# Generative AI tools — task management API

The exercise describes a REST API for a task management system: CRUD over tasks that have a title,
description, status and due date, each belonging to a user. That is the domain of this repository, and its
backend was built with **Claude Code**. So the sample output and the corrections below are real and can be
checked in the code and in the test suite.

## 1. The prompt

This is the prompt I would give the tool to generate the Tasks API. Most of it is not about *what* to build
but about boundaries and proof: what to leave out, where each rule must live, and how each step has to be
demonstrated before the next one starts.

```text
You are helping me build the backend of a small task-management system.
Work in small steps and prove each one before moving on.

## Goal
A REST API where an authenticated user manages their own tasks (create, read, update, delete).

## Stack
.NET 10, ASP.NET Core Web API with controllers, EF Core + SQL Server, xUnit + NSubstitute.

## Architecture
Clean Architecture, four projects, dependencies pointing inwards only:
- Domain: entities and their invariants. No dependencies.
- Application: use cases and the interfaces they need (repositories, clock).
- Infrastructure: EF Core, migrations, repositories.
- Api: controllers and error mapping only.
Do not add MediatR, AutoMapper, a generic repository, or any abstraction "for the future".
If a requirement below does not need it, leave it out.

## Domain
- Task: id (GUID), title (required, max 100), description (optional, max 1000),
  status (Todo | InProgress | Done), due_date (optional calendar date, no time),
  created/updated timestamps in UTC.
- Every task belongs to exactly one user. A basic User (id, name, email, password hash) already exists.

## Behaviour
- GET /api/tasks, GET /api/tasks/{id}, POST /api/tasks, PUT /api/tasks/{id}, DELETE /api/tasks/{id}.
- Every endpoint requires a JWT bearer token. The user id comes from the token's `sub` claim,
  never from the body or the URL.
- A user can only see and change their own tasks. Someone else's task returns 404, not 403.
- Validation lives in the domain, not in controllers or attributes. Report all invalid fields at once.
- Errors are RFC 9457 problem details: 400 with per-field errors, 401, 404.
  Never expose exception messages or stack traces.
- 200 for reads and updates, 201 with a Location header for creates, 204 for deletes.

## How to work
1. Start with the Domain. Write its unit tests first and show them failing before you implement.
2. Then Application, Infrastructure and Api, in that order, each with tests:
   repositories against a real SQL Server database (LocalDB), endpoints through WebApplicationFactory.
3. After every step run the build with warnings as errors and the whole test suite.
   Do not continue while anything is red.
4. Check package versions and framework APIs against the registry and the compiler, not from memory.
5. List every assumption you made and every place where you were unsure. Do not invent requirements.

## Out of scope
Pagination, refresh tokens, roles, soft delete, caching.
```

Why it is written this way:

- **Constraints before features.** Left alone, a model tends to add layers and libraries. Naming what is *not*
  wanted is the cheapest way to avoid reviewing code that should not exist.
- **Security rules stated as behaviour** ("user id from the token", "404 for someone else's task"), because
  these are precisely the things generated CRUD code gets wrong while still looking correct.
- **A definition of done for every step** (tests first, build and suite green), so the output arrives with evidence.
- **"Tell me what you assumed"** turns silent guesses into something I can review.

## 2. Output — a representative sample

The full result is in [`src/`](../src) and [`tests/`](../tests). Three excerpts show its shape.

The use case layer ([`TaskService.cs`](../src/TaskManager.Application/Tasks/TaskService.cs)) — no HTTP, no EF Core:

```csharp
public async Task<TaskResponse> UpdateAsync(Guid userId, Guid taskId, SaveTaskRequest request, CancellationToken cancellationToken = default)
{
    var task = await GetOwnedTaskAsync(userId, taskId, cancellationToken);

    task.Update(request.Title, request.Description, request.Status, request.DueDate, UtcNow);
    await taskRepository.UpdateAsync(task, cancellationToken);

    return TaskResponse.From(task);
}

// A task owned by someone else is reported as "not found" so its existence is not revealed.
private async Task<TaskItem> GetOwnedTaskAsync(Guid userId, Guid taskId, CancellationToken cancellationToken) =>
    await taskRepository.GetByIdAsync(userId, taskId, cancellationToken)
    ?? throw new NotFoundException($"Task '{taskId}' was not found.");
```

