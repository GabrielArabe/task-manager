# Task Manager

A small full-stack application where each user manages their own tasks.

- **Backend:** .NET 10, ASP.NET Core Web API (MVC controllers), EF Core + SQL Server, JWT authentication
- **Frontend:** Angular 22 + TypeScript (standalone components, signals, Reactive Forms), SCSS
- **Tests:** xUnit + NSubstitute on the backend, Vitest through the Angular CLI on the frontend

## User story

> As a busy professional, I want to keep my tasks in one place — each with a title, some notes,
> a status and a due date — so that I always know what needs my attention next,
> and nobody else can see or change my list.

Acceptance criteria:

1. I can create an account and log in. My session survives a page reload, and when it expires
   I am told why I have to log in again.
2. I can create, view, edit and delete tasks. A task has a title (required), an optional description,
   a status (*To do*, *In progress*, *Done*) and an optional due date.
3. I only ever see my own tasks.
4. What needs attention comes first: open tasks by due date, then tasks without a due date, then finished ones.
   Overdue tasks are highlighted.
5. When I enter something invalid, I am told exactly what to fix.

## Running it

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download), Node.js 22.22.3 or newer (required by
Angular 22), and SQL Server. By default the API uses **SQL Server LocalDB**, which is installed with Visual Studio
(see below for other instances). A newer .NET SDK also works, as long as the .NET 10 runtime is installed:
`global.json` prefers the .NET 10 SDK and falls back to a later one.

```bash
# Terminal 1 — API on http://localhost:5080
dotnet run --project src/TaskManager.Api

# Terminal 2 — web app on http://localhost:4200
cd frontend
npm install
npm start
```

Open <http://localhost:4200> and log in with the demo account:

| Email                  | Password     |
| ---------------------- | ------------ |
| `demo@taskmanager.dev` | `Demo@12345` |

There is nothing else to set up. On first run the API creates the `TaskManager` database on LocalDB,
applies the EF Core migrations and seeds the demo account with a few tasks. To start over, drop the database:

```bash
dotnet tool restore
dotnet ef database drop --project src/TaskManager.Infrastructure --startup-project src/TaskManager.Api
```

**Using another SQL Server instance** (SQL Server Express, a container, Azure SQL): override the connection
string with the `ConnectionStrings__Default` environment variable or `dotnet user-secrets`, so that credentials
never go into `appsettings.json`. For example, with Docker:

```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=<StrongPassword>" -p 1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest
export ConnectionStrings__Default="Server=localhost,1433;Database=TaskManager;User Id=sa;Password=<StrongPassword>;TrustServerCertificate=True"
```

Swagger UI is available at <http://localhost:5080/swagger>: call `POST /api/auth/login`, click *Authorize*,
paste the returned `accessToken` and try the other endpoints.

## Running the tests

```bash
dotnet test                                   # backend: 168 tests
dotnet test --filter "Category!=SqlServer"    # backend: the 107 that need no database
cd frontend && npm test                       # frontend: 72 tests (npm run test:watch while developing)
npm run lint                                  # frontend: ESLint with the Angular rules, templates included
```

| Test project                        | What it covers                                                                                           |
| ----------------------------------- | -------------------------------------------------------------------------------------------------------- |
| `TaskManager.Domain.Tests`          | Entity invariants: required fields, length limits, normalisation, state after a failed update            |
| `TaskManager.Application.Tests`     | Business logic (`TaskService`, `AuthService`) with the data layer mocked, the order of the list included |
| `TaskManager.Infrastructure.Tests`  | Data access against a real SQL Server database built from the migrations; hashing; JWT issuing           |
| `TaskManager.Api.Tests`             | Controllers in isolation, error mapping, and end-to-end HTTP tests through `WebApplicationFactory`       |
| `frontend` (`*.spec.ts`)            | HTTP interceptors, session store and route guards, task rules (sorting, overdue), pages, form and modal  |

The business rules were developed test-first: the domain and application tests were written before the code
that makes them pass. Data-access and endpoint tests were written right after each piece, before moving on.
The build treats warnings as errors.

The data-access and end-to-end tests run against SQL Server itself rather than a stand-in provider. They create
and drop their own databases (`TaskManager_Tests_*`) on LocalDB; set `TASKMANAGER_TEST_SQLSERVER` to a server
connection string to run them against another instance. They carry the `SqlServer` category, so the filter above
runs everything else — domain, application, controllers, error mapping, hashing and tokens — on a machine with
no database at all.

