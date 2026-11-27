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

Set secrets outside source control. For local development, initialize the existing User Secrets ID and set the values below (substitute your Bank of Cyprus sandbox credentials):

```powershell
dotnet user-secrets set "BankOfCyprus:BaseUrl" "https://sandbox-apis.bankofcyprus.com/" --project .\src\Kooshi.Integration.TestApi
dotnet user-secrets set "BankOfCyprus:ClientId" "<client-id>" --project .\src\Kooshi.Integration.TestApi
dotnet user-secrets set "BankOfCyprus:ClientSecret" "<client-secret>" --project .\src\Kooshi.Integration.TestApi
```

For a VPS or other hosted environment, supply the same configuration through environment variables:

```powershell
$env:BankOfCyprus__BaseUrl = "https://<verified-sandbox-host>/"
$env:BankOfCyprus__ClientId = "<client-id>"
$env:BankOfCyprus__ClientSecret = "<client-secret>"
```

The development-only authentication probe is `POST /api/hackathon/boc/auth/test`. It verifies a client-credentials token request and returns metadata only; it never returns the access token.

The application token is cached in memory and refreshed 60 seconds before it expires. Never add credentials or access tokens to source control, logs, or diagnostics.

## Subscriptions

The Hackathon API exposes the Bank of Cyprus Sandbox subscription flow at `POST /v1/subscriptions` and `GET /v1/subscriptions/{subscriptionId}`. Both operations obtain the cached application token automatically and add the required `Authorization`, `journeyId`, and `timeStamp` headers to the sandbox request.

Create a subscription with the account permissions your customer will consent to:

```json
{
  "accounts": {
    "transactionHistory": true,
    "balance": true,
    "details": true,
    "checkFundsAvailability": true
  }
}
```

`POST /v1/subscriptions` returns one subscription object. `GET /v1/subscriptions/{subscriptionId}` returns the Bank of Cyprus response array (containing the requested subscription). A returned subscription begins in a Bank of Cyprus status such as `PENDING`; it must still go through the Bank of Cyprus customer-consent and subscription-activation flow before it can be used for account APIs.
