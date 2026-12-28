# Feature Specification: Sign Up and Log In with a Code by Email

**Feature Branch**: `feature/012-email-code-accounts`

**Created**: 2026-12-28

**Status**: Draft

**Input**: User description: "Make a plan for the sign-up modal to actually work. Ignore what we decided earlier and what we have today, and focus on building the backend for our new sign-up modal."

## Clarifications

### Session 2026-12-28

- Q: The sign-up dialog has no password. How does a new user prove who they are, and log in later? → A: With a 6-digit code sent by email, both times. There are no passwords
- Q: Who owns the accounts? → A: Methi itself, instead of Keycloak (ADR-008)
- Q: What if someone signs up with an email address that already has an account? → A: They see the same screens, and the right code logs them in to that account
- Q: What if someone logs in with an email address that has no account? → A: They see the same screens. The email says that there is no account and points to Sign up
- Q: How long does a customer stay logged in? → A: 30 days, also after closing the browser
- Q: How do staff, drivers and admins log in? → A: With an email code too, but with today's shorter time limits
- Q: Are the proposed code rules right (10 minutes, 5 wrong tries, a new code after 60 seconds, 5 codes per hour)? → A: Yes
- Q: Should admins be able to block an account in this version? → A: No, later

## User Scenarios & Testing _(mandatory)_

"Visitor" means someone who is not logged in. "Customer" means someone logged in who can order.

### User Story 1 - Sign up without leaving the page (Priority: P1)

A visitor chooses "Sign up", enters their name and email address, accepts the terms and enters the code they receive. They now have an account and are logged in, still on the same page.

**Why this priority**: The dialog exists but does nothing useful. This is the reason for the feature.

**Independent Test**: Sign up with a new email address, read the code in the test inbox and enter it. The header shows the name, the page's address never changed, and an order can be placed.

**Acceptance Scenarios**:

1. **Given** a visitor on any page, **When** they submit a name, a new email address and accepted terms, **Then** the dialog asks for the code, names the email address, and the page's address stays the same
2. **Given** that step, **When** they enter the code from the email, **Then** the account is created as a customer, the dialog closes and the header shows their name
3. **Given** that step, **When** they enter a wrong code, **Then** the dialog says so and lets them try again
4. **Given** that step, **When** they choose to correct the email address, **Then** they return to the form with what they typed
5. **Given** a visitor who never enters the right code, **When** the code expires, **Then** no account exists

---

### User Story 2 - Log in without leaving the page (Priority: P1)

Someone with an account chooses "Log in", then "Continue with Email", enters their email address and the code, and is logged in.

**Why this priority**: An account without a password cannot use today's login page, so sign-up is of no use without this.

**Independent Test**: Log out, log in again with a code, and check that the same name and earlier orders are shown.

**Acceptance Scenarios**:

1. **Given** someone with an account, **When** they enter their email address and then the right code, **Then** the dialog closes and they are logged in on the same page
2. **Given** a sample staff, driver or admin account, **When** its owner logs in this way, **Then** they have the same roles and access as today
3. **Given** a logged-in user, **When** they sign out, **Then** the session ends and that browser needs a new code

---

### User Story 3 - The wrong dialog is not a dead end, and reveals nothing (Priority: P2)

People mix up "Sign up" and "Log in". Methi helps them by email, without telling others who has an account.

**Why this priority**: It protects customers' privacy and avoids a common frustration, but stories 1 and 2 work without it.

**Independent Test**: Use both dialogs with a known and an unknown email address. The screens are the same each time; only the emails differ.

**Acceptance Scenarios**:

1. **Given** an email address with an account, **When** someone signs up with it and enters the right code, **Then** they are logged in to that account, and its name and roles are unchanged
2. **Given** an email address without an account, **When** someone logs in with it, **Then** the dialog asks for a code as usual, and the email says that there is no account and how to sign up
3. **Given** either dialog, **When** a known and an unknown email address are compared, **Then** the messages, steps and waiting times give no hint about which one has an account

---

### User Story 4 - Stay logged in (Priority: P2)

A customer comes back days later and is still logged in.

**Why this priority**: Without it, almost every visit would need a new code.

**Independent Test**: Log in as a customer, close the browser and open it again. Then check both limits by moving the clock forward.

**Acceptance Scenarios**:

1. **Given** a logged-in customer, **When** they close the browser and return within 30 days, **Then** they are still logged in
2. **Given** a logged-in customer, **When** 30 days have passed since logging in, **Then** they must log in again
3. **Given** someone with a staff, driver or admin role, **When** 30 minutes pass without use, or 10 hours since logging in, or they close the browser, **Then** they must log in again
4. **Given** a customer whose session has been idle, **When** a page loads several things at once, **Then** they stay logged in