For a coverage report: `dotnet test --collect:"XPlat Code Coverage"`.

To change the database schema, edit the entity configuration and add a migration:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/TaskManager.Infrastructure --startup-project src/TaskManager.Api --output-dir Persistence/Migrations
```

## Architecture

The backend follows Clean Architecture. Dependencies only point inwards, so the business rules
know nothing about HTTP, EF Core or JWT.

```
            ┌────────────────────┐
            │   TaskManager.Api  │  HTTP: controllers, error mapping, OpenAPI, composition root
            └─────────┬──────────┘
                      │ uses                       ┌─────────────────────────────┐
                      ▼                            │  TaskManager.Infrastructure │
            ┌────────────────────┐   implements    │  EF Core + SQL Server, JWT, │
            │    Application     │◄────────────────│  password hashing, seeding  │
            │ use cases + ports  │                 └─────────────────────────────┘
            └─────────┬──────────┘
                      ▼
            ┌────────────────────┐
            │       Domain       │  entities and their invariants — no dependencies at all
            └────────────────────┘
```

| Project          | Responsibility                                                                                                                                             | Depends on  |
| ---------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------- | ----------- |
| `Domain`         | `TaskItem` and `User`. They can only be created or changed through methods that enforce the rules, so an invalid entity cannot exist.                       | nothing     |
| `Application`    | The business logic layer: `TaskService`, `AuthService`, and the interfaces they need (`ITaskRepository`, `IUserRepository`, `IPasswordHasher`, `ITokenGenerator`). | Domain      |
| `Infrastructure` | The data access layer and other technical details: `AppDbContext`, repositories, migrations, JWT issuing and validation, password hashing, demo data.      | Application |
| `Api`            | Translates HTTP to use-case calls and back. Also the only place that wires everything together.                                                            | Application (and Infrastructure, only for dependency injection) |

```
src/
  TaskManager.Domain/           Entities, enums, DomainValidationException
  TaskManager.Application/      Tasks/, Auth/, Abstractions/ (ports), Exceptions/
  TaskManager.Infrastructure/   Persistence/ (DbContext, repositories, migrations, seeder), Authentication/
  TaskManager.Api/              Controllers/, ErrorHandling/, OpenApi/, Program.cs
tests/                          One test project per layer
frontend/src/app/
  api/                          error interceptor (HTTP failure → message for the user), token storage
  features/auth/                AuthStore (session), auth interceptor, route guards, login and sign-up pages
  features/tasks/               TasksStore (list), page, card, form, delete dialog, pure task rules
  shared/                       layout, modal, error alert, autofocus directive, form helpers
