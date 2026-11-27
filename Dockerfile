# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/Kooshi.Integration.TestApi/Kooshi.Integration.TestApi.csproj", "src/Kooshi.Integration.TestApi/"]
RUN dotnet restore "src/Kooshi.Integration.TestApi/Kooshi.Integration.TestApi.csproj"

COPY . .
WORKDIR "/src/src/Kooshi.Integration.TestApi"
RUN dotnet publish "Kooshi.Integration.TestApi.csproj" --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Kooshi.Integration.TestApi.dll"]
