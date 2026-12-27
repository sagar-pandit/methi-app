# Contract Changes: City Picker

The files in `api/` are the contract; this lists what changes in them.

## Changed

| File | Version | Change |
|---|---|---|
| `api/ordering-service.openapi.yml` | 0.5.0 → 0.7.0 | `Basket` gains `restaurantCity` |
| `api/gateway.openapi.yml` | 0.8.0 → 0.10.0 | The same |

```yaml
restaurantCity:
  type: string
  nullable: true
  description: The city the restaurant delivers in. Null when the basket is empty
```

It is not in `required`, like `restaurantName` beside it. Every answer that returns a basket has it:
reading the basket, setting an item and removing one. The change is additive, so the version in the path
stays `v1`.

`feature/008-cancel-and-refund` is finished and takes 0.9.0 and 0.6.0, so this feature takes the numbers after
them. 008 merges first. If this feature has to go first, 008 moves on to 0.11.0 and 0.8.0.

## Used by the app for the first time, unchanged

- `GET /api/v1/cities`
- `GET /api/v2/restaurants?cityId=&page=`

## Unchanged

- `POST /api/v1/orders` still takes `delivery.city`, and still refuses a wrong one with
  `delivery-city-mismatch`.
- `GET /api/v1/restaurants` stays, but the app no longer uses it.

## The app's own addresses

| Address | Shows |
|---|---|
| `/restaurants` | The remembered city, or the question which city |
| `/restaurants?cityId={id}` | The first page of the city |
| `/restaurants?cityId={id}&page={n}` | That page of the city |
