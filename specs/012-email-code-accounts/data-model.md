# Data Model: Sign Up and Log In with a Code by Email

Times are `datetimeoffset`, in UTC.

## `methi_identity`

### Account

| Field             | Type                 | Rules                                           |
| ----------------- | -------------------- | ----------------------------------------------- |
| `Id`              | guid                 | Becomes `sub` in tokens                         |
| `Email`           | text, 254            | Unique. Trimmed and in lower case               |
| `Name`            | text, 100            | 1 to 100 characters after trimming              |
| `TermsVersion`    | text, 20             | Set by the server, not the browser              |
| `TermsAcceptedAt` | time                 |                                                 |
| `CreatedAt`       | time                 |                                                 |
| `Roles`           | list of AccountRole  | Any of customer, restaurant-staff, driver, admin |

### Attempt

One try to sign up or log in. Its id is random, because knowing it is needed to enter a code.

| Field             | Type       | Rules                                                        |
| ----------------- | ---------- | ------------------------------------------------------------ |
| `Id`              | guid       | Random, version 4                                            |
| `Kind`            | text       | `SignUp` or `LogIn`                                          |
| `Email`           | text, 254  | As in Account                                                |
| `Name`            | text, 100  | Sign-up only                                                 |
| `TermsAcceptedAt` | time       | Sign-up only                                                 |
| `CodeHash`        | 32 bytes   | HMAC-SHA256 of id and code. Random bytes for an unknown address |
| `CodeExpiresAt`   | time       | 10 minutes after the code was made                           |
| `WrongTries`      | number     | 0 to 5. Back to 0 with a new code                            |
| `UsedAt`          | time, null | Set when the right code was entered                          |
| `RowVersion`      | rowversion | Guards tries and use                                         |

```mermaid
stateDiagram-v2
  [*] --> Waiting: started
  Waiting --> Waiting: wrong code, fewer than 5
  Waiting --> Ended: fifth wrong code, or 10 minutes passed
  Ended --> Waiting: new code
  Waiting --> Waiting: new code
  Waiting --> Used: right code
  Used --> [*]
```

A new code is possible until 1 hour after the start, within the limits. Rows are deleted after 24 hours.

### SentEmail

`Email` and `SentAt`. A new email needs the last one to be 60 seconds old, and fewer than 5 in the past hour. Deleted after 24
hours.

### RoleChange

`AccountId`, `Role`, `Given` (yes or no), `ChangedBy` (account id) and `ChangedAt`. Never changed or deleted.

### From libraries

OpenIddict's four tables and `OutboxMessages`.

## `methi_notification`

`InboxMessages` only.

## Redis, session store

| Key              | Holds                                         | Expires                                               |
| ---------------- | --------------------------------------------- | ----------------------------------------------------- |
| `session:{key}`  | As today: claims, tokens, when it began       | Customer only: 30 days. Any other role: 30 minutes idle |
| `renewing:{key}` | The lock for one renewal                      | 10 seconds                                            |

## Tokens

| Claim           | Example              | In                   |
| --------------- | -------------------- | -------------------- |
| `sub`           | the account's id     | Access and ID token  |
| `name`, `email` | Asha Rao             | Access and ID token  |
| `roles`         | `customer`, or a list | Access and ID token  |
| `aud`           | `methi-api`          | Access token         |
