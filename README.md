# M365 Agents SDK .NET MVC App Calls Copilot Studio agent, with SSO

This repo is a small ASP.NET Core MVC app that:

- Signs users in with **Microsoft Entra ID (Azure AD)** using **OpenID Connect** + **Cookies**
- Uses **Microsoft.Identity.Web** to acquire **delegated access tokens** for the signed-in user
- Creates a **`CopilotClient`** (from `Microsoft.Agents.CopilotStudio.Client`) via DI using a token provider
- Exposes a protected endpoint `GET /copilot/probe` that:
  - starts a Copilot Studio conversation
  - asks a test question
  - returns the first text reply as JSON

It also supports **incremental consent**: if the user hasn’t consented to required scopes yet, the app redirects to Entra ID for consent and then returns to the probe endpoint.

---

## What’s in the code

### `Program.cs`
- Configures Entra ID authentication (`AddMicrosoftIdentityWebApp`)
- Enables token acquisition for downstream APIs (`EnableTokenAcquisitionToCallDownstreamApi`)
- Uses an in-memory token cache (`AddInMemoryTokenCaches`)
- Registers `CopilotClient` in DI with a `TokenProvider` that calls:
  - `ITokenAcquisition.GetAccessTokenForUserAsync(...)`

### `CopilotProbeController`
- `[Authorize]` protected controller
- `GET /copilot/probe` runs a test call to Copilot Studio using `CopilotClient`
- Catches `MicrosoftIdentityWebChallengeUserException` to trigger incremental-consent via `Challenge(...)`

---

## Prerequisites

- .NET SDK (the version matching the project’s target framework)
- An Entra ID tenant where you can register apps
- A Copilot Studio agent (and its Environment + Agent/Schema identifiers)
- Permission to grant consent (or an admin who can)

---

## 1) Create an Entra ID App Registration

Create an app registration in **Microsoft Entra admin center**:

1. **Register** a new application.
2. Add a **Web** platform and set a **redirect URI**:
   - For local dev: `https://localhost:<PORT>/signin-oidc`
   - `<PORT>` must match your local HTTPS port.
3. Create a **Client Secret** (Certificates & secrets) *or* use a dev cert approach as preferred.
4. (Optional but common) Ensure **ID tokens** and **Access tokens** are allowed as needed by your auth flow.
5. If your org requires it, configure:
   - Supported account types (single-tenant vs multi-tenant)
   - Sign-in audience
   - App roles / group claims, etc.

> The app uses **Authorization Code Flow** (`ResponseType = "code"`), which is the recommended approach for server-side web apps.

---

## 2) Configure `appsettings.json`

Create/update `appsettings.json` (or `appsettings.Development.json`) with these sections.

### Example

```json
{
  "AzureAd": {
    "Instance": "https://login.microsoftonline.com/",
    "TenantId": "<YOUR_TENANT_ID>",
    "ClientId": "<YOUR_CLIENT_ID>",
    "ClientSecret": "<YOUR_CLIENT_SECRET>",
    "CallbackPath": "/signin-oidc"
  },

  "CopilotStudioAgent": {
    "EnvironmentId": "<YOUR_ENVIRONMENT_ID>",
    "SchemaName": "<YOUR_AGENT_SCHEMA_NAME>"
  }
}
