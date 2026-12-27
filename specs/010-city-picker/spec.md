# Feature Specification: City Picker

**Feature Branch**: `feature/010-city-picker`

**Created**: 2026-12-27

**Status**: Draft

**Input**: User description: "Customer city picker. Customers and visitors choose a city on the restaurants page and see only that city's restaurants. The choice is kept in the page address and remembered for the next visit. The checkout city is filled in from the basket's restaurant, so a customer cannot enter a city the restaurant does not deliver to. The backend already exists from spec 005; the app still uses the list of all restaurants. Admin and staff screens are out of scope."

## User Scenarios & Testing _(mandatory)_

"Visitor" means anyone browsing, signed in or not. "Customer" means someone signed in who can order.

### User Story 1 - See the restaurants of a chosen city (Priority: P1)

A visitor opens the restaurants page, chooses a city and sees only the restaurants of that city.

**Why this priority**: Restaurants deliver only within their own city, but the page mixes all cities together and does not say which city a restaurant is in. Choosing a city is the point of the feature.

**Independent Test**: Choose each city in turn and check that the page shows that city's restaurants and no others.

**Acceptance Scenarios**:

1. **Given** a visitor who has never chosen a city, **When** they open the restaurants page, **Then** they are asked to choose one, and no restaurants are shown yet
2. **Given** the restaurants page, **When** the visitor opens the city choice, **Then** they see every active city, sorted by name
3. **Given** a chosen city, **When** its restaurants are shown, **Then** only that city's restaurants appear, open ones first, and the page names the city
4. **Given** the second page of one city's restaurants, **When** the visitor chooses another city, **Then** they see the first page of the new city
5. **Given** a city without restaurants, **When** the visitor chooses it, **Then** they are told there are none there yet and can choose another city

---

### User Story 2 - Check out with the right city (Priority: P2)

A customer checks out and finds the delivery city already set to the city their restaurant delivers in.

**Why this priority**: Today a customer types the city and learns only after placing the order that it is the wrong one. It is second because it needs no city choice, but the first story is what makes cities visible.

**Independent Test**: Fill a basket from a restaurant in one city, open checkout and check that the city is shown, cannot be changed and is on the order.

**Acceptance Scenarios**:

1. **Given** a basket from a restaurant in Pune, **When** the customer opens checkout, **Then** the delivery city is Pune, they cannot change it, and the page says the restaurant delivers only there
2. **Given** a customer whose last delivery was in Mumbai, **When** they check out from a restaurant in Pune, **Then** the city is Pune, the old address and PIN code are not filled in, and the mobile number is
3. **Given** a customer whose last delivery was in Pune, **When** they check out from a restaurant in Pune, **Then** the last address, PIN code and mobile number are filled in as they are today
4. **Given** the restaurant's city cannot be loaded, **When** the customer opens checkout, **Then** they are told and can try again, and cannot place the order until it is known

---

### User Story 3 - Keep the chosen city (Priority: P3)

A visitor does not have to choose their city again when they come back, and can share or bookmark a city's restaurants.

**Why this priority**: It saves a step on each visit, but the first two stories work without it.

**Independent Test**: Choose a city, close the browser, open the restaurants page again and see the same city. Then open the copied address in another browser.

**Acceptance Scenarios**:

1. **Given** a visitor who chose Pune earlier in this browser, **When** they open the restaurants page, **Then** they see Pune's restaurants without choosing again
2. **Given** the address of a city's restaurants, **When** someone else opens it, **Then** they see the same city and page
3. **Given** a remembered city of Pune, **When** the visitor opens an address for Chennai, **Then** they see Chennai, and Chennai is remembered from then on
4. **Given** a visitor who changed from Pune to Chennai, **When** they use the browser's Back button, **Then** they see Pune again
5. **Given** a visitor on a restaurant's page, **When** they return to all restaurants, **Then** they see the restaurants of the remembered city

### Edge Cases

- **The address names a city that is unknown, inactive or malformed**: the visitor is told the city was not found and can choose another. It is not remembered.
- **The remembered city is no longer active**: it is forgotten, and the visitor is asked to choose a city.
- **The browser does not allow anything to be remembered**: choosing a city still works for this visit.
- **The cities cannot be loaded**: the page says so and offers to try again, like other failed loads.
- **An address from before this feature, with a page number but no city**: it is treated as having no city, and shows the first page of the remembered city or asks for one.
- **A basket from another city**: choosing a city never changes the basket. Checkout uses the city of the basket's restaurant, not the chosen city.
- **The basket changes restaurant while checkout is open**: checkout shows the city of the new restaurant, or the order is refused as it is today.

