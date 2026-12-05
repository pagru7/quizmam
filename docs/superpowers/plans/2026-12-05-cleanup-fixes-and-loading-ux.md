# Cleanup, Bug Fixes & Loading UX Implementation Plan

> **For agentic workers:** Implement this plan task-by-task in order. Steps use checkbox (`- [ ]`) syntax for tracking. Follow the exact file paths, signatures, and snippets below.

**Goal:** Remove the unused React/Vite `ClientApp/` and leftover Vite assets, preserve `WordPair` IDs (and related stats) on collection updates, fix missing `SaveChangesAsync` in `EvaluateAnswerEndpoint`, update CI to `.NET 10` + Node tests, add loading spinners with double-submit protection across the frontend, and update `AGENTS.md`.

**Architecture:**
- Backend (`src/Quizmam.Api/`): ASP.NET Core 10 + FastEndpoints + EF Core (SQLite).
- Frontend (`src/Quizmam.Api/wwwroot/`): Static HTML + jQuery + Bootstrap 5 with UMD helper modules tested via Node's built-in `node:test`.
- Backend tests (`tests/Quizmam.Api.Tests/`): xUnit on `.NET 10` using SQLite in-memory (`DataSource=:memory:`) where DB persistence is tested.

## Global Constraints

- Do not add any new NuGet or npm packages.
- Do not add a frontend build step; keep all frontend code directly runnable from `src/Quizmam.Api/wwwroot/`.
- Do not modify `Migrations/`; none of these changes alter the database schema.
- Do not leave any app or server running in the background.
- Do not commit without the user's explicit confirmation.

---

## File Map

- **Delete:** `src/Quizmam.Api/ClientApp/` (entire directory)
- **Delete:** `src/Quizmam.Api/wwwroot/assets/index-BIM2Fug_.js`, `src/Quizmam.Api/wwwroot/assets/index-DyKjKTLa.css` (and empty `wwwroot/assets/`), `src/Quizmam.Api/wwwroot/favicon.svg`, `src/Quizmam.Api/wwwroot/icons.svg`
- **Modify:** `src/Quizmam.Api/Features/Collections/CollectionEndpoints.cs` — add optional `Guid? Id = null` to `WordPairInput`, add `CollectionWordPairUpdater.ApplyPairs(...)`, use it in `UpdateCollectionEndpoint`.
- **Modify:** `src/Quizmam.Api/Features/Learning/LearningAndTestsEndpoints.cs` — call `await dbContext.SaveChangesAsync(ct);` after `UpsertMistakeStatAsync` in `EvaluateAnswerEndpoint`; make `LearningStats` `public static` for testing.
- **Create:** `tests/Quizmam.Api.Tests/Learning/LearningStatsPersistenceTests.cs` — SQLite in-memory tests for mistake stat persistence and `WordPair` ID preservation on update.
- **Modify:** `.github/workflows/dotnet.yml` — bump `dotnet-version` to `10.0.x` and run `node --test tests/*.test.cjs`.
- **Create:** `src/Quizmam.Api/wwwroot/async-busy.js` — UMD helper for keyed exclusive async execution (double-submit guard) and global loading counter.
- **Create:** `tests/async-busy.test.cjs` — Node unit tests for `async-busy.js`.
- **Modify:** `src/Quizmam.Api/wwwroot/index.html` — add `#loadingOverlay` and load `/async-busy.js` before `/app.js`.
- **Modify:** `src/Quizmam.Api/wwwroot/styles.css` — add `.loading-overlay` styles.
- **Modify:** `src/Quizmam.Api/wwwroot/app.js` — preserve pair `id` in edit wizard, add `setButtonBusy` + delayed loading overlay, wrap async UI actions with `busyTracker.runExclusive(...)`.
- **Modify:** `AGENTS.md` — remove resolved gotchas and legacy `ClientApp/` notes; document `async-busy.js`.

---

### Task 1: Remove Unused `ClientApp/` and Leftover Vite Assets

**Files:**
- Delete: `src/Quizmam.Api/ClientApp/`
- Delete: `src/Quizmam.Api/wwwroot/assets/`
- Delete: `src/Quizmam.Api/wwwroot/favicon.svg`
- Delete: `src/Quizmam.Api/wwwroot/icons.svg`

