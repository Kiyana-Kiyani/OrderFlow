terraform {
  required_version = ">= 1.10"

  required_providers {
    azurerm = {
      source  = "hashicorp/azurerm"
      version = "~> 5.16"
    }
  }

  backend "azurerm" {
    resource_group_name  = "rg-orderflow-tfstate"
    storage_account_name = "storderflowtfstate"
    container_name       = "tfstate"
    key                  = "orderflow.tfstate"
    use_azuread_auth     = true
  }
}
