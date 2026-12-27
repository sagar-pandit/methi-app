# Tasks: Landing Page and Sign-In Dialogs

**Input**: Design documents from `specs/011-landing-and-sign-in/`

Tests are required (constitution III) and come first in each story. `[P]` means it can run alongside its neighbours. R1 to R12 are the sections of research.md. Below, `web/` is `frontend/methi-app/` and `app/` is `frontend/methi-app/src/app/`.

## Phase 1: Setup

- [ ] T001 Once `feature/010-city-picker` is in `main`, merge `main` into this branch, keeping `specs/011-landing-and-sign-in` in `.specify/feature.json`. Compare research.md R2 to R4 and the file names below with what 010 built in `app/features/restaurants/`, and correct this feature's documents where they differ

## Phase 2: Foundational

- [ ] T002 Move the list of cities and the chosen city out of `app/features/restaurants/restaurants.page.ts` into one service in `app/features/restaurants/chosen-city.ts`, so that the header and the page share one request (R3). The tests of 010 keep passing

## Phase 3: User Story 1, find a restaurant on the landing page (P1) 🎯 MVP

**Goal**: a landing page with search, cuisine photographs, filters and cards.

**Independent test**: quickstart.md, "Landing page", 1 to 9.

### Tests

- [ ] T003 [P] [US1] Test every rule of "Landing page state" in data-model.md, alone and together, in `app/features/restaurants/restaurant-filter.spec.ts`
- [ ] T004 [P] [US1] Test in `app/features/restaurants/cuisine-photos.spec.ts` that a cuisine is found whatever its case, an unknown one gets the general photograph, and every file named exists in `web/public/cuisines/`
- [ ] T005 [P] [US1] Test in `app/features/restaurants/landing-tools.spec.ts`: typing replaces the address without a new history entry; the search is disabled without a city; changing from one city to another drops `q`, `cuisine` and `open`; the first city keeps `cuisine`
- [ ] T006 [US1] Rewrite `app/features/restaurants/restaurants.page.spec.ts` for every row of "What the page shows" in data-model.md, one request with `pageSize=50`, an ignored `page`, the notice above 50 restaurants (R1), the announced number (FR-023), clearing all filters, and a cuisine chosen before the city (R4)

### Implementation

- [ ] T007 [P] [US1] Find, look at and convert the 15 photographs (R5) into `web/public/cuisines/`: South Indian, North Indian, Chinese, Cafe, Italian, Street Food, Hyderabadi, Mughlai, Desserts, Gujarati, Healthy, Rajasthani, Seafood, Tibetan and `general.webp`. Record each one in `web/PHOTO-CREDITS.md`
- [ ] T008 [US1] Add the map of data-model.md `Cuisine picture.Cuisine` to `Cuisine picture.File` in `app/features/restaurants/cuisine-photos.ts`
- [ ] T009 [P] [US1] Add `filterRestaurants` (R1), applying data-model.md `Landing page state.q`, `Landing page state.cuisine` and `Landing page state.open`, in `app/features/restaurants/restaurant-filter.ts`
- [ ] T010 [US1] Add the restaurant card (FR-007) in `app/features/restaurants/restaurant-card.ts`, with a fixed picture size so that nothing jumps
- [ ] T011 [US1] Add the row of round photographs, which scrolls sideways by touch, keyboard and buttons, in `app/features/restaurants/cuisine-row.ts`
- [ ] T012 [US1] Build the page from the row, the cuisine and "Open now" filters, the cards, the messages and the "Choose your city" prompt in `app/features/restaurants/restaurants.page.ts`, `restaurants.page.html` and `restaurants.page.scss`. Remove the page buttons (FR-006a), and add no control for what the spec puts out of scope (FR-008)
- [ ] T013 [US1] Add the city choice and search box (R3), limited as in data-model.md `Landing page state.q`, in `app/features/restaurants/landing-tools.ts`, and remove the city choice from the page
- [ ] T014 [US1] Test in `app/shared/header/header.spec.ts`, then build in `header.ts`, `header.html` and `header.scss` in the same folder: the tools show on `/restaurants` only, and the buttons say "Log in" and "Sign up" (R11)
- [ ] T015 [US1] Change the wording in `e2e/Tests/LocalStack.cs`, `RegistrationTests.cs`, `SessionTests.cs`, `SignInTests.cs` and `AccessibilityTests.cs`. "Sign in again" and Keycloak's own pages keep theirs. `SignInTests.cs` and `RegistrationTests.cs` return to `/restaurants?page=2`: use the address of a city with a search instead, and check that it comes back whole
- [ ] T016 [US1] Change `e2e/Tests/BrowseRestaurantsTests.cs`: for every sample city and cuisine, the filter shows the right restaurants (SC-003); Back restores the search and filters; an open restaurant's menu is reached from the landing page in at most 3 actions (SC-001); 20 filter changes, at least 19 within 0.5 seconds, and 20 visits, at least 19 within 2 seconds (SC-004)
- [ ] T017 [US1] Change the restaurants tests in `e2e/Tests/AccessibilityTests.cs`: every state of the page, in light and dark mode and at 360 pixels wide without sideways scrolling; replace the paging test with search, row and filters by keyboard

