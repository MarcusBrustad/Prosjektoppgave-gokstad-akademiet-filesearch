FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/FileSearch.Api/FileSearch.Api.csproj", "FileSearch.Api/"]
COPY ["src/FileSearch.Core/FileSearch.Core.csproj", "FileSearch.Core/"]
RUN dotnet restore "FileSearch.Api/FileSearch.Api.csproj"
COPY src/ .
WORKDIR "/src/FileSearch.Api"
RUN dotnet build "./FileSearch.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./FileSearch.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FileSearch.Api.dll"]