The controller ([`TasksController.cs`](../src/TaskManager.Api/Controllers/TasksController.cs)) — only HTTP concerns:

```csharp
[HttpPost]
[ProducesResponseType<TaskResponse>(StatusCodes.Status201Created, Json)]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
public async Task<ActionResult<TaskResponse>> Create(SaveTaskRequest request, CancellationToken cancellationToken)
{
    var task = await taskService.CreateAsync(User.GetUserId(), request, cancellationToken);

    return CreatedAtAction(nameof(Get), new { id = task.Id }, task);
}
```

And one of the end-to-end tests that hold it to the prompt
([`TasksEndpointsTests.cs`](../tests/TaskManager.Api.Tests/Integration/TasksEndpointsTests.cs)):

```csharp
[Fact]
public async Task AnotherUsersTask_CannotBeReadChangedOrDeleted()
{
    var owner = await factory.CreateClientForNewUserAsync();
    var intruder = await factory.CreateClientForNewUserAsync();
    var task = await CreateTaskAsync(owner, ValidTask);
    await CreateTaskAsync(intruder, ValidTask with { Title = "Intruder's own" });

    var read = await intruder.GetAsync($"/api/tasks/{task.Id}");
    var update = await intruder.PutAsJsonAsync($"/api/tasks/{task.Id}", ValidTask with { Title = "Hacked" }, ApiClientExtensions.ApiJsonOptions);
    var delete = await intruder.DeleteAsync($"/api/tasks/{task.Id}");

    Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    Assert.Equal(task, await GetTaskAsync(owner, task.Id));
}
```

## 3. How the output was validated

Nothing was accepted because it looked right; each claim had to be demonstrated.

1. **Tests are the contract.** 168 backend tests and 72 frontend tests, one test project per layer. The domain
   and application tests were written before the code they exercise.
2. **Framework behaviour is tested, not assumed.** The integration tests boot the real application
   (routing, JWT validation, model binding, error handling, EF Core migrations) against a real SQL Server database.
   Things a model will confidently describe — that a missing token gives 401, that an unknown enum value gives
   400, that timestamps come back from the database as UTC — each have a test.
3. **Versions and APIs were checked at the source.** A model's knowledge has a cutoff. Package versions were
   read from the NuGet and npm registries, and the project was scaffolded with the current templates, which
   had moved on from what the model would have written from memory.
4. **Warnings are errors** in the backend build, and the frontend passes its linter and the TypeScript compiler.
5. **The application was run and used** in a browser, on desktop and mobile widths, watching the
   browser console and the API log. Most of the corrections in the first table below came from this step — tests
   written by the same author as the code share its blind spots.
6. **Review against a checklist** of where generated code usually goes wrong:
   layer leaks (EF Core or HTTP types in the inner layers), identity taken from client input,
   swallowed exceptions, tests that cannot fail, and code nobody asked for.
7. **A second pass once everything worked.** The finished code was read again, file by file, against the
   exercise and against the prompt above, asking of every rule: *which test fails if this line goes away?*
   Where the answer was "none", the test was written first and seen failing. Removing the task-id condition
   from the repository query, for example, broke no data-access test; now it breaks four.

## 4. What was corrected or improved

