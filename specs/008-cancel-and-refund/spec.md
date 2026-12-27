# Feature Specification: Cancel and Refund

**Feature Branch**: `feature/008-cancel-and-refund`

**Created**: 2026-12-26

**Status**: Draft

**Input**: User description: "Start spec 008, cancel and refund. Use specs/008-cancel-and-refund/brief.md as the input." The brief: customers cancel before the restaurant accepts, staff and administrators cancel accepted orders, and taken money is refunded.

## Clarifications

### Session 2026-12-27

- Q: Do customers get a Cancel button on the order page in this feature? → A: Yes. They have no other practical way to cancel.
- Q: Are refunds always for the full amount? → A: Yes. Partial refunds are out of scope.
- Q: Who must give a reason for cancelling? → A: Only administrators. Customers and restaurants do not see it.
- Q: What happens when a refund keeps failing? → A: An alert, as for overdue payments in spec 006, instead of the administrators' list in the design.
- Q: Do cancelled items go back into the basket? → A: No, as when a restaurant rejects an order.

## User Scenarios & Testing _(mandatory)_

Customers use the order page. Restaurant staff and administrators use the system's interface
directly, without screens.

### User Story 1 - Customer cancels an order (Priority: P1)

A customer changes their mind before the restaurant accepts, and cancels from the order page. They
are not charged.

**Why this priority**: It is the most common reason to cancel, and today the customer can only wait
and hope the restaurant does not answer.

**Independent Test**: Place an order, cancel it from the order page, and see it cancelled and the
money hold released.

**Acceptance Scenarios**:

1. **Given** an order waiting for payment or for the restaurant, **When** the customer cancels and confirms, **Then** it is cancelled, any money hold is released and the restaurant can no longer accept it
2. **Given** an order the restaurant has accepted, **When** the customer opens it, **Then** they cannot cancel, and an attempt is refused as too late
3. **Given** an order the customer already cancelled, **When** they cancel again, **Then** it succeeds and changes nothing
4. **Given** another customer's order, **When** someone tries to cancel it, **Then** they are told it was not found

---

### User Story 2 - Restaurant cannot complete an order (Priority: P1)

Staff accepted an order but cannot make it, for example because an ingredient ran out. They say so,
and the customer gets their money back.

**Why this priority**: Without it a customer pays for food that never comes.

**Independent Test**: Accept an order, say it cannot be completed, and see it cancelled and the full
amount refunded once.

**Acceptance Scenarios**:

1. **Given** an order being prepared, **When** staff of its restaurant say they cannot complete it, **Then** it is cancelled and the full amount is refunded
2. **Given** such an order, **When** the customer views it, **Then** they see why it was cancelled, that a refund is on its way and, once confirmed, that it was made
3. **Given** an order that is not being prepared, **When** staff say this, **Then** it is refused and they are told the order has changed
4. **Given** the same answer sent again, **When** it arrives, **Then** it succeeds and nothing is refunded twice

---

### User Story 3 - Administrator cancels an order (Priority: P2)

An administrator steps in when an accepted order goes wrong, gives a reason, and the customer is
refunded.

**Why this priority**: It is the safety net when neither customer nor restaurant can act. It is rare.

**Independent Test**: As an administrator, view a ready order, cancel it with a reason, and see the
refund.

**Acceptance Scenarios**:

1. **Given** an order being prepared or ready, **When** an administrator cancels it with a reason, **Then** it is cancelled, the full amount is refunded, and the reason and who gave it are kept
2. **Given** no reason, **When** an administrator cancels, **Then** it is refused
3. **Given** an order in any other state, **When** an administrator cancels, **Then** it is refused and the current state is given
4. **Given** someone who is not an administrator, **When** they view or cancel an order this way, **Then** they are refused

---

### User Story 4 - Refund that fails or goes unanswered (Priority: P3)

The payment provider can refuse or stay silent. The customer must get their money exactly once, and
nobody may forget about it.

**Why this priority**: It is rare, but it is the customer's money.

**Independent Test**: Use test payment methods whose refund fails, answers late or never answers, and
check what was refunded and what was alerted.

**Acceptance Scenarios**:

1. **Given** a refund without a clear answer, **When** the system tries again, **Then** it first finds out whether the money was returned, and returns it at most once
2. **Given** a refund that keeps failing, **When** the attempts are used up, **Then** an alert is raised for an administrator, the order stays cancelled, and the customer still sees the refund as on its way
3. **Given** money that turns out to be taken for an order already cancelled, **When** that is noticed, **Then** it is refunded without anyone asking

