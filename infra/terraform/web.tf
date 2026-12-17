resource "azurerm_static_web_app" "web" {
  name                = "orderflow-web"
  resource_group_name = azurerm_resource_group.main.name
  location            = var.web_location
  sku_tier            = "Free"
  sku_size            = "Free"

  lifecycle {
    ignore_changes = [repository_url, repository_branch, repository_token]
  }
}
