# Kooshi Integration Test API

Lean .NET 10 minimal API scaffold for the Bank of Cyprus Hackathon. It deliberately contains no assumed Bank of Cyprus routes or mock providers.

## Run

```powershell
dotnet run --project .\src\Kooshi.Integration.TestApi
```

- Health: `GET /health`
- Development OpenAPI JSON: `/swagger/v1/swagger.json`
- Development Swagger UI: `/swagger`

## Bank of Cyprus configuration

Set secrets outside source control. The client is only registered with a base address when `BankOfCyprus__BaseUrl` is configured.

```powershell
$env:BankOfCyprus__BaseUrl = "https://<verified-sandbox-host>/"
$env:BankOfCyprus__ClientId = "<client-id>"
$env:BankOfCyprus__ClientSecret = "<client-secret>"
```

Use verified Bank of Cyprus documentation before adding any request path, headers, scopes, or authentication flow.
