# Spec 008 brief: cancel and refund

Input for `/speckit-specify`. Not yet a specification.

## Context

An order is cancelled today only by a declined or late payment, a restaurant that rejects or stays
silent, or money that cannot be taken. A customer cannot change their mind, a restaurant that runs
out of an ingredient after accepting has no way out, and taken money can never be returned. Spec 008
adds these (`docs/architecture/flows/07`, ADR-004) and finishes the cancellation and refund part of
build step 3. Specs 004 and 006 call this work "spec 007"; it moved when restaurant management took
that number.

## Scope

**In**

1. **Customer cancels** while the order is `PendingPayment` or `AwaitingRestaurant`; the hold is released.
2. **Staff say "cannot complete"** for a `Preparing` order of their restaurant; the money is refunded.
3. **Admin cancels** a `Preparing` or `Ready` order with a reason; the money is refunded. An admin can
   view one order by its id to do so.
4. **Refund** in Payment and the pretend provider, at most once, with retries and an alert.
5. **Customer pages:** a Cancel button, the new reasons, and refund progress.

**Out**

- Partial refunds, goodwill payments, and choosing whether to refund.
- Cancelling while money is being taken, or after pickup; "no driver" and failed deliveries.
- Webhooks and reconciliation (spec 009), email, live updates, and staff and admin screens.

## Rules that must hold

- Only Ordering changes order state; Payment decides between release and refund from its own record.
- A customer cancelling as staff accept: exactly one takes effect.
- Money is returned at most once, and no cancelled order keeps a hold or a charge unnoticed.

## Code it builds on

| Area | Where | Note |
|---|---|---|
| Order states | `backend/src/Methi.Services.Ordering/Orders/Order.cs` | new reasons; `Cancel` already guards |
| After a cancellation | `.../Orders/Cancellation.cs` | basket return depends on the reason |
| Staff answers | `.../StaffOrders/AnswerOrder.cs` | already handles repeats and races |
| Money taken for a cancelled order | `.../Orders/CaptureHandlers.cs` | only logs an error today; can now refund |
| Release | `backend/src/Methi.Services.Payment/Payments/` | asking to release captured money does nothing today |
| Gateway | `appsettings.json` | `/api/v1/admin/**` goes to Catalog; admin orders need a narrower route to Ordering |
| Order pages | `frontend/methi-app/src/app/features/orders/` | reasons, money text and the button |
