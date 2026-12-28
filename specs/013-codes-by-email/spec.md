# Feature Specification: Codes by Email

**Feature Branch**: `feature/013-codes-by-email`

**Created**: 2026-12-28

**Status**: Draft

**Input**: User description: "Use Spec Kit and a new spec for stage 2 of the sign-up work: a request puts a real code in a local test inbox."

## Context

This is stage 2 of [spec 012](../012-email-code-accounts/spec.md), which holds the whole design and the user's decisions. Here,
Methi learns to send codes. Entering them, accounts, logging in and the dialogs follow in later stages. Nothing changes for
people who use the app: until stage 4, the new requests can only be made from the developer's own machine.

"Requester" means whoever asks for a code: later the dialogs, for now the developer or a test.

## User Scenarios & Testing _(mandatory)_

### User Story 1 - A code arrives when someone signs up (Priority: P1)

A requester gives a name, an email address and accepted terms. An email with a 6-digit code arrives in the test inbox.

**Why this priority**: Everything later in sign-up and login depends on codes arriving.

**Independent Test**: Send one request and open the test inbox in the browser.

**Acceptance Scenarios**:

1. **Given** valid details, **When** the request is sent, **Then** it is accepted, and an email with a 6-digit code, its validity and advice for people who did not ask for it arrives
2. **Given** a missing or too long name, an invalid email address or terms that were not accepted, **When** the request is sent, **Then** it is refused with the reason and nothing is emailed
3. **Given** two requests for two addresses, **When** both emails arrive, **Then** the codes were made independently at random

---

### User Story 2 - Logging in sends the right email, and the answer gives nothing away (Priority: P2)

A requester gives only an email address. People with an account get a code. Others get an email that says there is no account.

**Why this priority**: It completes the ways to start, and settles from the beginning that Methi does not reveal who has an account.

**Independent Test**: Start logging in with a sample account's address and with an unknown one. Compare the two answers and the two emails.

**Acceptance Scenarios**:

1. **Given** the address of an account, **When** logging in is started, **Then** an email with a code arrives
2. **Given** an address without an account, **When** logging in is started, **Then** an email arrives that says there is no account and points to Sign up, and it has no code
3. **Given** both cases, **When** the answers are compared, **Then** they have the same status and fields, and the same kind of values
4. **Given** the address of an account, **When** signing up is started, **Then** the answer and email are the same as for a new address

---

### User Story 3 - A new code, within limits (Priority: P3)

A requester whose email did not arrive asks for a new code. Nobody can use Methi to flood an inbox.

**Why this priority**: Needed before the dialogs, but codes already work without it.

**Independent Test**: Ask again at once, after 60 seconds, and until the limit of the hour is reached.

**Acceptance Scenarios**:

1. **Given** a code sent less than 60 seconds ago, **When** another is requested for that address in any way, **Then** it is refused with the seconds to wait
2. **Given** 60 seconds have passed, **When** a new code is requested for the attempt, **Then** a different email arrives, and only its code counts from then on
3. **Given** 5 emails to an address within an hour, **When** another is requested, **Then** it is refused with the time to wait, alike for addresses with and without an account
4. **Given** an attempt that is unknown or was started more than an hour ago, **When** a new code is requested for it, **Then** the requester is told to start again

---

### Edge Cases

- **Capitals or spaces around the address**: it counts as the same address, for accounts and for limits.
- **Two requests for one address at the same moment**: only one email is sent.
- **The message broker or email sending is down**: the request is accepted, and the email follows when it is back, unless the code has expired by then.
- **The same instruction to send is delivered twice**: normally one email is sent. A second one with the same code is acceptable after a crash.
- **A name that contains text or links meant for the reader**: harmless, because the email never contains the name.
- **An address made to add extra recipients or headers**: refused as invalid.

## Requirements _(mandatory)_

### Functional Requirements

- **FR-001**: Starting to sign up MUST take a full name (1 to 100 characters after trimming), an email address (at most 254 characters) and accepted terms. Each MUST be checked, and a refusal MUST name what is wrong
- **FR-002**: Starting to log in MUST take only an email address
- **FR-003**: Starting MUST answer with the attempt's id, the seconds until the code expires and the seconds until a new one is possible
- **FR-004**: A code MUST have 6 digits, chosen by a secure random source, and be valid for 10 minutes. Whether it is right is checked in stage 3
- **FR-005**: A new code for an attempt MUST replace the earlier one. Other attempts for the same address MUST NOT be affected
- **FR-006**: Per email address, there MUST be at least 60 seconds between emails and at most 5 emails per hour, also when requests arrive at the same moment
- **FR-007**: Answers MUST NOT tell whether an address has an account: not by status, fields, limits or a noticeable difference in time
- **FR-008**: The email with a code MUST contain the code, that it is valid for 10 minutes, and that it can be ignored by someone who did not ask for it. The email without an account MUST say so and point to Sign up. Neither MUST contain the typed name
- **FR-009**: Codes MUST be stored only in a form that cannot be read back, apart from the message that is waiting to be sent, which MUST be cleared after sending. A code MUST NOT appear in any log
- **FR-010**: An email whose code has expired MUST NOT be sent
- **FR-011**: Emails MUST go only to a test inbox on the local machine
- **FR-012**: Attempts and email counts MUST be deleted after 24 hours
- **FR-013**: Started attempts, sent emails and refusals MUST be counted and logged, without codes, names or email addresses
- **FR-014**: The sample accounts MUST be known by their email addresses, so that both kinds of email can be tried
- **FR-015**: The app and today's way of logging in MUST NOT change

### Key Entities

- **Attempt**: One try to sign up or log in: kind, email address, the protected code, when it expires, and for a sign-up the name and when the terms were accepted.
- **Account**: Email address and name. In this stage only the sample accounts exist, and only to choose the right email.
- **Sent email**: An address and a time, used for the limits.

### Out of Scope

Everything else in spec 012: checking codes, creating accounts, tokens, roles, the gateway's limit per visitor, the dialogs and
removing Keycloak.

## Success Criteria _(mandatory)_

### Measurable Outcomes

- **SC-001**: On the local environment, 95% of emails are in the test inbox within 5 seconds of the request
- **SC-002**: In 100% of the tested cases, answers for addresses with and without an account differ only in the attempt's id
- **SC-003**: Of 20 requests for one address at the same moment, exactly 1 leads to an email
- **SC-004**: No code, name or email address is found in the log output of the full set of tests
- **SC-005**: All existing tests pass without changes to them

## Assumptions

- **Rules confirmed**: the user confirmed the code rules on 2026-12-28 for spec 012.
- **Numbering of requirements**: this spec's numbers are its own. Where the two specs differ, spec 012 wins.
- **Reachable locally only**: without the gateway in front, the per-visitor limit does not apply yet. The service is reachable only from the developer's machine.