---

### User Story 5 - Asked to log in only when it is needed (Priority: P3)

A visitor who does something that needs an account gets the log in dialog, and afterwards continues where they were.

**Why this priority**: Spec 011 planned this and it was not built. Today these paths leave the page for the login page that goes away.

**Independent Test**: While logged out, open the orders page by its link and log in. Then let a session end during checkout, log in again and check that the typed address is still there.

**Acceptance Scenarios**:

1. **Given** a visitor, **When** they open a page that needs an account by its link, **Then** the log in dialog opens over the home page, and after logging in they see the page they asked for
2. **Given** a visitor, **When** they add an item to the basket, **Then** the dialog opens, and after logging in they are still on the restaurant's page
3. **Given** a customer filling in checkout whose session has ended, **When** they place the order, **Then** the dialog opens over checkout, and after logging in what they typed is still there and the order was not sent by itself
4. **Given** that dialog, **When** they close it without logging in, **Then** they see the home page and what they typed is gone

---

### User Story 6 - An admin gives and takes away roles (Priority: P3)

An admin finds an account by its email address, sees its roles and changes them.

**Why this priority**: Roles are given in Keycloak's console today, and that goes away. The sample accounts cover development until then.

**Independent Test**: Sign up as a new customer, have an admin give that account the staff role and link it to a restaurant, and check that the person can answer orders.

**Acceptance Scenarios**:

1. **Given** an admin, **When** they look up an email address, **Then** they get the account's id, name and roles, or are told that there is none
2. **Given** an account, **When** an admin gives or takes away a role, **Then** it takes effect within 5 minutes, also for someone who is logged in
3. **Given** someone who is not an admin, **When** they try this, **Then** they are refused

---

### Edge Cases

- **Code expired or already used**: the dialog says so and offers a new code.
- **Too many wrong tries**: that code stops working, even if the next try is right. The dialog offers a new one.
- **A new code is requested**: the earlier one stops working.
- **Too many codes requested**: the dialog says how long to wait, alike for known and unknown email addresses.
- **The email does not arrive**: a new code can be requested after 60 seconds.
- **The right code is submitted twice at once**: one account is created.
- **Two people sign up with the same email address at the same time**: only someone who can read that inbox gets in, and one account is created.
- **The email address in another letter case or with spaces around it**: it counts as the same address.
- **Closing the dialog during the code step**: what was typed is gone, and starting again is possible.
- **Logging in cannot be reached**: the dialog says so and offers to try again. Browsing still works, and people who are logged in stay logged in.
- **Several requests are refused at once**: only one dialog opens.
- **Another account logs in after a session ended**: details typed by the previous customer are not shown to them.
- **A logged-in customer gets a staff, driver or admin role**: the shorter time limits apply to the session they already have.
- **The only admin takes away their own admin role**: refused, because nobody could undo it.
- **A sign-up asks for a role**: ignored. The account becomes a customer.

## Requirements _(mandatory)_

### Functional Requirements

**Signing up and logging in**

- **FR-001**: Signing up and logging in MUST happen in the existing dialogs, without changing the page's address or loading another page
- **FR-002**: Signing up MUST ask for a full name (1 to 100 characters), an email address and acceptance of the terms, and nothing else. All three MUST also be checked on the server
- **FR-003**: Logging in by email MUST ask only for the email address
- **FR-004**: Both MUST continue with a step that asks for the emailed code, names the email address, and offers a new code and a way to correct the email address
- **FR-005**: An account MUST be created only after the right code was entered, and only with the customer role
- **FR-006**: There MUST be at most one account per email address, ignoring letter case and surrounding spaces
- **FR-007**: Methi MUST record which version of the terms was accepted, and when
- **FR-008**: The right code for an email address with an account MUST log in to that account, also from the sign-up dialog, and MUST NOT change its name or roles
- **FR-009**: Logging in with an unknown email address MUST send an email saying that there is no account and how to sign up. No code MUST work for that attempt
- **FR-010**: Everything the dialogs show MUST be the same for known and unknown email addresses until the right code is entered, and response times MUST NOT differ noticeably

**Codes**

