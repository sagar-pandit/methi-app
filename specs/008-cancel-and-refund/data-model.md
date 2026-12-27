# Data Model: Cancel and Refund

## Ordering: `Orders` (changed)

| Field | Type | Rules |
|---|---|---|
| `CancellationReason` | text | adds `CustomerCancelled`, `RestaurantCouldNotComplete`, `AdminCancelled` |
| `AdminReason` | text, optional | 1 to 500 after trimming; set only for `AdminCancelled` |
| `CancelledByAdminId` | text, optional | at most 100; the administrator's account id |
| `PaymentRefundedAt` | time, optional | set once, only for a cancelled order |

| From | Event | To | Asked of Payment |
|---|---|---|---|
| `PendingPayment`, `AwaitingRestaurant` | customer cancels | `Cancelled` (`CustomerCancelled`) | `VoidPayment` |
| `Preparing` | staff cannot complete | `Cancelled` (`RestaurantCouldNotComplete`) | `RefundPayment` |
| `Preparing`, `Ready` | administrator cancels | `Cancelled` (`AdminCancelled`) | `RefundPayment` |
| `Cancelled` | `PaymentCaptured` | unchanged | `RefundPayment` |
| `Cancelled` | `PaymentRefunded` | unchanged, `PaymentRefundedAt` set | nothing |

The same event again succeeds and changes nothing. Any other combination is refused.

## Payment: `Payments` (changed)

| Field | Type | Rules |
|---|---|---|
| `Status` | text | adds `Refunded` |
| `RefundAttempted` | bool | the provider may already have refunded |
| `VoidRequested`, `VoidAttempts`, `NeedsAttention` | as today | now also cover refunds |

| Status when the money is asked back | Then |
|---|---|
| `Pending` | wait for the result; release if held (as today) |
| `Authorised`, not being taken | release (as today) |
| `Authorised`, being taken | wait for the result; refund if taken, release if refused |
| `Captured` | refund, then `Refunded` and `PaymentRefunded` |
| `Refunded` | `PaymentRefunded` again |
| `Declined`, `Voided`, `NotCharged` | `PaymentVoided` (as today) |

`ProviderStatus` adds `Refunded`.
