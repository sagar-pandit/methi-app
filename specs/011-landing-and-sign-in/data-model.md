# Data Model: Landing Page and Sign-In Dialogs

No database table, column or message changes.

## Landing page state (in the address)

| Name | Holds | Rule |
|---|---|---|
| `cityId` | The chosen city | As in spec 010 |
| `q` | Search text | Trimmed, at most 100 characters; left out when empty |
| `cuisine` | One cuisine | Compared without regard to case; left out for all |
| `open` | `1` for "Open now" | Any other value counts as off |
| `mode` | `dining-out` or `nightlife` | Any other value counts as Delivery; left out for Delivery |
| `page` | Old addresses only | Ignored |

A restaurant is shown when all of these hold:

- `q` is empty, or is part of the name or the cuisine, ignoring case
- `cuisine` is empty, or equals the restaurant's
- `open` is off, or the restaurant is open

### What changes the address

| Action | `cityId` | `q`, `cuisine`, `open` | `mode` | History |
|---|---|---|---|---|
| Choose the first city | set | `cuisine` kept, the others are empty | dropped | new entry |
| Choose another city | set | dropped | dropped | new entry |
| Type a search | kept | `q` set, the others kept | dropped | replaced |
| Choose a cuisine or "Open now" | kept | that one set, the others kept | already absent | replaced |
| Choose a mode | kept | kept | set, or dropped for Delivery | new entry |
| Breadcrumb "Home" | kept | dropped | dropped | new entry |

### What the page shows

The modes are always shown, and the breadcrumb whenever a city is chosen. In Dining Out and Nightlife, only the "Coming soon"
message and the way back to Delivery stand below them. The table is for Delivery.

| City | Restaurants | Shown |
|---|---|---|
| Cities still loading | not requested | Loading message |
| Cities failed to load | not requested | Message with "Try again" |
| Not found | not requested | "City not found", as in spec 010, and the same as for None |
| None | not requested | All cuisines with a photograph, and "Choose your city" |
| Chosen | loading | Loading message |
| Chosen | failed | Message with "Try again" |
| Chosen | none in the city | Message from spec 010 |
| Chosen | none match | Cuisines of this city, and "No restaurants match" with "Clear filters" |
| Chosen | some match | Cuisines of this city, the number found, and the cards |
| Chosen | more than 50 in the city | As above, and a notice that only the first 50 are shown (R1) |

## City box

| Situation | The input shows | The list shows |
|---|---|---|
| No city | "Choose a city" as a hint | Every active city |
| City chosen, list just opened | The city's name, selected | Every active city |
| Typing | The typed text, which replaces the city's name | Cities containing it, ignoring case and outer spaces; the first is highlighted |
| Nothing matches | The typed text | "No city matches", which cannot be chosen |
| Closed without choosing | The chosen city's name, or the hint | closed |

## Cuisine picture

| Field | Notes |
|---|---|
| Cuisine | The name Catalog uses, such as `South Indian` |
| File | In `/cuisines/` |

## Forms

| Field | Log in | Sign up | Rule |
|---|---|---|---|
| Email address | yes | yes | Required, valid, at most 254 characters |
| Password | yes | yes | Required, at most 128 characters. Signing up: also at least 12, and not the email address |
| First name, last name | no | yes | Required after trimming, at most 100 characters each |

The server checks everything again. Logging in does not check the 12 characters, so that older passwords keep working.

## Session (one proposed field)

| Field | Notes |
|---|---|
| `accountId` | Tells whether the same person logged in again (R9). Missing until spec 012 |

## Dialog result

| Result | Answer | What the visitor sees |
|---|---|---|
| Success | 200 or 201 | The dialog closes |
| Wrong details | 401 | "The email address or password is not right." |
| Email address in use | 409 `email-in-use` | Message at the field, with a link to log in |
| Refused password | 400 `password-refused` | The rules, at the field |
| Invalid value | any other 400 | "Check what you entered and try again." |
| Too many attempts | 429 | "Too many attempts. Try again later." |
| Unavailable | anything else | "Logging in is unavailable. Try again.", or "Signing up is unavailable. Try again." |

Each failure keeps the dialog open with the email address and names filled in.

## Dialog states

| From | Event | To |
|---|---|---|
| Closed | log in or sign up asked for | Open |
| Open | asked for again | Open, unchanged |
| Open | submit valid details | Sending |
| Sending | submit again | Sending, nothing sent |
| Sending | failure | Open, with a message |
| Sending | success | Closed, logged in |
| Open, Sending | close or Back | Closed; a late success still counts as logged in. After a session ended, a page that needs an account gives way to the landing page |