---

### Edge Cases

- A customer cancels at the moment staff accept, or the time limit passes: one takes effect and the others are told the order has changed
- Staff say "cannot complete" as an administrator cancels, or as other staff mark the order ready: one takes effect
- A customer cancels while the payment is still unknown: the order is cancelled at once, and money that turns out to be held is released
- An order's money is being taken: nobody can cancel until the result is known
- Payment is down when an order is cancelled: the money is returned once it is back
- Messages arrive twice, late or out of order: nothing is returned twice and no cancelled order revives
- The restaurant was made inactive: its orders can still be cancelled and refunded

## Requirements _(mandatory)_

### Functional Requirements

**Cancelling**

- **FR-001**: Customers MUST be able to cancel their own order while it waits for payment or for the restaurant, and MUST be asked to confirm on the order page
- **FR-002**: Staff MUST be able to say that an order of their own restaurant cannot be completed, while it is being prepared
- **FR-003**: Administrators MUST be able to view any order by its identifier, and to cancel it while it is being prepared or ready, giving a reason of 1 to 500 characters
- **FR-004**: Every other cancellation MUST be refused, saying that the order has changed or that it is too late
- **FR-005**: Repeating a cancellation by the same kind of person MUST succeed with the current state and change nothing
- **FR-006**: Of requests and time limits that arrive together, exactly one MUST take effect
- **FR-007**: A cancelled order MUST NOT change to any other state
- **FR-008**: These cancellations MUST NOT put the items back into the customer's basket

**Returning money**

- **FR-009**: Cancelling MUST release money that is held and refund money that was taken, always the full amount
- **FR-010**: Money MUST be returned at most once for an order, however often it is asked for or answered
- **FR-011**: A refund without a clear answer MUST be followed up by first asking what happened
- **FR-012**: A failing refund MUST be tried again a limited number of times, and then raise an alert as an error record and a count that monitoring can watch
- **FR-013**: Money found to be taken for a cancelled order MUST be refunded automatically

**Telling others**

- **FR-014**: The customer's order page MUST show who cancelled in plain words, and whether money is being returned or was returned; the administrator's reason MUST NOT be shown to customers or restaurants
- **FR-015**: Every cancellation MUST be announced with its cause, as today, so that delivery and notifications can use it later

**Contracts and operation**

- **FR-016**: New requests and internal messages MUST be described in the published contracts before they are built, with version changes
- **FR-017**: Cancellations and refund results MUST be recorded with who caused them and be measurable, without contact details, payment references or the text of the administrator's reason

### Key Entities

- **Order**: gains the causes cancelled by customer, restaurant could not complete and cancelled by administrator, the administrator's reason and who gave it, and when a refund was confirmed
- **Payment**: the money for one order; gains refund asked for, refunded, and refund needing attention

## Out of Scope

- Partial refunds, goodwill payments, and deciding whether to refund
- Cancelling while money is being taken or after pickup; no driver found, and failed deliveries
- Payment provider webhooks and scheduled reconciliation
- Email, pushed live updates, and reminders
- Screens for staff and administrators, and lists or searches of all orders or failed refunds
- Changing an order instead of cancelling it

## Success Criteria _(mandatory)_

### Measurable Outcomes

- **SC-001**: A customer can cancel a waiting order from its page in under 15 seconds
- **SC-002**: With everything running, 95% of refunds with a working payment method are confirmed on the order page within 10 seconds
- **SC-003**: In 100% of test runs, no order's money is returned twice, and no cancelled order keeps a hold or charge without either a pending attempt or an alert
- **SC-004**: 100% of attempts to cancel another customer's or another restaurant's order are refused
- **SC-005**: After any one part is stopped and restarted, every cancellation is kept and its money returned
- **SC-006**: The changed order pages have no violations in the automated accessibility checks
- **SC-007**: Ordering, restaurant order handling and restaurant management pass their existing tests with unchanged behaviour, except the one that kept taken money from being returned

## Assumptions

- **Approved design**: `docs/architecture/target-architecture.md`, flow 07 and ADR-004 apply. If they conflict with this spec, the design wins, except where noted here.
- **Failed refunds**: the design asks for an administrators' list. As with overdue payments in spec 006, an alert is enough until administrators have screens.
- **Staff reason**: staff give none, as when rejecting; the cause itself says that the restaurant could not complete the order.
- **Payment**: the pretend provider is extended to refund, to fail and to answer late.