| Found by | Problem in the first version | Fix |
| --- | --- | --- |
| Reviewing the choices | The tool picked SQLite because it needs no setup. Convenient, but not the database I work with or would deploy. | Moved to SQL Server. The change stayed inside Infrastructure, configuration and the test fixtures, and the data-access tests now run on the real engine. |
| Reviewing the choices | The tool picked a newer API reference UI (Scalar) that showed promotional prompts while I was testing it. | Replaced by Swagger UI on top of the same generated OpenAPI document. |
| Reviewing the choices | The tool built the frontend in React, the first framework the exercise mentions. I work with Angular, and I have to be able to explain and change this code. | Rewritten in Angular 22: same screens, same rules, same test cases. The API was not touched, and the browser checks below were repeated on the new version. |
| Running the frontend tests | The test environment (jsdom) has no modal API for `<dialog>`. Angular logged the error, but every test still passed: the suite was green while the dialog never opened. | Added the missing piece to the test setup, and a test for the modal that fails if the dialog is not opened. |
| Using the app after the database change | A browser holding a token for an account that no longer existed was sent to the login page, but the dead token stayed in storage and kept being sent. | The stored token is dropped as soon as the API stops recognising it. |
| Using the app | Tasks were sorted by due date only, so old finished tasks appeared at the top. | Changed the rule to open tasks first. Done test-first: a failing repository test and a failing frontend test, then the query and the client-side sort. |
| Using the app | The "new task" dialog opened with focus on the close button instead of the first field. | A small directive (`appAutofocus`) marks the element that receives focus when a page or a dialog appears. |
| Browser console | That directive also set the native `autofocus` attribute, and Chrome logged a line on every page load saying its own autofocus had been blocked. Removing the attribute brought the previous problem back: the field was asked to take focus before the dialog was open. | The directive only calls `focus()`, and the modal opens in an earlier render phase. Done test-first: the new modal test failed until the order was fixed. |
| Using the app | Dates were formatted in the browser's locale inside an English interface. | Fixed locale, with a test. |
| Mobile viewport | The header wrapped onto two lines on narrow screens. | CSS fix. |
| Browser console | A title made only of spaces was caught by the API but not by the form, leaving a `400` in the console. | Added the check to the form as well. The server rule stays: the client check is for the user, the server check is for safety. |
| Reading the tests | One assertion in the error-handler tests compared a value with itself in one branch, so it could never fail. | Replaced by a separate test with a real expectation. |
| Reading the code | The rule "the API must not start with a weak signing key" existed but nothing proved it. | Added `StartupTests`. |

The second pass over the finished code (step 7 above) found things that every earlier check had let through:

| Found by | Problem | Fix |
| --- | --- | --- |
| Comparing with the prompt | The prompt puts validation in the domain, but a request *without* a title never got there: MVC rejected it first, with a different error from the one a blank title gets. | MVC's automatic "required" check is switched off, so a missing field and a blank one get the same error from the same rule. |
| Comparing with the prompt | The prompt says never to expose exception messages, yet an unknown status name or a malformed date was answered with the JSON serializer's own message, which names internal types. | Those messages are no longer sent; the client gets a generic one. |
| Comparing with the prompt | Sign-up reported an invalid password and an invalid name or email in separate attempts, not all at once, and hashed the password before knowing the rest was valid. | Every invalid field is reported together, before anything is hashed or queried. |
| Comparing with the README | It said errors are always problem details, but a missing token and an unknown route were answered with an empty body. | Empty error responses now get a problem details body. |
| Reading the code | An endpoint was only protected if someone remembered to put `[Authorize]` on it. | A fallback policy requires a token everywhere; anonymous access has to be declared. |
| Reading the OpenAPI document | Every operation showed the padlock, login and sign-up included, and error responses were documented as plain `application/json`. | The token requirement is declared per operation, only where it applies (a test reads the document), and each response declares its real content type. |
| Reading the code | Login answered at once for an unknown email but verified a hash for a known one, so the response time could tell which emails are registered. | An unknown email now costs the same hashing work. |
| Reading the code | The sign-up and login request records printed the password in their `ToString()`, one careless log line away from a leak. | The records leave the password out. |
| Removing a condition to see which test fails | Deleting the task-id filter from the repository query broke no data-access test: none of them asked for one task among several of the same user. | Tests with several tasks per user; the same change now fails four of them. |
| Reading the code | The order of the list, a business rule, was written in the SQL query, so it could only be tested with a database. | Moved to `TaskService` and unit-tested there; the repository just returns the user's tasks. |
| Reading the code | The login card and the delete dialog received their title through an input named `title`, which is also the HTML attribute browsers show as a tooltip, here over the whole card. | Renamed to `heading`, with a test that fails if the attribute comes back. |
| Reading the code | Closing a dialog left the keyboard focus on nothing. A dialog could be closed while its save was still on its way, and the answer then acted on whichever dialog was open. A task created under a filter that hides it seemed to vanish. | Focus returns to whatever opened the dialog, closing waits for the pending answer, and the filter goes back to *All* when it would hide the new task. Each one test-first. |
| Reading the code | The browser attached the token to every outgoing request, whatever the host, and an expired session sent the user to the login page without a word. | The token only goes to this application's `/api/`, and the login page says that the session expired. |
| Reading the code | Many comments repeated what the code already said, and some names needed them (`details`, `FindAsync`, `register`). | Names say what things are (`validationErrors`, `GetOwnedTaskAsync`, `registerAndLogIn`); the comments that are left explain a *why*. |

