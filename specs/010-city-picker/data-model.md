# Data Model: City Picker

No database table, column or message changes.

## City (from Catalog, read only)

| Field | Type | Notes |
|---|---|---|
| `id` | UUID | Used in the page's address |
| `name` | text | Shown in the choice, sorted by the server |

Only active cities are served.

## Basket (from Ordering, one new field)

| Field | Type | Notes |
|---|---|---|
| `restaurantCity` | text, may be null | Main name of the city the restaurant delivers in. Null when the basket is empty |

The source is the `City` of Ordering's copied restaurant, which `RestaurantChanged` keeps up to date.

## Chosen city (browser only)

| Where | Holds | Rule |
|---|---|---|
| Address, `cityId` | The city being looked at | Wins over the remembered one (FR-009) |
| Address, `page` | The page of that city's list | Dropped when the city changes (FR-005) |
| `localStorage`, `methi.cityId` | The last valid city | Written only when the city is in the served list |

### What the restaurants page shows

| City in the address | Remembered city | Result |
|---|---|---|
| Active | any | Its restaurants; the city is remembered |
| Unknown, inactive or malformed | any | "City not found", with the choice; the remembered city is kept |
| None | Active | The address is replaced with the remembered city |
| None | No longer active | It is forgotten, and the page asks for a city |
| None | None | The page asks for a city |

If the cities cannot be loaded, the page says so and offers to try again, whatever the address holds.

## Delivery details at checkout

| Field | Source | Can be changed |
|---|---|---|
| City | `restaurantCity` of the basket | No |
| Address, PIN code | The last delivery, if in the same city; otherwise empty | Yes |
| Mobile number | The last delivery | Yes |
