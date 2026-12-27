# Research: City Picker

## 1. Where checkout gets the city

**Decision**: Ordering adds `restaurantCity` to the basket it returns.

**Rationale**: Ordering keeps a copy of each restaurant's city, and already refuses a wrong delivery city
with it. Taking the shown city from the same copy means the page and the check agree (SC-004). It needs no
migration, message or extra request: the basket view already loads that restaurant.

**Alternatives considered**:

- Read the restaurant's details from Catalog: a second request on the page, and it can differ from
  Ordering's copy for a moment after an administrator moves a restaurant.
- Use the city chosen on the restaurants page: wrong when the basket is from another city.

## 2. Contract version

**Decision**: An optional, nullable field in the current version; `info.version` goes to 0.10.0
(gateway) and 0.7.0 (Ordering), the numbers after those of 008.

**Rationale**: Adding a field to an answer breaks no client. It is null for an empty basket, as
`restaurantName` is.

## 3. What the address holds

**Decision**: `/?cityId={id}&page={n}`, with `page` left out for the first page. Changed on 2026-12-27,
after a first look at the app: the page was at `/restaurants`, whose links still work and lead to `/`.

**Rationale**: The list takes the city's id, so the address needs no translation, and it keeps working if
renaming a city is ever allowed. Back, Forward, sharing and reloading then work without extra code.

**Alternatives considered**: The name (`?city=pune`) reads better, but needs a lookup and rules for
spaces and alternative names.

## 4. Checking the city in the address

**Decision**: Load the cities first. Ask for restaurants only when the address's city is among them;
otherwise say the city was not found. Only a city that passes is remembered.

**Rationale**: Unknown, inactive and malformed cities all become one case (FR-006, FR-010), and the page
can tell a wrong city from a wrong page number. The cities are loaded once for each visit to the page, so
changing city is still one request.

**Alternatives considered**: Loading both at once is slightly faster on the first load, but the page would
have to work out from a 400 or 404 what was wrong.

## 5. Remembering the city

**Decision**: `localStorage`, key `methi.cityId`, behind a small service that ignores storage errors.

**Rationale**: It stays on the device, survives closing the browser and works without signing in
(FR-008). Private modes can refuse storage, and choosing must still work then.

**Alternatives considered**: A cookie is sent to the server with every request, which has no use for it.
The account would need sign-in and a backend change, and is out of scope.

## 6. An address without a city

**Decision**: The restaurants page replaces the address with the remembered city, without adding a step to
the browser's history and without any page number. With nothing remembered, or a city that is no longer
active, it asks.

**Rationale**: Every existing link without a city keeps working. Replacing rather than adding
means Back does not return to an address that immediately moves on.

## 7. The control

**Decision**: A native `<select>` in a Material form field, labelled "City", placed before the page's
heading.

**Rationale**: Browsers give it keyboard, screen reader and phone behaviour for free. Eleven names need no
search. Before the heading, the focus order stays as it is: after paging, focus is on the heading and Tab
goes to the first restaurant.

**Trade-off**: In some browsers, the arrow keys on a closed select pick each city in turn, so each one
becomes a step in the history. Accepted: every step is valid, and Back still works.

**Alternatives considered**: Material's own select adds code to the bundle for the same result. A page of
links avoids the arrow-key steps, but needs a separate "change city" state.

## 8. Telling screen readers

**Decision**: A status text that is always on the page says, for example, "4 restaurants in Pune".

**Rationale**: The existing request status announces loading and errors, but nothing says that the new list
has arrived (FR-015). Sighted users benefit from the count too.

## 9. The city at checkout

**Decision**: Remove the city from the form. Show it as text, and send the basket's city with the order.

**Rationale**: Text that cannot be changed is clearer than a disabled field, and there is nothing left to
validate. If the city is missing, the order button stays off and the page offers to try again.

**Filling in the last delivery**: the address and PIN code only if the last city equals the restaurant's,
ignoring letter case and surrounding spaces; the mobile number always. A city saved under an alternative
name counts as different, so that customer types the address once more.
