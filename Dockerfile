# ---- build ------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Shelved.sln ./
COPY src/Shelved.Web/Shelved.Web.csproj src/Shelved.Web/
COPY tests/Shelved.Tests/Shelved.Tests.csproj tests/Shelved.Tests/
RUN dotnet restore
COPY . .
RUN dotnet test --no-restore -c Release --logger "console;verbosity=minimal" \
 && dotnet publish src/Shelved.Web -c Release --no-restore -o /app

# ---- runtime ----------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
RUN mkdir -p /app/wwwroot/uploads /app/logs && chown -R app:app /app/wwwroot/uploads /app/logs
USER app
ENV ASPNETCORE_URLS=http://+:8080 \
    Hosting__BehindTlsProxy=true \
    Database__MigrateOnStartup=true
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=5s --start-period=40s CMD wget -qO- http://localhost:8080/health || exit 1
ENTRYPOINT ["dotnet", "Shelved.Web.dll"]
