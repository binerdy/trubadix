# Project Context

## Purpose
Trubadix builds rehearsal schedules for orchestras and ensemble courses. A course has many
musicians, a repertoire of pieces and a few rehearsal rooms; Trubadix works out which pieces can
rehearse at the same time in different rooms, so that nobody is needed in two rooms at once and
players wait as little as possible. It schedules a whole course, one week or a single day, repairs a
day quickly when something changes, and hands the result out as an Excel file.

Trubadix is made for the people who organise courses, not for schedulers by trade. One of them links
colours to meaning and to sounds, so colour is information in Trubadix, not decoration. The primary
user lives in London; the interface is British English and Swiss German.

The full requirements are in `docs/business-specification.md`; the design is in
`docs/technical-specification.md`. The capability specs here state what the code guarantees.

## Tech Stack
- .NET 11 (`net11.0`), C# latest, nullable enabled
- Uno Platform 7 (`Uno.Sdk`, single project), Skia desktop head `net11.0-desktop` on both Windows and
  macOS, CommunityToolkit.Mvvm
- Inter as the only UI typeface (`Uno.Fonts.Inter`)
- DocumentFormat.OpenXml for the Excel export
- Velopack for installers and auto-update from GitHub Releases
- xUnit v3 on Microsoft.Testing.Platform

## Architecture (CUPID)
- **Composable** – small types with one purpose. `AppServices` wires the app together; nothing else
  knows how the graph is built.
- **Unix philosophy** – `DaySolver` schedules one day, `CoursePlanner` spreads sessions over days,
  `DayRequestBuilder` turns a project into a solver request, `ScheduleApplier` writes results back,
  `ProjectFileReader`/`ProjectFileWriter` read and write the file, `ExcelWriter` writes workbooks.
- **Predictable** – scheduling in `Trubadix.Core` is pure and deterministic: the same request and seed
  list give the same schedules. Side effects (files, settings, updates) live in
  `Trubadix.Infrastructure`.
- **Idiomatic** – records, primary constructors, collection expressions, MVVM with source generators,
  `x:Bind`, analyzers at `latest-all` with warnings as errors.
- **Domain-based** – names come from the domain: player, piece, seat, room, session, schedule,
  waiting gap, change, owed session, lock. Folders follow domain concepts.

Projects:
- `src/Trubadix.Core` – project model, editing rules, colours, day solver, course planner, scheduling
  bridge, Excel row layout. No third-party dependencies.
- `src/Trubadix.Infrastructure` – project files, prototype import, project store with backups,
  settings, Excel writer, Velopack updates.
- `src/Trubadix.App` – Uno UI.
- `tests/Trubadix.ApiTests` – tests against the public API of Core and Infrastructure.

## Project Conventions

### Code Style
- `.editorconfig` follows the bbvch/DotNetTemplates baseline: file-scoped namespaces, `this.`
  qualification, UTF-8 with BOM for C# files, StyleCop + Sonar analyzers.
- `TreatWarningsAsErrors` everywhere. Suppress a rule only with a `Justification` or a scoped
  `.editorconfig` section that says why.
- `BannedSymbols.txt` bans `DateTime`, the `Now` clocks and sync-over-async; use `TimeProvider`. The
  app project uses `BannedSymbols.App.txt`, the same list without the `Uri(string)` ban, because Uno
  generates that call from XAML in memory.
- Comments explain *why* only. No XML doc summaries that restate names.
- One type per file; the file name matches the type.
- UI text in British English and Swiss German (`Strings/en-GB`, `Strings/de-CH`); no literals in
  XAML.

### Testing Strategy
- API-level tests: exercise public types end to end with temporary folders.
- Scheduling tests check hard rules on generated courses (no player in two rooms, room limit,
  availability, sessions per piece), small cases with known answers, determinism and time budgets.
- No real people or documents in test data; generated names only.
- No network in tests.

### Git Workflow
- `develop` is the integration branch; a nightly pre-release is built from it.
- `main` holds released code; a merge into `main` publishes `v<Version>` if that tag is new.
- Rename files with `git mv`, committing the pure rename separately from content changes.

### Commit Messages
- Commit messages carry no co-author trailers and no tool-generated footers.
- Nothing personal goes into the repository: no names, e-mail addresses, local paths or machine
  details of individual contributors, and no real course data.

## Domain Context
- **Project** – one course, possibly several weeks long, stored in one `*.trubadix.json` file.
- **Player** – a musician; only a name. Everything else about a player is a relation.
- **Piece** – a work to rehearse, with its players, total sessions over the course, a daily maximum
  and an optional concert date.
- **Assignment** – a player in a piece, with an optional seat: instrument, section and position.
- **Room** – rehearsal room; pieces in different rooms rehearse in parallel.
- **Session** – a time block of a day; every session ends with a fixed 10-minute break.
- **Schedule** – which piece rehearses on which day, in which session and room.
- **Waiting gap** – a free session between two of a player's rehearsals on the same day.
- **Change** – an absence (clock-time windows) or a cancelled piece on a day.
- **Owed session** – a session a piece still needs: total minus everything scheduled.
- **Lock** – a piece fixed to a session, a piece fixed to a day, or a whole day that never changes.

## Important Constraints
- The project file is the only place the user's work is stored. It is readable, indented JSON with a
  `formatVersion`; two saves of an unchanged project are identical.
- Trubadix works offline. The only network access is the update check against GitHub Releases.
- No telemetry, no account.
- The macOS build is not notarised; there is no Apple Developer ID.

## Licensing
- Not chosen yet; the repository has no `LICENSE` file.
- Third-party packages in use are MIT, BSD, Apache-2.0 (Uno Platform) and OFL-1.1 (Inter).

## External Dependencies
- GitHub Releases as the Velopack update feed (`binerdy/trubadix`).
