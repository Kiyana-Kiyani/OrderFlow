resource "azurerm_mssql_server" "main" {
  name                = "orderflow-sql"
  resource_group_name = azurerm_resource_group.main.name
  location            = var.location
  version             = "12.0"
  minimum_tls_version = "1.2"

  administrator_login          = "orderflowadmin"
  administrator_login_password = local.set_outside_terraform

  lifecycle {
    ignore_changes = [administrator_login_password]
  }
}

resource "azurerm_mssql_firewall_rule" "azure_services" {
  name             = "AllowAllWindowsAzureIps"
  server_id        = azurerm_mssql_server.main.id
  start_ip_address = "0.0.0.0"
  end_ip_address   = "0.0.0.0"
}

resource "azurerm_mssql_database" "main" {
  name                        = "OrderFlowDB"
  server_id                   = azurerm_mssql_server.main.id
  collation                   = "SQL_Latin1_General_CP1_CI_AS"
  sku_name                    = "GP_S_Gen5_2"
  max_size_gb                 = 32
  min_capacity                = 0.5
  auto_pause_delay_in_minutes = 60
  storage_account_type        = "Local"
  zone_redundant              = false
}
