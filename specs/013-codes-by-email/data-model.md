# Data Model: Codes by Email

A part of [spec 012's data model](../012-email-code-accounts/data-model.md). Times are `datetimeoffset`, in UTC.

## `methi_identity`

**Accounts**: `Id` (guid), `Email` (254, unique), `Name` (100), `TermsVersion` (20), `TermsAcceptedAt`, `CreatedAt`. Only the
sample accounts for now. Roles follow in stage 3.

**Attempts**

| Field             | Type           | Rules                                                               |
| ----------------- | -------------- | ------------------------------------------------------------------- |
| `Id`              | guid           | Random, version 4                                                   |
| `Kind`            | text, 20       | `SignUp` or `LogIn`                                                 |
| `Email`           | text, 254      | Valid, trimmed and in lower case ([research R1](./research.md))     |
| `Name`            | text, 100 null | Trimmed. Sign-up only                                               |
| `TermsAcceptedAt` | time, null     | Sign-up only                                                        |
| `CodeHash`        | 32 bytes       | HMAC-SHA256 of id and code. Random when the email holds no code     |
| `CodeExpiresAt`   | time           | 10 minutes after the code was made                                  |
| `StartedAt`       | time           | A new code is possible for 1 hour. Deleted after 24 hours           |
| `RowVersion`      | rowversion     |                                                                     |

`WrongTries` and `UsedAt` follow in stage 3, with checking.

**SentEmails**: `Id`, `Email`, `SentAt`. Index on both. Deleted after 24 hours.

**OutboxMessages**: from Methi.Messaging.

## `methi_notification`

**InboxMessages** and **OutboxMessages**, both from Methi.Messaging. The outbox stays empty: the library's publisher expects it.

## Which email is sent

| Kind    | Address has an account | Message              |
| ------- | ---------------------- | -------------------- |
| Sign up | Yes or no              | `SendEmailCode`      |
| Log in  | Yes                    | `SendEmailCode`      |
| Log in  | No                     | `SendNoAccountEmail` |

It is decided each time an email is sent, also for a new code.
