# Feature Specification: Accounts and Tokens

**Feature Branch**: `feature/014-accounts-and-tokens`

**Created**: 2026-12-28

**Status**: Draft

**Input**: User description: "Merge 117 once checks pass, then start stage 3."

## Context

This is stage 3 of [spec 012](../012-email-code-accounts/spec.md), which holds the whole design and the user's decisions. Since
[stage 2](../013-codes-by-email/spec.md), Methi can email codes. Here it learns to check them, to create accounts and to
prove to its other parts who someone is. The dialogs follow in stage 4. Until then nothing changes for people who use the app,
and the new requests can only be made from the developer's own machine.

Three terms:

- **Proof of login**: what Methi hands out for a right code. Its other parts accept it as the answer to "who is this, and what may they do?". It works for a few minutes.
- **Renewal**: a second secret, handed out with the proof, that gives a new proof when the old one runs out. It works once and is replaced each time.
- **Gateway**: the part of Methi between the browser and everything else. Only it may exchange a code or a renewal.

## User Scenarios & Testing _(mandatory)_

### User Story 1 - The right code logs someone in (Priority: P1)

Someone who started signing up or logging in enters the code from the email. Methi creates the account if there is none, and
hands out a proof of login that its other parts accept.

**Why this priority**: Without it, codes are of no use. Everything else here builds on it.

**Independent Test**: Start signing up with a new address, exchange the code, and use the proof to call a part of Methi that needs a customer.

**Acceptance Scenarios**:

1. **Given** a sign-up with a new address, **When** the right code is exchanged, **Then** an account exists with that name and address, the accepted terms and only the customer role, and a proof and a renewal are handed out
2. **Given** a sign-up with the address of an account, **When** the right code is exchanged, **Then** the proof is for that account, and its name and roles are unchanged
3. **Given** an account, **When** its owner logs in and the right code is exchanged, **Then** the proof holds their id, name, address and roles
4. **Given** a proof from Methi's new service, **When** the parts for restaurants and for orders check it, **Then** they accept it, and allow exactly what the roles allow

---

### User Story 2 - A code cannot be guessed, reused or stolen (Priority: P1)

Someone who does not have the email tries codes, tries an old code, or looks for one in the logs. None of it works.

**Why this priority**: A 6-digit code is the only thing that protects an account, so it ships together with story 1.

**Independent Test**: Try wrong, old, used and expired codes, one after another and many at once.

**Acceptance Scenarios**:

1. **Given** a code, **When** a wrong one is entered, **Then** it is refused as wrong, no account is created, and another try is possible
2. **Given** 5 wrong tries, **When** the right code is entered, **Then** it is refused as ended, and only a new code helps
3. **Given** a code that was used, has expired or was replaced by a newer one, **When** it is entered, **Then** it is refused
4. **Given** an attempt to log in with an address without an account, **When** any code is entered, **Then** the answers are the same as for wrong codes of an account
5. **Given** 20 wrong tries at the same moment, **When** they are counted, **Then** at most 5 were compared with the code
6. **Given** the right code entered twice at the same moment, **When** both are handled, **Then** one succeeds, and there is one account

---

### User Story 3 - Staying logged in, and logging out (Priority: P2)

The gateway renews a proof of login without asking for a new code, and ends it when someone signs out.

**Why this priority**: Stage 4 needs it for sessions of 30 days, but logging in already works without it.

**Independent Test**: Renew several times, change a role in between, then end the renewal and try it again.

**Acceptance Scenarios**:

1. **Given** a renewal, **When** the gateway uses it, **Then** it gets a new proof with the account's current name and roles, and a new renewal
2. **Given** a renewal that was used some time ago, **When** it is used again, **Then** it is refused, and so are the later ones from the same login, because someone may have copied it
3. **Given** 30 days since the code was entered, **When** the renewal is used, **Then** it is refused, however often it was renewed before
4. **Given** someone signs out, **When** the gateway ends the renewal, **Then** it does not work any more
5. **Given** anyone but the gateway, **When** they try to exchange a code or a renewal, **Then** they are refused

---

### User Story 4 - An admin gives and takes away roles (Priority: P3)

An admin finds an account by its address, sees its roles and changes them.

**Why this priority**: The sample accounts have their roles from the start. This is for everyone else.

**Independent Test**: Create a customer, give them the staff role as an admin, renew, and check that the proof has the role.

**Acceptance Scenarios**:

1. **Given** an admin, **When** they look up an address, **Then** they get the account's id, name, address and roles, or are told that there is none
2. **Given** an account, **When** an admin gives or takes away a role, **Then** every proof shows it within 5 minutes, and who changed what and when is recorded
3. **Given** the only admin, **When** the admin role is taken away, **Then** it is refused, also when two admins do this to each other at the same moment
4. **Given** someone without the admin role or without a proof, **When** they try any of this, **Then** they are refused

---

### Edge Cases

