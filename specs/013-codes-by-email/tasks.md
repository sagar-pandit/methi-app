# Tasks: Codes by Email

**Input**: Design documents in `specs/013-codes-by-email/`, and the research of `specs/012-email-code-accounts/`

**Tests**: Required by the constitution (III). They come with each story.

**Format**: `[ID] [P?] [Story] Description`. [P] means it can be done alongside others: different files, no open dependency.

Short names below: **Identity** is `backend/src/Methi.Services.Identity`, **Notification** is
`backend/src/Methi.Services.Notification`, and **tests** is `backend/tests`.

## Phase 1: Setup

- [ ] T001 Write `api/identity-service.openapi.yml` 0.1.0 with the three requests under Codes and health, from `specs/012-email-code-accounts/contracts/identity-service.openapi.yml`, and add it to `api/README.md`
- [ ] T002 [P] Add `SendEmailCode` and `SendNoAccountEmail` to `api/messaging.asyncapi.yml` 0.5.0, as in `contracts/changes.md`
- [ ] T003 Add MailKit and Testcontainers to `backend/Directory.Packages.props`, and create the Identity project, `tests/Methi.Services.Identity.Tests`, `tests/Methi.Services.Identity.IntegrationTests` and `tests/Methi.Services.Notification.IntegrationTests` in `backend/Methi.slnx`

## Phase 2: Foundation

- [ ] T004 Add both messages in `backend/src/Methi.Messaging/Contracts/EmailMessages.cs`, sensitive and with checks of every field, and the queue `methi.notification.email` in `backend/src/Methi.Messaging/Rabbit/Topology.cs`; test them in `tests/Methi.Messaging.IntegrationTests/OutboxTests.cs`
- [ ] T005 Add `Account`, `Attempt` and `SentEmail` in Identity `Accounts/` and `Codes/`, and their tables in Identity `Data/`, with the limits in `data-model.md` for `Accounts.Email`, `Accounts.Name`, `Accounts.TermsVersion`, `Attempts.Kind`, `Attempts.Email`, `Attempts.Name`, `Attempts.CodeHash`, `Attempts.RowVersion` and `SentEmails.Email`; create the first migration
- [ ] T006 Add Identity `Program.cs`, settings, launch profile and health checks, and `tests/Methi.Services.Identity.Tests/ServiceEndpointTests.cs`

## Phase 3: User Story 1 - A code arrives when someone signs up (P1)

**Goal**: One request puts a code in the test inbox.

**Independent test**: Quickstart step 1.

- [ ] T007 [P] [US1] Test and add `EmailAddress` in Identity `Codes/EmailAddress.cs`: research R1, with capitals, spaces, wide letters, line breaks and extra recipients in `tests/Methi.Services.Identity.Tests/EmailAddressTests.cs`
- [ ] T008 [P] [US1] Test and add `CodeMaker` in Identity `Codes/CodeMaker.cs`: 6 secure random digits and the keyed hash, and the check of `Codes:HashKey` (research R7), in `tests/Methi.Services.Identity.Tests/CodeMakerTests.cs`
- [ ] T009 [US1] Add `CodeSender` in Identity `Codes/CodeSender.cs`: saves the attempt, the sent email and the outbox message in one transaction, with `CodeMetrics` and logs without personal data (FR-013)
- [ ] T010 [US1] Add `POST /api/v1/sign-ups` in Identity `Codes/CodeEndpoints.cs`, refusing invalid values by field (FR-001)
- [ ] T011 [US1] Test signing up against SQL Server in `tests/Methi.Services.Identity.IntegrationTests/SignUpTests.cs`: the answer, the saved hash, the message, refusals that save nothing, and an ignored role
- [ ] T012 [P] [US1] Test and add the text with the code in Notification `Emails/EmailTexts.cs`, in `tests/Methi.Services.Notification.Tests/EmailTextTests.cs` (FR-008)
- [ ] T013 [US1] Add Notification's database, `EmailSender`, options, setup and the handler of `SendEmailCode` in Notification `Data/` and `Emails/`; expired codes are dropped (FR-010) and mail server errors are logged without the address (research R4)
- [ ] T014 [US1] Test it with RabbitMQ and Mailpit in `tests/Methi.Services.Notification.IntegrationTests/EmailTests.cs`: arrives, expired, delivered twice, mail server down and back
- [ ] T015 [US1] Add Identity, its migration, Notification's migration and Mailpit to `infra/docker/docker-compose.yml` and `docker-compose.override.yml`, both databases to `infra/docker/sql/init.sql`, `CODE_HASH_KEY` to `scripts/setup-sign-in.ps1` and `.env.example`, and both Dockerfiles

