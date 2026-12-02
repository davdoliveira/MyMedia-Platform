# Dockerfile multi-stage partilhado pelos 3 projetos web.
# Contexto de build: a pasta MyMedia/ (onde está a solução).
#   docker build --build-arg PROJECT=TP.Backend.API -t mymedia-api ./MyMedia
# PROJECT pode ser: TP.Backend.API | TP.Frontend | TP.Admin.Gestao

# ---------- 1) build ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG PROJECT
WORKDIR /src

# Copiar só os .csproj primeiro: o "restore" fica em cache enquanto as dependências não mudarem.
COPY TP.Backend.Data/TP.Backend.Data.csproj      TP.Backend.Data/
COPY TP.Shared.RCL/TP.Shared.RCL.csproj          TP.Shared.RCL/
COPY TP.Backend.API/TP.Backend.API.csproj        TP.Backend.API/
COPY TP.Frontend/TP.Frontend.csproj              TP.Frontend/
COPY TP.Admin.Gestao/TP.Admin.Gestao.csproj      TP.Admin.Gestao/
RUN dotnet restore "${PROJECT}/${PROJECT}.csproj"

COPY . .
RUN dotnet publish "${PROJECT}/${PROJECT}.csproj" -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- 2) runtime (imagem pequena, sem SDK) ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
ARG PROJECT
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080 \
    APP_DLL=${PROJECT}.dll
EXPOSE 8080

# Não correr como root
USER app
ENTRYPOINT ["sh", "-c", "exec dotnet \"$APP_DLL\""]
