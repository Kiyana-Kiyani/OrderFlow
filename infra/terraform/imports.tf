locals {
  rg_id = "/subscriptions/${data.azurerm_client_config.current.subscription_id}/resourceGroups/rg-orderflow"
}

import {
  to = azurerm_resource_group.main
  id = local.rg_id
}

import {
  to = azurerm_mssql_server.main
  id = "${local.rg_id}/providers/Microsoft.Sql/servers/orderflow-sql"
}

import {
  to = azurerm_mssql_database.main
  id = "${local.rg_id}/providers/Microsoft.Sql/servers/orderflow-sql/databases/OrderFlowDB"
}

import {
  to = azurerm_mssql_firewall_rule.azure_services
  id = "${local.rg_id}/providers/Microsoft.Sql/servers/orderflow-sql/firewallRules/AllowAllWindowsAzureIps"
}

import {
  to = azurerm_container_app_environment.main
  id = "${local.rg_id}/providers/Microsoft.App/managedEnvironments/orderflow-env"
}

import {
  to = azurerm_container_app.api
  id = "${local.rg_id}/providers/Microsoft.App/containerApps/api"
}

import {
  to = azurerm_container_app.worker["worker-payment"]
  id = "${local.rg_id}/providers/Microsoft.App/containerApps/worker-payment"
}

import {
  to = azurerm_container_app.worker["worker-courier"]
  id = "${local.rg_id}/providers/Microsoft.App/containerApps/worker-courier"
}

import {
  to = azurerm_container_app.rabbitmq
  id = "${local.rg_id}/providers/Microsoft.App/containerApps/rabbitmq"
}

import {
  to = azurerm_container_app.redis
  id = "${local.rg_id}/providers/Microsoft.App/containerApps/redis"
}

import {
  to = azurerm_static_web_app.web
  id = "${local.rg_id}/providers/Microsoft.Web/staticSites/orderflow-web"
}
