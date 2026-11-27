# Kooshi Integration Test API

Lean .NET 10 minimal API scaffold for the Bank of Cyprus Hackathon. It deliberately contains no assumed Bank of Cyprus routes or mock providers.

## Run

```powershell
dotnet run --project .\src\Kooshi.Integration.TestApi
```

- Health: `GET /health`
- Development OpenAPI JSON: `/swagger/v1/swagger.json`
- Development Swagger UI: `/swagger`

## Docker deployment

Build the Release image from the repository root:

```powershell
docker build --tag kooshi-integration-test-api:latest .
```

The container listens on port `8080`. Supply all deployment configuration at runtime; do not put credentials, User Secrets, or a secrets file in the image. For the Kooshi VPS, provide these values through its deployment secret store (or an uncommitted environment file):

```text
ASPNETCORE_ENVIRONMENT=Demo
BankOfCyprus__BaseUrl=https://<verified-sandbox-host>/
BankOfCyprus__ClientId=<client-id>
BankOfCyprus__ClientSecret=<client-secret>
BankOfCyprus__RedirectUri=https://your-app.example/v1/auth/callback
DemoCards__Enabled=true
DemoCards__EnabledEnvironments__0=Demo
DemoCards__ApiKey=<demo-api-key>
```

Run it locally with the same variables (replace the placeholders, or use your VPS secret injection mechanism):

```powershell
docker run --rm --publish 8080:8080 `
  --env ASPNETCORE_ENVIRONMENT=Demo `
  --env BankOfCyprus__BaseUrl="https://<verified-sandbox-host>/" `
  --env BankOfCyprus__ClientId="<client-id>" `
  --env BankOfCyprus__ClientSecret="<client-secret>" `
  --env BankOfCyprus__RedirectUri="https://your-app.example/v1/auth/callback" `
  --env DemoCards__Enabled=true `
  --env DemoCards__EnabledEnvironments__0=Demo `
  --env DemoCards__ApiKey="<demo-api-key>" `
  kooshi-integration-test-api:latest
