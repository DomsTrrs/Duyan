# Duyan: One-Hour Code Tour

**Audience:** Beginners | **Goal:** Explain how a hotel booking moves through Duyan, who builds and checks each part, and where to find the code.

## Roles and their purpose

| Role | Purpose in this project |
|---|---|
| Project Manager | Keeps the team aligned on requirements, priorities, responsibilities, and delivery. Helps decide what to build and tracks progress. |
| Backend Developer | Builds the server-side rules: controllers, services, login flow, booking rules, and connections to the database. |
| Frontend Developer | Builds the screens people use: Razor views, HTML, Bootstrap styling, CSS, and browser JavaScript. |
| Database Administrator (DBA) | Designs and maintains stored data, relationships, constraints, migrations, backups, and safe access. In this project the database is MySQL, mapped by Entity Framework Core. |
| QA (Quality Assurance) | Plans how to prevent defects: reviews requirements, risks, and coverage, and checks that features meet expectations. |
| Tester | Runs checks, follows user scenarios, reports failures with steps to reproduce, and verifies fixes. The automated browser tests are one way to do this. |

These are responsibilities, not necessarily six separate people. A team member can cover more than one role.

## Timed lesson (60 minutes)

| Time | Topic and teaching points | Suggested learner activity |
|---|---|---|
| 0–5 min | **Purpose and roles.** Duyan manages multiple hotels in one web app. Explain the six responsibilities above. | Ask: who cares about a guest booking correctly, and who checks it? |
| 5–10 min | **Project map.** Open `Duyan.sln`, the web project `Duyan`, and `Duyan.Tests`. Explain C#, ASP.NET Core MVC, Razor, MySQL, and the test project. | Locate one file in each project. |
| 10–17 min | **App startup and request path.** `Program.cs` registers MVC, services, database, sessions, middleware, and the default route. Explain that a browser request is routed to a controller action. | Trace `/Account/Login` to `AccountController.Login`. |
| 17–25 min | **Frontend and data shapes.** Show `Views`, shared modals/layout, `wwwroot` CSS/JS, `Models`, and `Models/ViewModels`. Explain a view model as a form-shaped bundle of information. | Match a reservation screen to its view model. |
| 25–35 min | **Controllers and backend services.** Group the controllers by login, platform admin, hotel manager, hotel staff/front desk, and booking data (hotel, user, guest, room, room type, reservation, check-in/out). Explain that controllers receive requests, validate input, call services/data, then return a view or redirect. Services hold reusable rules. | Trace a booking from form to controller to `BookingService`. |
| 35–42 min | **Database.** Show `DuyanDbContext`, entity models, lookup/status tables, and `Migrations`. Explain keys, links, unique room/type rules, and why hotel IDs separate hotel records. | Point out how a reservation links to a room and payments. |
| 42–49 min | **A complete workflow.** Walk through login/session/role redirect, room availability, reservation creation, and check-in/out/payment. Mention validation, date overlap, room status, and recorded balance. | Learners describe the path in their own words. |
| 49–56 min | **Testing code.** Show NUnit test fixtures, shared `BaseTest` and `TestSettings`, page objects, and test scenarios. Explain Playwright performs browser actions and NUnit checks results. | Follow one test from setup, through page action, to assertion. |
| 56–60 min | **Wrap-up and limits.** Recap roles and request path; distinguish implemented code from README plans. Ask learners what check they would add next. | Exit question: where would you investigate a failed reservation? |

## Key teaching message

**Screen → Controller → Service/rules → Database → Controller → Screen.** The browser tests exercise that journey from the user's point of view. Use the [flow diagrams in the code guide](Code-Explained.md#flows-through-the-code) during the lesson, alongside its file-by-file guide.
