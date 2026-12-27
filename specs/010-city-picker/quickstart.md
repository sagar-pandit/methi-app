# Quickstart: City Picker

Shows that the feature works. Details are in [data-model.md](./data-model.md) and
[contracts/changes.md](./contracts/changes.md).

## Start

```powershell
$env:RateLimit__PermitLimit = 1000000    # only for the end-to-end tests
docker compose --project-directory infra/docker up -d --build --wait
```

## Automated checks

```powershell
dotnet test backend/Methi.slnx
npm --prefix frontend/methi-app run lint
npm --prefix frontend/methi-app test -- --watch=false --coverage
npm --prefix frontend/methi-app start    # in a second terminal, for the end-to-end tests
dotnet test e2e/Methi.E2E.csproj
docker run --rm -v "${PWD}:/repo" -w /repo stoplight/spectral:6.17.1 lint "api/*.{openapi,asyncapi}.yml" --fail-severity=warn
```

All pass, and coverage stays at 70% or more.

## By hand

Use a private window, so that nothing is remembered, and open `https://localhost:5001/restaurants`.

1. **First visit**: the page asks for a city and shows no restaurants.
2. **Choose Pune**: only Pune's restaurants appear, the page names Pune, and the address has a `cityId`.
3. **Change to Chennai, then press Back**: Chennai's restaurants, then Pune's again.
4. **Close and reopen the tab at `/restaurants`** in the same window: a city is shown without asking.
5. **Open `/restaurants?cityId=nonsense`**: the city is not found, and another can be chosen.
6. **Stop Catalog** (`docker compose --project-directory infra/docker stop methi-catalog`) and reload: the
   page offers to try again. Start it, try again, and the page loads.
7. **Sign in as the sample customer**, add a dish from a Pune restaurant and check out: the city is Pune and
   cannot be changed. Place the order; its page shows Pune.
8. **Then order from a Chennai restaurant**: the city is Chennai, the address and PIN code are empty, and
   the mobile number is filled in.
9. **Keyboard only**: repeat steps 2 and 3 without a mouse.

## Success criteria

| Criterion | Shown by |
|---|---|
| SC-001, SC-002 | Steps 1, 2 and 4 |
| SC-003 | End-to-end test: the cities together hold all 50 sample restaurants, each once |
| SC-004 | Steps 7 and 8, and the end-to-end ordering tests |
| SC-005 | End-to-end test: 20 city changes, at least 19 within 1 second |
| SC-006 | Accessibility tests of each state in the data model |
| SC-007 | The whole suite |
