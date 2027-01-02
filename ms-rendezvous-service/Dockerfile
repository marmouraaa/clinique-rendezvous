# =========================
# Stage 1 : Build
# =========================
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ms-rendezvous-service.csproj .
RUN dotnet restore ms-rendezvous-service.csproj

COPY . .
RUN dotnet publish ms-rendezvous-service.csproj -c Release -o /app/publish --no-restore

# =========================
# Stage 2 : Runtime
# =========================
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8082

ENTRYPOINT ["dotnet", "ms-rendezvous-service.dll"]
