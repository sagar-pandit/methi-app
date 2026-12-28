# Feature Specification: Landing Page and Sign-In Dialogs

**Feature Branch**: `feature/011-landing-and-sign-in`

**Created**: 2026-12-27

**Status**: Draft

**Input**: User description: "I want the three pages restaurants, sign in and register to be changed. I want a landing page similar to the Zomato landing page. Don't worry if the backend is not ready for something, just build the Angular page for now. When I click sign in or register, the URL changes, which is not acceptable."

## Clarifications

### Session 2026-12-27

- Q: What should a first-time visitor see on the landing page before they have chosen a city? → A: The pictures for all cuisines and a clear "Choose your city" prompt where the restaurants will be. Choosing a cuisine first asks for the city, then applies that cuisine
- Q: Should the search box appear in the header on every page, or only on the landing page? → A: Only on the landing page, together with the city choice. Other pages keep the logo and links
- Q: Should the food pictures be real photographs or drawn illustrations? → A: Real photographs with a free licence, one per cuisine plus one general food photograph, stored in the app with their sources recorded
- Q: Should the landing page show all of a city's restaurants in one scrolling list, or split them into pages as today? → A: One scrolling list, without page buttons
- Q: How should the page follow the prototype of its top part, made after this spec was first written? → A: The city and the search share one box, a breadcrumb is added, and Dining Out, Delivery and Nightlife appear above the filters. Finding the visitor's location, dish search and "Pure Veg" stay out
- Q: What should Dining Out and Nightlife do, as Methi only delivers? → A: Show a short "Coming soon" message. This is an exception to FR-008

## User Scenarios & Testing _(mandatory)_

"Visitor" means anyone browsing, signed in or not. "Customer" means someone signed in who can order.

### User Story 1 - Find a restaurant on an inviting landing page (Priority: P1)

A visitor opens Methi and sees a page about food instead of a plain list: a search box, a row of cuisine pictures, filters and restaurant cards with pictures. They narrow the restaurants down until they find one they like.

**Why this priority**: It is the first page every visitor sees, and it is useful without any change to signing in.

**Independent Test**: Open the landing page in a city, then use the search, a cuisine picture and each filter in turn. Check that the right restaurants remain each time.

**Acceptance Scenarios**:

1. **Given** a visitor with a remembered city who opens Methi's home address, **When** the page has loaded, **Then** they see the header, the breadcrumb, the three modes with Delivery chosen, the row "What are you craving?", the filters and the restaurants of their city
2. **Given** the restaurants of a city, **When** the visitor types part of a restaurant's name or cuisine in the search box, **Then** only the restaurants that match remain
3. **Given** the row of cuisine pictures, **When** the visitor chooses one, **Then** only restaurants of that cuisine remain, and the cuisine filter shows the choice
4. **Given** the "Open now" filter is on, **When** the visitor also chooses a cuisine, **Then** only restaurants that match both remain
5. **Given** a search and filters that match nothing, **When** the list is shown, **Then** the visitor is told so and can clear them in one action
6. **Given** a search or filters, **When** the visitor opens a restaurant and goes back, **Then** the search and filters are as they left them
7. **Given** a phone, **When** the visitor opens the page, **Then** everything can be reached without scrolling the page sideways
8. **Given** a first-time visitor without a city, **When** they open the page, **Then** they see the pictures for all cuisines and a "Choose your city" prompt, and no restaurants
9. **Given** that visitor, **When** they choose a cuisine picture and then a city, **Then** they see that city's restaurants of that cuisine
10. **Given** Pune is the chosen city, **When** the visitor opens the city part of the box and types "mum", **Then** only cities containing those letters are offered, and choosing Mumbai shows Mumbai's restaurants
11. **Given** the visitor typed part of a city's name, **When** they leave the city part without choosing, **Then** it shows Pune again and the restaurants have not changed
12. **Given** the landing page, **When** the visitor chooses Dining Out or Nightlife, **Then** they see that it is coming soon instead of the cuisine pictures, filters and restaurants, with a way back to Delivery
13. **Given** a search and filters, **When** the visitor chooses Nightlife and then Delivery, **Then** the city, search and filters are as they left them

---

### User Story 2 - Log in without leaving the page (Priority: P2)

A visitor chooses "Sign in" and a dialog opens over the page they are on. The page's address does not change.

**Why this priority**: Being sent to another address with another look feels like leaving Methi. Existing customers sign in far more often than new ones register.

