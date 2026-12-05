# Quizmam — Repository Guide

Quizmam is a local-network vocabulary learning web app built with **ASP.NET Core 10**, **FastEndpoints**, **EF Core (SQLite)**, and a static **HTML + jQuery + Bootstrap 5** frontend.

## Repository Layout

- `Quizmam.slnx` — .NET solution (`src/Quizmam.Api` and `tests/Quizmam.Api.Tests`).
- `src/Quizmam.Api/` — ASP.NET Core 10 web host and API:
  - `Program.cs` — DI setup, automatic EF Core migration + language seeding on startup, static files, FastEndpoints, Swagger, `/api/health`, SPA fallback.
  - `Domain/Entities.cs` — EF Core entities (`User`, `Language`, `Collection`, `WordPair`, `TestSession`, `TestAnswer`, `WordMistakeStat`).
  - `Infrastructure/AppDbContext.cs`, `DbSeeder.cs` — SQLite DbContext, indexes/cascade rules, default language seeding (`Polski`, `Angielski`).
  - `Migrations/` — EF Core migrations.
  - `Common/` — Shared helpers (`AnswerEvaluationService`, `CurrentUserCookie`, `ProblematicWordScore`).
  - `Features/` — Vertical-slice FastEndpoints grouped by area (`Users`, `Languages`, `Collections`, `Learning`).
  - `wwwroot/` — **Active frontend** served directly by ASP.NET Core (`index.html`, `app.js`, `styles.css`, UMD helper scripts, and offline vendored Bootstrap 5 / Bootstrap Icons / jQuery in `wwwroot/vendor/`).
  - `ClientApp/` — **Legacy React + Vite + MUI frontend (unused)**. Not built by `Dockerfile` or `Quizmam.Api.csproj`. Do not edit unless explicitly asked.
- `tests/Quizmam.Api.Tests/` — xUnit backend unit tests (.NET 10).
- `tests/*.test.cjs` — Node.js unit tests for pure frontend helper modules in `wwwroot/`.
- `docs/superpowers/specs/` & `docs/superpowers/plans/` — Feature design specs and implementation plans.
- `Dockerfile`, `docker-compose.yml` — Containerized LAN deployment.

## Build, Run & Test Commands

```powershell
# Run API + static frontend locally (Development uses SQLite quizmam.dev.db)
# Default launchSettings URLs: http://localhost:5298 and https://localhost:7237
dotnet run --project src\Quizmam.Api\Quizmam.Api.csproj

# Run .NET backend tests
dotnet test tests\Quizmam.Api.Tests\Quizmam.Api.Tests.csproj

# Run Node.js frontend helper tests (uses built-in node:test, no npm install needed)
node --test tests\*.test.cjs

# Add a new EF Core migration (migrations run automatically on app startup)
dotnet ef migrations add <MigrationName> --project src\Quizmam.Api

# Build and run in Docker (LAN deployment: host port 8081 -> container 8080, DB in /data/quizmam.db)
docker compose up --build -d
```

## Backend Architecture & Conventions

- **Vertical slices with FastEndpoints**: Group related endpoints, request/response records, and `FluentValidation` `Validator<T>` classes in `src/Quizmam.Api/Features/<Area>/`.
- **Authentication / Current User**: Lightweight LAN user model with no passwords. `CurrentUserCookie` (`quizmam_user`, `HttpOnly`, `SameSite=Lax`, `Secure=false`, 30-day expiry) stores the active `User.Id`. Endpoints call `AllowAnonymous()` in `Configure()` and check `CurrentUserCookie.Read(HttpContext.Request)` manually, returning `401 Unauthorized` when missing and `403 Forbidden` when modifying another user's collection.
- **Database**: SQLite via EF Core (`DefaultConnection`: `quizmam.dev.db` in Development, `/data/quizmam.db` in Production/Docker). Unique constraints exist on `User.Name`, `Language.Name`, `(Collection.OwnerId, Collection.Name)`, and `(WordMistakeStat.UserId, WordMistakeStat.WordPairId)`.
- **Answer evaluation (`Common/AnswerEvaluationService.cs`)**: Trims and lowercases both strings. Exact match = `Correct`, Levenshtein distance `1` = `Typo` (diacritics count as distinct characters, e.g., `lód` vs `lod` is `Typo`), distance `> 1` = `Wrong`.
- **Problematic word score (`Common/ProblematicWordScore.cs`)**: `(wrongCount * 2) + typoCount`.

