provider "azurerm" {
  features {}
}

resource "azurerm_resource_group" "oficina" {
  name     = var.resource_group_name
  location = var.location
}

resource "azurerm_kubernetes_cluster" "oficina" {
  name                = var.cluster_name
  location            = azurerm_resource_group.oficina.location
  resource_group_name = azurerm_resource_group.oficina.name
  dns_prefix          = "oficina"

  default_node_pool {
    name       = "default"
    node_count = var.node_count
    vm_size    = "Standard_D2s_v4"
  }

  identity {
    type = "SystemAssigned"
  }
}

resource "azurerm_postgresql_flexible_server" "oficina" {
  name                   = "oficina-postgres-${random_integer.suffix.result}"
  resource_group_name    = azurerm_resource_group.oficina.name
  location               = azurerm_resource_group.oficina.location
  administrator_login    = "oficina"
  administrator_password = var.postgres_admin_password
  sku_name               = "B_Standard_B1ms"
  storage_mb             = 32768
  version                = "16"
  zone                   = "1"
}

resource "azurerm_postgresql_flexible_server_database" "oficina" {
  name      = "oficina"
  server_id = azurerm_postgresql_flexible_server.oficina.id
  collation = "en_US.utf8"
  charset   = "UTF8"
}

resource "azurerm_postgresql_flexible_server_firewall_rule" "azure_services" {
  name             = "allow-azure-services"
  server_id        = azurerm_postgresql_flexible_server.oficina.id
  start_ip_address = "0.0.0.0"
  end_ip_address   = "0.0.0.0"
}

resource "random_integer" "suffix" {
  min = 10000
  max = 99999
}