- [ ] **Step 1: Remove `src/Quizmam.Api/ClientApp/` and unused Vite outputs in `wwwroot/`**

Run in PowerShell:

```powershell
Remove-Item -Recurse -Force src\Quizmam.Api\ClientApp
Remove-Item -Recurse -Force src\Quizmam.Api\wwwroot\assets
Remove-Item -Force src\Quizmam.Api\wwwroot\favicon.svg, src\Quizmam.Api\wwwroot\icons.svg
```

- [ ] **Step 2: Verify no remaining references exist in active code**

Run:

```powershell
Select-String -Path src\Quizmam.Api\wwwroot\index.html,src\Quizmam.Api\wwwroot\app.js,src\Quizmam.Api\wwwroot\styles.css,src\Quizmam.Api\Quizmam.Api.csproj,Dockerfile -Pattern 'ClientApp|index-BIM2Fug|index-DyKjKTLa|favicon\.svg|icons\.svg'
```

Expected: no output.

---

### Task 2: Fix `EvaluateAnswerEndpoint` Persistence & Preserve `WordPair` IDs on Update

**Files:**
- Modify: `src/Quizmam.Api/Features/Learning/LearningAndTestsEndpoints.cs`
- Modify: `src/Quizmam.Api/Features/Collections/CollectionEndpoints.cs`
- Create: `tests/Quizmam.Api.Tests/Learning/LearningStatsPersistenceTests.cs`

- [ ] **Step 1: Fix missing `SaveChangesAsync` in `EvaluateAnswerEndpoint`**

In `src/Quizmam.Api/Features/Learning/LearningAndTestsEndpoints.cs`, update lines 53–56 in `EvaluateAnswerEndpoint.HandleAsync`:

```csharp
        if (outcome != AnswerOutcome.Correct)
        {
            await LearningStats.UpsertMistakeStatAsync(dbContext, currentUserId.Value, wordPair.Id, outcome, ct);
            await dbContext.SaveChangesAsync(ct);
        }
```

And change `internal static class LearningStats` (line 232) to `public static class LearningStats` so backend tests can verify it directly.

- [ ] **Step 2: Add optional `Id` to `WordPairInput` and diff `WordPairs` by `Id` on update**

In `src/Quizmam.Api/Features/Collections/CollectionEndpoints.cs`:

1. Update line 10:

```csharp
public sealed record WordPairInput(string SourceText, string TargetText, Guid? Id = null);
```

2. In `UpdateCollectionEndpoint.HandleAsync`, preserve `x.Id` when building `cleanPairs`:

```csharp
        var cleanPairs = req.Pairs
            .Select(x => new WordPairInput((x.SourceText ?? string.Empty).Trim(), (x.TargetText ?? string.Empty).Trim(), x.Id))
            .Where(x => x.SourceText.Length > 0 && x.TargetText.Length > 0)
            .ToList();
```

3. Replace the `dbContext.WordPairs.RemoveRange(collection.WordPairs);` and `for` loop in `UpdateCollectionEndpoint.HandleAsync` with:

```csharp
        CollectionWordPairUpdater.ApplyPairs(dbContext, collection, cleanPairs);
```

4. Add `CollectionWordPairUpdater` at the bottom of `src/Quizmam.Api/Features/Collections/CollectionEndpoints.cs`:

```csharp
public static class CollectionWordPairUpdater
{
    public static void ApplyPairs(AppDbContext dbContext, Collection collection, IReadOnlyList<WordPairInput> cleanPairs)
    {
        // Snapshot existing pairs before adding new rows so EF Core relationship fixup
        // does not cause newly added WordPairs to be included in the removal list.
        var existingById = collection.WordPairs.ToDictionary(x => x.Id);
        var retainedIds = new HashSet<Guid>();

        for (var i = 0; i < cleanPairs.Count; i++)
        {
            var input = cleanPairs[i];
            if (input.Id.HasValue && existingById.TryGetValue(input.Id.Value, out var existing) && retainedIds.Add(existing.Id))
            {
                existing.SourceText = input.SourceText;
                existing.TargetText = input.TargetText;
                existing.SortOrder = i;
            }
            else
            {
                dbContext.WordPairs.Add(new WordPair
                {
                    CollectionId = collection.Id,
                    SourceText = input.SourceText,
                    TargetText = input.TargetText,
                    SortOrder = i
                });
            }
        }

        var toRemove = existingById.Values.Where(x => !retainedIds.Contains(x.Id)).ToList();
        if (toRemove.Count > 0)
        {
            dbContext.WordPairs.RemoveRange(toRemove);
        }
    }
}
```

