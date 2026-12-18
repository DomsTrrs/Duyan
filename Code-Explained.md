# How Duyan's Code Works

## What the app does

Duyan is a web app for managing several hotels: accounts and roles, hotels, staff, room types and rooms, guests, reservations, check-in/check-out, and payments. ASP.NET Core MVC serves the pages; Entity Framework Core translates C# data operations into MySQL queries.

## The request in everyday terms

When someone uses a page, the browser sends a request. A **controller** is the traffic desk: it receives the request and chooses what should happen. It may ask a **service** to apply a business rule, use the database context to read or save records, and then return a **view** (the page) or redirect somewhere else. Models describe stored records; view models package data for forms and screens.

**Browser → route → controller → service/database → controller → view → browser**

## Flows through the code

Think of each flow as a request being passed along: the screen sends information, the controller decides where it goes, the service or database does the work, and the result comes back to the screen.

### 1. Starting the application and opening a page

1. `Program.cs` starts the web app and prepares MVC, session storage, services, and the MySQL connection.
2. Routing looks at the URL and selects a controller and action. For example, `/Account/Login` selects `AccountController.Login`.
3. The controller returns a Razor view from `Views/`, and the browser displays it using the shared layout, CSS, JavaScript, and Bootstrap.

### 2. Login and logout

1. The login screen sends the username and password to `AccountController`.
2. The controller checks that the form is valid and asks `AuthenticationService` to find the active user and verify the password hash.
3. If the details are wrong, the controller returns the login screen with an error. If correct, it stores the user's ID, name, role, and hotel ID in session.
4. The user's role decides which dashboard opens: platform admin, hotel manager, or hotel staff.
5. Logout clears the session and returns to login.

### 3. Creating and maintaining hotels, accounts, rooms, and guests

These follow a similar pattern: **show a form/list → submit a change → validate it → save through the database context → show the updated page or an error.**

- **Hotels:** `HotelController` handles hotel creation, edits, and deletion. `PlatformAdminController` presents platform-level hotel screens and dashboards.
- **Accounts/staff:** `UserController` creates, edits, and deletes user accounts; `HotelManagerController` shows hotel staff management. A new user's role determines which parts of the app they can use.
- **Room types and rooms:** `RoomTypeController` manages room categories and `RoomController` manages individual rooms. The database prevents duplicate room type names or room numbers within the same hotel.
- **Guests:** `GuestController` updates or deletes guest details. Guest details can also be collected as part of making a reservation.
- **Hotel information and dashboard pages:** `HotelManagerController` and `PlatformAdminController` gather data for their screens; the view displays the result.

### 4. Room status and availability

1. A manager or staff member opens the room management screen. `HotelManagerController` or `HotelStaffController` loads rooms for the appropriate hotel.
2. A status change is submitted to the relevant controller action and saved to the room record. Statuses include ready, occupied, cleaning, and under maintenance.
3. When a booking is requested, `ReservationController` asks `BookingService` to find a suitable room.
4. `BookingService` checks the hotel is active, the room is the requested type and hotel, it is not under maintenance, and no live reservation overlaps the requested dates.
5. The result is either an available room to continue with, or a message that no room is available.

### 5. Public booking and walk-in reservation

1. The guest or staff member fills in hotel, room type, dates, and guest details in a page/form.
2. The form sends those details to `ReservationController` (public booking or walk-in action).
3. The controller checks the information and dates, then uses `BookingService` to check room availability.
4. If no room is available or the dates/details are invalid, it returns an error for the screen to show.
5. If everything is valid, the controller saves or finds the guest, creates the reservation, and returns a confirmation or updated reservation page.

### 6. Editing or cancelling a reservation

1. The reservation management screen loads reservations for the user's hotel.
2. The user edits guest/stay details or requests a cancellation; the form submits to `ReservationController`.
3. The controller checks the reservation and any changed dates/room availability, then updates the database record or marks it cancelled.
4. The refreshed screen shows the current reservation and status. Cancellation keeps the reservation record/history rather than treating it as an active booking.

### 7. Check-in, check-out, and payment

**Check-in:** The front desk submits the reservation and confirmation details. `CheckInController` passes them to `FrontDeskService`. The service checks that it is the right hotel, the date is today, the reservation is confirmed, and the room is ready. If all checks pass, it marks the reservation checked in and the room occupied.

**Check-out:** The front desk submits the stay, payment received, payment method, and any extra charges. `CheckOutController` calls `FrontDeskService`. The service finds the checked-in stay, adds valid extra charges, totals prior paid amounts, and works out the remaining balance. It refuses checkout if too little money was received. Otherwise it records any new payment, calculates change, marks the stay checked out, and marks the room for cleaning.

