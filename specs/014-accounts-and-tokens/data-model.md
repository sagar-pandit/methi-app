# Data Model: Accounts and Tokens

A part of [spec 012's data model](../012-email-code-accounts/data-model.md), added to what
[stage 2](../013-codes-by-email/data-model.md) made. Times are `datetimeoffset`, in UTC. All in `methi_identity`.

## Attempts, new columns

| Field          | Type           | Rules                                                       |
| -------------- | -------------- | ----------------------------------------------------------- |
| `TermsVersion` | text, 20, null | Sign-up only. The version when the terms were accepted      |
| `WrongTries`   | number         | 0 to 5. Back to 0 with a new code                           |
| `UsedAt`       | time, null     | Set once, by the right code. After that nothing changes     |

A code works while `UsedAt` is empty, `WrongTries` is below 5 and `CodeExpiresAt` is in the future. `RowVersion` stays as a guard.

## AccountRoles

| Field       | Type     | Rules                                                       |
| ----------- | -------- | ----------------------------------------------------------- |
| `AccountId` | guid     | An account. Key together with `Role`                        |
| `Role`      | text, 20 | `customer`, `restaurant-staff`, `driver` or `admin`         |

At least one account has `admin`, once there is one.

## RoleChanges

| Field       | Type     | Rules                                          |
| ----------- | -------- | ---------------------------------------------- |
| `Id`        | number   | Counts up                                      |
| `AccountId` | guid     | Whose role changed                             |
| `Role`      | text, 20 | As above                                       |
| `Given`     | yes/no   | No means taken away                            |
| `ChangedBy` | guid     | The admin's account                            |
| `ChangedAt` | time     |                                                |

Only added to. A request that changes nothing adds nothing. The customer role of a new account is not a change by an admin, and is not here.

## From OpenIddict

`OpenIddictApplications`, `OpenIddictAuthorizations`, `OpenIddictScopes` and `OpenIddictTokens`. A login is a row in the second; its
tokens point to it.

## Tokens

| Claim           | Example               | In                  |
| --------------- | --------------------- | ------------------- |
| `iss`           | `http://methi-identity:8080/` | Both        |
| `sub`           | the account's id      | Both                |
| `name`, `email` | Asha Rao              | Both                |
| `roles`         | `customer`, or a list | Both                |
| `aud`           | `methi-api`           | Access token        |

Someone without roles has no `roles` claim.

## Sample accounts

| Address                | Roles              |
| ---------------------- | ------------------ |
| `staff@methi.local`    | `restaurant-staff` |
| `customer@methi.local` | `customer`         |
| `driver@methi.local`   | `driver`           |
| `admin@methi.local`    | `admin`            |
| `multi@methi.local`    | `customer`, `driver` |

The script adds roles only to a sample account that it has just created or that has never had one, so that changes made by hand stay.
