# Quickstart: Accounts and Tokens

```powershell
./scripts/setup-sign-in.ps1    # adds the two keys, and changes nothing that exists
docker compose --project-directory infra/docker up -d --build --wait
```

The gateway does not do this yet, so these steps play its part. They need its secret, and do not print it.

```powershell
$secret = ((Get-Content infra/docker/.env) -match '^GATEWAY_CLIENT_SECRET=')[0].Split('=', 2)[1]
$id = 'http://127.0.0.1:5007'
function Get-Token($fields) {
  $body = $fields + @{ client_id = 'methi-gateway'; client_secret = $secret }
  Invoke-RestMethod "$id/connect/token" -Method Post -Body $body -SkipHttpErrorCheck
}
function Start-LogIn($email) {
  (Invoke-RestMethod "$id/api/v1/sign-ins" -Method Post -ContentType application/json -Body (@{ email = $email } | ConvertTo-Json)).attemptId
}
function Send-Code($attempt, $code) {
  Get-Token @{ grant_type = 'urn:methi:grant:email-code'; scope = 'openid profile email offline_access'; attempt_id = $attempt; email_code = $code }
}
```

## 1 Sign up and log in (stories 1 and 2)

1. Start a sign-up as in [stage 2's quickstart](../013-codes-by-email/quickstart.md), and read the code at `http://localhost:8025`.
2. `Send-Code $attempt.attemptId '000000'`. Expected: `code_wrong`.
3. `$t = Send-Code $attempt.attemptId '<the code>'`. Expected: three tokens, and `expires_in` of about 270.
4. The same again. Expected: `code_ended`.

## 2 Renew and end (story 3)

1. `$n = Get-Token @{ grant_type = 'refresh_token'; refresh_token = $t.refresh_token }`. Expected: new tokens.
2. `Invoke-RestMethod "$id/connect/revoke" -Method Post -Body @{ token = $n.refresh_token; client_id = 'methi-gateway'; client_secret = $secret }`,
   then renew with `$n.refresh_token`. Expected: `invalid_grant`.

## 3 Roles (story 4)

1. Log in as `admin@methi.local` and keep the access token as `$admin`.
2. Find the new customer: `Invoke-RestMethod "$id/api/v1/admin/accounts/search" -Method Post -ContentType application/json -Headers @{ Authorization = "Bearer $admin" } -Body '{"email":"new@example.com"}'`
3. `PUT` and `DELETE` `$id/api/v1/admin/accounts/<id>/roles/driver` with the same header. Expected: the account with and without `driver`.
4. `DELETE` the admin role of the only admin. Expected: 409.

## 4 Nothing private in the logs, nothing else changed

As steps 4 and 5 of [stage 2's quickstart](../013-codes-by-email/quickstart.md). Search for a part of a token as well.
