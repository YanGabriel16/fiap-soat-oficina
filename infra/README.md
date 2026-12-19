# Infraestrutura Terraform e Kubernetes

## 1. O que será provisionado

O Terraform cria:

- Resource Group `rg-oficina-techchallenge`.
- Cluster Kubernetes AKS `oficina-aks` com dois nós.
- PostgreSQL Flexible Server versão 16.
- Banco de dados `oficina`.
- Regra de firewall para acesso dos serviços Azure.

Arquivos principais:

- `main.tf`: recursos do Azure.
- `variables.tf`: região, nomes e quantidade de nós.
- `outputs.tf`: endereço do PostgreSQL e nomes criados.

## 2. Instalar as ferramentas

Abra o PowerShell e execute:

```powershell
winget install -e --id Microsoft.AzureCLI
winget install -e --id Kubernetes.kubectl
winget install -e --id Hashicorp.Terraform
```

Feche e abra um novo terminal e confirme:

```powershell
az version
kubectl version --client
terraform version
```

## 3. Entrar na conta Azure

```powershell
az login
az account list --output table
az account set --subscription "SUBSTITUA_PELO_ID_OU_NOME_DA_SUBSCRIPTION"
az account show --output table
```

A conta precisa de permissão para criar grupos de recursos, clusters AKS e servidores PostgreSQL.

## 4. Provisionar os recursos

Na raiz do repositório:

```powershell
cd C:\Users\User\Repos\fiap-fase-1

$POSTGRES_PASSWORD="Fiap@2026"

cd infra
terraform init
terraform fmt -recursive
terraform validate
terraform plan -var="postgres_admin_password=$POSTGRES_PASSWORD"
terraform apply -var="postgres_admin_password=$POSTGRES_PASSWORD"
```

Confirme digitando `yes` quando solicitado.

Consulte os resultados:

```powershell
terraform output
terraform output -raw postgres_host
terraform output -raw postgres_database
terraform output -raw aks_name
terraform output -raw resource_group_name
```

## 5. Conectar ao AKS

```powershell
az aks get-credentials `
  --resource-group rg-oficina-techchallenge `
  --name oficina-aks `
  --overwrite-existing

kubectl config current-context
kubectl get nodes
```

## 6. Criar os Secrets do Kubernetes

Volte para a raiz do projeto:

```powershell
cd C:\Users\User\Repos\fiap-fase-1

$POSTGRES_HOST=terraform -chdir=infra output -raw postgres_host
$POSTGRES_PASSWORD="Fiap@2026"

$DB_CONNECTION_STRING="Host=$POSTGRES_HOST;Port=5432;Database=oficina;Username=oficina;Password=$POSTGRES_PASSWORD"
$JWT_KEY="OficinaJwtKey2026!Fase2#9mK4pR7xT2vL8sW6"
$WEBHOOK_API_KEY="OficinaWebhookKey2026!Fase2#X4nR9pT7vM2sL8"

kubectl create namespace oficina

kubectl create secret generic oficina-secrets `
  --namespace oficina `
  --from-literal="ConnectionStrings__DefaultConnection=$DB_CONNECTION_STRING" `
  --from-literal="Jwt__Key=$JWT_KEY" `
  --from-literal="Integracoes__WebhookApiKey=$WEBHOOK_API_KEY"

kubectl create secret generic postgres-secrets `
  --namespace oficina `
  --from-literal="password=$POSTGRES_PASSWORD"
```

Se os Secrets já existirem, atualize-os assim:

```powershell
kubectl create secret generic oficina-secrets `
  --namespace oficina `
  --from-literal="ConnectionStrings__DefaultConnection=$DB_CONNECTION_STRING" `
  --from-literal="Jwt__Key=$JWT_KEY" `
  --from-literal="Integracoes__WebhookApiKey=$WEBHOOK_API_KEY" `
  --dry-run=client -o yaml | kubectl apply -f -

kubectl create secret generic postgres-secrets `
  --namespace oficina `
  --from-literal="password=$POSTGRES_PASSWORD" `
  --dry-run=client -o yaml | kubectl apply -f -
```

## 7. Implantar a aplicação

Crie o Secret usado pelo Kubernetes para baixar a imagem privada do GHCR:

```powershell
kubectl create secret docker-registry ghcr-secret `
  --namespace oficina `
  --docker-server=ghcr.io `
  --docker-username=YanGabriel16 `
  --docker-password="SUBSTITUA_PELO_GITHUB_PERSONAL_ACCESS_TOKEN"
```

O token precisa da permissão `read:packages`. Se o Secret já existir:

```powershell
kubectl delete secret ghcr-secret -n oficina
kubectl create secret docker-registry ghcr-secret `
  --namespace oficina `
  --docker-server=ghcr.io `
  --docker-username=YanGabriel16 `
  --docker-password="SUBSTITUA_PELO_GITHUB_PERSONAL_ACCESS_TOKEN"
```

Antes do deploy, confirme a imagem em `../k8s/deployment.yaml`:

```yaml
image: ghcr.io/yangabriel16/oficina-api:latest
```

Depois execute:

```powershell
kubectl apply -k k8s
kubectl get pods,svc,hpa -n oficina
kubectl get service oficina-api -n oficina --watch
```

Quando o campo `EXTERNAL-IP` estiver preenchido:

```text
http://EXTERNAL-IP/swagger
```

Acompanhe o funcionamento:

```powershell
kubectl logs -n oficina deployment/oficina-api
kubectl rollout status deployment/oficina-api -n oficina --timeout=5m
kubectl get hpa -n oficina --watch
```

## 8. Connection string para GitHub Actions

A variável `DB_CONNECTION_STRING` deve seguir este formato:

```text
Host=<postgres_host>;Port=5432;Database=oficina;Username=oficina;Password=Fiap@2026
```

Para o GitHub Actions, cadastre no repositório:

- `AZURE_CREDENTIALS`.
- `AKS_CLUSTER_NAME`: `oficina-aks`.
- `AKS_RESOURCE_GROUP`: `rg-oficina-techchallenge`.
- `POSTGRES_PASSWORD`: `Fiap@2026`.
- `DB_CONNECTION_STRING`.
- `JWT_KEY`: `OficinaJwtKey2026!Fase2#9mK4pR7xT2vL8sW6`.
- `WEBHOOK_API_KEY`: `OficinaWebhookKey2026!Fase2#X4nR9pT7vM2sL8`.

## 9. Remover a aplicação do Kubernetes

```powershell
kubectl delete -k k8s
kubectl delete namespace oficina
```

## 10. Remover toda a infraestrutura Azure

```powershell
cd C:\Users\User\Repos\fiap-fase-1\infra
terraform destroy -var="postgres_admin_password=Fiap@2026"
```
