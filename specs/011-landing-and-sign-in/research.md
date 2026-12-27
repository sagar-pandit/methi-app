# Research: Landing Page and Sign-In Dialogs

## R1 Loading and filtering

- **Decision**: One request, `GET /api/v2/restaurants?cityId=&pageSize=50`, and a pure function
  `filterRestaurants(items, { text, cuisine, openNow })` in a computed signal.
- **Rationale**: 50 is the most the API returns at once and the most the spec assumes in a city. Filtering
  what is already loaded answers at once (SC-004) and covers the whole city (FR-006). The server already
  sorts open restaurants first.
- **Limit**: If `totalCount` is above 50, the page says that it shows the first 50.
- **Alternatives considered**: Search on the server needs a backend change, and is the way to go for larger cities.

## R2 Where the search and filters live

- **Decision**: In the address: `/restaurants?cityId=&q=&cuisine=&open=1`. Typing replaces the current
  history entry; choosing a cuisine or "Open now" does too. Only a change of city adds one, as in spec 010.
- **Rationale**: Back from a restaurant then restores everything (Story 1, scenario 6) without extra code, and
  the header and page share state without a service. Replacing keeps Back from undoing letter by letter.
- **City changes**: From one city to another, `q`, `cuisine` and `open` are dropped. From no city to a city,
  `cuisine` is kept (FR-003a). Completing an address with the remembered city keeps them all.
- **Old addresses**: `page` is ignored.

## R3 City and search in the header, on the landing page only

- **Decision**: A `LandingTools` component in `features/restaurants/`, which the header shows, loaded on
  demand, when the address's path is exactly `/restaurants`. The list of cities moves from the page to a
  service, so that the tools and the page share one request.
- **Alternatives considered**: A second router outlet, or a portal from the page into the header, does the same
  with more to understand.

## R4 No city yet

- **Decision**: In place of the restaurants, the page shows "Choose your city" with one button per city. The
  row shows every cuisine that has a photograph. Choosing one puts it in the address and moves the focus to the prompt.
  The search and filters are disabled.
- **Rationale**: Buttons in the page are easier to find than a select in the header, and need no extra step.

## R5 Photographs

- **Decision**: A map from cuisine name, ignoring case, to a file in `public/cuisines/`, with
  `general.webp` for the rest. WebP, 480 × 360, at most 40 kB each. Fixed width and height, lazy loading below the
  first screen, and an empty text alternative, because the name stands beside them.
- **Sources**: Only public domain, CC0, Unsplash or Pexels licences, which ask for no credit on the page.
  `PHOTO-CREDITS.md` records file, page, author, licence and date. Each picture is looked at before it is used:
  it must show the cuisine, and no logo, brand or recognisable person.
- **Rationale**: The content security policy allows only the app's own pictures, so linking to others would fail.

## R6 The switch and the simulation

- **Decision**: `environment.ts` holds `signInDialogs` and a list of extra interceptors.

  | Command | Dialogs | Answers |
  |---|---|---|
  | `npm run build` (what the gateway serves) | off | the gateway |
  | `npm start`, port 4200 | off | the gateway |
  | `npm run start:dialogs`, port 4201 | on | simulated |

  The third replaces `environment.ts` with a file that adds the interceptor from `src/simulated/`.
- **Rationale**: Other builds never import the simulation, so it cannot be in them (FR-020). CI also searches the
  production build for a marker text from it. `npm start` stays as it is, because developers need a real session there
  for basket and checkout.
- **Turning it on for real**: Spec 012 sets `signInDialogs` to true in `environment.ts`.
- **Limit**: A simulated session is not known to the gateway, so basket, orders and account are refused there. The
  accessibility tests fake those answers, as they do today.
- **Alternatives considered**: A setting read when the app starts would allow switching without a build, but the
  simulated code would then have to be in every build.

## R7 One dialog service

- **Decision**: `SessionService.signIn()` and `register()` keep their names and callers. With the switch on they ask a
  new `AccountDialogService`, which loads the dialog on demand, never opens a second one, and answers whether
  the user logged in.
- **Rationale**: The header, guard, interceptor and "Add to basket" all go through those two methods already, so no
  caller is missed (FR-016).
- **Form**: One Material dialog that shows either form, so switching keeps the email address and does not flicker.
  Material holds the focus and returns it. After a switch, focus moves to the dialog's title.
- **Closing**: Closing destroys the form and with it the password. Back closes the dialog, which is Material's default.

## R8 Protected pages

- **Decision**: If the app is just starting, the guard sends the visitor to the landing page and opens the
  dialog there, holding the address they asked for. If a page is already shown, the guard cancels the navigation and opens the
  dialog over that page. After logging in, the app goes to the page asked for, whose guard checks the role as today.
- **Effect**: Opening `/orders` by its link shows the landing page's address until the visitor logs in. SC-002
  allows this.

## R9 A session that ends

- **Decision**: The interceptor opens the dialog over the page and nothing leaves it, so forms keep what was typed.
  The failed request is not sent again (FR-018).
- **Reading**: Pages that failed to load with a 401 load again after logging in, through `retryOnce`, which they all use.
  Reading changes nothing, so this does not break FR-018.
- **Checkout**: The refusal for a 401 says that the session ended and that the order was not placed. Today it says that
  the order could not be confirmed.
- **Closing without logging in**: If the page's route has a guard, the app goes to the landing page, replacing the history
  entry, which drops the page with what was typed. Other pages stay (FR-017a).
- **Another account**: The contract adds `accountId` to the session. If it differs from the one before, or either is
  missing, the page is loaded afresh, which drops what was typed.

## R10 The proposed contract

- **Decision**: `POST /api/v1/session` logs in and `POST /api/v1/accounts` signs up. Both answer with the
  session. See [contracts/sign-in.openapi.yml](./contracts/sign-in.openapi.yml).
- **Rationale**: `/api/v1/session` already describes who is signed in, and the interceptor already leaves its 401 alone.
- **Left to spec 012**: How the gateway checks the password. Keycloak's password grant fits these forms, but the OAuth
  security guidance (RFC 9700) says it must not be used, so ADR-002 has to weigh that. Also protection against
  another site logging a visitor in, limits on attempts that do not reveal which accounts exist, and signing out
  without leaving the page.

## R11 Wording

- **Decision**: "Log in" and "Sign up" replace "Sign in" and "Create account" in the header, with the switch on or
  off. Keycloak's pages keep their words.
- **Row heading**: "What are you craving?", because the heading on Zomato's page is Zomato's text (FR-009).

## R12 Tests

- **Vitest**: filter function, landing page states, guard, interceptor, dialog service, both forms, the simulation.
- **Accessibility**: the landing page on port 4200, both dialogs in each state on 4201, each in light and dark mode and at 360
  pixels wide.
- **End to end**: browsing tests follow the new layout; sign-in tests change only the button names, because the served app
  still goes to Keycloak.