Both flows save related changes together in a database transaction so the reservation, room, and payment records stay in step if the operation succeeds.

### 8. How the browser tests flow

1. NUnit starts a test from a fixture under `Duyan.Tests/Tests/`.
2. `BaseTest` launches a browser and opens a page. `TestSettings` supplies the app URL and test account/data values from environment variables.
3. A page object under `Duyan.Tests/Pages/` performs realistic actions such as signing in, filling a form, or clicking a button.
4. The app handles those browser requests through the same routes, controllers, services, and database used by a person.
5. The test checks the resulting page or message. If the result differs from what was expected, NUnit reports a failed test. Setup/cleanup code prepares or removes test records where needed.
6. `BaseTest` closes the browser after the test.

The test suites group similar flows: platform admin and hotel management; hotel manager information/dashboard; room management; public booking and reservation management; and front-desk check-in/out/payment. The test names in `Duyan.Tests/Tests/` show the specific scenarios in each group.

### 9. Database change flow

When the shape of stored data changes, the developer updates a model or `DuyanDbContext`, creates an EF Core migration under `Duyan/Migrations/`, then applies that migration to MySQL. The migration updates tables and relationships while preserving existing data where possible. The context's keys, links, unique indexes, and delete rules help the database reject unsafe or duplicate records.

### Quick map: where to look when something happens

| What you see or do | Start here | Then follow |
|---|---|---|
| Login fails or redirects | `Views/Account/` and `AccountController` | `AuthenticationService`, then session/role redirect |
| Booking is rejected | Booking form/view and `ReservationController` | `BookingService`, room/reservation records, validation message |
| A room's status changes | Room management view | `HotelStaffController` or `RoomController`, then `Room` record |
| Check-in/out or payment changes | Front desk modal/view | `CheckInController` or `CheckOutController` → `FrontDeskService` → reservation/room/payment records |
| Automated scenario fails | `Duyan.Tests/Tests/` | Matching page object → app flow → test assertion and error output |
| Database structure is wrong or outdated | `DuyanDbContext` and model | Latest migration and MySQL schema |

## Where the code lives

### Startup and configuration

- `Duyan/Program.cs` starts the app. It registers the authentication, booking, and front-desk services; MVC; session storage; and the Entity Framework database connection. It enables static files and routing, then maps the default URL to the account login page.
- `Duyan/appsettings.json` supplies application settings, including the configured database connection. Secrets should be supplied safely and not committed.
- `Duyan/Duyan.csproj` identifies the web app and its libraries: ASP.NET/EF Core, MySQL provider, and BCrypt password hashing.

### Controllers: the request handlers

- `AccountController` displays login, checks submitted credentials through `AuthenticationService`, saves user ID/name/role/hotel in session, and redirects each role to its dashboard. Logout clears the session.
- `PlatformAdminController` presents platform-wide dashboard and hotel/account management pages.
- `HotelController` creates, edits, and deletes hotel records; `UserController` handles user account operations such as staff/manager creation and editing.
- `HotelManagerController` assembles hotel dashboard, staff, room, and reservation screens for the manager.
- `HotelStaffController` assembles staff-facing room and reservation pages and room-status updates.
- `RoomController` creates, edits, and deletes rooms; `RoomTypeController` manages room categories and their details.
- `GuestController` edits and deletes guest information.
- `ReservationController` handles public bookings, walk-in bookings, edits, and cancellations. It validates the request and checks room availability before saving the reservation.
- `CheckInController` and `CheckOutController` accept front-desk actions and use `FrontDeskService` to apply the check-in/out and payment rules.
- `BaseController` is shared controller support for accessing the database/context.

Controller actions often return a page on invalid input so the user can correct it, or redirect after a successful update. The role and hotel checks are important because they restrict access to the right parts of the multi-hotel app.

### Services: reusable rules

- `AuthenticationService` finds an active account and checks its password with BCrypt. Passwords are stored as hashes, not compared as plain text.
- `BookingService` loads hotel/room-type choices and finds a room that is free for the requested dates. It excludes unavailable hotels, rooms under maintenance, and reservations whose dates overlap.
- `FrontDeskService` checks that a reservation and room are eligible for check-in, marks the room occupied, and at checkout calculates what remains due, records payment, and marks the room for cleaning.
- `HotelService` prepares a list of active hotels for a selection field.
- `Services/Interfaces/IAuthenticationService.cs` defines the authentication service contract so the caller depends on the operation it needs.

