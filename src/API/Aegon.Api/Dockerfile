FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081
# Simulated ICOM (Bacen:Icom:Port)
EXPOSE 5142

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Central build and package settings, needed by every project during restore
COPY ["Directory.Build.props", "./"]
COPY ["Directory.Packages.props", "./"]

# Project files of the API and every project it depends on (restore needs them before the sources)
COPY ["src/API/Aegon.Api/Aegon.Api.csproj", "src/API/Aegon.Api/"]
COPY ["src/Common/Aegon.Common.Application/Aegon.Common.Application.csproj", "src/Common/Aegon.Common.Application/"]
COPY ["src/Common/Aegon.Common.Domain/Aegon.Common.Domain.csproj", "src/Common/Aegon.Common.Domain/"]
COPY ["src/Common/Aegon.Common.Infrastructure/Aegon.Common.Infrastructure.csproj", "src/Common/Aegon.Common.Infrastructure/"]
COPY ["src/Common/Aegon.Common.Presentation/Aegon.Common.Presentation.csproj", "src/Common/Aegon.Common.Presentation/"]
COPY ["src/Modules/Example/Aegon.Modules.Example.Application/Aegon.Modules.Example.Application.csproj", "src/Modules/Example/Aegon.Modules.Example.Application/"]
COPY ["src/Modules/Example/Aegon.Modules.Example.Domain/Aegon.Modules.Example.Domain.csproj", "src/Modules/Example/Aegon.Modules.Example.Domain/"]
COPY ["src/Modules/Example/Aegon.Modules.Example.Infrastructure/Aegon.Modules.Example.Infrastructure.csproj", "src/Modules/Example/Aegon.Modules.Example.Infrastructure/"]
COPY ["src/Modules/Example/Aegon.Modules.Example.IntegrationEvents/Aegon.Modules.Example.IntegrationEvents.csproj", "src/Modules/Example/Aegon.Modules.Example.IntegrationEvents/"]
COPY ["src/Modules/Example/Aegon.Modules.Example.Presentation/Aegon.Modules.Example.Presentation.csproj", "src/Modules/Example/Aegon.Modules.Example.Presentation/"]
COPY ["src/Modules/Accounts/Aegon.Modules.Accounts.Application/Aegon.Modules.Accounts.Application.csproj", "src/Modules/Accounts/Aegon.Modules.Accounts.Application/"]
COPY ["src/Modules/Accounts/Aegon.Modules.Accounts.Domain/Aegon.Modules.Accounts.Domain.csproj", "src/Modules/Accounts/Aegon.Modules.Accounts.Domain/"]
COPY ["src/Modules/Accounts/Aegon.Modules.Accounts.Infrastructure/Aegon.Modules.Accounts.Infrastructure.csproj", "src/Modules/Accounts/Aegon.Modules.Accounts.Infrastructure/"]
COPY ["src/Modules/Accounts/Aegon.Modules.Accounts.IntegrationEvents/Aegon.Modules.Accounts.IntegrationEvents.csproj", "src/Modules/Accounts/Aegon.Modules.Accounts.IntegrationEvents/"]
COPY ["src/Modules/Accounts/Aegon.Modules.Accounts.Presentation/Aegon.Modules.Accounts.Presentation.csproj", "src/Modules/Accounts/Aegon.Modules.Accounts.Presentation/"]
COPY ["src/Modules/Bacen/Aegon.Modules.Bacen/Aegon.Modules.Bacen.csproj", "src/Modules/Bacen/Aegon.Modules.Bacen/"]
COPY ["src/Modules/Spi/Aegon.Modules.Spi.Application/Aegon.Modules.Spi.Application.csproj", "src/Modules/Spi/Aegon.Modules.Spi.Application/"]
COPY ["src/Modules/Spi/Aegon.Modules.Spi.Domain/Aegon.Modules.Spi.Domain.csproj", "src/Modules/Spi/Aegon.Modules.Spi.Domain/"]
COPY ["src/Modules/Spi/Aegon.Modules.Spi.Infrastructure/Aegon.Modules.Spi.Infrastructure.csproj", "src/Modules/Spi/Aegon.Modules.Spi.Infrastructure/"]
COPY ["src/Modules/Spi/Aegon.Modules.Spi.IntegrationEvents/Aegon.Modules.Spi.IntegrationEvents.csproj", "src/Modules/Spi/Aegon.Modules.Spi.IntegrationEvents/"]
COPY ["src/Modules/Spi/Aegon.Modules.Spi.Presentation/Aegon.Modules.Spi.Presentation.csproj", "src/Modules/Spi/Aegon.Modules.Spi.Presentation/"]

RUN dotnet restore "src/API/Aegon.Api/Aegon.Api.csproj"

COPY . .
WORKDIR "/src/src/API/Aegon.Api"
RUN dotnet build "./Aegon.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build --no-restore

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Aegon.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false --no-restore

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Aegon.Api.dll"]
