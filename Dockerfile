# Build:  docker build -t eventmngt-api .
# Run:    docker run -p 8080:8080 -e ConnectionStrings__EventDb="Server=...;Database=Event_DB;User Id=...;Password=...;TrustServerCertificate=True" -e Jwt__Key="<32+ random chars>" eventmngt-api
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props EventMngt.sln ./
COPY src/EventMngt.Domain/EventMngt.Domain.csproj src/EventMngt.Domain/
COPY src/EventMngt.Application/EventMngt.Application.csproj src/EventMngt.Application/
COPY src/EventMngt.Infrastructure/EventMngt.Infrastructure.csproj src/EventMngt.Infrastructure/
COPY src/EventMngt.Api/EventMngt.Api.csproj src/EventMngt.Api/
RUN dotnet restore src/EventMngt.Api/EventMngt.Api.csproj
COPY src/ src/
RUN dotnet publish src/EventMngt.Api/EventMngt.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "EventMngt.Api.dll"]
