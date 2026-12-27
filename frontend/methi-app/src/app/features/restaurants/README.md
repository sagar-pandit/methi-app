# Restaurants Feature

Browse restaurants and read their menus, without signing in.

## Pages

| Route              | Component               | Shows                                                                  |
| ------------------ | ----------------------- | ---------------------------------------------------------------------- |
| `/`                | `RestaurantsPage`       | One city's restaurants, 20 a page, open ones first; `?cityId=…&page=2` |
| `/restaurants/:id` | `RestaurantDetailsPage` | Address, opening hours and menu of one restaurant                      |

The city is part of the address, so it can be shared and Back works. `ChosenCity` remembers the last one in
the browser, for an address without a city. Without either, the page asks.

The shapes of the API answers are in `restaurant.models.ts`. Loading, not-found, "too many requests" and
error states come from [`shared/request-status`](../../shared/request-status/), which also handles the one
automatic retry.

Customers see "Add to basket" beside each available item; it comes from [`basket`](../basket/).
