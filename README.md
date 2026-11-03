# E-Commerce Store

An ASP.NET Core MVC e-commerce application with product browsing, shopping cart, checkout, customer accounts, Firebase Authentication, Firestore security logging, and SQL Server order management.

## Technology

- ASP.NET Core MVC and .NET 9
- Entity Framework Core 9
- SQL Server
- Firebase Authentication
- Google Cloud Firestore
- Bootstrap and jQuery

## Features

- Product catalog, search, categories, and product details
- Shopping cart and checkout flow
- Customer registration, login, logout, and profile
- Firebase email/password authentication
- Firebase password-reset email requests
- Authentication throttling: four attempts per account and IP within one minute
- Temporary suspicious-IP blocking
- Firestore authentication security-event logging
- reCAPTCHA v3 support for production environments
- Admin product management and order dashboard
- Customer order history and order confirmation emails

## Requirements

- .NET SDK 9 or later
- SQL Server or SQL Server Express
- A Firebase project
- A Firebase Admin service-account JSON file for server-side Firestore access

## Local setup

1. Clone the repository and open the project folder.

2. Restore packages:

   ```powershell
   dotnet restore
   ```

3. Configure the SQL Server connection in `appsettings.json` or user-secrets.

4. Place the Firebase Admin JSON file in a secure local location. Do not commit it. Configure its path in `appsettings.Development.json` or user-secrets:

   ```powershell
   dotnet user-secrets set "Firebase:ServiceAccountPath" "path-to-firebase-admin-key.json"
   ```

5. Configure the Firebase Web API key:

   ```powershell
   dotnet user-secrets set "Firebase:WebApiKey" "your-firebase-web-api-key"
   ```

6. Apply database migrations:

   ```powershell
   dotnet ef database update
   ```

7. Run the application:

   ```powershell
   dotnet run
   ```

   Open `http://localhost:5272` in a browser.

## Firebase setup

In Firebase Console:

1. Create or select the project.
2. Enable Authentication → Sign-in method → Email/Password.
3. Configure the Authentication password-reset email template.
4. Create a Firestore database.
5. Generate a service-account key for server-side Firestore access.

The Firebase Admin JSON file and all private keys must remain outside Git. The Firebase Web API key is configured separately because it is used by Firebase Authentication REST endpoints.

## CAPTCHA

The application supports reCAPTCHA v3. Configure these values for a deployed environment:

```powershell
dotnet user-secrets set "Firebase:RecaptchaSiteKey" "your-recaptcha-v3-site-key"
dotnet user-secrets set "Firebase:RecaptchaSecretKey" "your-recaptcha-v3-secret-key"
```

Set `Firebase:RequireCaptcha` to `true` in production. Local Development disables CAPTCHA by default because Google reCAPTCHA keys commonly reject local hosts. Add the deployed hostname to the reCAPTCHA key configuration.

## Orders and administration

Customer orders are stored in SQL Server. The order dashboard is available at:

```text
/Product/Orders
```

It displays customer contact and shipping information, ordered products, quantities, totals, and payment information. The current application records orders and sends confirmation emails; courier shipping, tracking numbers, and shipping-label creation are not integrated yet.

## Database migrations

Create a migration after changing an EF model:

```powershell
dotnet ef migrations add MigrationName
dotnet ef database update
```

The `FirebaseUid` migration links the local order/profile record to the Firebase Authentication user.

## Security notes

- Never commit Firebase service-account JSON files, SMTP passwords, API secrets, or user-secrets files.
- Use ASP.NET Core user-secrets locally and environment variables in production.
- Rotate any credential that has previously been exposed.
- Use HTTPS in production.
- Add proper admin authorization before exposing product and order management publicly.
- The rate limiter is currently in-memory and should be backed by a shared store such as Redis for multi-instance production hosting.

## License

See [LICENSE](LICENSE).
