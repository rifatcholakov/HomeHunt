# 🏠 HomeHunt

> A real estate web application for searching, browsing and managing properties for sale and for rent.

**Live demo: [https://homehunt.runasp.net](https://homehunt.runasp.net)** (log in with the accounts listed under [Test accounts](#test-accounts))

![.NET Version](https://img.shields.io/badge/.NET-8.0-purple)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core_MVC-8.0-blue)
![EF Core](https://img.shields.io/badge/EF_Core-8.0-green)

---

## 📋 Table of Contents

- [About the Project](#-about-the-project)
- [Technologies Used](#-technologies-used)
- [Prerequisites](#-prerequisites)
- [Getting Started](#-getting-started)
  - [Option A: Command Line](#-option-a-command-line)
  - [Option B: Visual Studio](#-option-b-visual-studio)
- [Configuration](#-configuration)
  - [Cloudinary (image upload)](#cloudinary-image-upload)
  - [AutoMapper license key](#automapper-license-key)
  - [Test accounts](#test-accounts)
- [Project Structure](#-project-structure)
- [Features](#-features)
- [Roles and Permissions](#-roles-and-permissions)
- [Security](#-security)
- [Database Setup](#-database-setup)
- [Running the Tests](#-running-the-tests)
- [Credits](#-credits)
- [License](#-license)
- [Contact](#-contact)

---

## 📖 About the Project

HomeHunt helps visitors find a home and lets agents keep their listings up to date. Visitors can search properties by city, type, price, bedrooms and area, open a property to see its photos and details, and contact the agent who lists it. People can register, save properties as favorites, and become agents to publish their own listings. Administrators manage the locations, the agents and the users.

The project is built with ASP.NET Core MVC and Entity Framework Core. It is split into layers: controllers talk to services through contracts, services talk to repositories through contracts, and only the repositories touch the database.

---

## 🧰 Technologies Used

| Technology                 | Version | Purpose                                         |
|----------------------------|---------|-------------------------------------------------|
| .NET / C#                  | 8.0     | Platform and language                           |
| ASP.NET Core MVC           | 8.0     | Web framework                                   |
| Entity Framework Core      | 8.0     | ORM / database access (Code First)              |
| SQL Server                 | -       | Database                                        |
| ASP.NET Core Identity      | 8.0     | Accounts, roles, login and lockout              |
| AutoMapper                 | 15.1.4  | Mapping between entities, DTOs and view models  |
| Cloudinary                 | -       | Storage for uploaded property images            |
| Razor Views                | -       | Server-side HTML rendering                      |
| Bootstrap                  | 5       | Styling and responsive layout                   |
| jQuery + jQuery Validation | -       | Client-side form validation                     |
| SortableJS                 | -       | Drag and drop ordering of property images       |
| GLightbox                  | -       | Image gallery on the property page              |
| xUnit + Moq                | -       | Tests                                           |

---

## ✅ Prerequisites

Install these before you start:

| Tool | Why you need it | Download |
|------|-----------------|----------|
| .NET SDK 8.0 or newer | Build and run the app | [dotnet.microsoft.com/download](https://dotnet.microsoft.com/download) |
| SQL Server (Express, Developer, or LocalDB) | The database | [microsoft.com/sql-server](https://www.microsoft.com/en-us/sql-server) |
| Git | Clone the repository | [git-scm.com](https://git-scm.com/) |
| Visual Studio 2022 *or* VS Code | Editor (optional if you use the command line) | [visualstudio.microsoft.com](https://visualstudio.microsoft.com/) |
| Your own Cloudinary account | Optional. A shared test account is already set up in `appsettings.json` | [cloudinary.com](https://cloudinary.com/) |

**Check that everything is installed.** Open a terminal and run:

```bash
dotnet --version
git --version
```

You should see a version number for each (the .NET version should start with `8` or higher).

---

## 🚀 Getting Started

Pick **one** of the two ways below: [Option A: Command Line](#-option-a-command-line) or [Option B: Visual Studio](#-option-b-visual-studio). Each step says what you should see, so you know it worked before moving on.

Image upload works right away, because `appsettings.json` already contains a shared Cloudinary **test account**. See [Cloudinary (image upload)](#cloudinary-image-upload) if you want to use your own account instead.

---

## 🔵 Option A: Command Line

**Step 1. Get the code**

```bash
git clone https://github.com/rifatcholakov/HomeHunt.git
cd HomeHunt
```

✔ You should now be in a folder that contains `HomeHunt.sln`.

**Step 2. Install the EF Core tool** (once per computer)

```bash
dotnet tool install --global dotnet-ef --version 8.*
```

✔ Check it with `dotnet ef --version`. If the tool is already installed, you can skip this step.

**Step 3. Check the connection string**

The connection uses Windows authentication, so you only need to make sure the server name matches your SQL Server.

Open `HomeHunt.Web/appsettings.json` and look at `DefaultConnection`. The default points to a local SQL Server:

```
Server=.;Database=HomeHunt;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;
```

- Using the normal local SQL Server or SQL Express? Leave it as it is.
- Using LocalDB (comes with Visual Studio)? Change `Server=.` to `Server=(localdb)\MSSQLLocalDB`.

**Step 4. Create the database**

```bash
dotnet ef database update --project HomeHunt.Data --startup-project HomeHunt.Web
```

✔ The last line says `Done.` A database named **HomeHunt** now exists, with the tables and the 9 sample locations.

**Step 5. Run the application**

```bash
dotnet run --project HomeHunt.Web --launch-profile https
```

✔ The terminal prints `Now listening on: https://localhost:7231`. Open that address in your browser. You should see the HomeHunt home page with the properties.

The first start also creates the roles, the demo accounts, the 7 demo agents and their 12 properties. Nine of the properties come with 2 to 8 photos; the other three have none, so you can see how the site looks without images. This happens once; the next starts skip it.

To stop the app, press `Ctrl + C` in the terminal.

---

## 🟣 Option B: Visual Studio

**Step 1. Get the code**

```bash
git clone https://github.com/rifatcholakov/HomeHunt.git
```

✔ A folder called `HomeHunt` is created. It contains `HomeHunt.sln`.

**Step 2. Open the solution**

Open `HomeHunt.sln` in Visual Studio.

**Step 3. Set the startup project**

In **Solution Explorer**, right-click `HomeHunt.Web` and choose **Set as Startup Project**.

**Step 4. Create the database**

Open **Tools → NuGet Package Manager → Package Manager Console**. Set **Default project** (the dropdown at the top of the console) to `HomeHunt.Data`. Then run:

```
Update-Database
```

✔ The console ends without errors and the `HomeHunt` database is created.

**Step 5. Run the application**

Press **F5** (or the green **https** button) in the top menu bar of Visual Studio. The browser opens the home page.

---

## 🔧 Configuration

Settings live in `HomeHunt.Web/appsettings.json`. Secrets (anything that must not be committed) are kept in [user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), which are stored outside the project folder on your own computer.

| What | Where | Needed? |
|------|-------|---------|
| Connection string | `appsettings.json` | Already set. Change it only if your SQL Server has a different name. |
| Cloudinary values | `appsettings.json` | Already set to a shared test account. Use user secrets only if you want your own account. |
| AutoMapper license key | User secrets | Optional |
| Demo account passwords | `appsettings.json` | Already set (demo data for local use) |

### Cloudinary (image upload)

Property images are uploaded to Cloudinary. `appsettings.json` already holds the details of a shared **test account**, so image upload works without any setup:

| Setting | Value |
|---------|-------|
| Cloud name | `vmjpjsry` |
| API key name | SoftUni |
| API key | `625554719766466` |
| API secret | `9cDIzns5WIANvgsxr1eDq994WN0` |

> ⚠️ This is a public test account that anyone can use. Do not upload private photos to it, and do not use it for real data. Other people can see and delete what is in it.

**To use your own account instead**, user secrets override the values in `appsettings.json`:

1. Create a free account at [cloudinary.com](https://cloudinary.com/).
2. On the dashboard, copy the **cloud name**, the **API key** and the **API secret**.
3. Store them in user secrets. Run these from the folder that contains `HomeHunt.sln`:

```bash
dotnet user-secrets set "Cloudinary:CloudName" "your-cloud-name" --project HomeHunt.Web
dotnet user-secrets set "Cloudinary:ApiKey" "your-api-key" --project HomeHunt.Web
dotnet user-secrets set "Cloudinary:ApiSecret" "your-api-secret" --project HomeHunt.Web
```

In Visual Studio you can do the same: right-click `HomeHunt.Web`, choose **Manage User Secrets**, and paste:

```json
{
  "Cloudinary": {
    "CloudName": "your-cloud-name",
    "ApiKey": "your-api-key",
    "ApiSecret": "your-api-secret"
  }
}
```

✔ Restart the app. New uploads now go to your own account.

Images must be JPG, PNG, WebP or GIF, up to 3 MB each and up to 8 per property.

### AutoMapper license key

AutoMapper 15 writes one license warning to the console on start. The app works normally without a key. If you have one, add it the same way:

```bash
dotnet user-secrets set "AutoMapper:LicenseKey" "your-license-key" --project HomeHunt.Web
```

### Test accounts

The first time the app starts, it creates three roles (`Administrator`, `Agent` and `User`), an administrator, a demo user and seven demo agents with their sample properties. Every account can log in:

| Role | Email | Password |
|------|-------|----------|
| Administrator | admin@homehunt.com | Admin123! |
| User | user@homehunt.com | User123! |
| Agent | ivan.petrov@homehunt.com | Agent123! |

Sign in at `/Identity/Account/Login`. These are demo credentials for local testing only. All seven demo agents share the password `Agent123!`. Their emails are `firstname.lastname@homehunt.com`, for example `maria.georgieva@homehunt.com` (the full list is in `HomeHunt.Data/SeedData.cs`). The passwords come from the `AdminAccount`, `DemoUser` and `DemoAgents` sections of `appsettings.json`, so you can change them there before the first run.

> ⚠️ **Never commit secrets** (your own API keys, real passwords, database connection strings) to source control. Put them in user secrets, in environment variables such as `ConnectionStrings__DefaultConnection`, or in `appsettings.Production.json`, which git ignores. The only exception is the shared Cloudinary test account above, which is public on purpose.

---

## 📁 Project Structure

The solution is split into eight projects:

```
HomeHunt.sln
│
├── HomeHunt.Common/                        # Shared code with no dependencies
│   ├── Enums/                              #   PropertyType, ListingType, PropertyStatus
│   ├── Helpers.cs                          #   Text normalization helpers
│   ├── Roles.cs, Messages.cs               #   Role names and user-facing messages
│   └── ValidationConstants.cs
│
├── HomeHunt.Data/                          # Data access
│   ├── Models/                             #   Entities: Property, PropertyImage, Location, Agent, FavoriteProperty
│   ├── Migrations/                         #   EF Core migrations
│   ├── ApplicationDbContext.cs
│   ├── IdentitySeeder.cs                   #   Roles, demo accounts, agents and properties
│   └── SeedData.cs                         #   The sample data
│
├── HomeHunt.Data.Repositories.Contracts/   # Repository interfaces (IPropertyRepository, IUnitOfWork, ...)
│
├── HomeHunt.Data.Repositories/             # Repository implementations (the only layer that runs queries)
│
├── HomeHunt.Service.Data/                  # Service interfaces and the Request/Response models
│   ├── Properties/                         #   IPropertyService + Request/ and Response/ models
│   ├── Locations/, Agents/, Users/         #   The same for each area
│   └── Favorites/, Dashboard/, Images/
│
├── HomeHunt.Services/                      # Business logic (implements the service interfaces)
│   └── Mapping/                            #   AutoMapper profiles: entity <-> response/request models
│
├── HomeHunt.Web/                           # ASP.NET Core MVC application
│   ├── Controllers/                        #   Properties, Locations, Agents, Favorites, Home, Error
│   ├── Areas/Admin/                        #   Dashboard and Users (administrators only)
│   ├── Areas/Identity/Pages/               #   Login, register, manage account
│   ├── Mapping/                            #   AutoMapper profiles: response/request models <-> view models
│   ├── Authorization/, Security/           #   Policies, owner check, security headers
│   ├── ViewModels/, Views/                 #   Forms and Razor views
│   ├── wwwroot/                            #   CSS, JS and libraries
│   ├── appsettings.json                    #   App configuration
│   └── Program.cs                          #   App entry point and service registration
│
└── HomeHunt.Tests/                         # xUnit tests
```

**How the projects depend on each other**

```
Web                  ->  Services, Service.Data, Data.Repositories, Data.Repositories.Contracts, Data, Common
Services             ->  Service.Data, Data.Repositories.Contracts, Data, Common
Data.Repositories    ->  Data.Repositories.Contracts, Data
Data.Repositories.Contracts  ->  Data, Common
Service.Data         ->  Common
Data                 ->  Common
```

`Services` only knows the repository **interfaces**. `Web` is the one project that also references `Data.Repositories`, so it can register the implementations at startup.

Controllers send **request** models to a service and get **response** models back, then map them to view models. Services never use EF Core directly: they ask a repository, and `IUnitOfWork` saves the changes. The service and repository interfaces live in their own projects (`HomeHunt.Service.Data` and `HomeHunt.Data.Repositories.Contracts`), so the code that uses them does not depend on the implementations.

---

## ✨ Features

- [x] Browse all properties as cards, newest first
- [x] Search and filter by city, property type, listing type (sale or rent), price range, bedrooms and area
- [x] Sort by newest, price (low to high or high to low) and largest area
- [x] Property details with photo gallery, price per square meter, location and agent contact links
- [x] Image upload to Cloudinary: up to 8 images per property, drag and drop to reorder, the first image is the cover
- [x] Register as a user or as an agent, log in, log out, and manage your account
- [x] Upgrade a user account to an agent
- [x] Favorites: save properties with a heart button and see them on one page
- [x] Create, edit and delete properties (agents only for their own, administrators for all)
- [x] Administrators manage locations, agents and users (change a user's role, delete a user)
- [x] Admin dashboard with property counts by status
- [x] Home page with statistics, browse by city and recently added properties
- [x] Validation on the server and in the browser, including unique agent email and phone and unique locations
- [x] Custom 404 and 500 pages
- [x] Responsive layout with Bootstrap
- [ ] Email features (confirm email, forgot password). These pages exist but are hidden, because the project has no email service yet.

> 💡 **Tip:** The filters are part of the URL, so a search such as `/Properties?City=Sofia&ListingType=Rent` can be bookmarked and shared.

> ⚠️ **Deleting a location or an agent also deletes every property that belongs to it.** The confirmation page shows how many properties will be removed.

---

## 👥 Roles and Permissions

Every account has exactly one role.

| Action | Visitor | User | Agent | Administrator |
|--------|:-------:|:----:|:-----:|:-------------:|
| Browse and search properties | ✔ | ✔ | ✔ | ✔ |
| Save favorites | | ✔ | ✔ | ✔ |
| Upgrade to agent | | ✔ | | |
| Add a property | | | ✔ | ✔ |
| Edit or delete a property | | | own only | all |
| Manage locations and agents | | | | ✔ |
| Admin dashboard and users | | | | ✔ |

---

## 🔒 Security

- **Roles and policies.** Access is checked with authorization policies, not only by hiding links. Editing or deleting a property also checks that the signed-in agent owns it.
- **Anti-forgery tokens** are required on every POST, PUT and DELETE request.
- **Secure cookies.** Cookies are HTTPS-only outside Development, and HSTS is on in Production.
- **Account lockout.** An account is locked for 15 minutes after 5 failed logins.
- **No account enumeration.** The forgot-password and resend-confirmation pages give the same answer for an email that exists and one that does not.
- **Security headers.** Every response sends a Content-Security-Policy, `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` and `Permissions-Policy`.
- **Image checks.** Uploads are checked for the file extension, the size and the real file signature (not only the name), so a renamed file is rejected.
- **Open-redirect protection.** Return URLs are only followed when they point to this site.
- **Role changes** are done in a transaction, so a user is never left with no role.
- **Secrets** are kept in user secrets or in `appsettings.Production.json`, which git ignores, not in the repository. The only keys in the repository belong to the shared Cloudinary test account.

---

## 💾 Database Setup

The project uses **Entity Framework Core** with a Code First approach. The `DbContext` and the migrations are in `HomeHunt.Data`, so every EF command needs both projects:

- `--project HomeHunt.Data` is where the migrations live.
- `--startup-project HomeHunt.Web` is where the connection string is read from.

Create or update the database:

```bash
dotnet ef database update --project HomeHunt.Data --startup-project HomeHunt.Web
```

The locations are inserted by a migration. The roles, demo accounts, agents and properties are added by the seeder in `HomeHunt.Data/IdentitySeeder.cs` the first time the app starts.

After you change the entities, add a new migration and apply it:

```bash
dotnet ef migrations add MigrationName --project HomeHunt.Data --startup-project HomeHunt.Web
dotnet ef database update --project HomeHunt.Data --startup-project HomeHunt.Web
```

In Visual Studio's Package Manager Console, set the default project to `HomeHunt.Data`, then use `Add-Migration MigrationName` and `Update-Database`.

The seeder only adds the sample data when it is missing, so if you pulled an update to the sample data, an existing database keeps the old data. To get the new data, start again from an empty database. To do that, run `dotnet ef database drop --project HomeHunt.Data --startup-project HomeHunt.Web` and then the update command above.

---

## 🧪 Running the Tests

The tests are in `HomeHunt.Tests`. They need no SQL Server and no internet: the database is in memory and Cloudinary is not called.

Run all the tests:

```bash
dotnet test HomeHunt.Tests
```

Run them and measure the coverage:

```bash
dotnet test HomeHunt.Tests --settings HomeHunt.Tests/coverage.runsettings --collect:"XPlat Code Coverage"
```

The coverage file is written to `HomeHunt.Tests/TestResults/<id>/coverage.cobertura.xml`. The line coverage of the whole solution is about **82%**. The settings file leaves out only the EF migrations and the code Razor generates from `.cshtml` files.

To see the coverage as a report you can open in the browser:

```bash
dotnet tool install --global dotnet-reportgenerator-globaltool
reportgenerator -reports:"HomeHunt.Tests/TestResults/*/coverage.cobertura.xml" -targetdir:"coverage-report" -reporttypes:Html
```

Then open `coverage-report/index.html`. In Visual Studio Enterprise you can also use **Test → Analyze Code Coverage for All Tests**.

---

## 🙏 Credits

- [AutoMapper](https://automapper.io/) for object mapping
- [Cloudinary](https://cloudinary.com/) for image storage
- [SortableJS](https://sortablejs.github.io/Sortable/) for drag and drop ordering of images
- [GLightbox](https://github.com/biati-digital/glightbox) for the image gallery
- [Bootstrap](https://getbootstrap.com/), [jQuery](https://jquery.com/) and jQuery Validation for the layout and form validation

---

## 📄 License

This project is licensed under the [MIT License](LICENSE).

The libraries it uses keep their own licenses. In particular, AutoMapper 15 is not MIT. It has its own license terms, and a free community license is available (see [AutoMapper license key](#automapper-license-key)).

---

## 📬 Contact

**Rifat Cholakov** – [@rifatcholakov](https://github.com/rifatcholakov)

Project Link: [https://github.com/rifatcholakov/HomeHunt](https://github.com/rifatcholakov/HomeHunt)
