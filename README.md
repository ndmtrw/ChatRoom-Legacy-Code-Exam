# ChatRoom Legacy Code Exam – Solution

Solution for the Software Engineering exam on maintaining legacy code. The supplied
ChatRoom skeleton was upgraded to .NET 10 LTS, its controllers were refactored onto an
asynchronous service layer, room-owner membership management was completed, and the
service layer is covered by automated tests.

| | |
|---|---|
| **Student** | Atanas Dimitrov |
| **Class** | 12В |
| **Starter repository** | https://github.com/Nik-Sun/ChatRoom-Legacy-Code-Exam |

## Requirements

- **.NET 10 SDK** (verified with SDK `10.0.204`, runtime `10.0.x`). `global.json` pins the
  solution to a .NET 10 SDK (`10.0.100` with `rollForward: latestFeature`, so any 10.0.x
  feature band works).
- An IDE with .NET 10 support (for example Visual Studio 2026 or VS Code with C# Dev Kit), or
  only the .NET CLI.
- **SQL Server** for running the web application. Tests do not need SQL Server.

## Local database setup

The default connection string in `ChatRoom.WebApp/appsettings.json` uses
**SQL Server Express LocalDB** on Windows:

```
Server=(localdb)\mssqllocaldb;Database=ChatRoom;Trusted_Connection=True;MultipleActiveResultSets=true
```

1. Check that LocalDB is installed (it comes with the Visual Studio "ASP.NET and web
   development" workload): `sqllocaldb info` should list `MSSQLLocalDB`.
2. Run the application. On startup it calls `EnsureCreatedAsync()`, which creates the
   `ChatRoom` database and seeds the demonstration data. No migrations need to be applied.
   Because this runs at startup, the app exits with a `SqlException` straight away if SQL
   Server is not reachable, instead of starting and failing on the first request.

To use a different SQL Server instance, override the connection string without editing the
committed file, for example with user secrets:

```
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=ChatRoom;User Id=...;Password=...;TrustServerCertificate=True" --project ChatRoom.WebApp
```

`Microsoft.Data.SqlClient` (used by EF Core 10) encrypts connections by default, so a
full SQL Server instance with a self-signed certificate needs `TrustServerCertificate=True`
(or a trusted certificate). LocalDB does not need it.

To start from a clean database, drop the `ChatRoom` database (for example
`sqlcmd -S "(localdb)\mssqllocaldb" -Q "DROP DATABASE ChatRoom"`) and run the app again.

## Build, test and run

From the solution directory:

```
dotnet restore ChatRoom.sln
dotnet build ChatRoom.sln
dotnet test ChatRoom.sln
dotnet run --project ChatRoom.WebApp
```

The launch profile listens on `https://localhost:13369` and `http://localhost:13370`. Use the
URL the application prints.

Demonstration accounts (the password is the same as the username):

| Username | Password |
|---|---|
| guest | guest |
| guest2 | guest2 |
| maria | maria |

## Project structure

| Project | Responsibility |
|---|---|
| `ChatRoom.Data` | EF Core entities, `ApplicationDbContext`, seed data |
| `ChatRoom.Services` | Service contracts (`Contracts/`), implementations and service/view models (`Models/ChatRoom`, `Models/Home`, `Models/Message`) |
| `ChatRoom.WebApp` | ASP.NET Core MVC app: controllers (HTTP only), views, Identity pages |
| `ChatRoom.Tests.Common` | `TestDb`: isolated EF Core InMemory database with test users and rooms |
| `ChatRoom.Tests` | NUnit tests for every service operation, plus controller authorization tests |

## Summary of changes

### 1. Upgrade to .NET 10 LTS

All five projects were moved from `net6.0` to `net10.0`.

**Package changes**

| Project | Package | Before | After |
|---|---|---|---|
| Data | Microsoft.AspNetCore.Identity | 2.2.0 | **removed** (obsolete ASP.NET Core 2.2 package; its types now come from `Microsoft.Extensions.Identity.*` through Identity.EntityFrameworkCore) |
| Data | Microsoft.AspNetCore.Identity.EntityFrameworkCore | 6.0.11 | 10.0.16 |
| Data | Microsoft.EntityFrameworkCore | 6.0.11 | 10.0.16 |
| Data | Microsoft.EntityFrameworkCore.SqlServer | 6.0.11 | **removed** (Data never uses SQL Server; the provider belongs to WebApp) |
| Services | Microsoft.EntityFrameworkCore.Relational | – | **added** 10.0.16 (services call the relational `AsSplitQuery()`; before, they compiled only through Data's unused SQL Server reference) |
| Tests.Common | Microsoft.EntityFrameworkCore.InMemory | **7.0.0** (did not match EF Core 6) | 10.0.16 |
| WebApp | Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore | 6.0.11 | 10.0.16 |
| WebApp | Microsoft.AspNetCore.Identity.EntityFrameworkCore | 6.0.11 | 10.0.16 |
| WebApp | Microsoft.AspNetCore.Identity.UI | 6.0.11 | 10.0.16 |
| WebApp | Microsoft.EntityFrameworkCore.SqlServer | 6.0.11 | 10.0.16 |
| WebApp | Microsoft.EntityFrameworkCore.Tools | 6.0.11 | 10.0.16 |
| WebApp | Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation | 6.0.11 | **removed** (never enabled in `Program.cs`; Razor runtime compilation is obsolete in .NET 10, Hot Reload replaces it) |
| WebApp | Microsoft.VisualStudio.Web.CodeGeneration.Design | 6.0.10 | **removed** (design-time scaffolding package only; not needed to build or run) |
| Tests | Microsoft.NET.Test.Sdk | 17.1.0 | 18.13.0 |
| Tests | NUnit | 3.13.3 | 4.6.1 |
| Tests | NUnit3TestAdapter | 4.2.1 | 6.4.0 |
| Tests | NUnit.Analyzers | 3.3.0 | 4.15.0 |
| Tests | coverlet.collector | 3.1.2 | 10.1.1 |
| Tests | Moq | 4.18.3 | 4.20.72 |

Notes on the versions:

- Every EF Core, SQL Server, InMemory and ASP.NET Core package is aligned on **10.0.16**, the
  latest .NET 10 servicing release. The newest packages on NuGet are now 11.x, but they target
  `net11.0` and cannot be used by a .NET 10 project, so "latest" was deliberately not chosen.
- NUnit stays on the 4.x line (latest 4.6.1) because NUnit.Analyzers 4.x targets it; the new
  NUnit 5 major release was not adopted. All assertions use the constraint model
  (`Assert.That`), which works with NUnit 4 (the classic `Assert.AreEqual` API moved to
  `ClassicAssert` there).
- `dotnet list package --vulnerable --include-transitive` and `--deprecated` report no issues.

**Code changes required by the upgrade**

- `Register.cshtml.cs` imported `Microsoft.AspNetCore.Razor.Language.Intermediate`. That namespace
  compiled only because of the removed RuntimeCompilation/CodeGeneration packages, and it was
  unused, so the `using` was removed.
- Identity UI 10 serves Bootstrap 5 static assets, where the unobtrusive-validation script lives
  under `dist/`. The old path in `Areas/Identity/Pages/_ValidationScriptsPartial.cshtml` returned
  **404**, so client-side validation on the Login and Register pages was silently broken. The
  partial's non-Development branch also loaded scripts from the retired `ajax.aspnetcdn.com` CDN
  with a fallback to the same broken path. The partial now uses the app's own copies in
  `wwwroot/lib`, like the main `_ValidationScriptsPartial`.
- `CopyRefAssembliesToPublishDirectory` was removed from the web project. It only applied to
  runtime compilation.
- Nullable warnings in the `ChatRoom` entity were fixed (`= null!`, the same style as the other
  entities). The solution builds with **0 warnings**, NUnit analyzers included.

### 2. Asynchronous database operations

- Every service method that reads or writes the database is asynchronous and awaited:
  `AnyAsync`, `FirstOrDefaultAsync`, `ToListAsync`, `AddAsync`, `SaveChangesAsync`. Controllers
  and contracts are async from end to end, and every service method accepts a
  `CancellationToken`, which controllers pass as `HttpContext.RequestAborted`.
- No `Task.Run`, `.Result`, `.Wait()` or `GetAwaiter().GetResult()` anywhere in the solution.
- `ApplicationDbContext` used to call the synchronous `Database.EnsureCreated()` in its
  **constructor**, so every request made a blocking database call. It is now called once at
  startup with `await dbContext.Database.EnsureCreatedAsync()` in `Program.cs`, and `Program.cs`
  ends with `await app.RunAsync()`.
- Read-only queries use `AsNoTracking()` and project straight into models. Queries that load two
  collections (room details, room delete) use `AsSplitQuery()` to avoid a cartesian explosion;
  EF Core logged a `MultipleCollectionIncludeWarning` for this before the fix.
- `TestDb` (test seeding) no longer blocks on `UserManager.CreateAsync(...).Wait()`. A constructor
  cannot await, so users are now created directly with `PasswordHasher` and the lookup normalizer
  and saved with one synchronous `SaveChanges()`. This is a synchronous EF call, not a blocked
  async one.

### 3. Service layer

- The view/service models moved from `ChatRoom.WebApp/Models` to `ChatRoom.Services/Models/...`
  under the `ChatRoom.Services.Models.ChatRoom|Home|Message` namespaces that the skeleton's service
  files already referenced. `_ViewImports.cshtml` was updated to match.
- New models: `UserModel` (Id, UserName) and `MembershipResult` (Success, RoomNotFound,
  UserNotFound, NotOwner, AlreadyMember, NotMember, CannotRemoveOwner). `UserFormModel.Users` used
  to expose the `ChatUser` Identity entity, including password hashes and security stamps, to the
  view; it now holds `UserModel` objects.
- Project references: WebApp → Services → Data; Tests → Services, Tests.Common, WebApp.
- Contracts and implementations:
  - `IChatService` – `ExistsAsync`, `IsMemberAsync`, `IsOwnerAsync`, `GetChatDetailsAsync`,
    `GetChatRoomAsync`, `GetChatRoomFormAsync`, `SaveChatRoomAsync`, `EditChatRoomAsync`,
    `DeleteChatRoomAsync` (edit and delete take the current user's id and return
    `ChatRoomOperationResult`: Success, RoomNotFound or Forbidden)
  - `IHomeService` – `GetUserRoomsAsync`
  - `IMessageService` – `SaveMessageAsync` (checks that the room exists and that the author is a
    member; returns `ChatRoomOperationResult`)
  - `IUserService` – `GetUsersToAddAsync`, `GetUsersToRemoveAsync`, `AddUserToRoomAsync`,
    `RemoveUserFromRoomAsync`
- Services are registered as scoped in `Program.cs`. Controllers depend only on service
  interfaces; no controller references `ApplicationDbContext`. Controllers keep request handling,
  `ModelState` validation and HTTP results, and the existing authorization behavior is unchanged
  (`[Authorize]`, 404 for missing rooms, 401 for non-members or non-owners).
- Service methods take a user id string, not `ClaimsPrincipal`, so the service layer does not
  depend on HTTP types. `ClaimsExtensions.Id()` stays in the web project.
- Every write operation enforces its own rule **inside the service**: only the owner can edit or
  delete a room or manage its members, and only members can post messages. The controllers still
  check first (so a non-owner never sees an edit form), but the services do not trust their
  callers.
- Permission failures keep returning **401 Unauthorized**, as in the starter project, even though
  403 Forbidden would be the more precise status for a signed-in user. The exam requires
  preserving the existing authorization behavior, and the starter's `Error401` page depends on
  that status code.

**Legacy problems fixed during the extraction**

- Creating a room used two `SaveChanges` calls (room, then owner membership). If the second one
  failed, the room had no owner membership. Both rows are now saved in **one** `SaveChangesAsync`
  call (one transaction) through the `Members` navigation.
- Deleting a room now loads its memberships and messages before removing it. SQL Server cascades
  them anyway, but the EF Core InMemory provider only cascades **tracked** dependents, so without
  this it would leave orphaned rows. A test covers this; it fails if the `Include`s are removed.
- Messages in the room details are ordered by `Id` (posting order) and members by user name.
  Before, the order depended on the database.
- `HomeController.Index` used to throw `NullReferenceException` when the authenticated user no
  longer existed. It now shows an empty room list.
- `MessagesController.Create` used to accept a message from **any** logged-in user for **any**
  room id, including rooms the user is not in and rooms that do not exist (a foreign key exception
  on SQL Server). It now returns 404 for a missing room and 401 for a non-member, the same rules
  the Details page already applies.
- `Details.cshtml` threw a JavaScript error in rooms without messages (`#messageBox` is missing).
  The scroll script now checks that the element exists.
- An `AutoValidateAntiforgeryTokenAttribute` global filter was added. Every POST form already
  renders an antiforgery token, but no action validated it, so forged cross-site POSTs (delete
  room, add/remove member, post message) were possible.
- When a message failed validation with several errors, only the last error was shown; they are
  now all shown.

### 4. Room membership management

- **Add User (GET)** – only the owner; lists all users who are **not** members of the room, ordered
  by user name.
- **Add User (POST)** – `AddUserToRoomAsync` checks that the room exists, that the current user is
  its owner, that the selected user exists, and that the user is not already a member. Then it
  adds the membership. The composite primary key on `ChatRoomsUsers` also prevents duplicates at
  the database level. If two identical requests arrive at once (for example a double-click), the
  losing request's insert fails on that key. The service catches the `DbUpdateException`, sees
  that the membership now exists, and returns `AlreadyMember` instead of a 500 error. This was
  checked against SQL Server by inserting the same membership from a second context just before
  the save.
- **Remove User (GET)** – new `RemoveUser.cshtml` view (reuses `_UserFormPartial`); lists the room's
  members except the owner.
- **Remove User (POST)** – `RemoveUserFromRoomAsync` runs the same checks, refuses to remove the
  owner (`CannotRemoveOwner`; otherwise the owner would lose access to their own room), refuses
  users who are not members, and then removes only that membership. The user's messages are
  kept.
- The owner check runs **in the service** on every add/remove, not only in the controller, so a
  crafted POST by a non-owner returns **401** and changes nothing.
- Results map to HTTP responses as follows:
  - Success: redirect to the room's Details page, which shows the updated member list.
  - Missing room or user: 404.
  - Non-owner: 401.
  - Duplicate add, removing a non-member, or removing the owner: redirect back to the form with
    an error message.

  The error message uses its own TempData key (`MembershipError`) so that it never appears in
  the message form's error area on the Details page.
- `_UserFormPartial` now shows the membership error and a "Back to room" link.

### 5. Automated tests

All test classes inherit from `UnitTestsBase` and use `TestDb` from `ChatRoom.Tests.Common`. Each
test gets its own InMemory database, named with a GUID; the old tick-based names could collide.
`UnitTestsBase` disposes the context in `[TearDown]`. Every provided test method is implemented and
awaits the service calls. Persisted changes are checked through a **separate, fresh** `DbContext`,
so a test cannot pass because of entities still tracked in memory.

| Class | What it covers |
|---|---|
| `ChatServiceTests` | details (room info, current user, ordered messages with authors, members; missing room → null), create (room + owner membership saved), delete (room, memberships and messages removed, other room untouched; missing room → RoomNotFound; non-owner → Forbidden, room kept), edit (name changed, owner kept, other room untouched; missing room → RoomNotFound; non-owner → Forbidden, name kept), room/form models, exists / member / owner checks |
| `HomeServiceTests` | a user's rooms with owner names; only rooms where the user is a member; unknown user → empty |
| `MessageServiceTests` | message saved with the correct content, room and author; non-member → Forbidden and nothing saved; missing room → RoomNotFound |
| `UserServiceTests` | candidates to add (non-members only); candidates to remove (members except owner); successful add and remove (persisted, candidate lists updated); duplicate add; removing a non-member; removing the owner; non-owner add/remove; missing room; missing, null or empty user id. Failed operations leave membership data unchanged. |
| `ChatRoomControllerTests` | server-side authorization through the real controllers: a non-owner gets 401 for AddUser/RemoveUser GET and POST and for Delete POST, and nothing changes; missing room → 404; owner add/remove redirects to Details; duplicate add redirects back with the membership error; a non-member cannot post a message; and, with a mocked `IChatService`, every GET page returns 404 instead of crashing when the room disappears after the access check |
| `ApplicationDbContextTests` | seeded and unseeded contexts in one process get separate EF models; the seed data is identical on every build |

**49 tests, all passing.** To check that the tests really detect bugs, they were run against
deliberately broken code:
- removing the membership owner check made 4 tests fail;
- removing the delete `Include`s made the delete test fail;
- removing the seed-aware model cache key made the model test fail.

### 6. Manual verification

The app was run with `dotnet run --project ChatRoom.WebApp` on a fresh LocalDB database. Verified:

- startup, database creation and seeding;
- registration, login and logout;
- client-side validation scripts loading on the Identity pages;
- home room list;
- room details;
- posting a message;
- creating a room, including the too-short-name validation;
- editing and deleting a room;
- deleting a room that has messages and extra members: SQL Server cascades removed them and the
  other rooms were unchanged;
- adding and removing a member through the UI, with the updated member list shown afterwards;
- duplicate add, removing a non-member, and the error messages for both;
- the access rules: non-owner → 401, missing room/user → 404, missing antiforgery token → 400,
  non-member viewing or posting in a room → 401.

The server log showed no warnings or errors.

### 7. Code review fixes

A full code review after the first version found the problems below. All were fixed, and each
fix has a test or a check.

- **Room deleted between the access check and the page load.** The GET pages (Details, Edit,
  Delete, Add User, Remove User) check that the room exists, then load it in a second query. If
  the room was deleted in between, the view dereferenced a null model and returned a 500 error.
  Each action now null-checks the loaded model and returns 404.
- **Concurrent duplicate add** returned a 500 error; it now returns `AlreadyMember` (see
  section 4).
- **Authorization only in controllers** for room edit/delete and message posting. Those rules
  now also live in the services (see section 3).
- **EF model cache ignored `seedDb`.** EF Core builds the model once per context type, so the
  first context created in a process decided whether seed data existed for every later one,
  seeded or not. `SeedAwareModelCacheKeyFactory` adds the flag to the cache key.
- **Non-deterministic seed.** The seed users got a random Id, ConcurrencyStamp and SecurityStamp
  and a freshly salted password hash on every model build. Every `dotnet ef migrations add` would
  see changed seed data, and EF Core 9+ makes `Migrate()` throw `PendingModelChangesWarning`. The
  seed now uses fixed Ids, stamps and precomputed `PasswordHasher` hashes for the same
  demonstration passwords.
- **Package dependencies cleaned up** (see the package table in section 1).

## Repository hygiene

`.gitignore` excludes `bin/`, `obj/`, IDE folders (`.vs/`, `.idea/`), test results, local
settings and database files (`*.mdf`, `*.ldf`, `*.db`). No credentials are committed; the only
connection string is the default passwordless LocalDB string.

## Source

Original teaching material: SoftUni / Software University, Software Engineering course, Working
with Legacy Code exam skeleton. The original ChatRoom project is at
https://github.com/SoftUni/ChatRoom. Existing third-party license files are retained in
`ChatRoom.WebApp/wwwroot/lib`.
