# ADR-008: Our own Identity service, with codes by email

**Status**: Accepted (2026-12-28). Replaces the Keycloak part of [ADR-002](adr-002-identity-and-bff.md)
and "No User service" in [ADR-001](adr-001-service-boundaries.md). Not built yet: until spec 012 is
finished, the running system still uses Keycloak.

## Context

People sign up and log in inside a dialog, without leaving the page. The dialog has no password field:
a 6-digit code sent by email proves who they are. Keycloak expects the browser to visit its own pages,
and we found no built-in login by emailed code in it.

## Decision

- A new **Identity** service owns accounts and roles, checks codes and issues tokens. There are no passwords.
- [OpenIddict](https://documentation.openiddict.com/) signs, renews and revokes the tokens. The gateway
  exchanges a code for tokens with a custom grant.
- An account is created only after a correct code. Sign-up gives the `customer` role only.
- Known and unknown email addresses get the same answer. Only the email itself differs.
- Notification sends the emails, told by a command over RabbitMQ. Locally they end up in Mailpit.
- The gateway stays a BFF as in ADR-002: the browser holds only an HTTP-only session cookie.
- The gateway renews the tokens of one session one at a time.

## Alternatives

- **Keycloak behind the dialog**: fewer changes, but its
  [JWT authorization grant](https://www.keycloak.org/securing-apps/jwt-authorization-grant) gives no
  refresh token and needs every user linked to an identity provider.
- **A Keycloak plugin**: written in Java, and the browser would still leave the page.
- **Writing the token handling ourselves**: teaches more, but mistakes there are serious.

## Consequences

- Login security is now our responsibility, so these parts need a security review.
- Whoever can read someone's email can log in as them, admins included.
- Nobody can sign up or log in while RabbitMQ or Notification is down. Existing sessions keep working.
- Roles are no longer given in Keycloak's console, so Identity needs its own way to give them.
- Accounts in a local Keycloak are not moved.

## Tried out

OpenIddict 7.10.1 on .NET 10 was tested on 2026-12-28 in a throwaway program:

- The custom grant gives access, ID and refresh tokens, and the services' existing token check accepts them.
- Wrong codes, disabled accounts and revoked tokens are refused with `invalid_grant`.
- When several requests renew the same token at the same moment, some are refused, even within the
  library's grace period, and a retry does not reliably help. The gateway treats a refusal as the end of
  the session, which is why it must renew one at a time. With that, 40 sessions with 8 parallel requests
  each all kept working.
