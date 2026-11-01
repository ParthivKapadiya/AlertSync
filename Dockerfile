FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY AlertSync.sln ./
COPY src/AlertSync.Web/AlertSync.Web.csproj src/AlertSync.Web/
COPY tests/AlertSync.Tests/AlertSync.Tests.csproj tests/AlertSync.Tests/
RUN dotnet restore src/AlertSync.Web/AlertSync.Web.csproj
COPY src/AlertSync.Web/ src/AlertSync.Web/
RUN dotnet publish src/AlertSync.Web/AlertSync.Web.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
VOLUME ["/app/App_Data"]
ENTRYPOINT ["dotnet", "AlertSync.Web.dll"]
