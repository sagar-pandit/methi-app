# Research: Cancel and Refund

## R1 Request paths

- **Decision**: `POST /api/v1/orders/{orderId}/cancel`, `POST /api/v1/staff/orders/{orderId}/cannot-complete`,
  `GET /api/v1/admin/orders/{orderId}` and `POST /api/v1/admin/orders/{orderId}/cancel`, all in Ordering.
  The gateway gains the route `/api/v1/admin/orders/{**rest}`, which is more specific than the one to Catalog.
- **Rationale**: An order is changed by naming what happened, as staff answers already do.

## R2 When an order can be cancelled

- **Decision**: Methods on `Order` beside the existing ones. Customer: `PendingPayment` or
  `AwaitingRestaurant`. Staff: `Preparing`. Administrator: `Preparing` or `Ready`. A repeat is
  recognised by the cancellation reason. Everything else is refused.
- **Capturing**: Nobody can cancel then, because the outcome of taking the money is not known.

## R3 Races

- **Decision**: The order's `RowVersion` decides, and the loser reads the order again and applies the
  same rules once more, as staff answers do. That loop moves to `Orders/OrderChanges.cs`, used by all three.

## R4 Release or refund

- **Decision**: Ordering sends `VoidPayment` before the money is taken and `RefundPayment` after.
  Payment handles both the same way, by its own record: held money is released, taken money
  refunded, and otherwise nothing is owed. It answers `PaymentVoided` or `PaymentRefunded`.
- **Rationale**: Flow 07. Ordering cannot always know, for example when a late capture succeeds.
- **Changed**: Until now a `VoidPayment` for taken money did nothing.

## R5 Doing the refund

- **Decision**: The existing worker does it, with the order id as the provider's key. The payment
  records `RefundAttempted` before the call. After an unclear call the provider is asked what it
  knows first. A failure is tried again after a minute, at most 10 times, sharing the counter for
  releases, because a payment is either released or refunded.
- **Giving up**: `NeedsAttention` is set, an error logged and `methi_payments_attention_total` raised,
  for releases too.

## R6 A release while the money is being taken

- **Decision**: A request to return money does not interrupt a capture that has started. If the
  capture succeeds, the payment is refunded next. If its outcome is unknown, the worker asks the
  provider before it releases, and refunds if the money was taken.
- **Rationale**: Releasing blindly could leave a customer charged while the record says released.

## R7 Money taken for a cancelled order

- **Decision**: Ordering answers `PaymentCaptured` for a cancelled order with `RefundPayment`, where it
  only logged an error before.

## R8 What is stored

- **Decision**: The order keeps the administrator's reason, their account id and when the refund was
  confirmed. Customers and staff see only that support cancelled it. The reason's text is not logged,
  because it may name people.

## R9 Order page

- **Decision**: A Cancel button while the order waits, with a Material dialog as for replacing a
  basket. After the answer the order is read again. The page follows a cancelled order until the money
  is back. A `Ready` order is still not followed, so a later cancellation shows when the page is opened again.

## R10 Mock provider

- **Decision**: New references that pay normally and differ at the refund: `tok_refund_fail` (always
  refused), `tok_refund_late` (refunds, answers too slowly), `tok_refund_silent` (never answers, returns
  nothing). The checkout page lists them.

## R11 Contract versions

- **Decision**: Ordering 0.6.0, gateway 0.9.0, messages 0.4.0. New values for the cancellation
  reason and a new field `paymentRefunded`.

## R12 Counting cancellations

- **Decision**: `methi_order_cancellations_total` by reason, raised in `Orders/Cancellation.cs`, which every
  cancellation passes through.
