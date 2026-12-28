# Implementation Plan: Codes by Email

**Branch**: `feature/013-codes-by-email` | **Date**: 2026-12-28 | **Spec**: [spec.md](./spec.md)

## Summary

A new Identity service takes three requests: start signing up, start logging in and send a new code. It saves the attempt with a
keyed hash of the code, and queues a command. Notification reads it and sends the email to Mailpit. This is stage 2 of
[spec 012's plan](../012-email-code-accounts/plan.md). Its [research](../012-email-code-accounts/research.md) applies; what was
decided in addition is in [research.md](./research.md).

## Technical Context

**Language/Version**: C# on .NET 10

**Primary Dependencies**: New: MailKit 5.2.0; in containers, Mailpit v1.35.1. Existing: ASP.NET Core minimal APIs, EF Core 10, Methi.Messaging

**Storage**: SQL Server: new databases `methi_identity` and `methi_notification`

**Testing**: xUnit, Testcontainers (SQL Server, RabbitMQ, Mailpit)

**Target Platform**: Local Docker Compose stack

**Project Type**: Microservices web application, backend only

**Performance Goals**: 95% of emails in the test inbox within 5 seconds (SC-001)

**Constraints**: No code, name or email address in a log; the same answer for every address; nothing else changes

**Scale/Scope**: 1 new service with 3 requests, 1 service that gets its first task, 2 messages, 2 databases

## Constitution Check

| Principle | How the plan meets it | Result |
|---|---|---|
| I Learning first | Teaches one-time codes, keyed hashes, database locks and sending email from a queue | Pass |
| II Simplicity | Plain text emails; OpenIddict waits until stage 3; no interface with a single implementation | Pass |
| III Tests | Unit tests without Docker, container tests for database, broker and inbox; coverage stays at 70% or more | Pass |
| IV Contract first | Contracts change before the code; Identity and Notification meet only on the broker | Pass |
| V Security | Every input checked, limits, keyed hash with a secret from `.env`, ports open to this machine only | Pass |
| VI Observable | Counters and logs without personal data, traces through the broker, health and readiness checks | Pass |
| VII Local first | Mailpit runs locally and passes nothing on | Pass |

Re-checked after design: unchanged. The new service is justified in ADR-008.

## Project Structure

```text
api/                                       identity-service.openapi.yml (new), messaging.asyncapi.yml, README.md
backend/src/
├── Methi.Messaging/                       Contracts/EmailMessages.cs, Rabbit/Topology.cs
├── Methi.Services.Identity/               NEW, port 5007
│   ├── Accounts/Account.cs                email address and name
│   ├── Codes/                             CodeEndpoints, CodeSender, Attempt, SentEmail, SendLimit, CodeMaker,
│   │                                      EmailAddress, CodeOptions, CodeMetrics, CodeSetup
│   ├── Cleanup/CleanupWorker.cs           removes old attempts and counts
│   └── Data/                              context, table setup, migrations
└── Methi.Services.Notification/
    ├── Emails/                            handlers, texts, EmailSender, options, setup
    └── Data/                              context, migrations
backend/tests/
├── Methi.Services.Identity.Tests/                         NEW, without Docker
├── Methi.Services.Identity.IntegrationTests/              NEW
├── Methi.Services.Notification.Tests/                     texts
└── Methi.Services.Notification.IntegrationTests/          NEW, with Mailpit
infra/docker/                              compose files, sql/init.sql, sql/identity-sample-data.sql
infra/observability/prometheus/            the new service
scripts/                                   setup-sign-in.ps1 (hash key), seed-db.ps1
.github/workflows/docker.yml, .vscode/, postman/, README.md, .env.example, docs/architecture/folder-structure.md
```

**Structure Decision**: Identity follows Payment and Catalog: folders by feature, one project, its own migration image. The Kubernetes
files are left alone: they do not run Keycloak or a database either.

## Order of work

1. Contracts, messages and queue.
2. Identity with its database, then Story 1: signing up, up to the queued message.
3. Notification sends the email. Story 1 works from end to end.
4. Story 2: logging in, and the email without an account.
5. Story 3: new codes and limits.
6. Clean-up, containers, CI, documentation, quickstart run.
