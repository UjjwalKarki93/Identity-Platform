# syntax=docker/dockerfile:1.7

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS restore
WORKDIR /src
COPY Directory.Build.props global.json nuget.config Identity.Platform.slnx ./
COPY src/Identity.Domain/Identity.Domain.csproj src/Identity.Domain/
COPY src/Identity.Contracts/Identity.Contracts.csproj src/Identity.Contracts/
COPY src/Identity.Application/Identity.Application.csproj src/Identity.Application/
COPY src/Identity.Infrastructure/Identity.Infrastructure.csproj src/Identity.Infrastructure/
COPY src/Identity.Api/Identity.Api.csproj src/Identity.Api/
RUN dotnet restore src/Identity.Api/Identity.Api.csproj

FROM restore AS publish
COPY src/Identity.Domain/ src/Identity.Domain/
COPY src/Identity.Contracts/ src/Identity.Contracts/
COPY src/Identity.Application/ src/Identity.Application/
COPY src/Identity.Infrastructure/ src/Identity.Infrastructure/
COPY src/Identity.Api/ src/Identity.Api/
RUN dotnet publish src/Identity.Api/Identity.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
# The Microsoft ASP.NET image defines APP_UID (non-root). Do not run as root.
USER $APP_UID
COPY --from=publish /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
ENTRYPOINT ["dotnet", "Identity.Api.dll"]