**Checkpoint**: the landing page can be merged on its own. Signing in works as before.

## Phase 4: User Story 2, log in without leaving the page (P2)

**Goal**: a log in dialog, working with simulated answers.

**Independent test**: quickstart.md, "Dialogs", 1 to 4.

### Tests

- [ ] T018 [P] [US2] Test in `web/src/simulated/simulated-sign-in.spec.ts` each answer of `contracts/sign-in.openapi.yml` that quickstart.md names, and that a faked 401 with the code `session-ended` ends the simulated session
- [ ] T019 [P] [US2] Test in `app/core/auth/account-dialog.service.spec.ts`: one dialog however often it is asked for, whether the user logged in, a late success after closing, and Back closing it
- [ ] T020 [P] [US2] Test in `app/shared/account-dialog/log-in.form.spec.ts` each "Dialog result" of data-model.md that logging in can have, one request for two submits, showing the password, the field names that password managers know, an empty password after closing, and that the password is only in the request's body, never in the browser's storage, the address or the console (FR-014)
- [ ] T021 [P] [US2] Add to `app/core/auth/session.service.spec.ts`: the redirect with the switch off, the dialog with it on, the session after logging in, and going on to the address asked for

### Implementation

- [ ] T022 [US2] Add the switch (R6): `web/src/environments/environment.ts` and `environment.simulated.ts`, a token for it in `app/core/auth/sign-in-mode.ts`, the extra interceptors in `app/app.config.ts`, the configurations in `web/angular.json` and `start:dialogs` on port 4201 in `web/package.json`
- [ ] T023 [US2] Add the simulated answers in `web/src/simulated/simulated-sign-in.ts`, with the marker text that T042 looks for
- [ ] T024 [US2] Add `logIn` and the switch between redirect and dialog to `app/core/auth/session.service.ts`, and data-model.md `Session.accountId` to `app/core/auth/session.models.ts`
- [ ] T025 [US2] Add `app/core/auth/account-dialog.service.ts` (R7), following "Dialog states" in data-model.md
- [ ] T026 [P] [US2] Add the words for each "Dialog result" of data-model.md in `app/shared/account-dialog/account-messages.ts`
- [ ] T027 [US2] Add the form with data-model.md `Forms.Email address` and `Forms.Password` in `app/shared/account-dialog/log-in.form.ts`
- [ ] T028 [US2] Add the dialog that holds the forms, its title, close button and the switch between them, in `app/shared/account-dialog/account.dialog.ts`. Until T032 its "Sign up" link uses today's way to register
- [ ] T029 [US2] Add `e2e/Tests/AccessibilityTests.Dialogs.cs`, against port 4201: the log in dialog in each state, light and dark, at 360 pixels wide; focus goes in and comes back; the address never changes (SC-002). Start the second server in the accessibility job of `.github/workflows/build.yml`

**Checkpoint**: on port 4201 a visitor logs in without the address changing.

## Phase 5: User Story 3, sign up without leaving the page (P3)

**Goal**: a sign up form in the same dialog.

**Independent test**: quickstart.md, "Dialogs", 5 and 6.

