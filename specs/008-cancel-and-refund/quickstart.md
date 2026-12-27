# Quickstart: check cancel and refund

## Prerequisites

The local stack as in the root `README.md`. Sample users: `customer@methi.local`,
`staff@methi.local` (Spice Garden, Pune), `admin@methi.local`. Paths and bodies:
[contracts/changes.md](./contracts/changes.md).

## Scenarios

| # | Do | Expect |
|---|---|---|
| 1 | Customer orders, presses Cancel and confirms | cancelled, hold released, basket still empty |
| 2 | Customer cancels again with the request | 200, nothing new |
| 3 | Staff accept; customer cancels | 409 `too-late`; the page has no Cancel button |
| 4 | Staff say "cannot complete" for a preparing order | cancelled; page shows the refund as made within 10 seconds |
| 5 | Staff say it again | 200, one refund |
| 6 | Staff mark an order ready; admin cancels without, then with a reason | 400, then cancelled and refunded |
| 7 | Customer opens that order | "support cancelled", not the reason |
| 8 | Admin cancels a waiting order | 409 naming the state |
| 9 | "Refunded, answers late" | refunded once, after about a minute |
| 10 | "Cannot be refunded" | order cancelled, refund on its way; after 10 tries an error log and the counter |
| 11 | Stop Payment, staff "cannot complete", start Payment | refunded |

## Tests

```bash
dotnet test backend/Methi.slnx
```

```bash
cd frontend/methi-app && npm test && npm run lint && npm run build
```

```bash
dotnet test e2e/Methi.E2E.csproj
```