**Checkpoint**: Quickstart step 1 works on the local stack.

## Phase 4: User Story 2 - Logging in sends the right email (P2)

**Goal**: Login codes, and an email for addresses without an account, with the same answer.

**Independent test**: Quickstart step 2.

- [ ] T016 [US2] Add `POST /api/v1/sign-ins` to Identity `Codes/CodeEndpoints.cs` and `Codes/CodeSender.cs`: look up the account and choose the message, as in the table in `data-model.md`
- [ ] T017 [P] [US2] Add the text and handler for `SendNoAccountEmail` in Notification `Emails/`, with tests in the two Notification test projects
- [ ] T018 [US2] Add the five sample accounts in `infra/docker/sql/identity-sample-data.sql`, with the staff id that Catalog's sample data uses, a seed step in `infra/docker/docker-compose.yml`, and `scripts/seed-db.ps1`
- [ ] T019 [US2] Test logging in in `tests/Methi.Services.Identity.IntegrationTests/LogInTests.cs`: both messages, answers that differ only in the id (SC-002), and signing up with a known address

## Phase 5: User Story 3 - A new code, within limits (P3)

**Goal**: New codes, and no flooded inbox.

**Independent test**: Quickstart step 3.

- [ ] T020 [P] [US3] Test and add the rule for waiting in Identity `Codes/SendLimit.cs`, in `tests/Methi.Services.Identity.Tests/SendLimitTests.cs` (research R3)
- [ ] T021 [US3] Apply it in Identity `Codes/CodeSender.cs` behind a lock per address (research R2), and answer 429 with `Retry-After`
- [ ] T022 [US3] Add `POST /api/v1/email-codes/{attemptId}/resend` in Identity `Codes/CodeEndpoints.cs`: replaces the code, and answers 404 after an hour
- [ ] T023 [US3] Test in `tests/Methi.Services.Identity.IntegrationTests/LimitTests.cs`: 60 seconds, 5 an hour, alike with and without an account, 20 at once give one email (SC-003), a new code replaces only its own attempt's

## Phase 6: Finishing

- [ ] T024 Add `CleanupWorker` in Identity `Cleanup/CleanupWorker.cs`, tested in `tests/Methi.Services.Identity.IntegrationTests/CleanupTests.cs` (FR-012)
- [ ] T025 Check in both integration test projects that no code, name or address is logged, in `LogSafetyTests.cs` (SC-004)
- [ ] T026 [P] Add Identity to `.github/workflows/docker.yml`, `infra/observability/prometheus/prometheus.yml`, `.vscode/launch.json`, `.vscode/tasks.json`, the issue templates and `postman/`
- [ ] T027 [P] Update `README.md`, `docs/architecture/folder-structure.md` and `specs/012-email-code-accounts/` (research R6 and the plan's stage 2) with what was built
- [ ] T028 Run formatting, the contract check, all backend tests with coverage, and every step of `specs/013-codes-by-email/quickstart.md`; measure SC-001

## Dependencies

- Phase 1, then 2, then Story 1. Stories 2 and 3 build on Story 1's sender and can then be done in either order.
- T017 can run alongside T016. T026 and T027 can run alongside each other.

**Alongside each other in Story 1**: T007, T008 and T012.

## Strategy

Story 1 alone already proves the whole path from request to inbox. Stop there and try it before going on.
