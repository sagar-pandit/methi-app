# Tasks: City Picker

**Input**: Design documents from `specs/010-city-picker/`

Tests are required (constitution III) and come first in each story. `[P]` means it can run alongside its neighbours. R1 to R9 are the sections of research.md. Below, `app/` is `frontend/methi-app/src/app/features/` and `Ordering/` is `backend/src/Methi.Services.Ordering/`.

## Phase 1: Setup

- [X] T001 Once `feature/008-cancel-and-refund` is in `main`, merge `main` into this branch, keeping `specs/010-city-picker` in `.specify/feature.json`. Check that `api/gateway.openapi.yml` is at 0.9.0 and `api/ordering-service.openapi.yml` at 0.6.0

## Phase 2: Foundational

Constitution IV: written before the code.

- [X] T002 Add `restaurantCity` to `Basket` as in contracts/changes.md in `api/ordering-service.openapi.yml` (0.7.0) and `api/gateway.openapi.yml` (0.10.0), then run Spectral on `api/`

## Phase 3: User Story 1, see the restaurants of a chosen city (P1) 🎯 MVP

**Independent test**: choose each city in turn; the page shows its restaurants and no others.

- [X] T003 [US1] Rewrite `app/restaurants/restaurants.page.spec.ts` for: no city asks and requests no restaurants; the choice lists the served cities; a city in the address requests `/api/v2/restaurants` with `cityId` and page; choosing a city puts it in the address without a page; paging and "Go to the first page" keep the city; the announced count and city name; a city without restaurants; a city that is not served requests no restaurants; cities that fail to load, with "Try again"; focus after paging; the retry after a 429
- [X] T004 [US1] Add the `City` shape to `app/restaurants/restaurant.models.ts`, from data-model.md `City.id` and `City.name`
- [X] T005 [US1] Load the cities, find the address's city among them and request its restaurants only then (R3, R4) in `app/restaurants/restaurants.page.ts`
- [X] T006 [US1] Add the city select before the heading (R7), the city's name in the heading, the always present status text (R8) and the messages of FR-004 and FR-006 in `app/restaurants/restaurants.page.html` and `restaurants.page.scss`
- [X] T007 [P] [US1] Change `e2e/Tests/BrowseRestaurantsTests.cs`: the restaurants of all cities together are the 50 sample ones, each once (SC-003); opening and reloading a restaurant, from a city; 20 city changes, at least 19 within 1 second (SC-005)
- [X] T008 [P] [US1] Change `e2e/Tests/AccessibilityTests.cs`: answer the cities request in each restaurants test, open the list with a city, and cover no city chosen, a city not found and choosing a city with the keyboard. Paging stays tested here, with made-up answers

## Phase 4: User Story 2, check out with the right city (P2)

**Independent test**: open checkout with a basket; the city is shown, cannot be changed and is on the order.

- [X] T009 [P] [US2] Test in `backend/tests/Methi.Services.Ordering.IntegrationTests/BasketTests.cs` that `restaurantCity` is null for an empty basket, and is the restaurant's city when reading, setting and removing an item
- [X] T010 [US2] Return data-model.md `Basket.restaurantCity` from `Ordering/Baskets/BasketView.cs` (R1)
- [X] T011 [US2] Tests in `app/checkout/checkout.page.spec.ts`: the city is text, not a field; it is sent with the order; the address and PIN code are filled in only for the same city, ignoring case and spaces, and the mobile number always; without a city the order button is off and there is a way to try again; the city follows a changed basket; a city refusal is still shown
- [X] T012 [US2] Add `restaurantCity` to `app/basket/basket.models.ts`, then show and send it and fill in the last delivery (R9) in `app/checkout/checkout.page.ts` and `checkout.page.html`. Reword the city refusal in `refusal.ts`, which tells the customer to change a city they no longer can
- [X] T013 [P] [US2] Stop typing the city in `e2e/Tests/OrderingTests.cs`, and check there that the order shows the restaurant's city. In `e2e/Tests/AccessibilityTests.Ordering.cs`, add `restaurantCity` to the made-up basket, stop typing the city and cover the missing city

## Phase 5: User Story 3, keep the chosen city (P3)

**Independent test**: choose a city, open `/restaurants` in a new tab and see the same city.

Needs US1.

- [X] T014 [P] [US3] Tests in `app/restaurants/chosen-city.spec.ts`: remember, read and forget; nothing breaks when the browser refuses storage
- [X] T015 [US3] Add the service `app/restaurants/chosen-city.ts` (R5)
- [X] T016 [US3] Add tests to `app/restaurants/restaurants.page.spec.ts` for every row of "What the restaurants page shows" in data-model.md, for replacing the address rather than adding to the history, and for dropping a page number without a city
- [X] T017 [US3] Remember a served city, and complete an address without one (R6), in `app/restaurants/restaurants.page.ts`
- [X] T018 [US3] Add to `e2e/Tests/BrowseRestaurantsTests.cs`: the city is still there in a new tab, an address opened in another browser shows the same city, Back returns to the previous city, and "All restaurants" returns to the remembered one

## Phase 6: Polish

- [X] T019 [P] List one city's restaurants instead of all in `load/gateway.js`, and update `load/README.md` if it describes the list
- [X] T020 [P] Update `docs/architecture/flows/02-browse-restaurants.md`, `README.md`, `app/restaurants/README.md` and `app/checkout/README.md`
- [ ] T021 Run the backend, frontend and end-to-end tests, lint, both `dotnet format` checks, `npm run format:check`, Spectral, coverage of 70% or more, and `quickstart.md` on the local stack

## Dependencies

- T001, then T002, then the stories.
- US1 and US2 do not depend on each other. US3 needs US1.
- In each story, the tests come before the code they test. T010 comes before the end-to-end run of T013.

## Parallel work

- US1 and US2 can be built side by side: they share only `e2e/Tests/`, in different files.
- Within US1, T007 and T008. Within US2, T009 with T011. In Polish, T019 and T020.
- T003 to T006, and T016 and T017, touch the same page, so one after the other.

## Delivery

The MVP is US1: a visitor chooses a city and sees only its restaurants. One pull request for the whole feature.
