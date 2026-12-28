# Research: Accounts and Tokens

Adds to [spec 012's research](../012-email-code-accounts/research.md), R1 to R5 and R12 to R14, and
[spec 013's](../013-codes-by-email/research.md). Where a decision here differs, the reason is given.

## R1 Checking a code, one at a time per address

- **Decision**: Checking uses the same lock per address as sending does. Inside one transaction it reads the attempt, compares, and
  saves either a wrong try, or the use of the code together with the new account. The answer goes out after the commit.
- **Instead of** counting first and comparing after, guarded by `rowversion` (012, R4). That order matters only when tries run side by
  side. In line, 20 tries at once are 5 comparisons and 15 refusals. The lock also settles two sign-ups for one address
  and a new code that arrives during a check. The unique index stays as the last guard.
- **The fifth wrong try** answers `ended`, not `wrong`, because another try is no longer possible.

## R2 Which answer

| Case                                                          | Answer            |
| ------------------------------------------------------------- | ----------------- |
| Wrong code, tries left                                        | `code_wrong`      |
| Fifth wrong try, expired, used, or no such attempt            | `code_ended`      |
| `attempt_id` or `email_code` is missing                       | `invalid_request` |

An attempt for an unknown address has a random hash, so it takes the same path, with the same work, as a wrong code (012, R5).

## R3 Accepted terms

- **Decision**: The attempt stores the version of the terms at the moment of accepting. If the terms change before the code is entered,
  the account still records what the person saw. The version is a constant, `draft-1`, until the pages exist.

## R4 How long tokens last

- **Access tokens: 4 minutes 30 seconds**, not 5 minutes (012, R1). Services accept a token for 30 seconds after it ends, because clocks
  differ. Together that is the 5 minutes of FR-009.
- **Refresh tokens: 30 days from the code**, with sliding expiry turned off. By default each renewal would start 30 new days.
- **Reuse**: a used refresh token still works for 30 seconds, the library's default, for repeated requests. After that, using it ends all
  tokens of that login (FR-010).

## R5 Administration looks in the database

- **Decision**: Requests of admins need a valid token, and then the caller's admin role is read from the database, not from the token. A
  removed admin's token lives up to 5 minutes, long enough to give the role back to themselves.
- **Changing roles** takes one lock for all role changes. The caller's role, the last-admin rule and the change are handled inside it.
  This replaces the serializable transaction of 012's R12, for the reason in [013's R2](../013-codes-by-email/research.md): waiting in line
  instead of deadlocks.
- **Checking the token**: OpenIddict's validation, connected to the server in the same process. It needs no request to itself.

## R6 The gateway as a client

- **Decision**: `--register-gateway` creates or updates the client and stops, like Catalog's `--republish`. Compose runs it once before
  the service. The secret is `GATEWAY_CLIENT_SECRET`, which the gateway already has for Keycloak. OpenIddict stores only a hash.
- **Rights**: the token and revocation endpoints, our grant and refresh tokens. Nothing else.

## R7 Logs

- **Decision**: The minimum level of `OpenIddict` is Warning, set in code. In the settings file, one variable such as
  `Logging__LogLevel__OpenIddict` would be enough to write codes to the log.
- **Outcomes** are counted in one place, when the answer of the token endpoint is ready. It sees the library's refusals too. The grant type
  comes from the caller, so only known ones are logged; others are `other`.

## R8 Keys

- **Decision**: `setup-sign-in.ps1` writes `identity-signing.pem` and `identity-encryption.pem`, RSA with 3072 bits, into
  `infra/docker/keys/`, which is not in version control. A key that exists is never replaced. Only Identity gets these two files.
- **Development**: without paths, keys are temporary. Anywhere else, the service does not start without them.

## R9 Cleaning up

- **Decision**: The existing worker also asks OpenIddict to remove tokens and logins that ended, once they are 14 days old, which is
  OpenIddict's own default for this. Until then, a used token is still recognised as reused.

## R10 Do the services accept the tokens?

- **Decision**: One test starts the real Identity, Catalog and Ordering together, in `Methi.Saga.IntegrationTests`, which already runs
  several services. Catalog and Ordering get Identity's public keys from its own address for them, as in the local stack later.

## R11 Security review on 2026-12-29

No serious finding (SC-006). Found and fixed:

- **Keys**: they were in `infra/docker/certs/`, which the gateway and Keycloak read too. Now they have a folder of their own.
- **Ending a login**: OpenIddict ends only the token it is given. A login that was renewed twice within 30 seconds has two that work, so
  one stayed. Now the whole login ends.

Known and accepted:

- **Metrics** count log-ins without an account, so whoever can read `/metrics` can find out whether an address has one. Only this machine
  can reach them, and it can read every email in Mailpit as well. The gateway must never pass `/metrics` on.
- **On Linux**, every user of the machine can read the two keys, as with the certificate, because the container runs as its own user.
- **For stage 4**: services tell access tokens from ID tokens only by whom they are for. Once Keycloak is gone, they can also ask for the
  type `at+jwt`.
