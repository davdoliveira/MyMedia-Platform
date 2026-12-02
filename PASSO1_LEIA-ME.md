# Passo 1 — MyMedia + Docker + CI: o que fazer

## A. Copiar os ficheiros novos
Copia o conteúdo desta pasta para a **raiz do teu clone** (a pasta onde está o `README.md` e a pasta `MyMedia/`), aceitando substituir o `README.md`:

- `.env.example`, `docker-compose.yml`, `README.md`
- `.github/workflows/ci.yml`
- `MyMedia/Dockerfile`, `MyMedia/.dockerignore`
- `MyMedia/TP.Tests/` (projeto de testes)

## B. Fazer 5 edições no Visual Studio (Ctrl+H, "Localizar e substituir")

1. `MyMedia/TP.Frontend/Program.cs`
   - Procura: `string apiUrl = "https://localhost:7140";`
   - Substitui por: `string apiUrl = builder.Configuration["Api:BaseUrl"] ?? "https://localhost:7140";`
2. `MyMedia/TP.Backend.Data/SeedData.cs`
   - Procura: `context.Database.EnsureCreated();`
   - Substitui por: `await context.Database.MigrateAsync();`
3. `MyMedia/TP.Backend.API/Controllers/EncomendasController.cs`
   - Procura: `Roles = "Administrador,Funcionário"`
   - Substitui por: `Roles = "Administrador,Funcionario"`
4. `MyMedia/TP.Backend.API/appsettings.json`
   - Procura a linha `"Key": "EstaEUmaChave...`
   - Substitui o valor por: `"[DEFINIR-VIA-USER-SECRETS-OU-ENV]"`
5. `.gitignore` (raiz): acrescenta no fim uma linha `.env`

Não mexas em mais nada no código.

## C. Tirar do Git os ficheiros que já deviam estar ignorados
Numa PowerShell, na raiz do repositório:

```powershell
git rm --cached MyMedia/TP.Backend.API/appsettings.Development.json
git rm --cached MyMedia/TP.Admin.Gestao/appsettings.Development.json
git rm --cached MyMedia/TP.Frontend/appsettings.Development.json
git rm --cached MyMedia/TP.Backend.API/TP.Backend.API.csproj.user
git rm --cached MyMedia/TP.Admin.Gestao/TP.Admin.Gestao.csproj.user
git rm --cached MyMedia/TP.Frontend/TP.Frontend.csproj.user
git rm --cached MyMedia/TP.Frontend.Mobile/TP.Frontend.Mobile.csproj.user
```
(Os ficheiros continuam no teu PC, só deixam de ser versionados.)

## D. Validar, por esta ordem
1. **Testes** (instala o Docker Desktop mais tarde, isto só precisa do VS): `dotnet test MyMedia/TP.Tests/TP.Tests.csproj`
   - Se falhar a compilar ou algum teste falhar, **copia-me o erro completo**.
2. **Migrations coerentes com o modelo** (importante, passámos de `EnsureCreated` para `Migrate`):
   `dotnet tool install --global dotnet-ef` e depois, em `MyMedia/`:
   `dotnet ef migrations has-pending-model-changes --project TP.Backend.Data --startup-project TP.Backend.API`
   - Se disser que há alterações pendentes, diz-me. Não corras `migrations add` sem falarmos.
3. **Docker:** `Copy-Item .env.example .env`, edita o `.env`, e `docker compose up --build`.
   - Abre http://localhost:5113/swagger, http://localhost:5006 e http://localhost:5281.
   - Faz login na API com `admin@mymedia.com` / `DemoAdmin123!`.
4. **GitHub Actions:** faz commit e push; no separador *Actions* do repositório os 3 jobs devem ficar verdes.

## E. Commit sugerido
Faz commits pequenos (um por tema): `Add Docker and docker-compose`, `Add xUnit tests`, `Add GitHub Actions CI`, `Move secrets to environment variables`, `Fix role name and use EF migrations`, `Rewrite README`.