- [ ] **Step 3: Add backend persistence tests using SQLite in-memory**

Create `tests/Quizmam.Api.Tests/Learning/LearningStatsPersistenceTests.cs`:

```csharp
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Quizmam.Api.Common;
using Quizmam.Api.Domain;
using Quizmam.Api.Features.Collections;
using Quizmam.Api.Features.Learning;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Tests.Learning;

public class LearningStatsPersistenceTests
{
    private static async Task<(SqliteConnection Connection, AppDbContext Db, User User, Collection Collection, WordPair FirstPair, WordPair SecondPair)> CreateSeededContextAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var user = new User { Name = "Tester" };
        var sourceLang = new Language { Name = "Polski" };
        var targetLang = new Language { Name = "Angielski" };
        var collection = new Collection
        {
            Name = "Basics",
            Owner = user,
            SourceLanguage = sourceLang,
            TargetLanguage = targetLang
        };
        var firstPair = new WordPair { Collection = collection, SourceText = "kot", TargetText = "cat", SortOrder = 0 };
        var secondPair = new WordPair { Collection = collection, SourceText = "pies", TargetText = "dog", SortOrder = 1 };

        db.AddRange(user, sourceLang, targetLang, collection, firstPair, secondPair);
        await db.SaveChangesAsync();

        return (connection, db, user, collection, firstPair, secondPair);
    }

    [Fact]
    public async Task UpsertMistakeStatAsync_WhenSaved_PersistsAndIncrementsCounts()
    {
        var (connection, db, user, _, firstPair, _) = await CreateSeededContextAsync();
        await using var _conn = connection;
        await using var _db = db;

        await LearningStats.UpsertMistakeStatAsync(db, user.Id, firstPair.Id, AnswerOutcome.Wrong, CancellationToken.None);
        await db.SaveChangesAsync();

        await LearningStats.UpsertMistakeStatAsync(db, user.Id, firstPair.Id, AnswerOutcome.Typo, CancellationToken.None);
        await db.SaveChangesAsync();

        var saved = await db.WordMistakeStats.AsNoTracking()
            .SingleAsync(x => x.UserId == user.Id && x.WordPairId == firstPair.Id);

        Assert.Equal(1, saved.WrongCount);
        Assert.Equal(1, saved.TypoCount);
    }

    [Fact]
    public async Task ApplyPairs_PreservesExistingWordPairIdsAndMistakeStats_WhileAddingAndRemovingPairs()
    {
        var (connection, db, user, collection, firstPair, secondPair) = await CreateSeededContextAsync();
        await using var _conn = connection;
        await using var _db = db;

        await LearningStats.UpsertMistakeStatAsync(db, user.Id, firstPair.Id, AnswerOutcome.Wrong, CancellationToken.None);
        await LearningStats.UpsertMistakeStatAsync(db, user.Id, secondPair.Id, AnswerOutcome.Typo, CancellationToken.None);
        await db.SaveChangesAsync();

        var loaded = await db.Collections.Include(x => x.WordPairs).SingleAsync(x => x.Id == collection.Id);
        CollectionWordPairUpdater.ApplyPairs(db, loaded,
        [
            new WordPairInput("kotek", "kitty", firstPair.Id),
            new WordPairInput("dom", "house", null)
        ]);
        await db.SaveChangesAsync();

        var pairs = await db.WordPairs.AsNoTracking()
            .Where(x => x.CollectionId == collection.Id)
            .OrderBy(x => x.SortOrder)
            .ToListAsync();

        Assert.Equal(2, pairs.Count);
        Assert.Equal(firstPair.Id, pairs[0].Id);
        Assert.Equal("kotek", pairs[0].SourceText);
        Assert.Equal("kitty", pairs[0].TargetText);
        Assert.Equal(0, pairs[0].SortOrder);

        Assert.NotEqual(secondPair.Id, pairs[1].Id);
        Assert.Equal("dom", pairs[1].SourceText);
        Assert.Equal("house", pairs[1].TargetText);
        Assert.Equal(1, pairs[1].SortOrder);

        var remainingStats = await db.WordMistakeStats.AsNoTracking().ToListAsync();
        var preservedStat = Assert.Single(remainingStats);
        Assert.Equal(firstPair.Id, preservedStat.WordPairId);
        Assert.Equal(1, preservedStat.WrongCount);
    }
}
```

