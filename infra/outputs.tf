output "aks_name" {
  value = azurerm_kubernetes_cluster.oficina.name
}

output "resource_group_name" {
  value = azurerm_resource_group.oficina.name
}

output "postgres_host" {
  value = azurerm_postgresql_flexible_server.oficina.fqdn
}

output "postgres_database" {
  value = azurerm_postgresql_flexible_server_database.oficina.name
}
