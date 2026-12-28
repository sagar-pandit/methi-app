# Implementation Plan: Accounts and Tokens

**Branch**: `feature/014-accounts-and-tokens` | **Date**: 2026-12-28 | **Spec**: [spec.md](./spec.md)

## Summary

Identity learns to check codes, create accounts, issue tokens and manage roles. OpenIddict signs, renews and revokes the tokens;
our code decides who gets them. This is stage 3 of [spec 012's plan](../012-email-code-accounts/plan.md). Its
[research](../012-email-code-accounts/research.md) applies; what was decided in addition is in [research.md](./research.md).

In the spec's words, a "proof of login" is an access token with an ID token, and a "renewal" is a refresh token.

## Technical Context

**Language/Version**: C# on .NET 10

**Primary Dependencies**: New: OpenIddict 7.10.1 (`OpenIddict.AspNetCore`, `OpenIddict.EntityFrameworkCore`). Existing: ASP.NET Core minimal APIs, EF Core 10, Methi.Messaging

**Storage**: SQL Server, database `methi_identity`: new columns, two tables for roles and OpenIddict's four

**Testing**: xUnit, Testcontainers (SQL Server)

**Target Platform**: Local Docker Compose stack

**Project Type**: Microservices web application, backend only

**Performance Goals**: Refusals for known and unknown addresses within 10 ms of each other (SC-003)

**Constraints**: No code, token, secret, name or address in a log; a role change shows within 5 minutes; nothing else changes

**Scale/Scope**: 1 service, 5 new requests, 1 run-once command, 1 migration. About 200 logins a minute at the load target

## Constitution Check

| Principle | How the plan meets it | Result |
|---|---|---|
| I Learning first | Teaches token issuing, rotating refresh tokens, and rules that hold when requests arrive at once | Pass |
| II Simplicity | No ASP.NET Core Identity, no screens, one lock helper instead of two locking styles | Pass |
| III Tests | Rules tested without Docker, everything else against SQL Server; real Catalog and Ordering check the tokens | Pass |
| IV Contract first | `api/identity-service.openapi.yml` changes before the code | Pass |
| V Security | Keyed hashes, counted tries, keys outside version control, roles checked in the database, a security review | Pass |
| VI Observable | Counters and logs by outcome, without personal data | Pass |
| VII Local first | Nothing new to run except one short-lived container | Pass |

Re-checked after design: unchanged.

## Project Structure

```text
api/identity-service.openapi.yml           0.2.0: tokens and administration
backend/src/Methi.Services.Identity/
├── Accounts/                              Account, Role, RoleChange, AccountAdmin, AdminEndpoints
├── Codes/                                 Attempt (tries, use, terms), CodeChecker (new), CodeSender
├── Tokens/                                TokenSetup, TokenEndpoint, TokenOptions, TokenOutcomes, GatewayClient
├── Cleanup/CleanupWorker.cs               also OpenIddict's old rows
└── Data/                                  lock helper, role tables, migration
backend/tests/
├── Methi.Services.Identity.Tests/         attempt rules
├── Methi.Services.Identity.IntegrationTests/   logging in, refusals, renewing, roles, logs
└── Methi.Saga.IntegrationTests/           Catalog and Ordering accept the tokens
infra/docker/                              compose (identity-register, keys), sql/identity-sample-data.sql
scripts/setup-sign-in.ps1                  two keys
postman/, README.md, api/README.md, docs/architecture/
```

**Structure Decision**: As in stage 2, folders by feature in one project.

## Order of work

1. Contract, packages, tables and keys.
2. Stories 1 and 2 together: checking codes, creating accounts, tokens, refusals.
3. Story 3: renewing and ending.
4. Story 4: roles.
5. Clean-up, local stack, documentation.
6. Security review, all tests, quickstart run.

The developer's machine is short of memory. Tests run one project at a time, and the stack starts only for the last step.

## Risks

| Risk | What we do |
|---|---|
| OpenIddict logs codes at its default level | Level Warning, set in code so that settings cannot lower it by accident (R7), and a test |
| The library behaves differently from the trial | Every rule of the spec has its own test against the real library and SQL Server |
| Keys missing on a machine that ran setup before | The service does not start, and says which script to run |
