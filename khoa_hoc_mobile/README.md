# Khoa Hoc Mobile

Flutter application for the WebKhoaHoc online learning platform.

## Run on the Android emulator

1. Start the WebKhoaHoc backend and confirm its database settings are configured. SMTP settings are used by password recovery.
2. In Google Cloud Console, configure OAuth consent and create:
   - A **Web application** OAuth client. Its client ID is the backend audience.
   - An **Android** OAuth client using the application ID `com.spacexvn.khoa_hoc_mobile` and the debug SHA-1 reported by `signingReport`:

   ```powershell
   Set-Location .\khoa_hoc_mobile\android
   .\gradlew signingReport
   ```

   Save the Web application client ID in backend User Secrets:

   ```powershell
   $project = '.\WebKhoaHoc\WebKhoaHoc.csproj'
   dotnet user-secrets set "MobileAuth:GoogleClientId" "YOUR_WEB_CLIENT_ID" --project $project
   ```

3. Configure a signing secret for mobile access tokens in backend User Secrets:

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
4. Start a public HTTPS tunnel to the backend, for example:

   ```powershell
   cloudflared tunnel --url https://localhost:7058 --no-tls-verify
   ```

5. Copy the `https://...trycloudflare.com` URL printed by cloudflared.
6. In Android Studio, open **Run > Edit Configurations**, choose the Flutter run configuration, and add these to **Additional run args**:

   ```text
   --dart-define=API_BASE_URL=https://your-active-tunnel.trycloudflare.com
   --dart-define=GOOGLE_SERVER_CLIENT_ID=YOUR_WEB_CLIENT_ID
   ```

7. Apply the configuration and run the app again. A new tunnel URL must be supplied whenever cloudflared creates a different URL.
8. Register with a name, email, phone number and password, accept the terms, then tap **Tạo tài khoản**. You can sign in as soon as registration succeeds; email confirmation is not required.
9. Sign in with email/password or tap **Tiếp tục với Google**. Google login verifies the ID token on the backend, creates a Student account if needed, and returns the same 8-hour mobile bearer token.

The mobile app uses `POST /api/mobile/auth/register`, `POST /api/mobile/auth/login`, `POST /api/mobile/auth/google`, `POST /api/mobile/auth/forgot-password`, and `POST /api/mobile/auth/reset-password`. Password-reset codes expire after 10 minutes and are limited to five attempts. The app keeps the token in memory for the current session; persistent login will be added with protected mobile features.

Course discovery uses the public `GET /api/mobile/courses` endpoint for search, category, level, price filters, and pagination. `GET /api/mobile/courses/{id}` returns the course description and chapter/lesson outline. The backend includes sample requests in `WebKhoaHoc/MobileCourses.http`.

The lesson player supports timeline seeking, 10-second skip controls, playback speed, volume, landscape full-screen playback, and retry after playback errors. Full-screen playback reuses the active player session; rapid seek requests are serialized and resume playback afterward.

The signed-in **Cá nhân** tab calls `GET /api/mobile/profile` with the mobile bearer token to show account details, role, completed lessons, owned courses, and learning level. Order history uses the authenticated mobile orders API.

The profile menu also provides **Báo lỗi / Góp ý** and **Chat với CSKH**. Reports are saved for admin review; chat messages are delivered to the staff inbox in **Admin > Chăm sóc khách hàng** and the app polls for staff replies. AI auto-replies are not enabled for mobile support. Sample API requests are in `WebKhoaHoc/MobileSupport.http`.

Course checkout uses PayOS for paid courses: the mobile app creates a `ChoThanhToan` order through `POST /api/mobile/orders/payos`, opens the PayOS checkout URL, and polls the order until the PayOS webhook verifies payment and grants course access. Free courses are registered immediately without admin approval. The first lesson marked for free trial is available from the course detail page without buying the course; other lessons remain locked until enrollment. Configuration requires `PayOS:ClientId`, `PayOS:ApiKey`, `PayOS:ChecksumKey`, and a public HTTPS `PayOS:BaseUrl`. The PayOS webhook is handled by the existing web payment flow and must be confirmed in the PayOS console. Sample order requests are in `WebKhoaHoc/MobileOrders.http`; profile requests are in `WebKhoaHoc/MobileProfile.http`.

## Project layout

- `lib/core`: app configuration and shared theme.
- `lib/features/auth/data`: authentication API client and request/response models.
- `lib/features/auth/presentation`: login and registration UI.
- `lib/features/home/presentation`: first home screen after successful login.
- `lib/features/courses/data`: catalog/detail models and course API client.
- `lib/features/courses/presentation/pages`: course discovery and detail screens.
- `lib/features/courses/presentation/widgets`: reusable course cards and UI.
- `lib/features/orders/data`: temporary-order models and authenticated order API client.
- `lib/features/orders/presentation/pages`: test checkout and order-history screens.
- `lib/features/profile/data`: current-user profile model and authenticated API client.
- `lib/features/profile/presentation/pages`: account, learning-progress, and profile-detail screens.
- `lib/features/support/data`: authenticated bug-report and customer-support API client.
- `lib/features/support/presentation/pages`: bug-report form and customer-support chat.

The API host is configured with the `API_BASE_URL` compile-time define; use HTTPS.