**Independent Test**: Open the dialog from a restaurant's page, log in with simulated answers, and check that the address stayed the same throughout.

**Acceptance Scenarios**:

1. **Given** a visitor on any page, **When** they choose "Sign in", **Then** a dialog asks for their email address and password, and the page's address stays the same
2. **Given** correct details, **When** they submit them, **Then** the dialog closes, they are on the same page and the header shows their name
3. **Given** wrong details, **When** they submit them, **Then** the dialog stays open with a message that does not say whether the account exists, and the email address is kept
4. **Given** the open dialog, **When** they close it, **Then** they are back on the page as they left it, and the entered details are gone
5. **Given** the log in dialog, **When** they choose "Sign up", **Then** the sign up dialog takes its place

---

### User Story 3 - Sign up without leaving the page (Priority: P3)

A new visitor chooses "Sign up", fills in a dialog and is signed in as a customer, still on the same page.

**Why this priority**: It completes the change, but the first two stories are useful without it.

**Independent Test**: Sign up with simulated answers for success, an email address in use and a refused password. Check the messages and that the address stayed the same.

**Acceptance Scenarios**:

1. **Given** a visitor on any page, **When** they choose "Sign up", **Then** a dialog asks for their first name, last name, email address and password, shows the password rules, and the page's address stays the same
2. **Given** acceptable details, **When** they submit them, **Then** the dialog closes and they are signed in on the same page
3. **Given** a missing or invalid value, **When** they submit the form, **Then** each problem is shown beside its field and nothing is sent
4. **Given** an email address that already has an account, **When** they submit it, **Then** they are told so and can go to "Sign in" with the address filled in

---

### User Story 4 - Asked to log in only when it is needed (Priority: P4)

A visitor who does something that needs an account gets the same dialog, and afterwards continues where they were.

**Why this priority**: Without it, some paths would still leave the page. It builds on the log in dialog.

**Independent Test**: While signed out, open the orders page by its link and log in. Then let a session end during checkout, log in again and check that the typed address is still there.

**Acceptance Scenarios**:

1. **Given** a visitor who is not signed in, **When** they open a protected page by its link, **Then** the log in dialog opens over the landing page, and after logging in they see the page they asked for
2. **Given** that dialog, **When** they close it without logging in, **Then** they stay on the landing page and nothing of the protected page was shown
3. **Given** a visitor who is not signed in, **When** they add an item to the basket, **Then** the dialog opens, and after logging in they are still on the restaurant's page
4. **Given** a customer filling in checkout, **When** their session has ended and they place the order, **Then** the dialog opens over checkout, and after logging in what they typed is still there and the order has not been sent by itself
5. **Given** that dialog over checkout, **When** they close it without logging in, **Then** they see the landing page and what they typed is gone
6. **Given** a signed-in user without the needed role, **When** they open a protected page, **Then** they are told they have no access, as today, and no dialog opens

---

### Edge Cases

- **No city chosen yet**: the search and the filters cannot be used until a city is chosen. The cuisine pictures can, and ask for the city.
- **The cuisine chosen before the city is not available there**: the visitor is told that nothing matches and can clear the filter.
- **The visitor changes from one city to another**: the search and filters are cleared, because the new city may not have that cuisine.
- **No city matches what the visitor types**: they are told so, and the chosen city stays.
- **The cities cannot be loaded**: the page says so and offers to try again, as in spec 010.
- **A search or city is entered while "Coming soon" is shown**: the page returns to Delivery and shows the result.
- **The address names a mode that does not exist**: Delivery is shown.
- **A cuisine without its own picture**: the restaurant card shows the general food photograph.
- **A picture cannot be loaded**: the restaurant's name and details stay readable and the layout does not jump.
- **Restaurants cannot be loaded**: the page says so and offers to try again. The header still works.
- **Submitting twice**: a second click while the first is being answered does nothing.
- **Too many wrong passwords**: the visitor is asked to try later, without being told whether the account exists.
- **Signing in is unavailable**: the dialog says so and offers to try again. Browsing still works.
- **Several requests are refused at once**: only one dialog opens.
- **Another account logs in after a session ended**: details typed by the previous customer are not shown to them.
- **The dialog is closed after a session ended**: a page that needs an account gives way to the landing page, because it may show personal details on a shared computer. A page that everyone may see stays.
- **Back button with a dialog open**: the dialog closes with the page it belongs to, and does not stay open over another page.

