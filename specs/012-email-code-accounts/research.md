# Research: Sign Up and Log In with a Code by Email

"Tried out" means tested on 2026-12-28 in a throwaway program with OpenIddict 7.10.1 on .NET 10 and SQLite. The
integration tests repeat these checks on SQL Server.

## R1 Tokens from a code

- **Decision**: Identity runs OpenIddict with a token endpoint, a revocation endpoint and one client,
  `methi-gateway`. A custom grant, `urn:methi:grant:email-code`, takes the attempt's id and the code. Access tokens
  last 4 minutes 30 seconds ([spec 014, R4](../014-accounts-and-tokens/research.md)) and are not encrypted, so that services can read them. Refresh tokens last 30 days and work once.
- **Tried out**: The grant gives access, ID and refresh tokens. `Methi.Shared`'s token check accepts them, with one role
  or several. Own error names, such as `code_wrong`, reach the caller.
- **Renewing** reads the account again, so changed roles arrive within 5 minutes (FR-022).
- **Alternatives**: See ADR-008.

## R2 Codes stay out of the logs

- **Decision**: The log level of `OpenIddict` is Warning in every environment. An integration test signs up and searches
  all log output for the code (SC-005).
- **Tried out**: At its default level, OpenIddict hides the client secret and refresh token, but writes our code in
  plain text. At Warning it does not.

## R3 Keys

- **Decision**: `scripts/setup-sign-in.ps1` also makes two RSA keys, one to sign and one to encrypt, next to the
  certificate files, which are not in version control, and a secret for hashing codes in `.env`. A plain `dotnet run`
  uses temporary keys.
- **Tried out**: Keys loaded from PEM files work.
- **Issuer**: `http://methi-identity:8080/`, with the slash at the end. Only the gateway and the services use it.

## R4 Storing and checking codes

- **Decision**: HMAC-SHA256 over the attempt's id and the code, with a secret key. A plain hash of 6 digits can be reversed by
  trying all million.
- **Order**: Codes for one address are checked one after another, behind the lock that sending uses too. Otherwise many
  requests at once would get more than 5 tries ([spec 014, R1](../014-accounts-and-tokens/research.md)).
- **Only the newest code of one attempt works.** A second attempt for the same address, in another browser, does not
  end the first, or a stranger could keep someone from logging in by starting again and again.
- **Guessing**: at most 5 codes an hour with 5 tries each, so 25 guesses an hour out of a million for one address.
- **On the way**: the code is readable in the outbox until it is sent, normally under a second, and in the broker's queue.
  `ISensitiveMessage` then clears it from the outbox. Notification drops messages whose code has expired.

## R5 No hint about who has an account

- **Decision**: Starting always saves one attempt and one outbox message, whatever the address, and answers 202 with the same
  body. An attempt to log in with an unknown address gets a hash that no code matches. Limits count addresses, not
  accounts.
- **The typed name is never in an email.** Otherwise anyone could have Methi send their own text to a stranger.

## R6 Limits

- **Per address**: Identity counts sent emails in SQL Server, behind a lock for each address, so that two requests at once cannot
  both pass ([spec 013, R2](../013-codes-by-email/research.md)). Refusals are 429 with `Retry-After`.
- **Per visitor**: The gateway gives the login calls their own limit of 20 a minute, below the ordinary 120. The end-to-end
  tests raise it, as they do the ordinary one.

## R7 The email

- **Decision**: `SendEmailCode` and `SendNoAccountEmail` are commands to a new queue, `methi.notification.email`. The existing
  `methi.notification` queue stays as it is: nothing reads its order events yet, and RabbitMQ refuses to declare a
  queue again with other settings.
- **Notification** gets a small database for its inbox, as the messaging library needs one, and sends with MailKit 5.2.0.
  Microsoft [advises against](https://learn.microsoft.com/en-us/dotnet/api/system.net.mail.smtpclient) .NET's own `SmtpClient`.
- **Mailpit** v1.35.1 receives everything. It passes nothing on, and only this machine can reach it.
- **Twice is possible**: if Notification stops between sending and saving, the same code is sent again. That is harmless.

## R8 The gateway's session

- **Decision**: The gateway asks Identity for tokens itself and signs in with the existing cookie handler and
  `SessionTicketStore`. The OpenID Connect handler goes, because no browser is redirected any more.
- **Limits by role**: A session with only the customer role lasts 30 days in a lasting cookie. Any other role gives 30
  minutes idle, 10 hours at most, and a cookie that goes when the browser closes. When a renewal brings such a role, the cookie
  is sent again without an expiry date (FR-018).
- **Signing out** revokes the refresh token, ends the session and returns to the home page. If Identity does not answer, the
  session still ends.
- **Redis** gets a volume and an append-only file, so that sessions survive replacing the container (FR-017).

## R9 One renewal at a time

- **Decision**: Before renewing, the gateway takes a lock for that session in Redis. Whoever had to wait reads the session again and
  uses its new tokens. The new tokens are saved before the lock is released. Today they are saved when the answer starts,
  which is too late for those waiting.
- **Tried out**: OpenIddict changes a token's row on every use, so of several requests at the same moment some get
  `invalid_grant`, even within its grace period. The gateway takes that as the end of the session. One retry after
  200 ms was not enough: only 5 to 7 of 40 rounds were clean. One at a time, all 40 were.
- **Without Redis** (`dotnet run`), a lock inside the process does the same.

## R10 Other websites

- **Decision**: The calls that start, renew and check codes take JSON only, and are refused with 403 when `Sec-Fetch-Site` or
  `Origin` says that another site sent them. Otherwise a site could log a visitor in to the attacker's account.
  Requests with a session keep needing the CSRF token.

## R11 The dialogs

- **Decision**: Spec 011's research R7 to R9 applies: one `AccountDialogService` that opens a single dialog, answers whether the
  user logged in, and is used by the header, guards, interceptor and "Add to basket". The session gains `accountId`, to tell
  whether the same customer came back.
- **The code** is one text field with `autocomplete="one-time-code"` and a number keyboard. Six separate boxes make pasting,
  autofill and screen readers harder.

## R12 Roles

- **Decision**: Three requests for admins in Identity. The lookup is a POST, because an address in a URL would end up in logs
  (FR-024). Changes are saved in a table with who made them.
- **The last admin**: role changes run one after another, so that two admins cannot remove each other at once. The caller's own
  role is read from the database ([spec 014, R5](../014-accounts-and-tokens/research.md)).

## R13 Cleaning up

- **Decision**: A background worker in Identity deletes attempts and email counts after 24 hours, and OpenIddict's expired tokens.
  Attempts hold names and addresses of people who never finished, and every renewal adds token rows.

## R14 Samples

- **Decision**: The five sample accounts are added by a SQL script, as Catalog's sample data is, with fixed ids. The staff account
  keeps `40000000-0000-0000-0000-000000000001`. A run-once command registers the gateway as OpenIddict's client.
- **Tests** read codes through Mailpit's API. No shortcut for codes exists in the services.
