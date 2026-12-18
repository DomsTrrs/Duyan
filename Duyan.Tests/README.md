# Duyan integration tests

Run all 25 tests with

```powershell
dotnet test Duyan.Tests/Duyan.Tests.csproj
```

Tests are grouped into eight NUnit categories.

| Category | Tests |
|---|---:|
| FrontDesk | 5 |
| HotelDashboard | 1 |
| HotelInformation | 1 |
| HotelManagement | 3 |
| PlatformAdmin | 4 |
| PublicBooking | 5 |
| ReservationManagement | 2 |
| RoomManagement | 4 |

Run a category with, for example,

```powershell
dotnet test Duyan.Tests/Duyan.Tests.csproj --filter "TestCategory=FrontDesk"
```

The suite starts Duyan in process with an in-memory SQLite database. It seeds one hotel, its manager, an administrator, one room type, two rooms, one guest and one reservation. Two rooms are needed to exercise overlapping bookings.

Each test uses a transaction that is rolled back afterward. Tests that verify creation or deletion make temporary changes inside that transaction. The suite does not write to the configured MySQL database.

These tests exercise HTTP requests, rendered HTML and persisted application state. They do not run a browser or verify JavaScript interactions. MySQL-specific behavior still requires separate testing against MySQL.