- **Two people sign up with one new address at the same moment, and both enter their right codes**: one account is created, and both are logged in to it. Both could read that inbox.
- **An account is created between starting to log in and entering a code**: that attempt's code still does not work. A new code does.
- **A new code is requested after the attempt was used**: refused. The person starts again.
- **The new code replaces the old one while the old one is being entered**: the old one is refused.
- **Spaces around the code**: ignored. Anything other than 6 digits is a wrong code, and counts as a try.
- **Giving a role that is already there, or taking away one that is not**: nothing changes and nothing is recorded.
- **An unknown role**: refused.
- **All roles are taken away**: the person can still log in, and is allowed nothing that needs a role.
- **The answer to a right code is lost on the way**: the code is used up. The person starts again.
- **The service restarts**: proofs and renewals handed out before keep working on the local stack.

## Requirements _(mandatory)_

### Functional Requirements

**Codes and accounts**

- **FR-001**: A right code MUST be exchanged for a proof of login and a renewal. A code MUST work once, for 10 minutes, and only the newest code of its attempt
- **FR-002**: After 5 wrong tries a code MUST stop working. This MUST hold when many tries arrive at the same moment
- **FR-003**: A refusal MUST say only whether another try is possible (`wrong`) or a new code is needed (`ended`). It MUST be the same for addresses with and without an account, without a noticeable difference in time
- **FR-004**: An account MUST be created only by the right code of a sign-up, with the name typed, the customer role and nothing else that the requester asks for
- **FR-005**: There MUST be at most one account per address, also when codes are exchanged at the same moment
- **FR-006**: The right code of a sign-up for an address with an account MUST log in to it and MUST NOT change it
- **FR-007**: The account MUST record the version of the terms that applied when they were accepted, and that time

**Proof of login**

- **FR-008**: A proof MUST hold the account's id, name, address and roles, and MUST be accepted by the check that Methi's services already use
- **FR-009**: A change of roles MUST show in every proof that is still accepted within 5 minutes
- **FR-010**: A renewal MUST work once. Using it again later MUST end every renewal of that login. No renewal MUST work more than 30 days after the code was entered
- **FR-011**: Ending a renewal MUST take effect at once. An unknown one MUST get the same answer
- **FR-012**: Only the gateway, with its own secret, MUST be able to exchange, renew or end anything
- **FR-013**: The keys that proofs are signed with MUST NOT be in version control, and MUST survive a restart of the local stack

**Roles**

- **FR-014**: The roles are customer, restaurant staff, driver and admin. An account can have several, or none
- **FR-015**: Admins, and nobody else, MUST be able to look up an account by address and to give and take away roles
- **FR-016**: Taking away the last admin role MUST be refused, also when requests arrive at the same moment
- **FR-017**: Each change of a role MUST be recorded for good, with the account, the role, who changed it and when
- **FR-018**: The sample accounts MUST have the same roles as in today's login, and the sample staff account MUST keep its restaurant

**Care**

- **FR-019**: Logins, new accounts, refused codes, refused renewals and role changes MUST be counted and logged. Codes, proofs, renewals, secrets, names and email addresses MUST NOT appear in any log
- **FR-020**: Renewals and proofs that have expired MUST be removed regularly
- **FR-021**: The app and today's way of logging in MUST NOT change
- **FR-022**: A security review MUST be done before this stage is finished. Serious findings MUST be fixed, others fixed or written down

### Key Entities

- **Account**: Id, address, name, accepted terms with version and time, and roles.
- **Attempt**: As in stage 2, and now also the version of the terms, the wrong tries so far and when it was used.
- **Role change**: Account, role, given or taken away, by whom and when.
- **Login**: What a renewal belongs to: one account and the moment the code was entered.

### Out of Scope

Later stages of spec 012: sessions and their limits by role, the gateway's limit per visitor, protection against other websites, the
dialogs, making the services trust the new proofs in the running stack, and removing Keycloak. Also: changing a name or address, and
blocking or deleting an account.

## Success Criteria _(mandatory)_

### Measurable Outcomes

- **SC-001**: In 100% of the tested cases, proofs are accepted by the existing check of the parts for restaurants and for orders, with the right roles
- **SC-002**: Of 20 tries at the same moment on one code, at most 5 are compared with it. Of 20 right ones, exactly 1 succeeds
- **SC-003**: Refusals for addresses with and without an account are identical in 100% of the tested cases, and their median times differ by less than 10 milliseconds
- **SC-004**: A removed role is gone from every accepted proof within 5 minutes
- **SC-005**: No code, proof, renewal, secret, name or address is found in the log output of the full set of tests
- **SC-006**: The security review leaves no serious finding open
- **SC-007**: All existing tests pass without changes to what they check

## Assumptions

- **Rules confirmed**: the user confirmed the code rules, the 30 days and that whoever reads an inbox can log in with it, for spec 012 on 2026-12-28.
- **Numbering of requirements**: this spec's numbers are its own. Where the two specs differ, spec 012 wins.
- **Terms**: their pages do not exist yet, so the recorded version is a placeholder.
- **Copied renewals**: "some time ago" means after a short grace period, so that a repeated request on a bad connection does not log someone out.
- **Reachable locally only**: as in stage 2, the per-visitor limit comes with the gateway in stage 4. The limits per address and per code already apply.
