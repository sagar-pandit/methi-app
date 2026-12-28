# Contract Changes: Codes by Email

The files in `api/` are the contract; this lists what changes in them.

| File                               | Version       | Change                                                                  |
| ---------------------------------- | ------------- | ----------------------------------------------------------------------- |
| `api/identity-service.openapi.yml` | new, 0.1.0    | The three requests under Codes, and health, as designed in [spec 012](../../012-email-code-accounts/contracts/identity-service.openapi.yml). Tokens and administration follow in stage 3 |
| `api/messaging.asyncapi.yml`       | 0.4.0 → 0.5.0 | The two commands below                                                  |

| Message              | Address                              | Fields                       |
| -------------------- | ------------------------------------ | ---------------------------- |
| `SendEmailCode`      | `notification.send-email-code`       | `email`, `code`, `expiresAt` |
| `SendNoAccountEmail` | `notification.send-no-account-email` | `email`, `expiresAt`         |

Both go over `methi.commands` to the new queue `methi.notification.email`.

The gateway's contract does not change: nothing outside this machine can reach the new requests.
