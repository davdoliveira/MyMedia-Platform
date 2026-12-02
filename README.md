# MyMedia - E-Commerce Platform

[![CI](https://github.com/davdoliveira/MyMedia-Platform/actions/workflows/ci.yml/badge.svg)](https://github.com/davdoliveira/MyMedia-Platform/actions/workflows/ci.yml)

Plataforma de comércio eletrónico desenvolvida em .NET 8 como **trabalho de grupo** de uma unidade curricular do ISEC. Separa a lógica de negócio (API RESTful), o painel de administração (Backoffice) e a loja de clientes (Web e Mobile).

O sistema suporta um modelo B2B2C: vários fornecedores submetem produtos, o administrador aprova-os e define a margem de lucro, e os clientes compram através da loja.

## Arquitetura

```mermaid
flowchart LR
    Cliente([Cliente / Fornecedor<br/>browser]) -->|HTTP| FE
    Admin([Administrador<br/>browser]) -->|HTTP| BO
    Mobile[TP.Frontend.Mobile<br/>MAUI Blazor Hybrid] -->|REST + JWT| API

    subgraph Docker Compose
        FE[TP.Frontend<br/>Blazor Server :5006]
        BO[TP.Admin.Gestao<br/>Blazor Server :5281]
        API[TP.Backend.API<br/>ASP.NET Core Web API :5113]
        DB[(SQL Server 2022)]
    end

    FE -->|REST + JWT| API
    API -->|EF Core| DB
    BO -->|EF Core| DB

    RCL[[TP.Shared.RCL<br/>DTOs, serviços HTTP, páginas]] -.-> FE
    RCL -.-> API
    RCL -.-> Mobile
    DATA[[TP.Backend.Data<br/>entidades, DbContext, migrations]] -.-> API
    DATA -.-> BO
```

A solução tem **seis projetos**:

| Projeto | Função |
|---|---|
| `TP.Backend.API` | Web API REST: regras de negócio, autenticação JWT, Swagger |
| `TP.Backend.Data` | Entidades, `DbContext` (EF Core, Code-First), migrations e dados iniciais |
| `TP.Shared.RCL` | Razor Class Library: DTOs, serviços HTTP e páginas partilhadas |
| `TP.Frontend` | Loja web em Blazor **Server** (catálogo, carrinho, checkout, área do fornecedor) |
| `TP.Admin.Gestao` | Backoffice em Blazor Server |
| `TP.Frontend.Mobile` | App MAUI Blazor Hybrid (Android, iOS, macOS, Windows). Não entra no Docker nem no CI |

## Tecnologias

- **Backend:** C#, .NET 8 Web API, Entity Framework Core (Code-First), LINQ
- **Frontend / Backoffice:** Blazor Server, MAUI Blazor Hybrid, Bootstrap 5
- **Base de dados:** SQL Server
- **Segurança:** ASP.NET Core Identity, JWT, controlo de acesso por funções (RBAC)
- **Engenharia:** Docker (multi-stage), Docker Compose, xUnit, GitHub Actions

## Como correr

Pré-requisito: [Docker Desktop](https://www.docker.com/products/docker-desktop/). Não é preciso instalar .NET nem SQL Server.

```bash
git clone https://github.com/davdoliveira/MyMedia-Platform.git
cd MyMedia-Platform
cp .env.example .env      # Windows PowerShell: Copy-Item .env.example .env
# edita o .env e define MSSQL_SA_PASSWORD e JWT_KEY
docker compose up --build
```

| Serviço | URL |
|---|---|
| Loja | http://localhost:5006 |
| Backoffice | http://localhost:5281 |
| API (Swagger) | http://localhost:5113/swagger |

No primeiro arranque a API aplica as migrations e cria os dados iniciais (roles, categorias, modos de entrega e um administrador de demonstração: `admin@mymedia.com` / `DemoAdmin123!`, **só para demonstração**).

Para parar e apagar também a base de dados: `docker compose down -v`.

### Correr sem Docker (Visual Studio)

1. Define os segredos da API com *Manage User Secrets* (botão direito no projeto `TP.Backend.API`):
   `{ "Jwt": { "Key": "<chave-com-32+-caracteres>" } }`
2. Define vários projetos de arranque: `TP.Backend.API`, `TP.Frontend` e `TP.Admin.Gestao`.
3. Usa SQL Server LocalDB (connection string em `appsettings.json`). A base de dados é criada pelas migrations no arranque.

## Testes e CI

```bash
dotnet test MyMedia/TP.Tests/TP.Tests.csproj
```

Os testes (xUnit + EF Core InMemory) cobrem as regras de negócio mais importantes:

- cálculo do preço final a partir da margem de lucro;
- checkout: carrinho vazio, stock insuficiente e uso do preço da base de dados (não o enviado pelo cliente);
- expedição: desconto de stock, inativação do produto a zero e proteção contra expedir duas vezes;
- coerência entre os nomes de roles do `[Authorize]` e os roles emitidos no token.

O workflow `.github/workflows/ci.yml` corre em cada push e pull request:

1. build e testes;
2. build das três imagens Docker;
3. validação do `docker-compose.yml`.

## Funcionalidades

O sistema tem três perfis de utilizador, controlados por *Role-Based Access Control*.

- **Administrador (Backoffice):**
  - **Gestão de utilizadores:** aprovação de contas de fornecedores e clientes (*Pendente* → *Ativo*).
  - **Margens de lucro:** definição de uma margem percentual sobre o preço base; o preço final é calculado automaticamente.
  - **Moderação do catálogo:** aprovação e inativação de produtos.
  - **Expedição:** processamento de encomendas e atualização de estados, o que desconta o stock.
- **Fornecedor (área privada):**
  - **Inventário:** criação de produtos com preço base e stock.
  - **Acompanhamento:** estado dos produtos (*Pendente* / *Ativo*) e das vendas.
  - **Aprovação:** os produtos só ficam públicos depois de aprovados.
- **Cliente (loja):**
  - **Catálogo:** navegação por categorias em três níveis, com consultas LINQ.
  - **Carrinho:** persistente entre sessões (`LocalStorage`).
  - **Checkout:** verificação de stock e escolha do modo de entrega.

## Decisões técnicas

- **Um só Dockerfile parametrizado** (`--build-arg PROJECT=...`) para os três projetos web: menos duplicação, e o `restore` fica em cache porque só se copiam primeiro os `.csproj`.
- **Imagem final sem SDK** (`aspnet:8.0`) e a correr como utilizador não-root.
- **Segredos por variáveis de ambiente** (`.env`, fora do Git). O `appsettings.json` só tem um marcador, e a API recusa arrancar se a chave ou a connection string tiverem o marcador.
- **Migrations em vez de `EnsureCreated`**, para a base de dados evoluir de forma controlada.
- **Blazor Server:** as chamadas à API partem do servidor, por isso dentro do Docker o URL da API é interno (`http://api:8080`).
- **Testes com EF Core InMemory:** rápidos e sem infraestrutura, mas não reproduzem restrições do SQL Server (chaves estrangeiras, transações).

## Limitações conhecidas

- O backoffice (`TP.Admin.Gestao`) **não tem autenticação**: acede diretamente à base de dados. Adequado apenas a demonstração local.
- `PUT api/produtos/{id}/aprovar` na API não exige autorização.
- O stock só é descontado na expedição; duas expedições simultâneas de produtos com pouco stock não estão protegidas contra concorrência.
- O compose expõe apenas HTTP (sem HTTPS).
- A app mobile não está no CI e o URL da API está definido no código.
- Os testes cobrem a lógica dos controllers de produtos e encomendas; não há testes de interface nem de integração com SQL Server.

## Aplicação

<div align="center">

### Página Inicial
<img src="https://github.com/user-attachments/assets/86f96b2a-0276-4a8d-a37e-2f61b67d9641" width="800" alt="homescreen" />
<br><br>

### Catálogo e Navegação
<img src="https://github.com/user-attachments/assets/10fb7cb5-eae3-4ecf-9470-ce9d05bdf082" width="350" alt="musicpage" />
<br><br>

### Dashboard do Admin
<img src="https://github.com/user-attachments/assets/b34c19d9-ee0b-44e5-87c0-205561d9bfc4" width="800" alt="admin_edit" />

</div>
