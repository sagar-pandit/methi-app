# Tasks: Cancel and Refund

**Input**: Design documents from `specs/008-cancel-and-refund/`

Tests are required (constitution III). `[P]` means it can run alongside its neighbours. Below, `Ordering/` is `backend/src/Methi.Services.Ordering/`, `Payment/` is `backend/src/Methi.Services.Payment/`, and `OrderingTests/` and `PaymentTests/` are `backend/tests/Methi.Services.Ordering.IntegrationTests/` and `backend/tests/Methi.Services.Payment.IntegrationTests/`.

## Phase 1: Contracts

Constitution IV: written before the code.

- [X] T001 Add the requests, fields and reasons of contracts/changes.md to `api/ordering-service.openapi.yml` (0.6.0)
- [X] T002 Add the same to `api/gateway.openapi.yml` (0.9.0)
- [X] T003 Add `RefundPayment`, `PaymentRefunded` and the new reasons to `api/messaging.asyncapi.yml` (0.4.0), then run Spectral on `api/`

## Phase 2: Foundational

Blocks every story.

- [X] T004 Add `RefundPayment` and `PaymentRefunded` in `backend/src/Methi.Messaging/Contracts/PaymentMessages.cs` and bind them in `backend/src/Methi.Messaging/Rabbit/Topology.cs`; test in `backend/tests/Methi.Messaging.IntegrationTests/OutboxTests.cs` that each has a queue
- [X] T005 Add data-model.md `Orders.CancellationReason`, `Orders.AdminReason`, `Orders.CancelledByAdminId`, `Orders.PaymentRefundedAt` and the transitions of data-model.md to `Ordering/Orders/Order.cs`, with every state tested in `backend/tests/Methi.Services.Ordering.Tests/OrderStateTests.cs`
- [X] T006 Configure the fields in `Ordering/Data/OrderConfigurations.cs` and add a migration under `Ordering/Data/Migrations/`
- [X] T007 Move the save with one retry after a lost race from `Ordering/StaffOrders/AnswerOrder.cs` to `Ordering/Orders/OrderChanges.cs` (R3)

## Phase 3: User Story 1, customer cancels (P1) 🎯 MVP

**Independent test**: place an order, cancel it from its page, and see the hold released.

- [X] T008 [US1] Tests for cancelling in both waiting states, a repeat, too late, another customer's order, cancel against accept at once, cancel as the time limit passes, the basket and the messages, in `OrderingTests/CancelOrderTests.cs`
- [X] T009 [US1] Add `Ordering/Orders/CancelOrder.cs`, map it in `Ordering/Orders/OrderSetup.cs`, and log it (FR-017); count every cancellation by reason (R12), and do not refill the basket, in `Ordering/Orders/Cancellation.cs` (FR-008)
- [X] T010 [US1] Add the button, `frontend/methi-app/src/app/features/orders/cancel-order.dialog.ts` and the words to `order.page.ts`, `order.page.html` and `order.models.ts` in the same folder, with tests in `order.page.spec.ts`

## Phase 4: User Story 2, restaurant cannot complete (P1)

**Independent test**: accept an order, say it cannot be completed, and see one full refund.

- [X] T011 [US2] Tests for a refund, asking twice, a release that finds taken money, and one that arrives while the money is being taken (R6), in `PaymentTests/RefundTests.cs`; replace the test in `PaymentTests/CaptureTests.cs` that kept taken money
- [X] T012 [US2] Add data-model.md `Payments.Status` and `Payments.RefundAttempted` in `Payment/Payments/Payment.cs` with a migration under `Payment/Data/Migrations/`; `RefundAsync` and `Refunded` in `Payment/Provider/`; the handler in `Payment/Payments/CommandHandlers.cs`; and the work in `Payment/Payments/PaymentProcessor.cs` and `PaymentOutcomes.cs` (R4 to R6)
- [X] T013 [US2] Tests for "cannot complete" in every state, its repeat, another restaurant, and against ready at once, in `OrderingTests/StaffOrderTests.cs`
- [X] T014 [US2] Add "cannot complete" to `Ordering/StaffOrders/AnswerOrder.cs` and `StaffOrderSetup.cs`, and record `PaymentRefunded` in `Ordering/Orders/PaymentHandlers.cs`; add `paymentRefunded` to `OrderViews.cs` and `OrderQueries.cs`
- [X] T015 [US2] Show the reason and the refund's progress in `frontend/methi-app/src/app/features/orders/`, following the order until the refund is made, with tests
- [X] T016 [US2] Add the refund to `backend/tests/Methi.Saga.IntegrationTests/OrderFlowTests.cs`, and one asked for while Payment is stopped to `FailureTests.cs` (SC-005)

## Phase 5: User Story 3, administrator cancels (P2)

**Independent test**: as an administrator view a ready order, cancel it with a reason, and see the refund.

- [X] T017 [US3] Tests for viewing and cancelling, a missing and too long reason, every refused state, cancel against ready at once, no role, and that customer and staff never see the reason, in `OrderingTests/AdminOrderTests.cs`
- [X] T018 [US3] Add `Ordering/AdminOrders/AdminOrders.cs` with the policy, the view and the cancellation; map it in `Ordering/Program.cs`; log it without the reason's text (FR-017)
- [X] T019 [US3] Add the gateway route in `backend/src/Methi.Gateway/appsettings.json`, with tests in `backend/tests/Methi.Gateway.Tests/OrderingRouteTests.cs` that it reaches Ordering and other admin requests still reach Catalog

## Phase 6: User Story 4, refund that fails or goes unanswered (P3)

**Independent test**: the three new payment methods give one late refund, and two orders that raise an alert.

- [X] T020 [US4] Tests for a late, silent and refused refund, a restart between the call and its answer, and giving up after 10 tries with an error log, in `PaymentTests/RefundTests.cs`; for taken money of a cancelled order (R7) in `OrderingTests/CancelOrderTests.cs`
- [X] T021 [US4] Add the references of R10 to `Payment/Provider/MockPaymentProvider.cs` and `frontend/methi-app/src/app/features/checkout/checkout.page.ts`; count payments that need attention in `Payment/Payments/PaymentOutcomes.cs` (R5)
- [X] T022 [US4] Answer `PaymentCaptured` for a cancelled order with `RefundPayment` in `Ordering/Orders/CaptureHandlers.cs` (R7)

## Phase 7: Polish

- [X] T023 [P] Add accessibility cases for the button, dialog and new reasons in `e2e/Tests/AccessibilityTests.Ordering.cs`
- [X] T024 [P] Update `README.md`, `api/README.md`, `docs/architecture/target-architecture.md`, `docs/architecture/flows/06-restaurant-capture-and-kitchen.md`, `07-cancel-and-refund.md` and `README.md` in the same folder, and `postman/methi-gateway.postman_collection.json`
- [X] T025 Run all backend, frontend and accessibility tests, the format checks, Spectral, the breaking-change check, coverage of 70% or more, and `quickstart.md` on the local stack with the SC-002 timing

## Dependencies

Contracts, then Foundational. US1 needs only that. US2 needs only that too. US3 and US4 need US2's refund.

## Parallel work

- T011 and T012 (Payment) can be done alongside T013 and T014 (Ordering).
- US1 can be done alongside US2, except in `order.page.*`.

## Delivery

US1 alone is useful and safe to deliver. US2 should not go out without US4, or a failing refund goes unnoticed. One pull request for the whole feature.