- [ ] T030 [P] [US3] Test in `app/shared/account-dialog/sign-up.form.spec.ts` each rule of "Forms" and each "Dialog result" of data-model.md that signing up can have, that nothing is sent while a value is invalid, and that the password stays out of storage, address and console as in T020 (FR-014)
- [ ] T031 [US3] Add `signUp` to `app/core/auth/session.service.ts`, with its test in `session.service.spec.ts`, and its answers to `web/src/simulated/simulated-sign-in.ts`, with theirs
- [ ] T032 [US3] Add the form with data-model.md `Forms.First name, last name`, `Forms.Email address` and `Forms.Password` in `app/shared/account-dialog/sign-up.form.ts`, and show it in `account.dialog.ts`. Switching keeps the email address and moves the focus to the title
- [ ] T033 [US3] Add the sign up dialog in each state, and switching between the two, to `e2e/Tests/AccessibilityTests.Dialogs.cs`

**Checkpoint**: both dialogs work on port 4201.

## Phase 6: User Story 4, asked to log in only when it is needed (P4)

**Goal**: no path leaves the page when the dialogs are on.

**Independent test**: quickstart.md, "Dialogs", 7 and 8, and T039 for checkout.

### Tests

- [ ] T034 [P] [US4] Add to `app/core/auth/auth.guard.spec.ts`, with the switch on: the first page goes to the landing page with the dialog, a later one stays where it is, both go on after logging in, closing goes nowhere, and a missing role still shows "No access" (R8)
- [ ] T035 [P] [US4] Add to `app/core/auth/unauthorized.interceptor.spec.ts`, with the switch on: several 401 answers open one dialog, the request is not sent again, the same account keeps the page, another or unknown account loads it afresh, and closing leaves a page that needs an account but not a public one (R9, FR-017a)
- [ ] T036 [P] [US4] Add to `app/shared/request-status/retry-once.spec.ts` loading again after logging in, once, and to `app/features/checkout/checkout.page.spec.ts` that a 401 keeps the form, says that the order was not placed and sends nothing by itself

### Implementation

- [ ] T037 [US4] Open the dialog from `app/core/auth/auth.guard.ts` (R8) and `app/core/auth/unauthorized.interceptor.ts` (R9), comparing data-model.md `Session.accountId`, and leave a page that needs an account when the dialog is closed (FR-017a)
- [ ] T038 [US4] Load again after logging in, in `app/shared/request-status/retry-once.ts`, and add the message for a 401 to `app/features/checkout/refusal.ts`
- [ ] T039 [US4] Add to `e2e/Tests/AccessibilityTests.Dialogs.cs`: a protected address, closing its dialog, "Add to basket" as a visitor, and a session that ends during checkout with every typed detail kept after logging in (SC-005) and gone after closing (FR-017a)

**Checkpoint**: with the dialogs on, nothing sends the browser to another address, except signing out.

## Phase 7: Polish

- [ ] T040 [P] Update `README.md`, `docs/architecture/flows/02-browse-restaurants.md`, `docs/architecture/folder-structure.md` (port 4201), and `README.md` in `app/features/restaurants/`, `app/features/checkout/` and `app/shared/`
- [ ] T041 [P] Open an issue for spec 012 with "Left to spec 012" from research.md R10, and link it from `web/src/environments/environment.ts`
- [ ] T042 Fail the Angular build job in `.github/workflows/build.yml` when the marker text of `web/src/simulated/simulated-sign-in.ts` is in `web/dist/` (FR-020). Try it once with the simulated build, which must fail
- [ ] T043 Run the frontend and end-to-end tests, lint, `npm run format:check`, `dotnet format` on `e2e/Methi.E2E.csproj`, actionlint, coverage of 70% or more, the bundle budget and `quickstart.md`

## Dependencies

- T001, then T002, then the stories.
- US1 does not need the others. US2 needs nothing from US1 but shares `AccessibilityTests.cs` and the header with it, so it follows.
- US3 and US4 need US2. They do not need each other.
- In each story, the tests come before the code they test. T008 needs T007, T012 needs T008 to T011, and T028 needs T025 to T027.

## Parallel work

- US1: T003, T004 and T005 together; then T007 beside T009.
- US2: T018 to T021 together; T026 beside T025.
- US4: T034 to T036 together. US3 and US4 can be built side by side, apart from `AccessibilityTests.Dialogs.cs`.
- Polish: T040 and T041.

## Delivery

The MVP is US1: a landing page that visitors see on port 5001. Two pull requests: US1 first, then US2 to US4 with the polish, which change nothing on port 5001 until spec 012.
