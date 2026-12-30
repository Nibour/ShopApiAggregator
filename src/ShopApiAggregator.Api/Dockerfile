FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["global.json", "Directory.Build.props", "Directory.Packages.props", "./"]
COPY ["src/ShopApiAggregator.Api/ShopApiAggregator.Api.csproj", "src/ShopApiAggregator.Api/"]
COPY ["src/ShopApiAggregator.Application/ShopApiAggregator.Application.csproj", "src/ShopApiAggregator.Application/"]
COPY ["src/ShopApiAggregator.Domain/ShopApiAggregator.Domain.csproj", "src/ShopApiAggregator.Domain/"]
COPY ["src/ShopApiAggregator.Infrastructure/ShopApiAggregator.Infrastructure.csproj", "src/ShopApiAggregator.Infrastructure/"]
RUN dotnet restore "src/ShopApiAggregator.Api/ShopApiAggregator.Api.csproj"
COPY . .
WORKDIR "/src/src/ShopApiAggregator.Api"
RUN dotnet build "./ShopApiAggregator.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./ShopApiAggregator.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ShopApiAggregator.Api.dll"]
