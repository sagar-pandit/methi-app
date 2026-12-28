# Quickstart: Sign Up and Log In with a Code by Email

Checks for the finished feature. Field names and answers are in [contracts/](./contracts/changes.md).

## Start

```powershell
./scripts/setup-sign-in.ps1
docker compose --project-directory infra/docker up -d --build --wait
```

Open the app at `https://localhost:5001` and the test inbox at `http://localhost:8025`, side by side.

## 1 Sign up (story 1)

1. On a restaurant's page, choose Sign up. Enter a name and a new email address, tick the terms, and choose Create account.
2. The dialog asks for the code. The inbox has an email with 6 digits within 5 seconds.
3. Enter a wrong code: the dialog says so. Enter the right one: it closes and the header shows the name.
4. The page's address never changed. Add a dish and place an order.

## 2 Log in (story 2)

1. Sign out. Choose Log in, then Continue with Email, and use the same address and the new code.
2. The earlier order is listed.
3. Do the same as `staff@methi.local`, `driver@methi.local` and `admin@methi.local`. Each has its role on the profile page.

## 3 Wrong dialog (story 3)

1. Sign up with `customer@methi.local` and another name. The code logs in as Asha Rao.
2. Log in with an address that has no account. The dialog asks for a code as usual; the email says that there is no account.

## 4 Staying logged in (story 4)

1. As a customer, close the whole browser and open it again: still logged in. As `admin@methi.local`: logged out.
2. Replace the session store's container (`docker compose --project-directory infra/docker up -d --force-recreate redis-session`): the customer is still
   logged in.

The 30 days, 30 minutes and 10 hours are checked by tests that move the clock.

## 5 Asked to log in (story 5)

1. Logged out, open `https://localhost:5001/orders`. The dialog opens over the home page; after logging in, the orders are shown.
2. Logged out, choose Add to basket on a dish. After logging in, the same restaurant is still shown.

## 6 Roles (story 6)

1. As the admin, find the new customer's account with `POST /api/v1/admin/accounts/search`, and give it `restaurant-staff`.
2. Within 5 minutes that person's profile shows the role, without logging in again.
3. Take away the admin's own admin role: refused with 409.

## 7 Limits

1. Choose Send a new code: possible after 60 seconds. After the fifth email in an hour, the dialog says how long to wait.
2. Enter 5 wrong codes: the right one no longer works, and the dialog offers a new one.

## Tests

```powershell
dotnet test backend/Methi.slnx
dotnet test e2e/Methi.E2E.csproj
cd frontend/methi-app; npm test
```

The end-to-end tests need raised request limits: set `RateLimit__PermitLimit` and `SignInRateLimit__PermitLimit` to `1000000`
in the shell before starting the stack.