- [ ] **Step 4: Run .NET tests**

Run:

```powershell
dotnet test tests\Quizmam.Api.Tests\Quizmam.Api.Tests.csproj
```

Expected: all tests PASS (including the 2 new tests).

---

### Task 3: Update GitHub Actions CI Workflow

**Files:**
- Modify: `.github/workflows/dotnet.yml`

- [ ] **Step 1: Update `.github/workflows/dotnet.yml` to `.NET 10` and add frontend unit tests**

Replace `.github/workflows/dotnet.yml` content with:

```yaml
# This workflow will build a .NET project
# For more information see: https://docs.github.com/en/actions/automating-builds-and-tests/building-and-testing-net

name: .NET

on:
  push:
    branches: [ "main" ]
  pull_request:
    branches: [ "main" ]

jobs:
  build:

    runs-on: ubuntu-latest

    steps:
    - uses: actions/checkout@v4
    - name: Setup .NET
      uses: actions/setup-dotnet@v4
      with:
        dotnet-version: 10.0.x
    - name: Restore dependencies
      run: dotnet restore
    - name: Build
      run: dotnet build --no-restore
    - name: Test backend
      run: dotnet test --no-build --verbosity normal
    - name: Test frontend helpers
      run: node --test tests/*.test.cjs
```

---

### Task 4: Add Tested `async-busy.js` Helper for Double-Submit Guard & Loading Counter

**Files:**
- Create: `tests/async-busy.test.cjs`
- Create: `src/Quizmam.Api/wwwroot/async-busy.js`

**Interfaces:**
- `createBusyTracker({ onCountChange } = {})` returns `{ isBusy(key), getPendingCount(), runExclusive(key, task) }`.
- `runExclusive(key, task)`:
  - If `key` is already in flight, returns `Promise.resolve(undefined)` without invoking `task`.
  - Otherwise marks `key` busy, increments pending count, calls `onCountChange(count)`, runs `await task()`, and in `finally` clears `key`, decrements pending count, and calls `onCountChange(count)`.
- Browser global: `window.createBusyTracker`; CommonJS export: `{ createBusyTracker }`.

- [ ] **Step 1: Write unit tests in `tests/async-busy.test.cjs`**

Create `tests/async-busy.test.cjs`:

