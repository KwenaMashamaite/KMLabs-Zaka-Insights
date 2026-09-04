# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER root
RUN apt-get update \
    && apt-get install -y --no-install-recommends fontconfig fonts-lato \
    && rm -rf /var/lib/apt/lists/*
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081


# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
ARG KMLABS_GITHUB_USERNAME
ARG KMLABS_GITHUB_PACKAGES_TOKEN
ENV KMLABS_GITHUB_USERNAME=$KMLABS_GITHUB_USERNAME
ENV KMLABS_GITHUB_PACKAGES_TOKEN=$KMLABS_GITHUB_PACKAGES_TOKEN
WORKDIR /src
COPY ["NuGet.Config", "./"]
COPY ["KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.Api/KMLabs.ZakaInsights.Api.csproj", "KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.Api/"]
COPY ["KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.Agents/KMLabs.ZakaInsights.Agents.csproj", "KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.Agents/"]
COPY ["KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.Application/KMLabs.ZakaInsights.Application.csproj", "KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.Application/"]
COPY ["KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.DataAccess/KMLabs.ZakaInsights.DataAccess.csproj", "KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.DataAccess/"]
COPY ["KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.Domain/KMLabs.ZakaInsights.Domain.csproj", "KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.Domain/"]
COPY ["KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.DTOs/KMLabs.ZakaInsights.DTOs.csproj", "KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.DTOs/"]
COPY ["KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.DocumentsImporter/KMLabs.ZakaInsights.DocumentsImporter.csproj", "KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.DocumentsImporter/"]
RUN dotnet restore "./KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.Api/KMLabs.ZakaInsights.Api.csproj"
COPY . .
WORKDIR "/src/KMLabs.ZakaInsights.Backend/KMLabs.ZakaInsights.Api"
RUN dotnet build "./KMLabs.ZakaInsights.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build -p:TreatWarningsAsErrors=false

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./KMLabs.ZakaInsights.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false -p:TreatWarningsAsErrors=false

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "KMLabs.ZakaInsights.Api.dll"]
