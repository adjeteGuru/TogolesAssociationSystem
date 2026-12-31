# Togolese Association System

The Togo Diaspora Solidarite (TDS) System is a web-based platform designed to streamline the management of a charity organization. It provides tools for managing memberships, campaigns, and contributions, with a modern Blazor WebAssembly frontend and a .NET 8 API backend.

---

## Features

### **Core Features**
1. **Membership Management**
   - Add, update, and manage member details.
   - Track membership status and contributions.
   - Handle unpaid memberships with cleanup functionality.
   - Any paid campaign is always visible in the payment history on each member details page, which clearly shows members who genuinely fulfill their obligations and others who don't.

2. **Campaign Management**
   - Create and manage TDS campaigns.
   - Track contributions made by members to specific campaigns.
   - Log and remove unpaid contributions.
   - **Admin-Only Features:**
     - Only admins can create new campaigns.
     - Admins can remove campaigns that have passed their deadlines.
     - Admins can manage members with unpaid contributions for specific campaigns.
   - **Member Features:**
     - Authenticated members can view their details.
     - Members can view open campaigns and freely select the ones they wish to contribute to.

3. **Authentication and Authorization**
   - Secure login system with claims-based authentication.
   - Role-based access control for managing user permissions.

   **Key Features:**
   1. **Login for Existing Users:**
      - Users can log in using their registered email and password.
      - Upon successful login, a JSON Web Token (JWT) is issued to authenticate subsequent API requests.

   2. **Register for First-Time Users:**
      - New users can register by providing their email, password, and other required details.
      - Passwords are securely hashed and stored using ASP.NET Core Identity.

   3. **Reset Password for Existing Users:**
      - Users can request a password reset link via email.
      - The system generates a secure token for resetting the password, ensuring the process is safe and time-limited.

   4. **Claims-Based Authentication:**
      - The system uses claims (e.g., `member_id`, `Email`) to identify users and personalize their experience.
      - Claims are embedded in the JWT token and validated on each API request.

   5. **Role-Based Access Control:**
      - Different roles (e.g., Admin, Member) are assigned to users to control access to specific features.
      - Role-based policies ensure that only authorized users can perform certain actions.

   6. **Secure Token Management:**
      - JWT tokens are securely stored in the browser's local storage or session storage.
      - Tokens are validated on the server to prevent unauthorized access.

4. **Alerts and Notifications**
   - Display alerts for unpaid memberships, errors, and other events.

5. **Responsive and Interactive UI**
   - Built with Blazor WebAssembly for a modern, single-page application experience.

---

## Technology Stack

### **Frontend**
- **Blazor WebAssembly**: Provides a responsive and interactive user interface.
- **HTML/CSS/JavaScript**: For styling and client-side interactivity.

### **Backend**
- **.NET 8 API**: Handles business logic, data processing, and API endpoints.
- **Entity Framework Core**: For database access and management.

### **Database**
- **SQL Server**: Stores member, campaign, and contribution data.

### **Authentication**
- **Claims-Based Authentication**: Uses claims (e.g., `member_id`) to identify users.

---

## Community configuration and event campaigns

Communities require separate frontend, API, database, credentials and hosting.
Set the public frontend `Community` configuration in `wwwroot\appsettings.json`
and configure the API's allowed frontend origins using `Cors__AllowedOrigins__0`
and subsequent indexes. Never place secrets in frontend configuration. See
[FLY_TRIAL.md](FLY_TRIAL.md) for the existing API URL override and trial safeguards.
Each community's privacy notice is a draft and requires review before launch.

Set `FacebookUrl`, `XUrl`, and `InstagramUrl` on the selected community to
configure the footer. For the Togo profile, omit a URL to keep its existing
default or use an empty string to hide it. URLs must use HTTPS and cannot include
credentials. Verify that each URL opens the intended community profile.

Administrators can enable optional event campaigns under Campaign Settings after
the database schema has been updated. Event campaigns have a fixed GBP contribution
and no member claim. Active members who join before the event date are eligible,
including those who join after collection closes; event payments are recorded
manually. Disabling the feature prevents new events but preserves existing history.

The GitHub checkout has a separate
[initial PostgreSQL migration for Fly.io](TogoleseSolidarity.PostgreSqlMigrations/README.md).
It is for a new PostgreSQL database and must not be mixed with the SQL Server
migrations. The Fly API does not yet enable PostgreSQL at runtime.

### Member profile reliability

The member profile retries a failed read once for a network failure, timeout or
HTTP 408, 502, 503 or 504, unless the server sends `Retry-After`. A failed
contribution-history page keeps the last loaded page visible and lets the user
retry the requested page. Leaving a profile cancels its pending read and hides
the previous member's details. Profile updates are not retried automatically.
If an update cannot be confirmed, refresh and check it before trying again.
Preventing duplicate submissions in one page does not prevent conflicts across
separate sessions.

### Next-of-kin lookup during registration

After sign-in, the profile completion form can search by the start of a first
name, surname or full name (at least three characters). Only active members who
have opted in through their own profile appear. Select a match to fill the
contact fields, then enter the relationship separately. If there is no suitable
match, enter the contact manually. Sharing is off by default. Saved details are
a snapshot, not an update to the other member's profile.

Apply the `NextOfKinContactSharing` migration to the SQL Server application
database before deploying to SQL Server. For a new PostgreSQL database, the
initial PostgreSQL migration already includes the sharing column.

## Local browser journey tests

These opt-in tests use Windows SQL Server LocalDB (`MSSQLLocalDB`), the .NET SDK,
the ASP.NET Core HTTPS development certificate, and Playwright's Chromium. They
create a uniquely named `TogoBrowserTest_<guid>` database, apply the SQL Server
migrations, and seed synthetic accounts and campaign data. Do not point the tests
at a real database.

From the repository root in PowerShell:

```powershell
dotnet build .\TogoleseSolidarity.API.Integration.Tests\TogoleseSolidarity.API.Integration.Tests.csproj
.\TogoleseSolidarity.API.Integration.Tests\bin\Debug\net10.0\playwright.ps1 install chromium
dotnet dev-certs https --check
dotnet publish .\TogoleseSolidarity.Web\TogoleseSolidarity.Web.csproj --no-restore -c Debug -o .\TogoleseSolidarity.Web\bin\BrowserTests\publish
$env:TOGO_BROWSER_TESTS = '1'
dotnet test .\TogoleseSolidarity.API.Integration.Tests\TogoleseSolidarity.API.Integration.Tests.csproj --no-restore --filter 'FullyQualifiedName~BrowserJourneysTests'
Remove-Item Env:\TOGO_BROWSER_TESTS
```

Republish after changing the frontend. The tests normally delete their generated
database even if a test fails; inspect any database left by an interrupted process
before deleting it manually.

The browser journeys cover registration, both next-of-kin entry paths, sign-in,
profile updates, access restrictions, and creating and viewing disability,
memorial, and event campaigns. They do not verify campaign closure, payments,
production CORS or certificate trust, or PostgreSQL compatibility.
