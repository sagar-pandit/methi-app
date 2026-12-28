# Implementation Plan: Landing Page and Sign-In Dialogs

**Branch**: `feature/011-landing-and-sign-in` | **Date**: 2026-12-27 | **Spec**: [spec.md](./spec.md)

## Summary

The restaurants page becomes a landing page: one box for city and search in the header, a breadcrumb, the modes
Dining Out, Delivery and Nightlife, a row of cuisine photographs, filters and restaurant cards. Only Delivery has content;
the other two say "Coming soon". It loads one city's restaurants with the existing API and
filters them in the browser. Logging in and signing up get dialogs, written against a proposed contract.
The build that the gateway serves keeps today's Keycloak redirect. A separate development build switches
the dialogs on with simulated answers. Decisions are in [research.md](./research.md).

## Technical Context

**Language/Version**: TypeScript 6 with Angular 22; C# on .NET 10 for the end-to-end tests only

**Primary Dependencies**: Angular Material (autocomplete, tabs, icon, dialog, form field, chips), Angular Router, `httpResource`, reactive forms. No new dependency.

**Storage**: None new. Search, filters and mode live in the page's address; the city as in spec 010.

**Testing**: Vitest; Playwright with axe, against the normal and the simulated development server

**Target Platform**: Current desktop and phone browsers, from 360 pixels wide

**Project Type**: Microservices web application; this feature changes the frontend only

**Performance Goals**: 95% of searches and filters change the list within 0.5 seconds; 95% of landing page visits show restaurants within 2 seconds (SC-004)

**Constraints**: No backend change; no simulated code and no password request in the served build; pictures come from the app's own address, as its content security policy requires; initial bundle within the existing budget

**Scale/Scope**: 1 page, 2 dialogs, 1 header; at most 50 restaurants in a city

## Constitution Check

| Principle | How the plan meets it | Result |
|---|---|---|
| I Learning first | Teaches page state in the address, an accessible city box, lazy dialogs, focus handling, and building against a contract before the server exists | Pass |
| II Simplicity | Filtering is one pure function; one switch; no state library and no new dependency. The two "Coming soon" modes are the user's decision and add one message, no structure for later | Pass |
| III Tests | Unit and accessibility tests with each story; a check that the served build holds no simulation; coverage stays at 70% or more | Pass |
| IV Contract first | [contracts/sign-in.openapi.yml](./contracts/sign-in.openapi.yml) comes before the dialogs. It stays out of `api/`, which describes what runs | Pass |
| V Security | The served build sends no password. Password handling needs a new decision in ADR-002 before spec 012 | Pass |
| VI Observable | No new server operation. Passwords are never logged | Pass |
| VII Local first | Photographs are free and stored in the repository; nothing hosted | Pass |

Re-checked after design, and again on 2026-12-27 with the city box, breadcrumb and modes: no violations to justify.

## Project Structure

### Documentation (this feature)

```text
specs/011-landing-and-sign-in/
├── spec.md, plan.md, research.md, data-model.md, quickstart.md
├── checklists/requirements.md
├── contracts/sign-in.openapi.yml
└── tasks.md             # made by /speckit-tasks
```

### Source code (what changes)

```text
frontend/methi-app/
├── angular.json, package.json          the simulated configuration and `npm run start:dialogs`
├── PHOTO-CREDITS.md                    source and licence of every photograph and of the icons
├── public/cuisines/                    one WebP for each of the 14 cuisines, and general.webp
└── src/
    ├── environments/                   the switch: dialogs off, or on with simulated answers
    ├── simulated/                      the simulated sign-in; used by no other build
    └── app/
        ├── app.config.ts               takes the switch and extra interceptors from the environment
        ├── core/auth/                  session service, dialog service, guard, interceptor
        ├── shared/account-dialog/      the dialog with its log in and sign up forms
        ├── shared/header/              wording; shows the landing tools on the landing page
        ├── shared/request-status/      loads again after logging in
        ├── shared/icon.ts              the icons, as inline SVG
        ├── features/restaurants/       landing page with breadcrumb and modes, landing tools with the city box,
        │                               cuisine row, card, filter function; services for the address and the cities
        └── features/checkout/          message when the session has ended
e2e/Tests/                              landing page, wording, dialog accessibility
.github/workflows/build.yml             second development server; check of the served build
docs/architecture/flows/02-browse-restaurants.md, README.md
```

**Structure Decision**: The existing feature folders. The dialog is in `shared/`, because the header, the
guard and the interceptor all open it.

## Order of work

Spec 010 merges to `main` first, and `main` is then merged into this branch. Both change the restaurants page,
its tests and the header's surroundings.

1. Photographs and their credits.
2. Landing page (P1): filter function, cards, row, filters, city and search box, breadcrumb, modes, tests. It can ship on its own.
3. Contract, switch, simulated answers and the dialog service.
4. Log in dialog (P2), then sign up (P3).
5. Guard, interceptor and checkout (P4).
6. Accessibility states, check of the served build, documentation, quickstart run.

## Risks

| Risk | Handling |
|---|---|
| Spec 010 is built but not merged, and may still change | Step 2 starts only after it is merged. Its page is at `/`, which this plan already follows |
| Material's autocomplete closes its list when nothing matches, or changes this in an update | Unit tests cover every row of "City box" in data-model.md |
| The gateway cannot offer the proposed contract | Spec 012 may change it. Only the session service and the simulation know its details |
| Too few good photographs with a free licence | The general photograph stands in for a cuisine until one is found; spec FR-009a needs all of them before the feature is done |
