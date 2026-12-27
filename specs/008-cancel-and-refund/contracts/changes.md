# Contract changes

## Requests (`ordering-service` 0.6.0, `gateway` 0.9.0)

| Request | Who | Body | Success | Refusals |
|---|---|---|---|---|
| `POST /api/v1/orders/{orderId}/cancel` | the customer | | 200 order | 404; 409 `too-late` |
| `POST /api/v1/staff/orders/{orderId}/cannot-complete` | staff of the restaurant | | 200 staff order | 404; 409 `order-changed` |
| `GET /api/v1/admin/orders/{orderId}` | administrator | | 200 admin order | 404 |
| `POST /api/v1/admin/orders/{orderId}/cancel` | administrator | `reason`, 1 to 500 | 200 admin order | 400; 404; 409 `order-changed`, naming the state |

All: 401 when not signed in, 403 without the role or link. Repeating a cancellation is 200.

- **Admin order**: `id`, `restaurantId`, `restaurantName`, `status`, `total`, `placedAt`, `items`,
  `cancellationReason`, `adminReason`, `cancelledByAdminId`, `paymentReleased`, `paymentRefunded`. No
  address or phone.
- **Customer's order**: gains `paymentRefunded`.
- **Cancellation reason**, everywhere: adds `CustomerCancelled`, `RestaurantCouldNotComplete`, `AdminCancelled`.

## Messages (`messaging` 0.4.0)

| Message | Routing key | Exchange | Fields | Read by |
|---|---|---|---|---|
| `RefundPayment` | `payment.refund` | commands | `orderId` | Payment |
| `PaymentRefunded` | `payment.refunded` | events | `orderId` | Ordering |

`VoidPayment` and `RefundPayment` both ask for the money back; Payment decides how. `OrderCancelled`
carries the new reasons, never the administrator's text.
