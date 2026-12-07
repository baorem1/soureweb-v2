# Khoa Hoc Mobile

Flutter application for the WebKhoaHoc online learning platform.

## Run on the Android emulator

1. Start the WebKhoaHoc backend and confirm its database settings are configured. SMTP settings are used by password recovery.
2. Configure a signing secret for mobile access tokens in backend User Secrets:

   ```powershell
   $project = '.\WebKhoaHoc\WebKhoaHoc.csproj'
   $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
   $bytes = New-Object byte[] 32
   $rng.GetBytes($bytes)
   $jwtSecret = [Convert]::ToBase64String($bytes)
   dotnet user-secrets set "MobileAuth:JwtSecret" $jwtSecret --project $project
   $rng.Dispose()
   Remove-Variable bytes, jwtSecret, rng
   ```

   Restart the backend after setting this secret. Do not commit the secret.
3. Start a public HTTPS tunnel to the backend, for example:

   ```powershell
   cloudflared tunnel --url https://localhost:7058 --no-tls-verify
   ```

4. Copy the `https://...trycloudflare.com` URL printed by cloudflared.
5. In Android Studio, open **Run > Edit Configurations**, choose the Flutter run configuration, and add this to **Additional run args**:

   ```text
   --dart-define=API_BASE_URL=https://your-active-tunnel.trycloudflare.com
   ```

6. Apply the configuration and run the app again. A new tunnel URL must be supplied whenever cloudflared creates a different URL.
7. Register with a name, email, phone number and password, accept the terms, then tap **Tạo tài khoản**. You can sign in as soon as registration succeeds; email confirmation is not required.
8. Enter the registered email and password on the login screen. A successful login opens the mobile home screen. For password recovery, enter your email, then the six-digit code sent to your inbox and a new password.

The mobile app uses `POST /api/mobile/auth/register`, `POST /api/mobile/auth/login`, `POST /api/mobile/auth/forgot-password`, and `POST /api/mobile/auth/reset-password`. The backend creates a Student account without email confirmation and returns an 8-hour signed bearer token after login. Password-reset codes expire after 10 minutes and are limited to five attempts. The app keeps the token in memory for the current session; persistent login will be added with protected mobile features.

## Project layout

- `lib/core`: app configuration and shared theme.
- `lib/features/auth/data`: authentication API client and request/response models.
- `lib/features/auth/presentation`: login and registration UI.
- `lib/features/home/presentation`: first home screen after successful login.

The API host is configured with the `API_BASE_URL` compile-time define; use HTTPS.
