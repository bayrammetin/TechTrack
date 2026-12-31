FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY TechTrack.csproj ./
RUN dotnet restore TechTrack.csproj

COPY . ./
RUN dotnet publish TechTrack.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish ./
# Uygulama root yerine yetkisiz kullanıcıyla çalışır
USER $APP_UID
ENTRYPOINT ["dotnet", "TechTrack.dll"]
