# Quickstart: check the landing page and dialogs

## Prerequisites

The local stack with sample data, as in the root `README.md`, and spec 010 merged. The sample accounts and
answers are in [data-model.md](./data-model.md) and [contracts/sign-in.openapi.yml](./contracts/sign-in.openapi.yml).

## Landing page, on https://localhost:5001

| # | Do | Expect |
|---|---|---|
| 1 | Open `/` in a private window | All cuisine photographs and "Choose your city"; no restaurants |
| 2 | Choose Italian, then Pune | Pune's Italian restaurants only |
| 3 | Clear the filters, type `noo` in Mumbai | Night Owl Noodles only |
| 4 | Turn on "Open now", open a restaurant, go back | The search and filter are as they were |
| 5 | Type `mum` in the city part of the box and press Enter | Mumbai's restaurants; the search and filters are cleared |
| 6 | Search for `zzz` | "No restaurants match", and one button clears it |
| 7 | Open `/restaurants?page=2` | The list, without an error |
| 8 | Repeat 1 to 3 at 360 pixels wide, then with the device set to dark | Nothing cut off, no sideways scrolling; the colours stay light |
| 9 | Choose "Sign in" | Keycloak's page, as before this feature; basket and checkout work |
| 10 | Type `zzz` in the city part, then press Tab | "No city matches", then the chosen city's name again; the list is unchanged |
| 11 | Turn on "Open now", choose Nightlife, then Back | "Coming soon" without restaurants, then the same filtered list |
| 12 | Choose Dining Out, then type a search | Delivery again, with the result |
| 13 | Choose "Home" in the breadcrumb | The same city without search and filters; "India" is not a link |
| 14 | At 360 pixels wide, look at the top of the page | City above search in one box; all three modes visible |

## Dialogs, on https://localhost:4201

Start them with `npm run start:dialogs` in `frontend/methi-app`. The page's address must not change in 1 to 6.

| # | Do | Expect |
|---|---|---|
| 1 | "Sign in" on a restaurant's page, with `customer@methi.local` and any password | Same page, "Asha Rao" in the header |
| 2 | Log in with `wrong@methi.local` | Message; the email address is kept |
| 3 | Log in with `locked@methi.local`, then `down@methi.local` | Try later; unavailable |
| 4 | Type a password, close, open again | The password is gone |
| 5 | "Sign up" with an 11-character password | Message at the field; nothing sent |
| 6 | Sign up with `customer@methi.local`, follow the link to log in | The email address is filled in |
| 7 | Open `/profile` by its address, log in | Landing page with the dialog, then the account page |
| 8 | Do 7 again but close the dialog | The landing page stays |

The simulation signs nobody in at the gateway, so the account, basket and orders cannot load their contents there.
The accessibility tests cover a session that ends during checkout, both logging in again and closing the dialog, with
faked answers.

## Tests

```bash
cd frontend/methi-app && npm test -- --watch=false --coverage && npm run lint && npm run build
```

```bash
dotnet test e2e/Methi.E2E.csproj
```

The end-to-end tests need the stack, `npm start` and `npm run start:dialogs` running.
