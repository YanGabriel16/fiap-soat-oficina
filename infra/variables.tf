variable "resource_group_name" {
  type        = string
  description = "Nome do Resource Group existente ou a ser criado"
  default     = "rg-oficina-techchallenge"
}

variable "location" {
  type    = string
  default = "brazilsouth"
}

variable "cluster_name" {
  type    = string
  default = "oficina-aks"
}

variable "node_count" {
  type    = number
  default = 2
}

variable "postgres_admin_password" {
  type      = string
  sensitive = true
}
