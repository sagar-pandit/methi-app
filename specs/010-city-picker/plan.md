# Implementation Plan: City Picker

**Branch**: `feature/010-city-picker` | **Date**: 2026-12-27 | **Spec**: [spec.md](./spec.md)

## Summary

The restaurants page gets a city choice and moves from the list of all restaurants to the list of one
city's restaurants, both of which Catalog already offers. The city lives in the page's address, and the
last valid one is remembered in the browser. Checkout stops asking for a city and uses the one of the
basket's restaurant, which Ordering adds to the basket it already returns. Decisions are in
[research.md](./research.md).

## Technical Context

**Language/Version**: TypeScript 6 with Angular 22; C# on .NET 10

**Primary Dependencies**: Angular Material, Angular Router, `httpResource`; ASP.NET Core minimal APIs, EF Core 10. No new dependency.

**Storage**: The browser's `localStorage` for the remembered city. No database change.

**Testing**: Vitest, xUnit, Testcontainers, Playwright with axe

**Target Platform**: Local Docker Compose stack; current desktop and phone browsers

**Project Type**: Microservices web application

**Performance Goals**: 95% of city changes show the new restaurants within 1 second (SC-005)

**Constraints**: No breaking contract change; the app talks only to the gateway; keyboard and screen reader use (FR-015)

**Scale/Scope**: 2 pages and 1 response change; 11 cities in the sample data. The cities are one more small request when the restaurants page opens.

## Constitution Check

| Principle | How the plan meets it | Result |
|---|---|---|
| I Learning first | Teaches the address as page state, dependent requests with signals, and an additive contract change | Pass |
| II Simplicity | A native select, one small service for remembering, one new response field; no state library | Pass |
| III Tests | Unit, integration and end-to-end tests with each story; coverage stays at 70% or more | Pass |
| IV Contract first | The Ordering and gateway OpenAPI files change first, with versions after those of 008 | Pass |
| V Security | The server still checks the delivery city; a city from the address is used only if it is in the served list | Pass |
| VI Observable | Existing logs, traces and metrics cover the same requests; no new operation | Pass |
| VII Local first | Nothing paid or hosted | Pass |

Re-checked after design: unchanged. No violations to justify.

## Project Structure

### Documentation (this feature)

```text
specs/010-city-picker/
├── spec.md, plan.md, research.md, data-model.md, quickstart.md
├── checklists/requirements.md
├── contracts/changes.md
└── tasks.md             # made by /speckit-tasks
```

### Source code (what changes)

```text
api/                                    ordering-service and gateway OpenAPI
backend/src/Methi.Services.Ordering/
└── Baskets/BasketView.cs               the restaurant's city
backend/tests/Methi.Services.Ordering.IntegrationTests/BasketTests.cs
frontend/methi-app/src/app/features/
├── restaurants/                        city choice, chosen-city service, v2 list, models, README
├── basket/basket.models.ts             the new field
└── checkout/                           city shown instead of typed; what is filled in
e2e/Tests/                              browsing by city, checkout, accessibility states
load/gateway.js                         lists one city's restaurants, as the app now does
docs/architecture/flows/02-browse-restaurants.md, README.md, postman/
```

**Structure Decision**: The existing feature folders. The choice of city stays in `restaurants/`, because
no other page needs it: links to `/restaurants` without a city are completed there.

## Order of work

008 merges to `main` first, and `main` is then merged into this branch before step 1. Both features change the
contract versions, `checkout.page.ts` and `AccessibilityTests.Ordering.cs`.

1. Contracts.
2. Choose a city (P1): models, city choice, v2 list, messages, browsing tests.
3. Checkout (P2): the basket's new field, then the checkout page. Independent of step 2.
4. Keep the choice (P3): the chosen-city service, completing an address without a city.
5. Accessibility states, load script, documentation, quickstart run.

Existing end-to-end tests change in the step that changes what they test. The sample data has about 4 or
5 restaurants in each city, so no real city has a second page: paging is tested with made-up answers.