## Requirements _(mandatory)_

### Functional Requirements

**Choosing a city**

- **FR-001**: Visitors MUST be able to choose one active city on the restaurants page, without signing in
- **FR-002**: The choice MUST list every active city, sorted by name
- **FR-003**: The restaurants page MUST show only the restaurants of the chosen city, and MUST name that city
- **FR-004**: Without a chosen or remembered city, the page MUST ask for one and show no restaurants
- **FR-005**: Changing the city MUST show the first page of the new city
- **FR-006**: The page MUST have clear messages for a city without restaurants, an unknown city and a failed load, each with a way to continue

**Keeping the choice**

- **FR-007**: The chosen city and the page number MUST be part of the page's address, so that it can be shared, bookmarked and reached with Back and Forward
- **FR-008**: The last valid city MUST be remembered in the same browser for later visits, signed in or not
- **FR-009**: A city in the address MUST win over the remembered one
- **FR-010**: A city that is unknown or no longer active MUST NOT be remembered

**Checkout**

- **FR-011**: Checkout MUST set the delivery city to the city of the basket's restaurant, show it, and not let the customer change it
- **FR-012**: Checkout MUST fill in the last address and PIN code only when the last delivery was in the same city. The mobile number MUST be filled in either way
- **FR-013**: An order MUST NOT be placed before the restaurant's city is known
- **FR-014**: The existing refusal of a wrong delivery city MUST stay in place

**Quality**

- **FR-015**: Choosing a city MUST work with the keyboard alone and with a screen reader, which MUST hear when the list of restaurants changes
- **FR-016**: Restaurant pages, menus, basket and orders MUST keep their current behaviour

### Key Entities

- **City**: A place Methi serves, with a name. Only active cities can be chosen.
- **Chosen city**: The city whose restaurants a visitor is looking at. Kept in the page's address and remembered in their browser. It is not part of their account.
- **Restaurant**: Belongs to one city, and delivers only there.

### Out of Scope

- Admin and staff screens, including managing cities and restaurants
- Finding the visitor's city from their location
- Remembering the city in the customer's account or across devices
- Searching or filtering restaurants by anything other than city
- Removing the existing list of all restaurants
- Checking that a PIN code belongs to the city

## Success Criteria _(mandatory)_

### Measurable Outcomes

- **SC-001**: With the sample data, a first-time visitor sees the restaurants of their city within 2 actions of opening the restaurants page
- **SC-002**: A returning visitor sees the restaurants of their city with no action
- **SC-003**: For every sample city, the page shows all of its active restaurants and none from another city
- **SC-004**: No order placed from the checkout page is refused because of its delivery city
- **SC-005**: On the local environment, 95% of city changes show the new restaurants within 1 second
- **SC-006**: Automated accessibility checks find no violations on the changed pages and their states
- **SC-007**: All existing browsing, sign-in and ordering tests pass, apart from those that expect a list of all cities together or type the delivery city

## Assumptions

- **Asking first**: a first-time visitor is asked for a city instead of seeing every city together or a default one, because most restaurants shown would not deliver to them.
- **Remembered in the browser**: the city is not personal data that needs an account, so it is kept only on the visitor's device.
- **City names**: customers see the main name, such as Bengaluru. Alternative names, such as Bangalore, still work on the server but are not needed here. A last delivery saved under an alternative name counts as a different city, so its address is not filled in.
- **Number of cities**: few enough (11 in the sample data) for one list without a search.
- **Dependency on spec 005**: the list of cities, the list of one city's restaurants and the refusal of a wrong delivery city already exist.
- **Dependency for checkout**: the basket does not say which city its restaurant is in. The restaurant's own details do. The plan decides where checkout reads it from, and updates the contract first if that has to change.
- **Appearance**: the page uses the shared styles from the refresh of the customer pages.
- **Numbering**: 008 is used by cancellation and refunds, and 009 is reserved for payment webhooks and reconciliation. This feature does not depend on either.
