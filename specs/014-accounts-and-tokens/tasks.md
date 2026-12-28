# Tasks: Accounts and Tokens

**Input**: Design documents in `specs/014-accounts-and-tokens/`, and the research of `specs/012-email-code-accounts/`

**Tests**: Required by the constitution (III). They come with each story.

**Format**: `[ID] [P?] [Story] Description`. [P] means it can be done alongside others: different files, no open dependency.

Short names below: **Identity** is `backend/src/Methi.Services.Identity`, **unit tests** is
`backend/tests/Methi.Services.Identity.Tests`, and **tests** is `backend/tests/Methi.Services.Identity.IntegrationTests`.

## Phase 1: Setup

- [X] T001 Change `api/identity-service.openapi.yml` to 0.2.0: the token, revocation and administration requests from `specs/012-email-code-accounts/contracts/identity-service.openapi.yml`; update `api/README.md`
- [X] T002 [P] Add OpenIddict 7.10.1 to `backend/Directory.Packages.props` and Identity's project file
- [X] T003 [P] Write the two keys in `scripts/setup-sign-in.ps1`, and never replace one that exists (research R8)

## Phase 2: Foundation

- [X] T004 Add the columns `Attempts.TermsVersion`, `Attempts.WrongTries` and `Attempts.UsedAt` to Identity `Codes/Attempt.cs`, and `AccountRoles.Role`, `RoleChanges.Role` and OpenIddict's tables to Identity `Accounts/` and `Data/`, with the limits for each of these fields in `data-model.md`; create the migration
- [X] T005 Move the lock per address out of Identity `Codes/CodeSender.cs` into a helper on Identity `Data/IdentityDbContext.cs`, for sending, checking and role changes (research R1 and R5)
- [X] T006 Add the token server in Identity `Tokens/TokenSetup.cs` and `Tokens/TokenOptions.cs`: keys, issuer, lifetimes (R4), log level (R7), and refusing to start without keys (R8)
- [X] T007 Add `--register-gateway` in Identity `Tokens/GatewayClient.cs` and `Program.cs` (R6)

## Phase 3: User Stories 1 and 2 - The right code logs in, and nothing else does (P1)

**Goal**: A right code gives tokens that Methi's services accept. Every other code gives nothing away.

**Independent test**: Quickstart step 1.

They are one phase, because checking a code without refusing wrong ones must never be merged.

- [X] T008 [P] [US2] Test and add the rules of an attempt in Identity `Codes/Attempt.cs`: right, wrong, fifth wrong try, expired, used, replaced, spaces (R1 and R2, FR-001, FR-002), in unit tests `AttemptTests.cs`
- [X] T009 [US1] Add `CodeChecker` in Identity `Codes/CodeChecker.cs`: under the lock, count or use the code, and find or create the account with the customer role and the accepted terms (FR-004 to FR-007)
- [X] T010 [US1] Add the token endpoint in Identity `Tokens/TokenEndpoint.cs`: our grant, the claims in `data-model.md`, and the errors in R2 (FR-001, FR-008)
- [X] T011 [US1] Test logging in in tests `TokenTests.cs`: new account, known address, claims, ignored role, accepted terms, only the gateway (FR-012)
- [X] T012 [US2] Test refusals in tests `RefusalTests.cs`: each case in R2, alike for an unknown address (FR-003), 20 wrong and 20 right at once (SC-002), two sign-ups for one address at once (FR-005)
- [X] T013 [US2] Refuse a new code for a used attempt in Identity `Codes/CodeSender.cs`, tested in tests `LimitTests.cs`
- [X] T014 [US1] Test in `backend/tests/Methi.Saga.IntegrationTests/IdentityTokenTests.cs` that the real Catalog and Ordering accept the tokens and apply the roles (R10, FR-008, SC-001)

**Checkpoint**: Codes give tokens.

## Phase 4: User Story 3 - Staying logged in, and logging out (P2)

**Goal**: The gateway can renew and end a login.

**Independent test**: Quickstart step 2.

- [X] T015 [US3] Renew in Identity `Tokens/TokenEndpoint.cs` with the account's current name and roles (FR-009)
- [X] T016 [US3] Test in tests `RenewalTests.cs`: changed roles (SC-004), used again at once and later (FR-010), 30 days in spite of renewals, revoked, unknown token (FR-011), after a restart with the same keys (FR-013)

## Phase 5: User Story 4 - An admin gives and takes away roles (P3)

**Goal**: Roles without Keycloak's console.

**Independent test**: Quickstart step 3.

- [X] T017 [US4] Add `AccountAdmin` and the three requests in Identity `Accounts/` for the roles of FR-014, for admins only (FR-015): the caller's role from the database (R5), the last admin (FR-016), and a `RoleChanges` row for each change (FR-017)
- [X] T018 [US4] Test in tests `RoleTests.cs`: finding, giving, taking, repeating, unknown role, who may not, a removed admin with an old token, two admins at once
- [X] T019 [US4] Give the sample accounts their roles in `infra/docker/sql/identity-sample-data.sql` as `data-model.md` says, tested in tests `SampleAccountTests.cs` (FR-018)

## Phase 6: Finishing

- [X] T020 Count and log the outcomes of the token endpoint in Identity `Tokens/TokenOutcomes.cs` (R7, FR-019)
- [X] T021 Search the logs for codes, tokens, secrets, names and addresses in tests `LogSafetyTests.cs` (SC-005)
- [X] T022 Remove old tokens and logins in Identity `Cleanup/CleanupWorker.cs`, tested in tests `CleanupTests.cs` (R9, FR-020)
- [X] T023 Add `identity-register`, the keys and the issuer to `infra/docker/docker-compose.yml`
- [X] T024 [P] Update `README.md`, `docs/architecture/folder-structure.md`, `postman/` and `specs/012-email-code-accounts/` (R1, R4 and R12) with what was built
- [X] T025 Review the security of the whole change, fix serious findings, and write down the others in `research.md` (FR-022, SC-006)
- [ ] T026 Run formatting, the contract check, all backend tests with coverage one project at a time, and every step of `quickstart.md`; compare the times of refusals (SC-003); check that the app and today's login still work (FR-021, SC-007)

## Dependencies

- Phase 1, then 2, then 3. Stories 3 and 4 both build on Phase 3, and can then be done in either order.
- T025 needs everything before it. T026 is last.

## Strategy

Phase 3 is the smallest useful step: a code from the inbox becomes tokens. Because the machine is short of memory, run only the tests
of the part being changed until T026.