## 5. Edge cases, authentication and validation

| Concern | How it is handled | Where it is tested |
| --- | --- | --- |
| Blank, whitespace-only or missing title, over-long text, unknown status (as text or as a number), malformed date | The rules live in the entity itself, so no code path can save an invalid task; all invalid fields are reported together as a `400` with per-field errors, and a missing field gets the same error as a blank one. What cannot be read at all (an unknown status name, a date like "next week", broken JSON) is rejected by model binding, also with `400` and without the serializer's own message. | `TaskItemTests`, `TasksEndpointsTests.Create_WithoutTitle_Returns400WithTheSameErrorAsABlankTitle`, `TasksEndpointsTests.Create_WithUnreadableBody_Returns400WithoutExposingSerializerDetails` |
| Failed update | The entity validates before changing anything, so it is never left half-updated. | `TaskItemTests.Update_WithInvalidData_ThrowsAndKeepsCurrentState` |
| Access to another user's task | Every query filters by `(userId, taskId)`; the id comes from the token. The answer is `404`. | `TaskRepositoryTests`, `TasksEndpointsTests.AnotherUsersTask_CannotBeReadChangedOrDeleted` |
| Missing, malformed, expired or wrongly signed token; a token from another issuer or for another audience | `401` with a problem details body; issuer, audience, lifetime and signature are validated. Every endpoint requires a token unless it is declared anonymous. | `TokenValidationTests`, `TasksEndpointsTests.AnyEndpoint_WithoutToken_Returns401`, `JwtTokenGeneratorTests` |
| Password storage | PBKDF2 with a per-password salt through ASP.NET Core Identity's hasher. Length limited to 8–128 characters. The request records leave the password out of `ToString()`, so it cannot end up in a log. | `PasswordHasherTests`, `AuthServiceTests`, `AuthRequestsTests` |
| Account enumeration at login | Unknown email and wrong password produce the same `401` and message, after the same hashing work. | `AuthEndpointsTests.Login_WithUnknownEmail_Returns401WithTheSameMessageAsAWrongPassword`, `AuthServiceTests.LoginAsync_WithUnknownEmail_StillDoesTheWorkOfAPasswordCheck` |
| Duplicate email, including different casing and two simultaneous sign-ups | Emails are normalised; the service checks, and the unique index is the final guard. Both give `409`. | `AuthServiceTests`, `UserRepositoryTests.AddAsync_WhenEmailIsAlreadyStored_ThrowsEmailAlreadyRegistered` |
| Dates and timezones | The due date is a `DateOnly`; timestamps are UTC end to end. | `TaskRepositoryTests.GetByIdAsync_ReturnsTimestampsAsUtc` |
| Unexpected failures | `500` with a generic message; details go to the log, never to the client. | `GlobalExceptionHandlerTests` |
| Weak or missing signing key | The API refuses to start. | `StartupTests` |
| Expired session in the browser | A `401` on a request that carried a token logs the user out and returns them to the login page, which says that the session expired. The token is only ever sent to this application's own API. | `auth-interceptor.spec.ts`, `auth-store.spec.ts`, `login-page.spec.ts` |

Known limits, left out on purpose and listed in the README: no pagination, no refresh tokens, no rate limiting
on the auth endpoints, and the token is stored in `localStorage`.