- **FR-011**: A code MUST have 6 random digits, be valid for 10 minutes, work once, and stop working after 5 wrong tries or when a new one is requested
- **FR-012**: A new code MUST be possible after 60 seconds, and at most 5 codes MUST be sent to one email address per hour. The dialog MUST show the time left
- **FR-013**: Codes MUST be stored so that they cannot be read back, and MUST NOT appear in a log or a page's address
- **FR-014**: Requests to start, renew and check codes MUST have a stricter limit per visitor than ordinary requests
- **FR-015**: The email MUST contain the code, how long it is valid, and what to do if the reader did not ask for it
- **FR-016**: Another website MUST NOT be able to log a visitor in or out

**Sessions**

- **FR-017**: A customer's session MUST last 30 days from logging in, also after closing the browser or restarting the system's parts
- **FR-018**: A session of anyone with a staff, driver or admin role MUST end after 30 minutes without use, 10 hours after logging in, or when the browser closes. These limits MUST also apply to a session that began before the role was given
- **FR-019**: Requests made at the same time MUST NOT end a session
- **FR-020**: Signing out MUST end the session in that browser at once

**When logging in is needed**

- **FR-021**: Everywhere the app sends visitors to log in today, it MUST open the log in dialog instead, and continue to the page they asked for afterwards. FR-017, FR-017a and FR-018 of spec 011 apply: typed values are kept for the same customer, dropped when the dialog is closed, and nothing is repeated by itself

**Roles**

- **FR-022**: Admins MUST be able to look up an account by email address, and to give and take away the roles customer, restaurant staff, driver and admin. A change MUST take effect within 5 minutes
- **FR-023**: Taking away the last admin role MUST be refused
- **FR-024**: Role changes MUST be recorded with who made them and when. Sign-ups, logins, sign-outs and refused codes MUST be recorded too, without codes and without full email addresses

**Replacing today's login**

- **FR-025**: The sample accounts MUST exist with the same email addresses and roles, and the sample staff account MUST still belong to its restaurant
- **FR-026**: When this feature is finished, nothing MUST use Keycloak any more
- **FR-027**: Emails MUST go to a test inbox on the local machine, and never to a real address

**Quality**

- **FR-028**: Both dialogs, with the code step, MUST work with the keyboard alone and with a screen reader, which hears errors and the change of step. They MUST be complete on screens from 360 pixels wide
- **FR-029**: Phones and browsers MUST be able to recognise the code field, and pasting a code MUST work

### Key Entities

- **Account**: A person's name, email address, roles, and the accepted terms with version and time.
- **Attempt**: One try to sign up or log in: the email address, the protected code, when it expires, wrong tries so far, and for a sign-up the name and accepted terms. It ends when used or expired.
- **Session**: One browser in which someone is logged in, with the time it began. Its limits depend on the roles.
- **Role**: Customer, restaurant staff, driver or admin. An account can have several.

### Out of Scope

- Google and phone codes. Their buttons stay without effect
- The pages behind Terms of Service, Privacy Policy and Content Policies, which do not exist yet
- A second step for admins, such as an authenticator app
- Sending emails to real inboxes
- Moving accounts from a local Keycloak, or the orders that belong to them
- Changing a name or email address, deleting or blocking an account, and signing out of all browsers
- Screens for admins. As with restaurants and staff today, admins send requests
- How the driver client, which is not a browser, logs in

## Success Criteria _(mandatory)_

### Measurable Outcomes

- **SC-001**: A new visitor can sign up in under 60 seconds with the inbox open, entering only a name, an email address, one tick and one code
- **SC-002**: The page's address stays the same in 100% of the tested ways to sign up and log in, except when continuing to a page the visitor asked for
- **SC-003**: On the local environment, 95% of emails are in the test inbox within 5 seconds
- **SC-004**: In 100% of the tested cases, screens and messages are the same for known and unknown email addresses
- **SC-005**: No code is found in any log or page address after the full set of tests
- **SC-006**: In 100 tested moments where 8 requests arrive together as a session needs renewing, no session ends
- **SC-007**: All existing basket, checkout, order, staff and admin tests pass with the new way of logging in
- **SC-008**: Automated accessibility checks find no violations in either dialog, in each of its steps

## Assumptions

- **No real users**: only the developer uses Methi, so existing accounts are not moved.
- **Email is proof enough**: whoever can read an inbox can log in with it, admins included. The user accepted this on 2026-12-28.
- **Being kept out on purpose**: someone who keeps requesting codes for another person's address can use up its 5 codes and delay their next login by up to an hour. Existing sessions are not affected.
- **Replaces parts of earlier specs**: the password dialogs and their contract in spec 011, and registration, passwords, lockout and session limits in spec 003.
- **Terms**: until the pages exist, the recorded version is a placeholder.