```

In the explicitly configured `Demo` environment, Swagger remains available at `/swagger`; it is not enabled for the default production environment. The mock-card routes additionally require all three `DemoCards` settings above. Health is available at `GET /health`.

## Bank of Cyprus configuration

Set secrets outside source control. For local development, initialize the existing User Secrets ID and set the values below (substitute your Bank of Cyprus sandbox credentials):

```powershell
dotnet user-secrets set "BankOfCyprus:BaseUrl" "https://sandbox-apis.bankofcyprus.com/" --project .\src\Kooshi.Integration.TestApi
dotnet user-secrets set "BankOfCyprus:ClientId" "<client-id>" --project .\src\Kooshi.Integration.TestApi
dotnet user-secrets set "BankOfCyprus:ClientSecret" "<client-secret>" --project .\src\Kooshi.Integration.TestApi
dotnet user-secrets set "BankOfCyprus:RedirectUri" "https://localhost:49390/v1/auth/callback" --project .\src\Kooshi.Integration.TestApi
```

For a VPS or other hosted environment, supply the same configuration through environment variables:

```powershell
$env:BankOfCyprus__BaseUrl = "https://<verified-sandbox-host>/"
$env:BankOfCyprus__ClientId = "<client-id>"
$env:BankOfCyprus__ClientSecret = "<client-secret>"
$env:BankOfCyprus__RedirectUri = "https://your-app.example/v1/auth/callback"
```

The development-only authentication probe is `POST /api/hackathon/boc/auth/test`. It verifies a client-credentials token request and returns metadata only; it never returns the access token.

The application token is cached in memory and refreshed 60 seconds before it expires. Never add credentials or access tokens to source control, logs, or diagnostics.

## Mock card demo

The hackathon-only card demo is deliberately isolated from the Bank of Cyprus integration. It maps no routes unless `DemoCards:Enabled` is true, the active environment is listed in `DemoCards:EnabledEnvironments`, and a non-empty `DemoCards:ApiKey` is configured. Development sets `DemoCards:Enabled` and `DemoCards:EnabledEnvironments` in `appsettings.Development.json`; configure the key in local User Secrets only:

```powershell
dotnet user-secrets set "DemoCards:ApiKey" "<a-local-demo-key>" --project .\src\Kooshi.Integration.TestApi
```

To test in Swagger, run the API with the `Development` environment and open `/swagger`. Select **Authorize**, enter the local User Secret value for `DemoApiKey`, and authorize. Then use these operations in order:

```powershell
dotnet user-secrets list --project .\src\Kooshi.Integration.TestApi
dotnet run --project .\src\Kooshi.Integration.TestApi
```

Copy the value shown for `DemoCards:ApiKey` into the `DemoApiKey` authorization dialog; Swagger sends it as `X-Demo-Api-Key`.

The demo has two deliberately fictional customers. Login requires the API key and returns an opaque customer session token that expires after 15 minutes. It is held in memory only, is not a Bank of Cyprus OAuth token, and must never be logged or committed.

| Username | Password | Cards visible |
| --- | --- | --- |
| `elena.demo` | `Elena-Only-2026!` | `demo-card-001`, `demo-card-003` |
| `andreas.demo` | `Andreas-Only-2026!` | `demo-card-002` |

1. Call `POST /v1/mock/auth/login` with one of the above JSON request bodies. Swagger supplies `X-Demo-Api-Key` automatically after authorizing `DemoApiKey`.
2. Copy the returned `sessionToken` into the **DemoCustomerSession** Swagger authorization dialog. Swagger sends it as `X-Demo-Customer-Session`.
3. Use the card operations below. Every card operation requires both headers and only returns the authenticated customer's cards. Attempting to block or view transactions for another customer's card returns `404` and does not reveal ownership.

- `GET /v1/mock/cards` — click **Try it out**, then **Execute**; copy one of your returned `cardId` values such as `demo-card-001`.
- `POST /v1/mock/cards/{cardId}/block` — click **Try it out**, enter that `cardId`, then **Execute**. A repeat call remains successful and returns `Blocked`.
- `GET /v1/mock/cards/{cardId}/transactions` — click **Try it out**, enter the same `cardId`, then **Execute** to receive up to ten newest fictional transactions.

All customers, accounts, cards, and transactions are fictional. Block status is retained in application memory only, and blocking is idempotent. The transaction route returns the latest ten mock transactions.

## Customer authorization

After creating a subscription, call `GET /v1/auth/authorize?subscriptionId={subscriptionId}`. The response contains the Bank of Cyprus Sandbox customer-consent URL. It uses the documented `response_type=code`, `scope=UserOAuth2Security`, `client_id`, `redirect_uri`, and lowercase `subscriptionid` parameters, plus a short-lived single-use OAuth `state` value.

Register the configured redirect URI with Bank of Cyprus. The bank redirects the customer to `GET /v1/auth/callback`; this endpoint validates the state and acknowledges receipt of the authorization code without logging or returning it. Exchanging the code and activating the subscription are intentionally not implemented yet.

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

## Accounts

`GET /v1/accounts?subscriptionId={subscriptionId}` proxies the Bank of Cyprus Sandbox Get Accounts operation:

`https://sandbox-apis.bankofcyprus.com/df-boc-org-sb/sb/psd2/v1/accounts`

It requires an `Authorization: Bearer {customer-access-token}` request header. This must be the customer `UserOAuth2Security` access token received only after the Bank of Cyprus consent flow and subscription activation—not the cached application `TPPOAuth2Security` token. The API rejects requests without a bearer token and forwards the token, supplied `subscriptionId`, a generated `journeyId`, and a Unix-seconds `timestamp` to the sandbox. Tokens and upstream response bodies are never logged.

The returned typed account list includes the documented account identifiers, name/type, `IBAN`, currency, timestamps, lending fields, and balances. In Swagger, use the **Authorize** button to provide the customer bearer token before calling this endpoint.

Additional customer-consented account operations are exposed in Swagger and require the same `Authorization: Bearer {customer-access-token}` header and `subscriptionId` query parameter:

- `GET /v1/accounts/{accountId}` gets account details.
- `GET /v1/accounts/{accountId}/balance` gets available and current balances.
- `GET /v1/accounts/{accountId}/transactions?startDate=YYYY-MM-DD&endDate=YYYY-MM-DD` gets an account statement. The API forwards dates to Bank of Cyprus as `dd/MM/yyyy` and fixes upstream `maxCount=10`, so no more than the last 10 matching transactions are requested.

These calls use the customer `UserOAuth2Security` token only; they do not substitute the application `TPPOAuth2Security` token or bypass the active subscription consent.

The local callback deliberately validates state and does not yet exchange the authorization code or activate the subscription. Until that existing flow is extended, obtain the customer token through the completed Bank of Cyprus OAuth/activation process and pass it in the request header. No mock account responses are provided.

Contract verified against the Bank of Cyprus official [Sandbox testing guide](https://developer.bankofcyprus.com/docs/how-to-test-our-apis) and [PSD2 Accounts API listing](https://sandbox.bankofcyprus.com/product/psd2-sb-aisp-pisp-alias/api/1869).
