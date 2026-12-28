# Contract Changes: Sign Up and Log In with a Code by Email

The files in `api/` are the contract; this lists what changes in them. Each changes in the stage that builds it.

| File                               | Version         | Stage | Change                                               |
| ---------------------------------- | --------------- | ----- | ---------------------------------------------------- |
| `api/identity-service.openapi.yml` | new, 0.1.0      | 2, 3  | [identity-service.openapi.yml](./identity-service.openapi.yml) |
| `api/messaging.asyncapi.yml`       | 0.4.0 → 0.5.0   | 2     | Two commands, below                                  |
| `api/gateway.openapi.yml`          | 0.10.0 → 0.11.0 | 4     | Below                                                |

## Messages

Both go from Identity over the exchange `methi.commands` to the queue `methi.notification.email`.

| Message              | Address                             | Fields                             |
| -------------------- | ----------------------------------- | ---------------------------------- |
| `SendEmailCode`      | `notification.send-email-code`      | `email`, `code`, `expiresAt`       |
| `SendNoAccountEmail` | `notification.send-no-account-email` | `email`, `expiresAt`              |

`SendEmailCode` is sensitive: it is cleared from the outbox once sent. After `expiresAt` neither is sent.

## Gateway

**Added.** Passed on to Identity, as in its contract: `POST /api/v1/sign-ups`, `POST /api/v1/sign-ins`,
`POST /api/v1/email-codes/{attemptId}/resend`, and `/api/v1/admin/accounts/...` for admins.

**Added.** Handled by the gateway:

`POST /api/v1/session` with `{ "attemptId": "...", "code": "123456" }`

| Answer | When                                                                         |
| ------ | ---------------------------------------------------------------------------- |
| 200    | Logged in. The session as in `GET`, with the session and `XSRF-TOKEN` cookies |
| 400    | `code-wrong`: try again. `code-ended`: expired, used or too many tries        |
| 403    | Sent by another website                                                      |
| 429    | Too many requests, with `Retry-After`                                        |
| 503    | Logging in cannot be reached                                                 |

**Changed.** `Session` gains `accountId`, present when someone is logged in. `POST /auth/logout` returns to the app without
visiting Keycloak. All calls that start, renew or check codes answer 403 to another website and 429 after 20 a
minute.

**Removed.** `GET /auth/login` and `GET /auth/register`. Only the app used them, and it changes in the same step.

## Tokens

The issuer changes from Keycloak's address to `http://methi-identity:8080/`. The claims that services read, `sub`,
`name`, `email`, `roles` and `aud`, stay the same.

## Replaced

`specs/011-landing-and-sign-in/contracts/sign-in.openapi.yml`, the proposal with passwords, will not be built.
