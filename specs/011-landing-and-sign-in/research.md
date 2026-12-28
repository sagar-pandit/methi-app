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

- **Decision**: In the address: `/?cityId=&q=&cuisine=&open=1&mode=`. Typing replaces the current
  history entry; choosing a cuisine or "Open now" does too. Only a change of city, as in spec 010, or of mode (R14) adds one.
- **Rationale**: Back from a restaurant then restores everything (Story 1, scenario 6) without extra code, and
  one small service, `LandingAddress`, reads and changes it for the header and the page. Replacing keeps Back from undoing letter by letter.
- **City changes**: From one city to another, `q`, `cuisine` and `open` are dropped. From no city to a city,
  `cuisine` is kept (FR-003a). Completing an address with the remembered city keeps them all.
- **Old addresses**: `page` is ignored. Spec 010 moved the page from `/restaurants` to `/` and redirects the old
  address with its parameters; this feature keeps that redirect.

## R3 City and search in the header, on the landing page only

- **Decision**: A `LandingTools` component in `features/restaurants/`, which the header shows, loaded on
  demand, when the address's path is exactly `/`. The list of cities moves from the page to a
  service, `Cities`, so that the tools and the page share one request.
- **Alternatives considered**: A second router outlet, or a portal from the page into the header, does the same
  with more to understand.

## R4 No city yet

- **Decision**: In place of the restaurants, the page shows "Choose your city" with one button per city. The
  row shows every cuisine that has a photograph. Choosing one puts it in the address and moves the focus to the prompt.
  The search and filters are disabled. The buttons disappear once a city is chosen, so the focus then moves to the
  page's heading, as after paging in spec 010. "Clear filters" does the same.
- **Rationale**: Buttons in the page are easier to find than the box in the header, and need no extra step.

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

- **Decision**: In the header, "Sign up" replaces "Create account" and "Sign in" stays, with the switch on or off. Keycloak's pages keep their words.
- **Row heading**: "What are you craving?", because the heading on Zomato's page is Zomato's text (FR-009).

## R12 Tests

- **Vitest**: filter function, city box, modes, breadcrumb, landing page states, guard, interceptor, dialog service, both forms, the simulation.
- **Accessibility**: the landing page on port 4200, both dialogs in each state on 4201, each in light and dark mode and at 360
  pixels wide.
- **End to end**: browsing tests follow the new layout; sign-in tests change only the button names, because the served app
  still goes to Keycloak.

## R13 The box for city and search

- **Decision**: One bordered `<form role="search">` with two plain inputs. The city input has Material's
  autocomplete, attached to the whole city part so that the list lines up with it. Below 40rem the parts are stacked.
  This replaces the native select of spec 010, research 7.
- **Showing the city**: The input's value is the chosen city's name, and it is selected when the list opens, so
  typing replaces it. Until something is typed, every city is listed.
- **Typing**: The first match is highlighted, so Enter chooses it. Before typing nothing is highlighted, so Enter
  changes nothing.
- **Leaving without choosing**: The list's `closed` event puts the chosen city's name back. Material also sends that event
  when the last option disappears, which would delete what the visitor is typing. So "No city matches" is
  a disabled option, and the list is never empty.
- **Rationale**: Typing to filter needs more than a select. Two Material form fields would each draw their own box.
- **Search text**: The box says "Search for a restaurant or cuisine", because dishes cannot be searched (FR-008).
- **Alternatives considered**: The prototype showed the city as the placeholder of an empty input. It looks the same, but
  screen readers do not reliably read a placeholder beside a label, and FR-023 needs them to say the city.

## R14 Modes

- **Decision**: Material's tab links (`mat-tab-nav-bar`) with an icon in a circle, above one panel. `mode=dining-out` or
  `mode=nightlife` in the address; without it, or with anything else, Delivery. Choosing one adds a history entry and
  keeps the other parameters (FR-002d).
- **Coming soon**: The panel then holds only the message and a link back to Delivery. The restaurants stay loaded, so going back
  asks the server for nothing. That link disappears when used, so the focus moves to the page's heading.
- **City or search meanwhile**: Both drop `mode`, so the visitor sees the result.
- **Narrow screens**: Below 40rem the icon stands above a smaller name, so that all three fit at 360 pixels. At the
  prototype's size Material hides Nightlife behind an arrow.
- **Alternatives considered**: A route for each mode would lose the shared city, search and filters. `mat-tab-group` keeps its
  choice in itself, not in the address.

## R15 Breadcrumb

- **Decision**: A `<nav aria-label="Breadcrumb">` with an ordered list, written in the landing page. Home links to `/?cityId=`
  with the current city, so search, filters and mode are dropped (FR-002b), even in a browser that remembers nothing. India is text; the last entry has
  `aria-current="page"`. Not shown without a city.
- **Rationale**: Material has no breadcrumb, and one use does not justify a shared component.

## R16 Icons

- **Decision**: A small `app-icon` component that draws the few Material Icons needed as inline SVG. Their Apache 2.0 licence and source go
  into the credits file beside the photographs.
- **Alternatives considered**: `mat-icon` takes inline SVG only when Angular's sanitizing is switched off for it.
- **Rationale**: No icon font to download, no request that the content security policy would have to allow, and colours
  follow the theme. Zomato's icons are not used (FR-009).

## R17 What screen readers hear

- **Decision**: The status text of spec 010 announces results and modes. It says, for example, "4 restaurants in Pune" or
  "Nightlife is coming soon." The tabs say which mode is chosen, and the city box which city.
- **With `app-request-status`**: That shared component has its own live region for loading and errors. The status text is
  empty while it speaks, and the page adds no third region.
- **Rationale**: Only one of the two speaks at a time (FR-023).
