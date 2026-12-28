# Implementation Plan: Sign Up and Log In with a Code by Email

**Branch**: `feature/012-email-code-accounts` | **Date**: 2026-12-28 | **Spec**: [spec.md](./spec.md)

## Summary

A new Identity service owns accounts and checks codes, and Notification emails them. The gateway exchanges a right code for
tokens and keeps the cookie session it has today. The dialogs gain a code step. Keycloak goes. Decisions are
in [research.md](./research.md), and the reason for the new service is in
[ADR-008](../../docs/architecture/adr-008-own-identity-service.md).

## Technical Context

**Language/Version**: C# on .NET 10; TypeScript 6 with Angular 22

**Primary Dependencies**: New: OpenIddict 7.10.1, MailKit 5.2.0 and, in containers, Mailpit v1.35.1. Existing: ASP.NET Core minimal APIs, EF Core 10, YARP, StackExchange.Redis, Angular Material

**Storage**: SQL Server, with new databases `methi_identity` and `methi_notification`; Redis for sessions, now with a volume

**Testing**: xUnit, Testcontainers (SQL Server, RabbitMQ, Redis, Mailpit), Vitest, Playwright with axe

**Target Platform**: Local Docker Compose stack; current desktop and phone browsers

**Project Type**: Microservices web application

**Performance Goals**: 95% of emails in the test inbox within 5 seconds (SC-003)

**Constraints**: No code in a log or address; the same answers for known and unknown addresses; the page's address stays the same

**Scale/Scope**: 1 new service, 2 services and the gateway changed, 2 dialogs, 4 login paths in the app. About 200 logins a minute at
the load target; sessions, not logins, carry the load.

## Constitution Check

| Principle | How the plan meets it | Result |
|---|---|---|
| I Learning first | Teaches one-time codes, token issuing, a BFF session and a distributed lock | Pass |
| II Simplicity | No ASP.NET Core Identity, because there are no passwords; one text field for the code; no admin screens | Pass |
| III Tests | Unit, container and end-to-end tests in each stage; coverage stays at 70% or more | Pass |
| IV Contract first | Identity contract written; the AsyncAPI and gateway files change first in their stage | Pass |
| V Security | Keyed hashes, limits, one answer for all addresses, protection against other sites. A security review in stages 3 and 4 | Pass |
| VI Observable | Logins, sign-ups, refused codes, emails and role changes are logged and counted, without codes or addresses | Pass |
| VII Local first | Mailpit instead of an email provider; nothing paid | Pass |

Re-checked after design: unchanged. The new service is justified in ADR-008.

## Project Structure

### Documentation (this feature)

```text
specs/012-email-code-accounts/
├── spec.md, plan.md, research.md, data-model.md, quickstart.md
├── checklists/requirements.md
├── contracts/identity-service.openapi.yml, contracts/changes.md
└── tasks.md             # made by /speckit-tasks
```

### Source code (what changes)

```text
api/                                    identity-service (new), gateway, messaging
backend/src/
├── Methi.Services.Identity/            NEW, port 5007
│   ├── Codes/                          start, resend, check, limits, hashing
│   ├── Accounts/                       account, find, give and take roles
│   ├── Tokens/                         OpenIddict setup and token endpoint
│   ├── Cleanup/                        removes old attempts and tokens
│   └── Data/                           context, migrations
├── Methi.Services.Notification/        Emails/ (handlers, templates, sender), Data/ (inbox)
├── Methi.Messaging/                    Contracts/EmailMessages.cs, the new queue in Rabbit/Topology.cs
└── Methi.Gateway/Auth/                 IdentityClient, LogIn, SessionLock, OtherSites (new);
                                        SignInSetup, TokenRenewal, SessionLifetime, SessionTicketStore (changed)
backend/tests/
├── Methi.Services.Identity.Tests/, Methi.Services.Identity.IntegrationTests/     NEW
├── Methi.Services.Notification.Tests/  templates, expired messages
└── Methi.Gateway.Tests/, Methi.Gateway.IntegrationTests/     Identity instead of Keycloak
frontend/methi-app/src/app/
├── shared/account-dialogs/             code step, email step, AccountDialogService
└── core/auth/                          session service, guards, interceptor
infra/docker/                           compose, init.sql, identity-sample-data.sql
scripts/setup-sign-in.ps1               keys and new secrets
e2e/Tests/                              Mailpit helper; sign-in, registration, session, accessibility
.github/workflows/                      build.yml, zap.yml
```

**Structure Decision**: Identity follows Catalog's layout: folders by feature, one project, its own migrations image.

## Order of work

Each stage is one pull request, reviewed by the user before the next begins. `main` keeps working after each.

| Stage | Contains | Done when |
|---|---|---|
| 2 Codes by email | Identity with attempts, limits and outbox; Notification sending; Mailpit; both databases | A request to Identity puts a code in the test inbox. The app is unchanged |
| 3 Accounts and tokens | Checking codes, accounts, OpenIddict, keys, sample accounts, roles for admins, clean-up; security review | A code gives tokens that Catalog's and Ordering's token check accepts, in tests. The app is unchanged |
| 4 Switch over | Gateway, dialogs, login paths, services' issuer, Redis volume, end-to-end tests; security review | All of [quickstart.md](./quickstart.md) works. Keycloak still runs, unused |
| 5 Remove Keycloak | Container, realm, database, secrets, tests, CI, README, design documents | No file outside `specs/` and the ADRs needs Keycloak |

Stage 4 is the largest. Its parts cannot be merged separately, because services trust one issuer and the old login
page gives tokens of the other. It is built in this order: gateway, services, dialogs, login paths, tests.

## Risks

| Risk | What we do |
|---|---|
| OpenIddict writes codes to its log by default | Log level Warning, and a test that searches the logs (R2) |
| Simultaneous renewals end sessions | One at a time per session, tested with 100 rounds of 8 requests (R9, SC-006) |
| A login service of our own has a hole | Two security reviews, and OWASP's authentication guidance as the checklist |
| Local RabbitMQ or Notification is down | Nobody can log in; the dialog says to try again. Existing sessions keep working |
