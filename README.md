# Oficina API — Tech Challenge Fase 1 e Fase 2

API REST para gestão do atendimento de uma oficina mecânica, cobrindo clientes, veículos, catálogo de serviços e peças, ordens de serviço, orçamentos, estoque, histórico e relatórios operacionais.

## Objetivo do projeto

Digitalizar o fluxo de uma oficina: cadastrar clientes e veículos, abrir ordens de serviço, elaborar orçamentos, controlar aprovação ou recusa, movimentar o estoque e acompanhar o histórico de cada operação.

## Descrição da solução

A aplicação implementa uma API REST com autenticação por JWT e autorização por perfis (`Admin`, `Atendente` e `Cliente`). O fluxo principal é:

1. Cadastro e autenticação do usuário.
2. Cadastro do cliente, veículo e itens do catálogo.
3. Abertura da ordem de serviço com orçamento.
4. Baixa automática dos itens utilizados no estoque.
5. Aprovação ou recusa do orçamento pelo cliente.
6. Reposição automática do estoque quando o orçamento é recusado.
7. Controle do ciclo de status da ordem e consulta dos históricos.
8. Consulta de relatórios de tempo, orçamento, status e estoque.

## Arquitetura utilizada

O projeto utiliza uma arquitetura monolítica em camadas, com separação inspirada em DDD:

```text
Controller → Service → Repository → Entity Framework Core → PostgreSQL
```

- `Api`: inicialização, configurações, autenticação, Swagger e middlewares.
- `Application`: controllers, requests, services e regras de aplicação.
- `Domain`: entidades, enums, DTOs, interfaces e regras de domínio.
- `Infra.Data`: contexto EF Core, mapeamentos e repositories.
- `Infra.Data.Postgres`: provider PostgreSQL e migrations.

Os controllers não acessam o banco diretamente. As regras ficam nos services e no domínio, enquanto os repositories concentram o acesso a dados.

Documentação de arquitetura e DDD: [docs/ddd/README.md](./docs/ddd/README.md).

## Tecnologias utilizadas

- C#
- .NET 10
- ASP.NET Core Web API com Controllers
- Entity Framework Core 10
- PostgreSQL 16
- Npgsql
- JWT Bearer Authentication
- Swagger/OpenAPI com Swashbuckle
- Docker e Docker Compose
- NUnit e Moq para testes unitários
- Migrations do Entity Framework Core

## Pré-requisitos

Para execução local:

- .NET SDK 10
- PostgreSQL 16 ou Docker Desktop
- Git

Para execução conteinerizada:

- Docker Desktop com Docker Compose habilitado

## Execução com Docker

Na raiz do projeto, execute:

```powershell
docker compose up -d --build
```

Os serviços disponibilizados são:

| Serviço | Endereço |
|---|---|
| API | `http://localhost:8080` |
| Swagger | `http://localhost:8080/swagger` |
| PostgreSQL | `localhost:5432` |

O Docker Compose utiliza:

```text
Database: meubanco
Username: postgres
Password: 123456
```

Para acompanhar os logs:

```powershell
docker compose logs -f api
docker compose logs -f postgres
```

Para parar os containers:

```powershell
docker compose down
```

As migrations são aplicadas automaticamente durante a inicialização da API.

## Execução local

Com um PostgreSQL disponível e a connection string configurada em `appsettings.json`:

```powershell
dotnet restore
dotnet run --project src/Oficina.Api/Oficina.Api.csproj
```

A API local utiliza, por padrão, `http://localhost:5080`.

## Execução dos testes

Executar todos os testes da solução:

```powershell
dotnet test Oficina.sln
```

Executar apenas os testes da aplicação:

```powershell
dotnet test tests/Oficina.Application.Tests/Oficina.Application.Tests.csproj
```

Executar somente os testes dos controllers:

```powershell
dotnet test tests/Oficina.Application.Tests/Oficina.Application.Tests.csproj --filter "FullyQualifiedName~Controllers"
```

Os testes utilizam NUnit e Moq e cobrem respostas HTTP, autorização, validações, regras de orçamento, estoque, históricos e relatórios.

## Swagger e documentação da API

Com a aplicação local:

