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
- [Design Decisions](#-design-decisions)
- [Services](#-services)
- [Features](#-features)
- [Roles and Permissions](#-roles-and-permissions)
- [Security](#-security)
- [Validation](#-validation)
- [Seeding](#-seeding)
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

**Step 2. Restore the packages**

```bash
dotnet restore
```

✔ The output ends without errors. A fresh clone has no packages yet, and the next steps fail with an "assets file not found" error if you skip this one. (Visual Studio restores them for you when you open the solution.)

**Step 3. Install the EF Core tool** (once per computer)

```bash
dotnet tool install --global dotnet-ef --version 8.*
```

✔ Check it with `dotnet ef --version`. If the tool is already installed, you can skip this step.

**Step 4. Check the connection string**

The connection uses Windows authentication, so you only need to make sure the server name matches your SQL Server.

Open `HomeHunt.Web/appsettings.json` and look at `DefaultConnection`. The default points to a local SQL Server:

```
Server=.;Database=HomeHunt;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;
```

- Using the normal local SQL Server or SQL Express? Leave it as it is.
- Using LocalDB (comes with Visual Studio)? Change `Server=.` to `Server=(localdb)\MSSQLLocalDB`.

**Step 5. Create the database**

```bash
dotnet ef database update --project HomeHunt.Data --startup-project HomeHunt.Web
```

✔ The last line says `Done.` A database named **HomeHunt** now exists, with the tables and the 9 sample locations.

**Step 6. Run the application**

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

## 🧭 Design Decisions

**Layers that depend on interfaces, not on each other.** The service interfaces and their request and response models live in `HomeHunt.Service.Data`. The repository interfaces live in `HomeHunt.Data.Repositories.Contracts`. A controller only knows `IPropertyService`, a service only knows `IPropertyRepository`, and the real classes are plugged in at startup with dependency injection. This keeps the coupling loose and means every layer can be tested with fakes.

**Controllers never touch entities.** A controller sends a *request model* to a service and gets a *response model* back, then maps it to a *view model* for the page. Entities never reach the views, and a form can only change the fields that its view model has. This protects against over-posting and parameter tampering. The mapping is done with AutoMapper in two small sets of profiles: `HomeHunt.Services/Mapping` (entity to response model) and `HomeHunt.Web/Mapping` (response model to view model).

**Repositories and a unit of work.** Services do not use EF Core directly. They ask a repository for data, and `IUnitOfWork` saves the changes and starts transactions. This keeps the queries in one place and the business rules in the services.

**Expected problems are results, not exceptions.** A duplicate location, an unknown property or a role that can't be changed are normal situations. Services return an `OperationResponseData` (succeeded, not found, a list of errors) and the controller shows the messages. Only unexpected errors become exceptions and end on the custom 500 page. The one exception is the database's unique indexes: they are the final protection against duplicates, and if two requests collide, the unit of work raises a `DataUpdateException` marked as a duplicate, and the service turns it into the same friendly message.

**Authorization by policy, plus an owner check.** Pages are protected with named policies (for example `CanManageProperties` for agents and administrators, `CanManageLocations` for administrators only). Editing or deleting a property also goes through `PropertyOwnerHandler`, so an agent can only change their own listings, while an administrator can change all of them.

**One role per user.** A user is either `User`, `Agent` or `Administrator`. Role changes run in a transaction, so a user is never left without a role, and an agent who still owns listings can't be turned back into a normal user.

**Unused account pages are hidden, not deleted.** The Identity pages that need an email service (confirm email, forgot password, two-factor login and external logins) are kept in the project but removed from the routes by `DisabledIdentityPagesExtensions`. They return 404 now and can be switched on later when an email service exists.

**Images live in Cloudinary.** The database stores only the image link, its Cloudinary id and its position. The first image is the cover. If one upload in a batch fails, the files that already uploaded are deleted again so nothing is left behind. Files are checked for size, extension and their real file signature before upload.

**No magic strings.** Messages, validation limits, policy names, TempData keys, routes and sort options are constants in `HomeHunt.Common`, so a rule is changed in one place and the same value is used by the model, the view and the tests.

**Management pages stay with their controllers.** Locations and Agents are managed in their own controllers and are limited to administrators by policy. Only the dashboard and the user management are in the `Admin` area.

---

## 🧩 Services

Each service has an interface in `HomeHunt.Service.Data` and its implementation in `HomeHunt.Services`.

| Service | What it does |
|---------|--------------|
| `PropertyService` | Searches, filters, sorts and pages properties; returns details and edit data; creates, updates and deletes properties with their images; counts available properties for the home page; finds the owner of a property for the owner check. |
| `LocationService` | Lists locations with paging; creates, updates and deletes them (deleting a location removes its properties and their images); keeps city and neighborhood unique; checks that a postal code belongs to one city; provides the city list and the property count per city. |
| `AgentService` | Lists agents with paging; returns details; creates agents, upgrades a user account to an agent and updates profiles; deletes an agent with the properties; checks that email and phone are unique. |
| `FavoriteService` | Adds and removes favorites for a user, lists their favorite properties, and ignores a duplicate add. |
| `DashboardService` | Counts properties per status (available, reserved, sold, rented) for the admin dashboard. |
| `UserService` | Lists and searches users with paging; changes a user's role in a transaction; deletes users (administrators can't be deleted). |
| `PropertyImageManager` | Uploads a batch of images, arranges existing and new images in the order chosen on the form, and deletes images from storage. |
| `CloudinaryImageStorageService` | Uploads and deletes files in Cloudinary and builds the resized image links. |
| `IdentitySeeder` (in `HomeHunt.Data`) | Creates the roles, the demo accounts, agents and properties on the first start. |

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

## 📝 Validation

Every rule is checked in three places, so bad data is caught in the browser, on the server and in the database.

| Where | How |
|-------|-----|
| **Browser** | Data annotations on the view models become `data-val` attributes, and jQuery Validation shows the messages before the form is sent. The image picker only accepts the allowed file types. |
| **Server** | Every action checks `ModelState`. View models also clean their input: they trim text, collapse repeated spaces and remove spaces from phone numbers. Services add the rules a form can't check, such as duplicates, and return the error messages. |
| **Database** | Required columns, maximum lengths, decimal precision, foreign keys with a delete rule, and unique indexes on location (city and neighborhood), agent phone and the one-agent-per-account link. |

The main rules (all in `HomeHunt.Common/ValidationConstants.cs`):

| Data | Rule |
|------|------|
| Property title | 5 to 300 characters |
| Property description | 20 to 2000 characters |
| Price | 1 to 100,000,000 |
| Area | 1 to 1,000,000 |
| Bedrooms and bathrooms | 0 to 50 |
| Images | up to 8 per property, 3 MB each, JPG, PNG, WebP or GIF, checked by extension and by the real file signature |
| City | 2 to 50 characters |
| Neighborhood | 2 to 60 characters |
| Postal code | exactly 4 digits, and one postal code can't belong to two cities |
| Agent first and last name | 2 to 40 characters |
| Agent phone | `+` followed by 7 to 15 digits, unique |
| Agent email | up to 100 characters, unique |
| Agency name | optional, 2 to 80 characters |
| Password | at least 6 characters, with Identity's default rules for digits, upper and lower case letters and symbols |

**Special characters and HTML.** Razor encodes everything it prints, so text such as `<script>` or `<br />` typed into a title or description is shown as plain text and never runs. The project has no `Html.Raw`, and the content security policy blocks inline scripts as a second layer.

**Errors.** Users see the validation messages next to the fields. The custom 404 and 500 pages replace the default error pages, and failed actions show a message instead of crashing.

---

## 🌱 Seeding

The database starts with relevant sample data, so the site is useful right after the first run.

| Data | What is created | When |
|------|-----------------|------|
| Locations | 9 locations in Sofia (Lozenets, Mladost, Lyulin), Plovdiv (Kapana, Trakia), Varna (Chaika, Briz), Burgas (Lazur) and Blagoevgrad (Varosha) | By a migration, when the database is created |
| Roles | `Administrator`, `Agent`, `User` | First app start |
| Accounts | An administrator and a demo user | First app start |
| Agents | 7 demo agents in 4 agencies, each with a login | First app start |
| Properties | 12 properties for sale and for rent: apartments, a studio, houses, an office, a shop and a plot, in different statuses (available, reserved, sold, rented) | First app start |
| Images | 9 properties have between 2 and 8 photos, and the luxury house has the maximum of 8. 3 properties have no photos on purpose, so you can see how the site looks without images. | First app start |

The seeder only adds what is missing, so starting the app again changes nothing, and it makes sure each account has exactly one role. The demo passwords come from the `AdminAccount`, `DemoUser` and `DemoAgents` sections of `appsettings.json` (see [Test accounts](#test-accounts)). The sample photos are links to Unsplash, so they need an internet connection.

To get the sample data again, recreate the database as described in [Database Setup](#-database-setup).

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

### Measuring the coverage

Coverage tells you how much of the code the tests run. Do the steps below in this order. Run every command from the solution folder, the one that contains `HomeHunt.sln` (for example `D:\My Files\Projects\HomeHunt\HomeHunt`).

**Step 1. Run the tests and collect the coverage.**

```bash
dotnet test HomeHunt.Tests --settings HomeHunt.Tests/coverage.runsettings --collect:"XPlat Code Coverage"
```

This runs all the tests and writes a raw XML file to `HomeHunt.Tests/TestResults/<id>/coverage.cobertura.xml`. That file is meant for tools, not for reading. The settings file leaves out only the EF migrations and the code Razor generates from `.cshtml` files. Nothing else is excluded. You do not need to install anything extra for this step, because the coverage collector is already a package of the test project.

**Step 2. Install the report tool (only once per computer).**

```bash
dotnet tool install --global dotnet-reportgenerator-globaltool
```

This tool turns the XML file into a web page you can read. It is only needed to see the report in the browser, so you can skip it if you only want to run the tests. If it is already installed, the command tells you so and you can continue.

**Step 3. Generate the report.**

```bash
reportgenerator -reports:"HomeHunt.Tests/TestResults/*/coverage.cobertura.xml" -targetdir:"coverage-report" -reporttypes:Html
```

This creates a folder named `coverage-report` in the solution folder, next to `HomeHunt.sln`.

**Step 4. Open the report.**

In File Explorer, go to the solution folder, open the `coverage-report` folder and double-click `index.html`. It opens in your browser. The first page shows the coverage for each project. Click a project or a class to see its code with the covered lines in green and the lines the tests never run in red.

The `TestResults` and `coverage-report` folders are not committed to Git, so they do not exist after a fresh clone. They appear when you do the steps above. Each run of step 1 adds a new folder inside `TestResults`, and step 3 combines all of them, so delete the old `TestResults` folder before step 1 if you want the report to show only the latest run.

**What is tested:**
- **Services** with fake repositories (Moq): every business rule, including the failure paths.
- **Repositories and the seeder** against an in-memory database.
- **Controllers** with fake services: redirects, `NotFound`, `Forbid`, validation errors and messages.
- **Mapping, view models and helpers:** AutoMapper profiles, input cleaning, validation attributes, the image validator and the owner authorization handler.
- **Razor pages** for login, register, agent upgrade and account management.
- **The whole app** started in memory with real HTTP requests: login with an anti-forgery token, hidden pages returning 404, admin pages refusing normal users, security headers, and Production and no-Cloudinary startup.

**Coverage by project** (line coverage):

| Project | Lines covered | Coverage |
|---------|--------------:|---------:|
| `HomeHunt.Common` | 24 of 24 | 100% |
| `HomeHunt.Data` | 451 of 451 | 100% |
| `HomeHunt.Data.Repositories.Contracts` | 3 of 3 | 100% |
| `HomeHunt.Data.Repositories` | 369 of 369 | 100% |
| `HomeHunt.Services` (the business logic) | 693 of 715 | **96.9%** |
| `HomeHunt.Web` | 1543 of 2191 | 70.4% |
| **Whole solution** | **3083 of 3753** | **82.1%** |

The lines that are not covered are the calls that send images to Cloudinary over the network, and the Microsoft Identity template pages that the project does not use yet (two-factor login, external logins and the hidden account pages).

To see these numbers yourself, follow the steps in **Measuring the coverage** above. In Visual Studio Enterprise you can also use **Test → Analyze Code Coverage for All Tests**.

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
