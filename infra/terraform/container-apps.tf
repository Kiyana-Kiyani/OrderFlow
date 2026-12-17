locals {
  set_outside_terraform = "set-outside-terraform"
  web_origin            = "https://${azurerm_static_web_app.web.default_host_name}"

  api_env = [
    { name = "ASPNETCORE_ENVIRONMENT", value = "Production" },
    { name = "Database__MigrateOnStartup", value = "true" },
    { name = "Seed__DemoData__Enabled", value = "true" },
    { name = "RabbitMQ__Host", value = "rabbitmq" },
    { name = "RabbitMQ__VirtualHost", value = "/" },
    { name = "RabbitMQ__Port", value = "5672" },
    { name = "RabbitMQ__Username", value = "rabbitmqadmin" },
    { name = "Jwt__Issuer", value = "orderflow-api" },
    { name = "Jwt__Audience", value = "orderflow-web" },
    { name = "Redis__ConnectionString", value = "redis:6379" },
    { name = "Cors__AllowedOrigins__0", value = local.web_origin },
    { name = "ConnectionStrings__Default", secret = "sql-connection" },
    { name = "RabbitMQ__Password", secret = "rabbitmq-password" },
    { name = "Jwt__SecretKey", secret = "jwt-secret" },
    { name = "Seed__DemoData__Password", secret = "demo-password" },
    { name = "Seed__Admin__Email", value = "admin@orderflow.azure" },
    { name = "Seed__Admin__Password", secret = "admin-password" },
    { name = "Cors__AllowedOrigins__1", value = "https://orderflow.kiyanakiyani.de" },
  ]

  worker_rabbitmq_env = [
    { name = "RabbitMQ__Host", value = "rabbitmq" },
    { name = "RabbitMQ__Port", value = "5672" },
    { name = "RabbitMQ__VirtualHost", value = "/" },
    { name = "RabbitMQ__Username", value = "rabbitmqadmin" },
  ]

  workers = {
    worker-payment = concat(
      [{ name = "DOTNET_ENVIRONMENT", value = "Production" }],
      local.worker_rabbitmq_env,
      [{ name = "RabbitMQ__Password", secret = "rabbitmq-password" }],
    )
    worker-courier = concat(
      [{ name = "DOTNET_ENVIRONMENT", value = "Production" }],
      local.worker_rabbitmq_env,
      [
        { name = "Redis__ConnectionString", value = "redis:6379" },
        { name = "RabbitMQ__Password", secret = "rabbitmq-password" },
      ],
    )
  }
}

resource "azurerm_container_app_environment" "main" {
  name                = "orderflow-env"
  resource_group_name = azurerm_resource_group.main.name
  location            = var.location

  workload_profile {
    name                  = "Consumption"
    workload_profile_type = "Consumption"
  }
}

resource "azurerm_container_app" "api" {
  name                         = "api"
  resource_group_name          = azurerm_resource_group.main.name
  container_app_environment_id = azurerm_container_app_environment.main.id
  revision_mode                = "Single"
  max_inactive_revisions       = 100
  workload_profile_name        = "Consumption"

  dynamic "secret" {
    for_each = toset([for e in local.api_env : e.secret if lookup(e, "secret", null) != null])
    content {
      name  = secret.value
      value = local.set_outside_terraform
    }
  }

  ingress {
    external_enabled = true
    target_port      = 8080
    transport        = "auto"

    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  template {
    min_replicas = 0
    max_replicas = 1

    container {
      name   = "api"
      image  = "ghcr.io/kiyana-kiyani/orderflow-api:latest"
      cpu    = 0.5
      memory = "1Gi"

      dynamic "env" {
        for_each = local.api_env
        content {
          name        = env.value.name
          value       = lookup(env.value, "value", null)
          secret_name = lookup(env.value, "secret", null)
        }
      }

      liveness_probe {
        transport     = "TCP"
        port          = 8080
        initial_delay = 0
        timeout       = 5
      }

      readiness_probe {
        transport               = "TCP"
        port                    = 8080
        interval_seconds        = 5
        timeout                 = 5
        failure_count_threshold = 48
        success_count_threshold = 1
      }

      startup_probe {
        transport               = "TCP"
        port                    = 8080
        initial_delay           = 1
        interval_seconds        = 1
        timeout                 = 3
        failure_count_threshold = 240
      }
    }

    http_scale_rule {
      name                = "http-scaler"
      concurrent_requests = "10"
    }
  }

  lifecycle {
    ignore_changes = [secret, template[0].container[0].image]
  }
}

resource "azurerm_container_app" "worker" {
  for_each = local.workers

  name                         = each.key
  resource_group_name          = azurerm_resource_group.main.name
  container_app_environment_id = azurerm_container_app_environment.main.id
  revision_mode                = "Single"
  max_inactive_revisions       = 100
  workload_profile_name        = "Consumption"

  secret {
    name  = "rabbitmq-password"
    value = local.set_outside_terraform
  }

  template {
    min_replicas = 1
    max_replicas = 1

    container {
      name   = each.key
      image  = "ghcr.io/kiyana-kiyani/orderflow-${each.key}:latest"
      cpu    = 0.25
      memory = "0.5Gi"

      dynamic "env" {
        for_each = each.value
        content {
          name        = env.value.name
          value       = lookup(env.value, "value", null)
          secret_name = lookup(env.value, "secret", null)
        }
      }
    }
  }

  lifecycle {
    ignore_changes = [secret, template[0].container[0].image]
  }
}

resource "azurerm_container_app" "rabbitmq" {
  name                         = "rabbitmq"
  resource_group_name          = azurerm_resource_group.main.name
  container_app_environment_id = azurerm_container_app_environment.main.id
  revision_mode                = "Single"
  max_inactive_revisions       = 100
  workload_profile_name        = "Consumption"

  secret {
    name  = "rabbitmq-password"
    value = local.set_outside_terraform
  }

  ingress {
    external_enabled = false
    target_port      = 5672
    exposed_port     = 5672
    transport        = "tcp"

    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  template {
    min_replicas = 1
    max_replicas = 1

    container {
      name   = "rabbitmq"
      image  = "docker.io/rabbitmq:3"
      cpu    = 0.5
      memory = "1Gi"

      env {
        name  = "RABBITMQ_DEFAULT_USER"
        value = "rabbitmqadmin"
      }

      env {
        name        = "RABBITMQ_DEFAULT_PASS"
        secret_name = "rabbitmq-password"
      }
    }
  }

  lifecycle {
    ignore_changes = [secret]
  }
}

resource "azurerm_container_app" "redis" {
  name                         = "redis"
  resource_group_name          = azurerm_resource_group.main.name
  container_app_environment_id = azurerm_container_app_environment.main.id
  revision_mode                = "Single"
  max_inactive_revisions       = 100
  workload_profile_name        = "Consumption"

  ingress {
    external_enabled = false
    target_port      = 6379
    exposed_port     = 6379
    transport        = "tcp"

    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  template {
    min_replicas = 1
    max_replicas = 1

    container {
      name   = "redis"
      image  = "docker.io/redis:7.2-alpine"
      cpu    = 0.25
      memory = "0.5Gi"
    }
  }
}
