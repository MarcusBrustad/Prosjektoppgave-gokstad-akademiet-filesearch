FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/FileSearch.Web/FileSearch.Web.csproj", "FileSearch.Web/"]
RUN dotnet restore "FileSearch.Web/FileSearch.Web.csproj"
COPY src/ .
WORKDIR "/src/FileSearch.Web"
RUN dotnet publish "./FileSearch.Web.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM nginx:alpine AS final
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html
COPY docker/nginx/nginx.conf /etc/nginx/nginx.conf