```js
const { createBusyTracker } = require('../src/Quizmam.Api/wwwroot/async-busy.js');
const assert = require('node:assert/strict');
const test = require('node:test');

test('prevents duplicate concurrent execution for the same key', async () => {
  const tracker = createBusyTracker();
  let calls = 0;
  let resolveFirst;

  const first = tracker.runExclusive('save-collection', () => {
    calls += 1;
    return new Promise((resolve) => {
      resolveFirst = resolve;
    });
  });

  assert.equal(tracker.isBusy('save-collection'), true);
  assert.equal(tracker.getPendingCount(), 1);

  const duplicate = await tracker.runExclusive('save-collection', () => {
    calls += 1;
    return 'second';
  });

  assert.equal(duplicate, undefined);
  assert.equal(calls, 1);

  resolveFirst('first');
  const firstResult = await first;

  assert.equal(firstResult, 'first');
  assert.equal(tracker.isBusy('save-collection'), false);
  assert.equal(tracker.getPendingCount(), 0);
});

test('allows independent keys to run concurrently and tracks pending count', async () => {
  const counts = [];
  const tracker = createBusyTracker({
    onCountChange: (count) => counts.push(count),
  });

  let resolveA;
  let resolveB;

  const taskA = tracker.runExclusive('a', () => new Promise((r) => { resolveA = r; }));
  const taskB = tracker.runExclusive('b', () => new Promise((r) => { resolveB = r; }));

  assert.equal(tracker.getPendingCount(), 2);

  resolveA('ok-a');
  await taskA;
  assert.equal(tracker.getPendingCount(), 1);

  resolveB('ok-b');
  await taskB;
  assert.equal(tracker.getPendingCount(), 0);
  assert.deepEqual(counts, [1, 2, 1, 0]);
});

test('clears busy state and decrements pending count when task rejects', async () => {
  const counts = [];
  const tracker = createBusyTracker({
    onCountChange: (count) => counts.push(count),
  });

  await assert.rejects(
    tracker.runExclusive('failing', async () => {
      throw new Error('boom');
    }),
    /boom/,
  );

  assert.equal(tracker.isBusy('failing'), false);
  assert.equal(tracker.getPendingCount(), 0);
  assert.deepEqual(counts, [1, 0]);
});
```

- [ ] **Step 2: Run tests and confirm they fail before implementation**

Run: `node --test tests/async-busy.test.cjs`

Expected: FAIL with `Cannot find module '../src/Quizmam.Api/wwwroot/async-busy.js'`.

- [ ] **Step 3: Implement `src/Quizmam.Api/wwwroot/async-busy.js`**

Create `src/Quizmam.Api/wwwroot/async-busy.js`:

```js
(function (root, factory) {
  const helpers = factory();

  if (typeof module === 'object' && module.exports) {
    module.exports = helpers;
  } else {
    Object.assign(root, helpers);
  }
})(globalThis, function () {
  function createBusyTracker(options = {}) {
    const onCountChange = typeof options.onCountChange === 'function' ? options.onCountChange : () => {};
    const activeKeys = new Set();

    function isBusy(key) {
      return activeKeys.has(key);
    }

    function getPendingCount() {
      return activeKeys.size;
    }

    async function runExclusive(key, task) {
      if (activeKeys.has(key)) {
        return undefined;
      }

      activeKeys.add(key);
      onCountChange(activeKeys.size);
      try {
        return await task();
      } finally {
        activeKeys.delete(key);
        onCountChange(activeKeys.size);
      }
    }

    return { isBusy, getPendingCount, runExclusive };
  }

  return { createBusyTracker };
});
```

- [ ] **Step 4: Run tests and verify they pass**

Run: `node --test tests/async-busy.test.cjs`

Expected: 3/3 tests PASS.

---

### Task 5: Wire Loading Spinners, Global Overlay & Pair ID Preservation in Frontend

**Files:**
- Modify: `src/Quizmam.Api/wwwroot/index.html`
- Modify: `src/Quizmam.Api/wwwroot/styles.css`
- Modify: `src/Quizmam.Api/wwwroot/app.js`

- [ ] **Step 1: Add `#loadingOverlay` and `<script src="/async-busy.js">` in `src/Quizmam.Api/wwwroot/index.html`**

1. Immediately before `<script src="/vendor/jquery-3.12.12.min.js"></script>`, add:

```html
    <div id="loadingOverlay" class="loading-overlay d-none" role="status" aria-live="polite" aria-busy="true">
      <div class="loading-overlay-card">
        <div class="spinner-border text-primary" aria-hidden="true"></div>
        <span class="visually-hidden">Loading...</span>
      </div>
    </div>
```

2. Immediately before `<script src="/app.js"></script>`, add:

```html
    <script src="/async-busy.js"></script>
```

- [ ] **Step 2: Add `.loading-overlay` styles in `src/Quizmam.Api/wwwroot/styles.css`**

Append before `@media (max-width: 767.98px)`:

```css
.loading-overlay {
  position: fixed;
  inset: 0;
  z-index: 2000;
  background: rgba(15, 23, 42, 0.18);
  backdrop-filter: blur(1px);
  display: flex;
  align-items: center;
  justify-content: center;
}

.loading-overlay-card {
  background: var(--panel);
  border: 1px solid var(--border);
  border-radius: 16px;
  padding: 1.25rem 1.5rem;
  box-shadow: 0 18px 36px rgba(15, 23, 42, 0.14);
  display: inline-flex;
  align-items: center;
  justify-content: center;
}
```

- [ ] **Step 3: Preserve pair `id` in `app.js` edit wizard and save payload**

In `src/Quizmam.Api/wwwroot/app.js`:

1. In `openEditWizard(id)`, change the `pairs` mapping to keep `id`:

```js
      pairs: details.pairs.length
        ? details.pairs.map((pair) => ({ id: pair.id, sourceText: pair.sourceText, targetText: pair.targetText }))
        : [{ sourceText: '', targetText: '' }],
```

2. In `saveCollection()`, include `id: pair.id || null` in `payload.pairs`:

```js
    pairs: cleanPairs.map((pair) => ({
      id: pair.id || null,
      sourceText: pair.sourceText.trim(),
      targetText: pair.targetText.trim(),
    })),
```

- [ ] **Step 4: Add busy tracker, delayed overlay, and `setButtonBusy` helpers in `src/Quizmam.Api/wwwroot/app.js`**

Near the top of `src/Quizmam.Api/wwwroot/app.js` (after `const VOICE_STORAGE_KEY = ...;`), add:

```js
let loadingOverlayTimer = null;

function setLoadingOverlayVisible(visible) {
  if (visible) {
    if (loadingOverlayTimer || !$('#loadingOverlay').hasClass('d-none')) return;
    loadingOverlayTimer = setTimeout(() => {
      loadingOverlayTimer = null;
      $('#loadingOverlay').removeClass('d-none');
    }, 150);
    return;
  }

  if (loadingOverlayTimer) {
    clearTimeout(loadingOverlayTimer);
    loadingOverlayTimer = null;
  }
  $('#loadingOverlay').addClass('d-none');
}

const busyTracker = createBusyTracker();

function setButtonBusy($button, isBusy, busyLabel) {
  if (!$button || !$button.length) return;

  if (isBusy) {
    if ($button.data('original-html') === undefined) {
      $button.data('original-html', $button.html());
    }
    const label = busyLabel || $button.text().trim();
    $button
      .prop('disabled', true)
      .html(`<span class="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true"></span>${escapeHtml(label)}`);
    return;
  }

  const originalHtml = $button.data('original-html');
  if (originalHtml !== undefined) {
    $button.html(originalHtml).removeData('original-html');
  }
  $button.prop('disabled', false);
}

async function runWithFeedback(key, { $button = null, busyLabel = null, showOverlay = false } = {}, task) {
  return busyTracker.runExclusive(key, async () => {
    setButtonBusy($button, true, busyLabel);
    if (showOverlay) {
      setLoadingOverlayVisible(true);
    }
    try {
      return await task();
    } finally {
      setButtonBusy($button, false);
      if (showOverlay) {
        setLoadingOverlayVisible(false);
      }
    }
  });
}
```

- [ ] **Step 5: Guard and add spinners to async UI actions in `src/Quizmam.Api/wwwroot/app.js`**

Update the click handlers in `bindUi()` so collection card actions pass `$(this)`:

```js
  $(document).on('click', '[data-action="open-collection"]', function () {
    const id = $(this).data('id');
    openCollection(id, $(this));
  });

  $(document).on('click', '[data-action="edit-collection"]', function () {
    const id = $(this).data('id');
    openEditWizard(id, $(this));
  });

  $(document).on('click', '[data-action="delete-collection"]', function () {
    const id = $(this).data('id');
    removeCollection(id, $(this));
  });
```

Give the manual practice submit button in `renderManualPractice()` an `id`:

```html
<button id="manualSubmitButton" type="submit" class="btn btn-primary btn-lg mt-3 px-5">${state.manualResult ? 'Next' : 'Check'}</button>
```

Wrap these async functions with `runWithFeedback(...)`:

1. `selectOrCreateUser()` — after input validation, wrap the `try/catch` body with:
   `await runWithFeedback('auth', { $button: $('#continueButton'), busyLabel: 'Signing in...' }, async () => { ... });`
2. `switchUser(name)` — wrap with:
   `await runWithFeedback('switch-user', { showOverlay: true }, async () => { ... });`
3. `loadCollections(scope)` — wrap with:
   `await runWithFeedback('load-collections', { showOverlay: true }, async () => { ... });`
4. `openEditWizard(id, $triggerButton)` — wrap with:
   `await runWithFeedback(`edit-collection:${id}`, { $button: $triggerButton, busyLabel: 'Opening...', showOverlay: true }, async () => { ... });`
5. `saveCollection()` — keep client-side validation BEFORE `runWithFeedback`, then wrap the `try/catch` API request + modal hide + reload with:
   `await runWithFeedback('save-collection', { $button: $('#saveCollectionButton'), busyLabel: state.wizard.editingCollection ? 'Updating...' : 'Saving...', showOverlay: true }, async () => { ... });`
   *(Wait for `await loadCollections(state.scope);` inside the block or let it run after hiding the modal so the button stays locked until the POST/PUT finishes.)*
6. `removeCollection(id, $triggerButton)` — wrap with:
   `await runWithFeedback(`delete-collection:${id}`, { $button: $triggerButton, busyLabel: 'Deleting...' }, async () => { ... });`
7. `openCollection(id, $triggerButton)` — wrap with:
   `await runWithFeedback(`open-collection:${id}`, { $button: $triggerButton, busyLabel: 'Opening...', showOverlay: true }, async () => { ... });`
8. `submitManualAnswer()` — after the `if (!activeWord) return;` and `if (state.manualResult) { continueManualQueue(); return; }` guards, wrap the `try/catch` API call with:
   `await runWithFeedback('manual-answer', { $button: $('#manualSubmitButton'), busyLabel: 'Checking...' }, async () => { ... });`
9. `submitTest()` — wrap the `try/catch` body with:
   `await runWithFeedback('submit-test', { $button: $('#submitTestButton'), busyLabel: 'Submitting...', showOverlay: true }, async () => { ... });`
10. `startProblemPractice()` — wrap the `try/catch` body with:
    `await runWithFeedback('problem-practice', { $button: $('#practiceProblematicButton'), busyLabel: 'Loading...', showOverlay: true }, async () => { ... });`

---

### Task 6: Update `AGENTS.md`

**Files:**
- Modify: `AGENTS.md`

- [ ] **Step 1: Sync `AGENTS.md` with the cleaned-up repository**

Update `AGENTS.md`:
- Remove the `ClientApp/` bullet under Repository Layout.
- Mention `async-busy.js` in the Testable Helper Pattern bullet alongside `card-flip.js`, `wizard-pairs.js`, and `manual-practice-display.js`.
- Remove the resolved items from **Known Gotchas** (`ClientApp/`, `UpdateCollectionEndpoint` replacing all `WordPairs`, `EvaluateAnswerEndpoint` missing `SaveChangesAsync`, `.github/workflows/dotnet.yml` .NET 8 pin) — or replace the section with a brief note that `UpdateCollectionEndpoint` preserves `WordPair.Id` when `Id` is supplied in `WordPairInput`.

---

### Task 7: Full Verification

- [ ] **Step 1: Run all Node frontend tests and JS syntax checks**

```powershell
node --test tests\*.test.cjs
node --check src\Quizmam.Api\wwwroot\app.js
node --check src\Quizmam.Api\wwwroot\async-busy.js
```

Expected: all Node tests pass (including `async-busy.test.cjs`), syntax checks exit 0.

- [ ] **Step 2: Run all .NET backend tests**

```powershell
dotnet test tests\Quizmam.Api.Tests\Quizmam.Api.Tests.csproj
```

Expected: all xUnit tests pass (including `LearningStatsPersistenceTests`).

- [ ] **Step 3: Check git status & whitespace**

```powershell
git status --short
git diff --check
```

Expected: only intended deletions/modifications/new files; `git diff --check` reports no whitespace errors.
