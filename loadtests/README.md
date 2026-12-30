# EduHub load test

This k6 scenario sends read-only requests to `/health`, `/api/study-years`, and `/api/study-years/1`. It ramps the offered request rate and checks that responses stay below 500 ms at p95 with fewer than 1% failed requests.

Run the API with its HTTPS launch profile, then run from the repository root:

```powershell
& 'C:\Program Files\k6\k6.exe' run loadtests/eduhub.js
```

To change the final offered rate:

```powershell
$env:MAX_RATE = '1000'
& 'C:\Program Files\k6\k6.exe' run loadtests/eduhub.js
Remove-Item Env:MAX_RATE
```

Set `BASE_URL` if the API uses another address. The default is `https://localhost:7207` and TLS verification is disabled for the local development certificate.

## Local run recorded on 2026-12-30

- Reached the configured peak target of 500 iterations per second for the final 15-second stage.
- Completed 13,200 requests across the full 75-second ramp, averaging about 176 requests per second.
- Failed requests: 0 of 13,200.
- p95 response time: 2.08 ms; maximum: 17.66 ms.
- The tested API and SQL Server were running locally. These results describe this development machine, its current data volume, and these read endpoints. They are not a production capacity guarantee; authentication-heavy, write, payment, media, and real multi-host scenarios need separate tests.