## Requirements _(mandatory)_

### Functional Requirements

**Landing page**

- **FR-001**: Methi's home address MUST lead to the landing page, which replaces the current restaurants page. Existing links to the restaurants page MUST keep working
- **FR-002**: On every page, the header MUST show the logo, and "Sign in" and "Sign up" for visitors who are not signed in. On the landing page only, it MUST also show the city choice from spec 010 and the search box. The "Restaurants" link MUST show for everyone on every page except the landing page, and signed-in users MUST keep the other links they have today
- **FR-002a**: The city choice and the search MUST share one box, the city first. The city part MUST show the chosen city, or "Choose a city" without one, and offer the active cities, narrowed to those containing what is typed, ignoring letter case. On a narrow screen the two parts MUST be stacked
- **FR-002b**: With a chosen city, the page MUST show a breadcrumb: Home, India and the city's restaurants, such as "Pune Restaurants". Home MUST lead to the landing page of the same city without a search or filters. India MUST be plain text, because it has no page
- **FR-002c**: The page MUST show the modes Dining Out, Delivery and Nightlife, each with an icon and its name. Delivery MUST be chosen at first and hold everything the landing page offers. Dining Out and Nightlife MUST show only a "Coming soon" message and a way back to Delivery
- **FR-002d**: The chosen mode MUST be part of the page's address, so that Back returns to the previous mode. Changing the mode MUST keep the city, search and filters
- **FR-003**: The page MUST show a row of round cuisine pictures under "What are you craving?". Choosing one MUST filter the restaurants by that cuisine. Only cuisines available in the chosen city MUST be shown
- **FR-003a**: Without a chosen or remembered city, the page MUST show the pictures for all cuisines and a "Choose your city" prompt in place of the restaurants. Choosing a cuisine MUST ask for the city and then apply that cuisine
- **FR-004**: Visitors MUST be able to search the chosen city's restaurants by name and cuisine, ignoring letter case
- **FR-005**: Visitors MUST be able to filter by cuisine and by "Open now", and to clear all filters at once
- **FR-006**: The search and filters MUST apply together, and to all restaurants of the chosen city, not only those currently on the screen
- **FR-006a**: The page MUST show all matching restaurants of the city in one scrolling list, open ones first, without page buttons. An address with a page number MUST still open the list, ignoring the number
- **FR-007**: Each restaurant MUST be shown as a card with a picture that suits its cuisine, its name, its cuisine and whether it is open
- **FR-008**: The page MUST NOT show controls for things Methi cannot do yet, apart from the modes Dining Out and Nightlife (FR-002c). The search box MUST NOT promise a search for dishes
- **FR-009**: The page MUST use Methi's own name, logo and colours. Zomato's logo, pictures, icons and text MUST NOT be used, and every picture MUST have a licence that allows its use, with its source recorded
- **FR-009a**: The food pictures MUST be real photographs: one for each cuisine in the sample data and one general food photograph. They MUST be delivered with the app, not loaded from another website

**Dialogs**

- **FR-010**: Logging in and signing up MUST each happen in a dialog over the current page, without changing the page's address or loading another page
- **FR-011**: The log in dialog MUST ask for an email address and password. The sign up dialog MUST ask for first name, last name, email address and password, and show the existing password rules: at least 12 characters, and not the email address
- **FR-012**: Visitors MUST be able to show and hide the password, and to switch between the two dialogs, keeping the email address
- **FR-013**: The dialogs MUST have clear messages for missing or invalid values, wrong details, an email address in use, a refused password, too many attempts and signing in being unavailable
- **FR-014**: Passwords MUST NOT be stored in the browser by Methi, put in an address or recorded in a log, and MUST be cleared when the dialog closes
- **FR-015**: Password managers MUST be able to recognise and fill in the fields

**When logging in is needed**

- **FR-016**: Everywhere the app sends visitors to sign in today, it MUST open the log in dialog instead, and continue to the page they asked for afterwards
- **FR-017**: When a session ends, the dialog MUST open over the current page, and what the customer typed there MUST be kept if the same customer logs in again
- **FR-017a**: If they close that dialog without logging in on a page that needs an account, the landing page MUST replace it and what they typed MUST be dropped
- **FR-018**: After logging in, an action that failed MUST NOT be repeated by itself. The customer decides

**Before the server is ready**

