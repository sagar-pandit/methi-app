# Research: Codes by Email

Adds to [spec 012's research](../012-email-code-accounts/research.md), R2, R4 to R7 and R13.

## R1 Which email addresses are valid

- **Decision**: The pattern browsers use for email fields, on the trimmed address: ASCII only, at most 254 characters, 64 of them before
  the @. Unlike browsers, it refuses empty parts between dots. Only then is it put in lower case, because that would turn a few
  other characters into ordinary letters.
- **Rationale**: SQL Server's default comparison treats some different characters as equal, such as wide letters. An address that only
  looks like Asha's could then find her account, and her code would go to someone else. ASCII only rules this out. The pattern
  also refuses line breaks, commas and brackets, which could add recipients.
- **Also**: the columns compare byte by byte (`Latin1_General_BIN2`), so the database agrees with the code.

## R2 One request at a time per address

- **Decision**: `sp_getapplock` inside the transaction, on the address. This replaces the serializable transaction of spec
  012's R6.
- **Rationale**: With serializable transactions, 20 requests at once all read the count, and then block each other until SQL Server ends
  most of them as deadlocks. With the lock they wait in line, and all but the first find that an email was just sent.

## R3 Limits

- **Decision**: A refusal gives the seconds until both rules allow an email again: 60 seconds after the last one, and one hour after the
  fifth last one. Refused requests save nothing and do not count.

## R4 What may be logged

- **Decision**: Attempt ids, kinds and outcomes only. The mail server's own error text is not logged, because it can contain the
  address; its status code is.
- **Outbox**: both messages are sensitive, not only the one with the code, as both hold an address. They are cleared once sent.

## R5 Never in the dead letters

- **Decision**: A handler drops a message whose code has expired and reports it done. The library retries for about 17 minutes, longer
  than the 10 minutes a code is valid, so neither message ends up in the dead-letter queue, where it would stay.

## R6 The email

- **Decision**: Plain text. The code is in the body, not in the subject, which phones show on a locked screen. The validity is worked out
  when the email is sent, so a late email does not promise 10 minutes.
- **Links**: none. Emails without links are easier to trust, and the sign-up dialog has no address of its own.

## R7 The hash key

- **Decision**: `Codes:HashKey`, written to `.env` by `setup-sign-in.ps1`. Outside development, the service does not start without it. In
  development, an empty key is replaced by a random one, and codes stop working at a restart.

## R8 Mailpit's ports

- **Decision**: The web page (8025) and SMTP (1025) are open to this machine only, as RabbitMQ's ports are, so that Notification can also be
  started with `dotnet run`. Mailpit has no server set to pass emails on to.
