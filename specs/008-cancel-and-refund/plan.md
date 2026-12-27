# Implementation Plan: Cancel and Refund

**Branch**: `feature/008-cancel-and-refund` | **Date**: 2026-12-27 | **Spec**: [spec.md](./spec.md)

## Summary

Customers cancel waiting orders from the order page; staff and administrators cancel accepted ones.
Ordering decides whether a cancellation is allowed and asks Payment to return the money. Payment
decides from its own record whether that means a release, a refund or nothing, does it in its
existing worker, and reports back. Decisions are in [research.md](./research.md).

## Technical Context

**Language/Version**: C# on .NET 10; TypeScript with Angular 22

**Primary Dependencies**: ASP.NET Core minimal APIs with built-in validation, EF Core 10, the existing outbox and inbox, YARP, Angular Material. No new dependency.

**Storage**: SQL Server 2022, the Ordering and Payment databases

**Testing**: xUnit, Testcontainers, Vitest, Playwright accessibility tests

**Target Platform**: Local Docker Compose stack

**Project Type**: Microservices web application

**Performance Goals**: 95% of refunds confirmed on the order page within 10 seconds (SC-002)

**Constraints**: Money is returned at most once; only Ordering changes order state; services talk only by message

**Scale/Scope**: The project's load target of 1,000 visitors per minute

## Constitution Check

| Principle | How the plan meets it | Result |
|---|---|---|
| I Learning first | Teaches the compensating step of the saga, and refunds with an unknown outcome | Pass |
| II Simplicity | Extends the existing order, worker and answer code; the retry after a lost race is shared instead of written a third time | Pass |
| III Tests | Tests with every story; containers for integration tests; coverage stays at 70% or more | Pass |
| IV Contract first | OpenAPI and AsyncAPI updated before code, versions bumped, input validated | Pass |
| V Security | Each caller reaches only their orders; administrators need the role; no address, phone or reference in logs or staff and admin answers | Pass |
| VI Observable | Cancellations and refunds are logged and counted; a refund that gives up is an error and a count | Pass |
| VII Local first | Mock provider; nothing paid or hosted | Pass |

Re-checked after design: unchanged. No violations to justify.

## Project Structure

### Documentation (this feature)

```text
specs/008-cancel-and-refund/
├── brief.md, spec.md, plan.md, research.md, data-model.md, quickstart.md
├── contracts/changes.md
└── tasks.md             # made by /speckit-tasks
```

### Source code (what changes)

```text
api/                                    ordering, gateway OpenAPI; messaging AsyncAPI
backend/src/Methi.Messaging/            Contracts: refund messages; Rabbit/Topology.cs
backend/src/Methi.Services.Ordering/
├── Orders/                             order states, shared change with retry, customer cancel, refund news
├── StaffOrders/                        cannot complete
├── AdminOrders/                        view and cancel
├── Data/                               fields and migration
backend/src/Methi.Services.Payment/     Payments/, Provider/, migration
backend/src/Methi.Gateway/              appsettings.json: route /api/v1/admin/orders
backend/tests/                          the matching test projects, and Methi.Saga.IntegrationTests
frontend/methi-app/src/app/features/    orders: button, dialog, words; checkout: test methods
e2e/Tests/                              accessibility cases
```

**Structure Decision**: The existing services and feature folders. Administrators get a folder of
their own in Ordering, as staff have.

## Order of work

1. Contracts.
2. Messages and queue bindings; order fields and states; the shared change.
3. Customer cancels, with the page.
4. Refund in Payment, then "cannot complete".
5. Administrator view and cancel.
6. Failing and unanswered refunds, and money taken for a cancelled order.
7. Accessibility cases, docs, quickstart.
