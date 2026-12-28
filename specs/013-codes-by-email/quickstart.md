# Quickstart: Codes by Email

```powershell
./scripts/setup-sign-in.ps1    # adds the new secret, and changes none that exists
docker compose --project-directory infra/docker up -d --build --wait
```

Open the test inbox at `http://localhost:8025`. Identity listens on `http://localhost:5007`.

## 1 Sign up (story 1)

```powershell
$body = @{ name = 'Asha Rao'; email = 'new@example.com'; acceptedTerms = $true } | ConvertTo-Json
$attempt = Invoke-RestMethod http://localhost:5007/api/v1/sign-ups -Method Post -ContentType application/json -Body $body
$attempt
```

Expected: an attempt id, 600 and 60. The inbox has an email with 6 digits, and it does not contain the name.

## 2 Log in (story 2)

```powershell
foreach ($email in 'customer@methi.local', 'nobody@example.com') {
  Invoke-RestMethod http://localhost:5007/api/v1/sign-ins -Method Post -ContentType application/json -Body (@{ email = $email } | ConvertTo-Json)
}
```

Expected: two answers that differ only in the id. The first address gets a code. The second gets an email that says there is no account.

## 3 A new code and the limits (story 3)

```powershell
Invoke-WebRequest "http://localhost:5007/api/v1/email-codes/$($attempt.attemptId)/resend" -Method Post -SkipHttpErrorCheck |
  Select-Object StatusCode, @{ n = 'RetryAfter'; e = { $_.Headers['Retry-After'] } }
```

Expected: 429 with the seconds to wait within a minute of step 1, and 202 with a second email after that.

## 4 Nothing private in the logs

```powershell
docker compose --project-directory infra/docker logs methi-identity methi-notification | Select-String 'example.com', 'Asha', 'methi.local'
```

Expected: nothing. Search for a code from the inbox as well.

## 5 Nothing else changed

Sign in at `https://localhost:5001` as before.

## Results on 2026-12-28

- All five steps gave the expected result. All 652 backend tests and the 7 browser tests for signing in pass
- SC-001: 30 of 30 emails arrived within 5 seconds, half of them within 0.27 seconds, the slowest after 0.44
- Answers for addresses with and without an account took about as long: medians of 24 and 28 ms, 8 requests each
- In your own scripts on Windows, use `127.0.0.1`. `localhost` can add 2 seconds to each request, because IPv6 is tried first