- **FR-019**: What the dialogs send and which answers they expect MUST be written down as a contract before they are built
- **FR-020**: Until the server supports that contract, the dialogs MUST work with simulated answers during development only. The simulation MUST NOT be part of what the running system serves
- **FR-021**: Until then, the running system MUST keep today's way of signing in and registering, so that basket, checkout and orders keep working. One setting MUST switch it to the dialogs

**Quality**

- **FR-022**: The landing page and both dialogs MUST work with the keyboard alone and with a screen reader. Opening a dialog MUST move the focus into it, and closing it MUST return the focus. When a control on the landing page disappears because it was used, the focus MUST move to a sensible place on the page
- **FR-023**: Screen readers MUST hear how many restaurants remain after a search or filter, and MUST hear which city and which mode are chosen
- **FR-024**: The landing page and dialogs MUST be readable and complete on screens from 360 pixels wide, and always in the light colours, whatever the device is set to

### Key Entities

- **Restaurant**: As today: name, cuisine, whether it is open, and its city. It has no picture of its own.
- **Cuisine picture**: A photograph for one cuisine, delivered with the app and used in the row and on the cards. Restaurants of the same cuisine share it.
- **Mode**: Dining Out, Delivery or Nightlife. Only Delivery has content.
- **Dialog result**: What came of logging in or signing up: success, wrong details, email address in use, refused password, too many attempts or unavailable.

### Out of Scope

- The server side of the dialogs, planned as spec 012: logging in, signing up and signing out without leaving the page, and the update of ADR-002 that this needs
- Signing out, which keeps working as today
- Signing in with a mobile number and one-time password, or with Google or another provider
- Anything behind Dining Out and Nightlife beyond the "Coming soon" message, because Methi only delivers
- Finding the visitor's city from their location, because cities have no position
- Searching for dishes, and a "Pure Veg" filter, because the list of restaurants does not have that information
- Pictures uploaded by restaurants, ratings, prices for two, delivery times and offers
- Resetting a password
- Admin, driver and staff pages

## Success Criteria _(mandatory)_

### Measurable Outcomes

- **SC-001**: With a city already chosen, a visitor reaches the menu of an open restaurant of a given cuisine in at most 3 actions from the landing page
- **SC-002**: With the dialogs switched on, the page's address stays the same in 100% of the tested ways to open, submit and close them, apart from three cases: a protected page opened by its link shows the landing page until the visitor logs in, logging in moves on to the protected page they asked for, and closing the dialog after a session ended leaves a page that needs an account (FR-017a)
- **SC-003**: For every sample city and cuisine, the search and filters show all matching restaurants and no others
- **SC-004**: On the local environment, 95% of searches and filters change the list within 0.5 seconds, and 95% of landing page visits show the restaurants within 2 seconds
- **SC-005**: No typed checkout details are lost when a session ends and the same customer logs in again
- **SC-006**: Automated accessibility checks find no violations on the landing page and both dialogs, in each of their states
- **SC-007**: In the running system, all existing sign-in, basket, checkout and order tests pass, apart from changes for the new layout and wording

## Assumptions

- **Similar, not the same**: the page follows the structure of the Zomato page the user showed (header with city and search, breadcrumb, modes, row of pictures, filters, cards), in Methi's own look.
- **The prototype**: the user approved its layout and colours on 2026-12-27. Where it shows "Detect current location", "Pure Veg" or a search for dishes, this spec wins.
- **Passwords pass through Methi**: the user accepted on 2026-12-27 that the dialogs mean the app and gateway handle passwords. ADR-002 keeps passwords with the identity provider, so it must be changed before spec 012 is built. This feature sends no password to the server in the running system.
- **Replaces part of spec 003**: FR-020a there, which keeps the identity tool's own pages, stops applying once the dialogs are switched on.
- **Dependency on spec 010**: the city choice is built first. This feature moves it into the landing page's header and keeps its rules, including asking a first-time visitor for a city and keeping the city in the page's address. Its page numbers are the exception: FR-006a replaces them. Only signing in and up must leave the address alone.
- **Number of restaurants**: few enough in one city (4 or 5 in the sample data, 50 at most) to search and filter in the browser. A larger city needs a search on the server.
- **Names**: first and last name are separate fields, unlike Zomato's single one, because accounts already hold them separately.
- **Language**: the app is in English only.
- **Numbering**: 009 is reserved for payment webhooks and reconciliation, and 010 is the city picker.