- Swagger: [http://localhost:5080/swagger](http://localhost:5080/swagger)
- Em Docker: [http://localhost:8080/swagger](http://localhost:8080/swagger)

Também estão disponíveis exemplos de requisições no [Postman](./postman/) e no arquivo [item-catalogo.http](./item-catalogo.http), além da collection de relatórios [Relatorios.postman_collection.json](./postman/Relatorios.postman_collection.json).

## Decisão sobre o banco de dados

Foi escolhido o PostgreSQL por ser um banco relacional open source, estável e adequado ao domínio da oficina, que possui relacionamentos claros entre clientes, veículos, ordens, orçamentos, itens e históricos.

O modelo relacional também facilita:

- Integridade referencial.
- Transações para criação da OS e movimentação de estoque.
- Consultas com joins e filtros por período.
- Uso de migrations versionadas pelo Entity Framework Core.
- Execução padronizada via Docker.

## Autenticação e credenciais de demonstração

A autenticação é feita pelo endpoint:

```text
POST /api/auth/login
```

O ambiente do Postman utiliza as seguintes senhas de demonstração:

| Perfil | E-mail | Senha |
|---|---|---|
| Admin | Gerado automaticamente pelo Postman | `Admin@123456` |
| Cliente | Gerado automaticamente pelo Postman | `Cliente@123456` |

Os e-mails são gerados com timestamp para evitar duplicidade. O fluxo completo está em [Oficina.postman_collection.json](./postman/Oficina.postman_collection.json) e o ambiente em [Oficina.postman_environment.json](./postman/Oficina.postman_environment.json).

Após o login, envie o token recebido no header:

```text
Authorization: Bearer {token}
```

## Estrutura dos principais diretórios

```text
src/
├── Oficina.Api/
│   ├── Configurations/
│   ├── Middleware/
│   ├── Program.cs
│   └── Startup.cs
├── Oficina.Application/
│   ├── Controllers/
│   ├── Requests/
│   └── Services/
├── Oficina.Domain/
│   ├── Common/
│   ├── Dtos/
│   ├── Entities/
│   ├── Enums/
│   └── Interfaces/
├── Oficina.Infra.Data/
│   ├── Context/
│   ├── Mappings/
│   └── Repositories/
└── Oficina.Infra.Data.Postgres/
    └── Migrations/

tests/
└── Oficina.Application.Tests/
    ├── Controllers/
    └── Services/

context/
└── arquitetura.md
```

## Documentação DDD

A documentação de arquitetura, camadas, entidades, fluxo e decisões relacionadas ao domínio está em [docs/ddd/README.md](./docs/ddd/README.md), com a arquitetura geral em [context/arquitetura.md](./context/arquitetura.md).

## Melhorias arquiteturais — Fase 2 ✅

A aplicação segue a composição de Clean Architecture para o monólito:

- ✅ Controllers recebem requests HTTP e encaminham casos de uso.
- ✅ Casos de uso em `Oficina.Application/UseCases` representam criação de OS, alteração de status e decisão de orçamento.
- ✅ Os use cases críticos dependem diretamente de repositórios e `IUnitOfWork`, sem chamar services.
- ✅ Use cases são registrados automaticamente por convenção de `IUseCase`.
- ✅ `IUnitOfWork` controla transações, persistência e rollback.
- ✅ `EfUnitOfWork` e os repositórios EF Core ficam em `Oficina.Infra.Data`.
- ✅ A composição de repositórios e Unit of Work ocorre na API.
- ✅ Exceções específicas do domínio são convertidas pelo tratamento global em Problem Details.
- ✅ Estoque evoluiu para reserva na aprovação e baixa definitiva na finalização: `QuantidadeEstoque - QuantidadeReservada` representa disponibilidade.
- 🔄 Services legados permanecem temporariamente para consultas e fluxos ainda não migrados.

Estrutura de dependências atual:

```text
Oficina.Api
  -> Oficina.Application
  -> Oficina.Infra.Data
  -> Oficina.Infra.Data.Postgres

Oficina.Application -> Oficina.Domain
Oficina.Infra.Data -> Oficina.Domain + Oficina.Application
Oficina.Infra.Data.Postgres -> Oficina.Infra.Data
```

## Vídeo da entrega


```text
Link do vídeo: https://...
```

## Evolução da Fase 2 ✅

A Fase 2 preserva o monólito em camadas e acrescenta uma fila operacional, integrações externas e infraestrutura de entrega.

### Fila de ordens de serviço ✅

`GET /api/ordens-servico` agora:

- exclui ordens `Finalizada` e `Entregue`;
- prioriza `EmExecucao > AguardandoAprovacao > EmDiagnostico > Recebida`;
- dentro de cada prioridade, lista as ordens mais antigas primeiro.

### Notificações externas ✅

Os endpoints abaixo são protegidos pelo header `X-Webhook-Key` e pela configuração `Integracoes:WebhookApiKey`:

```text
POST /api/ordens-servico/{id}/orcamento/notificacao
POST /api/ordens-servico/{id}/status/notificacao
```

Exemplo de decisão de orçamento:

```http
POST /api/ordens-servico/{id}/orcamento/notificacao
X-Webhook-Key: {webhook-key}
Content-Type: application/json

{
  "decisao": 1
}
```

Valores de `StatusOrcamento`: `Pendente = 0`, `Aprovado = 1`, `Recusado = 2`. O endpoint de status aceita o mesmo formato de `AtualizarStatusOrdemRequest`.

### Aprovação com prazo de peças ✅

A OS permanece em `AguardandoAprovacao` enquanto o atendente informa o prazo estimado:

```text
Atendente identifica peças faltantes
  -> informa prazo e observação no orçamento

Cliente aprova sem espera
  -> permitido somente quando todas as peças estão disponíveis

Cliente aprova com espera
  -> reserva as peças disponíveis
  -> cria solicitações das peças faltantes
  -> muda a OS para AguardandoPecas

Cliente recusa
  -> cancela a aprovação
  -> libera eventuais reservas
```

Quando peças chegam por `POST /api/itens-catalogo/{id}/estoque`, a API atende as solicitações pendentes pela ordem de prazo e reserva as peças recebidas. A OS retorna automaticamente para `EmExecucao` após todas as solicitações serem atendidas.

### Fluxo de estoque aprovado ✅

O estoque agora segue os estados da OS sem bloquear peças antes da autorização:

```text
Criação da OS
  -> verifica disponibilidade
  -> não altera QuantidadeEstoque

Aprovação do orçamento
  -> aumenta QuantidadeReservada
  -> mantém QuantidadeEstoque físico

Recusa do orçamento
  -> libera a reserva

Execução
  -> utiliza as peças reservadas

Finalização
  -> confirma a reserva
  -> reduz QuantidadeEstoque
  -> zera QuantidadeReservada do item
```

A API retorna `QuantidadeEstoque`, `QuantidadeReservada` e `QuantidadeDisponivel` no catálogo e nos relatórios de estoque.

### Docker Compose ✅

```powershell
docker compose up -d --build
docker compose ps
docker compose logs -f api
```

A imagem usa .NET 10 e a API permanece disponível em `http://localhost:8080`. JWT e webhook podem ser definidos no terminal:

```powershell
$env:JWT_KEY="OficinaJwtKey2026!Fase2#9mK4pR7xT2vL8sW6"
$env:WEBHOOK_API_KEY="OficinaWebhookKey2026!Fase2#X4nR9pT7vM2sL8"

docker compose up -d --build
```

### Kubernetes ✅

Os manifestos ficam em `k8s/`:

- `namespace.yaml`, `configmap.yaml` e `secret.yaml`;
- `postgres.yaml` para banco local no cluster;
- `deployment.yaml` e `service.yaml`;
- `hpa.yaml` para escala por CPU e memória;
- `kustomization.yaml` para instalação agrupada.

Deploy local ou em cluster existente:

```powershell
kubectl apply -k k8s
kubectl get pods,svc,hpa -n oficina
```

Substitua o Secret real antes do deploy e use a imagem publicada no GitHub Container Registry. O HPA mantém entre 2 e 10 réplicas com metas de 70% de CPU e 75% de memória.

### Terraform ✅

Os scripts em `infra/` provisionam no Azure:

- Resource Group;
- AKS;
- PostgreSQL Flexible Server 16;
- banco `oficina` e firewall básico.

Consulte [infra/README.md](./infra/README.md) para comandos e outputs.

### CI/CD ✅

O workflow `.github/workflows/ci-cd.yaml` executa build, testes, publicação da imagem GHCR e deploy no AKS em pushes para `main`.

Configure os Secrets do repositório:

- `AZURE_CREDENTIALS`;
- `AKS_CLUSTER_NAME`;
- `AKS_RESOURCE_GROUP`;
- `POSTGRES_PASSWORD`;
- `DB_CONNECTION_STRING`;
- `JWT_KEY`;
- `WEBHOOK_API_KEY`.

### Arquitetura da entrega ✅

```text
Cliente / sistema externo
        |
        v
LoadBalancer Kubernetes
        |
        v
Oficina API (2+ pods)
        |
        +--> PostgreSQL (manifest local ou Azure Flexible Server)

GitHub Actions
  -> restore/build/test
  -> build/push GHCR
  -> kubectl apply
  -> rollout status

Terraform
  -> Resource Group
  -> AKS
  -> PostgreSQL Flexible Server
```
