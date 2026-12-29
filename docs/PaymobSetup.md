# Paymob configuration (development and deployment)

The application creates coupon checkout intentions through Paymob and accepts fulfillment only from an HMAC-verified processed callback. Configure these values outside source control before enabling the coupon checkout page.

## ASP.NET User Secrets

Run from the repository root, replacing placeholders with values from the Paymob merchant dashboard:

```powershell
dotnet user-secrets set "Paymob:SecretKey" "<secret-key>" --project Backend/EduHub.Presentation/EduHub.Presentation.csproj
dotnet user-secrets set "Paymob:PublicKey" "<public-key>" --project Backend/EduHub.Presentation/EduHub.Presentation.csproj
dotnet user-secrets set "Paymob:HmacSecret" "<hmac-secret>" --project Backend/EduHub.Presentation/EduHub.Presentation.csproj
dotnet user-secrets set "Paymob:PaymentMethodIds:0" "<integration-id>" --project Backend/EduHub.Presentation/EduHub.Presentation.csproj
dotnet user-secrets set "Paymob:PlatformMerchantId" "<platform-connected-mid>" --project Backend/EduHub.Presentation/EduHub.Presentation.csproj
dotnet user-secrets set "Paymob:NotificationUrl" "https://<public-api-host>/api/payments/paymob/webhook" --project Backend/EduHub.Presentation/EduHub.Presentation.csproj
dotnet user-secrets set "Paymob:ReturnUrl" "http://localhost:5173/teacher/offline-coupons" --project Backend/EduHub.Presentation/EduHub.Presentation.csproj
dotnet user-secrets set "Paymob:CourseReturnUrl" "http://localhost:5173/student/enrollments" --project Backend/EduHub.Presentation/EduHub.Presentation.csproj
dotnet user-secrets set "Paymob:UsageReturnUrl" "http://localhost:5173/teacher/usage-fees" --project Backend/EduHub.Presentation/EduHub.Presentation.csproj
```

Add more payment methods with `Paymob:PaymentMethodIds:1`, `:2`, and so on. The exact integration IDs depend on the merchant's enabled Paymob methods.

## Coupon-code encryption key

Set `EDUHUB_COUPON_ENCRYPTION_KEY` in the backend process environment to a base64-encoded random 32-byte key. In PowerShell, generate a value locally with:

```powershell
[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
```

Keep the same key across restarts and deployments that share the database. Losing or changing it prevents decrypting unused coupon codes for printing. Do not commit the value or paste it into chat.

## Paymob account requirements

- The API credentials and HMAC secret must belong to the Paymob account receiving coupon payments.
- The notification URL must be reachable by Paymob over HTTPS.
- Payment callbacks are validated using the transaction fields and HMAC order documented by Paymob before the coupon batch is confirmed.
- Online course payments send fixed split amounts for the platform and teacher. Paymob must enable Split Amount for the account, and PlatformAdmin must save each teacher's connected merchant ID using `/api/admin/teacher-spaces/{teacherSpaceId}/payment-account`.
- The configured platform merchant ID and each teacher merchant ID must be valid connected Paymob accounts. Coupon payment setup alone does not enable split settlement.
