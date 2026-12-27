# Checkout

Delivery details, a test payment method and "Place order" (`/checkout`). The request repeats what the
customer saw, with an idempotency key that changes only when the request does, so pressing the button
again never orders twice.

The city is the one the basket's restaurant delivers in, and cannot be changed. The last address is filled in
only when it is in that city.