### API Endpoints

| Method & Route | Purpose |
| :--- | :--- |
| `GET /api/health` | Health check (`{ status: "ok" }`) |
| `GET /api/users` | List all users |
| `POST /api/users/select-or-create` | Select existing or create user, set cookie |
| `POST /api/users/switch` | Switch active user cookie |
| `GET /api/users/me` | Current user from cookie (`404` if none/invalid) |
| `POST /api/users/logout` | Clear user cookie (`204`) |
| `GET /api/languages` | List available languages |
| `GET /api/collections?scope=my\|all` | List collections with pair/test counts and average score |
| `POST /api/collections` | Create collection (requires >= 2 complete word pairs, unique name per owner) |
| `GET /api/collections/{id:guid}` | Collection details and ordered word pairs |
| `PUT /api/collections/{id:guid}` | Update collection (owner only; requires >= 2 complete pairs) |
| `DELETE /api/collections/{id:guid}` | Delete collection (owner only) |
| `POST /api/learning/evaluate` | Evaluate single manual-practice answer (`source-to-target` / `target-to-source`) |
| `POST /api/tests/submit` | Grade and persist a full `TestSession`, `TestAnswers`, and `WordMistakeStats` |
| `GET /api/tests/collections/{id:guid}/stats` | Aggregate test statistics for a collection |
| `GET /api/practice/problematic?limit=10\|20\|30` | Top problematic words for current user |

## Frontend Architecture & Conventions (`src/Quizmam.Api/wwwroot/`)

- **Zero build step**: Served directly from `wwwroot/` with offline vendored Bootstrap 5, Bootstrap Icons, and jQuery (`wwwroot/vendor/`) so the app works on a LAN without internet access.
- **State & Rendering**: `app.js` maintains a single `state` object, renders Bootstrap modals/views via jQuery, and uses delegated `$(document).on(...)` handlers. Use `api()` (`fetch` with `credentials: 'include'`) for API calls, and always sanitize interpolated text with `escapeHtml()` / `escapeAttribute()`.
- **Practice Modes**:
  - `manual` — Queue-based translation drill; incorrect/typo words re-queue until answered correctly. Session state persists in `localStorage` (`quizmam:last-manual-session`).
  - `cards` — Flashcard review; click or press `Space` to flip (speaks revealed translation via Web Speech API), press `Enter` for next card.
  - `test` — All pairs in one form, graded and saved via `POST /api/tests/submit`.
- **Speech Synthesis (TTS)**: Uses `window.speechSynthesis`; selected voice persists in `localStorage` (`quizmam:selected-voice`), defaulting to `pl-PL` / `en-US` based on language name.
- **Testable Helper Pattern**: Extract pure UI logic into UMD-wrapped modules in `wwwroot/` (see `card-flip.js`, `wizard-pairs.js`, `manual-practice-display.js`) that export to `module.exports` in Node and attach to `globalThis` in the browser. Load them via `<script>` tags in `index.html` before `app.js`, and cover them with `node:test` suites in `tests/<name>.test.cjs`.

## Known Gotchas

- **Do not edit `ClientApp/`** for normal UI work — the live UI is `src/Quizmam.Api/wwwroot/`.
- **Updating a collection replaces all `WordPairs`**: `UpdateCollectionEndpoint` removes existing `WordPairs` and inserts new rows with new GUIDs, which cascades deletes to related `TestAnswers` and `WordMistakeStats`.
- **`EvaluateAnswerEndpoint` persistence**: `EvaluateAnswerEndpoint` calls `LearningStats.UpsertMistakeStatAsync` without calling `SaveChangesAsync` afterwards; keep this in mind if working on manual-practice mistake tracking.
- **CI workflow**: `.github/workflows/dotnet.yml` currently pins `dotnet-version: 8.0.x` even though the projects target `net10.0`.