```

Each component is a folder with its `.ts`, `.html` and `.scss`; the global `styles.scss` only holds the design
tokens and the building blocks every screen shares (buttons, fields, cards).

## API

Two groups of endpoints. Every error is an [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) problem details
response (`application/problem+json`), including a missing token, an unknown route and a body that cannot be read.

**Auth API** — user creation, login, and one authorized endpoint

| Method | Route                | Auth      | Success              | Errors                             |
| ------ | -------------------- | --------- | -------------------- | ---------------------------------- |
| POST   | `/api/auth/register` | anonymous | `201` user           | `400` validation, `409` email taken |
| POST   | `/api/auth/login`    | anonymous | `200` token + user   | `401` invalid credentials          |
| GET    | `/api/auth/me`       | bearer    | `200` current user   | `401`                              |

**Tasks API** — CRUD over the caller's own tasks (all endpoints require a bearer token)

| Method | Route             | Success                  | Errors                       |
| ------ | ----------------- | ------------------------ | ---------------------------- |
| GET    | `/api/tasks`      | `200` list               | `401`                        |
| GET    | `/api/tasks/{id}` | `200` task               | `401`, `404`                 |
| POST   | `/api/tasks`      | `201` task + `Location`  | `400` validation, `401`      |
| PUT    | `/api/tasks/{id}` | `200` task               | `400` validation, `401`, `404` |
| DELETE | `/api/tasks/{id}` | `204`                    | `401`, `404`                 |

The exercise asks for "a second API" for users. I implemented it as a second, separate set of endpoints
(`AuthController`, backed by its own application service) inside the same host. Splitting it into a second
deployable service would add a token-sharing and deployment story that this scope does not need.

## Design decisions

**Kept simple on purpose**

- **Plain application services, no MediatR/CQRS, no AutoMapper, no generic repository.** Two services and two
  repositories are easier to read and to debug than the indirection those patterns bring at this size.
- **Request/response records live in the Application layer and are used directly by the controllers.**
  A separate set of API models would be identical today; it is a cheap change if the two ever need to differ.
- **Exceptions for business failures, mapped to HTTP in one place** (`GlobalExceptionHandler`).
  Controllers contain no `try/catch` and no validation — each action is one or two lines.
- **Validation has one home, the domain.** MVC's automatic "required" check is switched off, so a missing title
  and a blank one are caught by the same rule and get the same message. Model binding only rejects what cannot be
  read at all (broken JSON, an unknown status name), with a generic message instead of the serializer's own.
- **Frontend state without a library:** two injectable stores built on signals — `AuthStore` for the session and
  `TasksStore` for the list — instead of NgRx. The modal is the native `<dialog>` element.
- **Pages do the work, small components only show and ask.** `TasksPage` talks to the store; the card, the form
  and the delete dialog receive inputs and emit outputs, which keeps them easy to test and to reuse.
- **HTTP concerns live in two interceptors,** one that sends the token (to this application's API only) and ends
  an expired session, and one that turns any failed response into a message for the user. No component reads an
  HTTP status code.

**Data**

- **SQL Server through EF Core, with migrations.** LocalDB is the default so the project runs on a Windows
  development machine without credentials; any other instance is one configuration value away.
  Migrations are applied at startup, which suits a demo; in production I would run them as a deployment step.
- **Repositories sit behind interfaces owned by the Application layer**, so the database is a detail of
  Infrastructure. This was put to the test: the first version ran on SQLite, and moving to SQL Server meant changing
  the Infrastructure project (provider, migration, the duplicate-key check), configuration and the test fixtures —
  no business rule, use case or controller was touched.
- **Data-access tests use the real engine.** A stand-in provider would not reproduce SQL Server's unique-index
  errors or its date and time column types, which is exactly what those tests are there to check.
- **The order of the list is a business rule, so it lives in `TaskService`,** not in the query, and is unit-tested
  without a database. A user's list is small and not paged; with pagination the rule would move into the query.
  The browser applies the same order when a task is created or edited, so the list is not reloaded.
- **`DueDate` is a `DateOnly`** — a calendar day, not an instant — so it can never shift across timezones.
  Whether a task is *overdue* is decided in the browser because it depends on what day it is for the user.
- Timestamps are stored in UTC and marked as UTC when read back (`datetime2` carries no timezone).

**Security**

- **Every endpoint requires a token unless it says otherwise.** A fallback authorization policy makes anonymous
  access (sign-up and login) the exception that has to be declared, so a new endpoint is protected by default.
- **A task is always queried by `(userId, taskId)`.** The user id comes from the token's `sub` claim, never from
  the request. Someone else's task answers `404`, not `403`, so its existence is not revealed.
- **Passwords** are hashed with ASP.NET Core Identity's `PasswordHasher` (PBKDF2 with a per-password salt)
  rather than hand-written cryptography. Login gives the same answer for an unknown email and a wrong password,
  and does the same hashing work for both, so the response time does not tell them apart either.
  The request records leave the password out of `ToString()`, so logging one of them cannot leak it.
- **Emails are unique** case-insensitively. The service checks first, and the unique index catches the race
  between two simultaneous sign-ups; both paths end in the same `409`.
- **The JWT signing key** is required and must be at least 256 bits, or the API refuses to start. The key in
  `appsettings.Development.json` exists only so the demo runs out of the box; any other environment must provide
  `Jwt__Key` through an environment variable or a secret store.
- **The token is kept in `localStorage`**, which is simple but readable by injected scripts. For a production
  app I would move to an `HttpOnly` cookie or a short-lived token plus refresh token.
- In development the browser calls the API through the Angular dev-server proxy (`proxy.conf.json`), so both are
  on the same origin and no CORS policy is needed.

## What I would add next

- Server-side pagination and filtering once lists grow.
- Refresh tokens (or cookie sessions) and rate limiting on the auth endpoints.
- A CI pipeline (build, tests, lint) and a container image.
- A few browser-level end-to-end tests (Playwright) for the main flows.

## Generative AI

The answer to the GenAI part of the exercise — the prompt, a sample of the output, and how it was validated
and corrected — is in [docs/GENAI.md](docs/GENAI.md).
