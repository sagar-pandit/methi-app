# Sign up, log in and authorised request

Target design, built by spec 012. Until then the running system sends the browser to Keycloak instead.
Decisions: [ADR-008](../adr-008-own-identity-service.md) for accounts and codes,
[ADR-002](../adr-002-identity-and-bff.md) for the session at the gateway.

## Sign up and log in

Everything happens in a dialog. The page's address never changes.

```mermaid
flowchart TD
  A["Sign up: name, email, terms"] --> C["Identity stores a keyed hash<br/>of a new 6-digit code"]
  B["Log in: email"] --> D{"Account exists?"}
  D -- Yes --> C
  D -- No --> E["Email: no account, please sign up"]
  C --> F["Notification emails the code"]
  E --> G["Dialog asks for the code, whatever was emailed"]
  F --> G
  G --> H{"Correct, unused and in time?"}
  H -- "No, tries left" --> G
  H -- "No tries left, or expired" --> I["Ask for a new code"]
  I --> J["Same steps again, with a new code"]
  H -- Yes --> K{"Account exists?"}
  K -- No --> L["Create it with the customer role"] --> M
  K -- Yes --> M["Identity issues tokens to the gateway"]
  M --> N["Gateway stores them in session Redis,<br/>sets an HTTP-only, secure cookie"]
  N --> O["Dialog closes, header shows the name"]
```

## Authorised request

```mermaid
flowchart TD
  A["Browser calls a protected API"] --> B{"Valid session cookie?"}
  B -- No --> C["Gateway answers 401,<br/>app opens the log in dialog"]
  B -- Yes --> I{"Access token expired?"}
  I -- Yes --> W["Renew, one request at a time per session.<br/>The others wait and use the result"]
  W --> J{"Renewal succeeds?"}
  J -- "Refused" --> K["End session"] --> C
  J -- "No answer" --> X["503, session kept"]
  J -- Yes --> L
  I -- No --> L{"State-changing request<br/>without valid CSRF token?"}
  L -- Yes --> M["403"]
  L -- No --> N["Gateway forwards request with JWT"]
  N --> O{"Service: JWT valid?"}
  O -- No --> P["401"]
  O -- Yes --> Q{"Caller owns this resource<br/>or works at this restaurant?"}
  Q -- No --> R["403"]
  Q -- Yes --> S["Handle request"]
```

How the driver client, which is not a browser, gets its token is decided with the delivery step.