### Data and database

- `Duyan/Data/DuyanDbContext.cs` is EF Core's map between C# objects and database tables. Its `DbSet`s represent users, hotels, rooms, guests, reservations, payments, and lookup/status records.
- `Duyan/Models/` contains the stored record shapes (such as `Hotel`, `Room`, `Guest`, `Reservation`, and `Payment`) and the role/status/type values used by the app.
- `Duyan/Models/ViewModels/` contains screen/form data packages. These are shaped for a page or task and are distinct from database records.
- The context configures links between rooms, room types, reservations, and payments. It prevents duplicate room numbers and room type names within the same hotel, protects records with history from accidental deletion, sets money precision, and seeds lookup values such as room and payment status.
- `Duyan/Migrations/` records database schema changes. Applying a migration creates or updates the database structure to match the code. The project targets MySQL through the Pomelo EF Core provider.

### Frontend: what the user sees

- `Duyan/Views/` contains Razor pages, which combine HTML with server-provided data. Folders generally line up with controller areas; `Views/Shared/` contains reusable layout, modal forms, and validation snippets.
- `Duyan/wwwroot/css/` contains page styling. Bootstrap provides common layout and responsive components.
- `Duyan/wwwroot/js/` contains browser behavior, including login interactions and reservation management behavior. `wwwroot/lib/` holds third-party browser libraries such as jQuery and Bootstrap.
- A form submits information to a controller action; the action validates and saves it, then returns a refreshed page or a redirect.

## Testing code

The test project is `Duyan.Tests`. It uses **NUnit** to organize and report tests and **Playwright** to open a browser and interact with the running app. These are primarily browser-based end-to-end workflow tests, not a collection of isolated service unit tests.

- `Duyan.Tests/Utils/BaseTest.cs` starts a headless Chromium browser for each test, provides helper methods to sign in as admin or manager, and closes browser resources afterward.
- `Duyan.Tests/Utils/TestSettings.cs` reads the app URL, test account credentials, hotel/room IDs, and room rate from environment variables. Tests require configured accounts and seeded test data.
- `Duyan.Tests/Pages/` contains page objects: reusable instructions for opening screens, filling forms, clicking controls, and reading results. This keeps repeated browser steps out of test scenarios.
- `Duyan.Tests/Tests/` contains the scenarios. The suites cover platform dashboard and hotel/manager administration, hotel information, manager dashboards, room types/rooms/status and duplicate room numbers, public bookings and invalid/overlapping/unavailable dates, reservation edits/costs, and front-desk check-in, ID confirmation, check-out, payment, and balance display.
- A test typically sets up a browser, signs in, performs actions through a page object, and asserts that the app displays or records the expected outcome. Some tests create data and clean it up afterward.
- `Duyan.Tests/Duyan.Tests.runsettings` provides test-runner settings. `Duyan.Tests.csproj` lists NUnit, the test runner, Playwright, and coverage tooling.

QA defines useful scenarios and checks whether important requirements are covered. A tester runs those scenarios, captures failures, and confirms fixes. Automated browser tests help repeat key paths, but they do not prove every situation works; the team still needs review of security, data isolation, edge cases, and manual usability.

## Team roles in this codebase

| Role | What the role looks after here |
|---|---|
| Project Manager | Defines priorities and scope, coordinates work, and tracks whether the app meets the team's agreed requirements. |
| Backend Developer | Controllers, services, authentication, validation, and database operations. |
| Frontend Developer | Razor views, forms/modals, CSS/Bootstrap, and browser JavaScript. |
| Database Administrator | MySQL health and access, data structure, migrations, constraints, backup/recovery, and data integrity. |
| QA | Requirements, risk-based coverage, quality reviews, and deciding which workflows need checks. |
| Tester | Executes manual or automated cases, records steps/results, reports defects, and rechecks fixes. |

One person may perform more than one role. The roles describe the work that must be covered, not necessarily the current team assignment.

## Important scope note

The README describes planned AI-assisted answers, room suggestions, and guest summaries, but the current code reviewed here has no AI controller/service or API integration. Present those as roadmap/documentation claims, not as working features of this code snapshot. The current code does include hotel and reservation workflows and the browser tests listed above.

## A simple tracing exercise

To understand a booking, open the login/public booking view, find its form and browser script, locate the matching `ReservationController` action, follow its availability check into `BookingService`, then see how the reservation and guest are saved through `DuyanDbContext`. Finally, look for the corresponding `PublicBookingTests` scenario and its `PublicBookingPage` helper. This follows the same journey a user takes.
