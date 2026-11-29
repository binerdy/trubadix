# Trubadix — Technical specification

Status: draft for review · rev 3 · 2026-11-29

How Trubadix is built. What it must do is in the [business specification](business-specification.md);
requirement IDs such as D-3, V-1, or R-6 refer to it.

## 1. Technology

Trubadix follows the stack and conventions of Idefix and Otis, with one addition: a macOS target.

| Topic | Choice |
| --- | --- |
| Runtime | .NET 11 (`global.json` pins 11.0.100), C# latest, nullable on. .NET 11 is STS and supported until November 2028 under the 24-month policy; plan the move to .NET 12 LTS before then. |
| UI | Uno Platform 7 (`Uno.Sdk`, latest 7.0 service release — the first 7.0 packages were built against .NET 11 RCs), single project, MVVM with CommunityToolkit.Mvvm, `x:Bind`, Inter font |
| Targets | `net11.0-desktop` (Uno Skia desktop head) on both Windows and macOS: one renderer and one code path, so what is tested on Windows is what Mac users see. Published per runtime: `win-x64`, `osx-arm64`, `osx-x64`. This deliberately differs from Idefix and Otis, which ship the Windows App SDK head. |
| Graphics | Plain XAML shapes: the timelines are coloured borders and the pixel-art startup animation is a grid of rectangles, so no SkiaSharp dependency is needed |
| Excel | DocumentFormat.OpenXml (already used in Idefix; chosen over ClosedXML for stack consistency) |
| Solver | Own solver in `Trubadix.Core`, no third-party dependency |
| Installer / updates | Velopack, published to GitHub Releases |
| Localisation | `.resw` resources with `x:Uid`, cultures `en-GB` (default and fallback) and `de-CH`, as in Otis; dates and numbers formatted with the active culture (G-3, Should) |
| Tests | xUnit v3 on Microsoft.Testing.Platform, API-level tests against the planning core, including the D-7 performance budget, course progress reporting (W-9), determinism and byte-stable saves |
| Code quality | bbvch/DotNetTemplates baseline: `.editorconfig`, StyleCop + Sonar + BannedApiAnalyzers, warnings as errors, central package management, `BannedSymbols.txt` (no `DateTime.Now`, use `TimeProvider`) |
| Specs | `openspec/project.md` plus one capability spec per area, as in Idefix and Otis |

Avoid Windows-only APIs in shared code: no DPAPI, no registry, no `%LOCALAPPDATA%` paths. Use
`Environment.SpecialFolder.LocalApplicationData` and keep platform specifics behind an interface
(including reduced-motion detection, G-6, section 7).

## 2. Structure

| Project | Content |
| --- | --- |
| src/Trubadix.Core | Project model, calendar, validation and cascade rules (A-4), scheduling bridge (`Trubadix.Core.Scheduling`: builds day and course requests from a project — cancellations, concert dates, absences turned into session masks, locks — applies results, computes owed sessions and proposals), day solver, course and week allocation, lexicographic goal cost scoring, gap calculation, bottleneck diagnostics, suggestions, activity revalidation flags (R-4), colour contrast, automatic piece colours (C-8), Excel row layout. Pure and deterministic: the same project and seed list always produce the same schedules (completed runs, section 3.4). No third-party dependencies. |
| src/Trubadix.Infrastructure | Project file store with backups and retention, project file reader and writer (the only place 1-based ↔ 0-based conversion lives), prototype file import, Excel writer, settings (last project P-2, "Try again" attempt counter), Velopack updates. |
| src/Trubadix.App | Uno UI: players, pieces, grid, seats, colours, calendar, scheduler, changes, review, settings, startup animation. Dirty tracking and save prompts (P-3), paste import and culture-aware list sorting (A-1, A-2), reduced-motion-aware startup (G-6). |
| tests/Trubadix.ApiTests | Solver properties (no player conflicts, room limit, availability respected, sessions per piece met, pin preservation; lock scope: a locked day is never changed, on unlocked days cancellation releases piece locks and absence unlocks the affected session pin; course totals met or reported, per-day maximum, past and locked days unchanged, a week re-plan touches only its own days), known-optimal small cases, forced repair minimality (V-3), canonical dedup (D-4), break-only absence mapping (V-1), empty-piece and post-concert exclusion (D-2, A-7), activity revalidation (R-4), file round-trips and byte-identical saves, determinism (same seeds twice, golden files), prototype import, Excel content and colours, D-7 performance budget (under 2 s on the reference fixture), course progress reported for every day and round and cancellation returning the best schedule so far (W-9). |

Names follow the domain (`Player`, `Piece`, `Seat`, `Room`, `Session`, `Schedule`, `WaitingGap`,
`DayChange`), per CUPID as in Otis.

## 3. Day solver & repair engine (`Trubadix.Core.Planning`)

Scheduling a day is a constrained timetabling and multi-objective combinatorial optimization
problem (conflict-graph coloring with room capacities, player availability masks, multi-session
pieces, pinned slots, and minimal-perturbation repair).

To handle arbitrary ensemble sizes cleanly without a 64-player cap or dual code paths,
`Trubadix.Core` maps domain entities to dense integer indices (`0..N-1`) and represents player
sets and piece conflicts as fixed-length `ulong[]` bit-vectors (`BitSet`, typically 1–2 `ulong`
words).

### 3.1 Core data structures

```csharp
namespace Trubadix.Core.Planning;

public readonly record struct PlayerIndex(int Value);
public readonly record struct PieceIndex(int Value);
public readonly record struct SessionIndex(int Value);
public readonly record struct RoomIndex(int Value);

/// <summary>
/// Fixed-size bit-vector backed by ulong[] for arbitrary player/piece counts.
/// Copies share the backing array: Set/Clear/UnionWith/ExceptWith mutate in place and are
/// only used on SearchState-owned scratch sets; use Clone() for snapshots.
/// default(BitSet) is invalid and every member throws on it.
/// Binary operations require equal capacities and throw otherwise.
/// </summary>
public readonly struct BitSet
{
    private readonly ulong[] _words;
    public BitSet(int bitCapacity) => _words = new ulong[(bitCapacity + 63) >> 6];
    public ReadOnlySpan<ulong> Words => _words;
    public void Set(int bit) { /* bounds-checked */ }
    public void Clear(int bit) { /* bounds-checked */ }
    public bool Contains(int bit) { /* bounds-checked */ }
    public bool IsEmpty { get { /* all words zero */ } }
    public bool Intersects(in BitSet other) { /* word-wise (a & b) != 0 */ }
    public void UnionWith(in BitSet other) { /* word-wise a |= b */ }
    public void ExceptWith(in BitSet other) { /* word-wise a &= ~b */ }
    public int PopCount() { /* sum of BitOperations.PopCount(word) */ }
    public BitSet Clone() { /* deep copy of _words */ }
}

public enum PlanningGoal
{
    FewestWaitingGaps,       // Free sessions strictly between a player's first and last session
    FewestIdleSessions,      // Total free sessions across the day for players rehearsing that day
    FewestSessionsUsed,      // Compact the day into fewer active time blocks
    MinimalChangesFromPrior, // Preserve existing (piece -> session, room) assignments during repair
    PreferBackToBackRepeats, // Keep multi-session pieces adjacent on the same day
}

public sealed record GoalPreference(PlanningGoal Goal, bool Enabled);

public sealed record PieceDemand(
    PieceIndex Piece,
    string PieceId,
    int SessionsNeeded, // Day total INCLUDING pinned and prior placements, 1..MaxPerDay (A-5).
                        // Pieces with no session that day are omitted by the request builder.
    int MaxPerDay,
    BitSet PlayerMask); // Must be non-empty: pieces without players are reported, not scheduled (D-2).

public sealed record PinnedSlot(
    PieceIndex Piece,
    SessionIndex Session,
    RoomIndex? PreferredRoom = null);

public sealed record PriorAssignment(
    PieceIndex Piece,
    SessionIndex Session,
    RoomIndex Room);

public sealed record SolverOptions(
    IReadOnlyList<int> Seeds,
    int MaxBacktrackStepsPerSeed = 150_000,
    int LocalSearchIterations = 400, // Full neighbourhood sweeps; early stop when no improving move
    int MaxSuggestions = 6);

public sealed record DayPlanningRequest(
    int SessionCount,                                  // 1..64 (one ulong gap mask per player)
    int RoomCount,                                     // e.g. 4 (D-1)
    IReadOnlyList<int> SessionDurationMinutes,         // Per session (D-1), count == SessionCount
    int PlayerCount,                                   // Players are indexed 0..PlayerCount-1
    IReadOnlyList<PieceDemand> Pieces,                 // Indexed by PieceIndex
    IReadOnlyList<BitSet> SessionUnavailablePlayers,   // Per session: bit i = 1 if Player i unavailable (V-1)
    IReadOnlyList<PinnedSlot> Pins,                    // Locked assignments (D-8)
    IReadOnlyList<PriorAssignment> PriorSchedule,      // Empty for fresh plan; populated for repair (V-3)
    IReadOnlyList<GoalPreference> Goals,               // User-ordered on/off goal list (D-3)
    IReadOnlyList<PieceDemand> Candidates,             // Unselected pieces for one-click additions (D-6)
    SolverOptions Options);
```

The request constructor validates: `SessionCount` in 1..64, durations count matches, every
`PlayerMask` non-empty, all indices in range, pins reference listed pieces and fit within
`SessionsNeeded`, and no two pins share a cell. The request builder (`Trubadix.Core.Scheduling`) has already removed
cancelled pieces (V-2) and pieces whose concert lies before this day (A-7) from `Pieces`, `Pins`
and `PriorSchedule`, and reports released locks to the user; the solver never sees them.

Mutable backtracking operates over pre-allocated flat arrays (`SearchState`) so recursive
branching incurs zero heap allocations:

- `ulong[][] SessionPlayerWords` — players currently scheduled in each session (O(1) word-wise conflict and availability checks).
- `int[] SessionRoomCount` — occupied rooms per session (`<= RoomCount`).
- `int[] Grid` — flattened `[session * RoomCount + room]` storing `PieceIndex.Value` or `-1`.
- `bool[] IsPinnedCell` — marks locked cells that search, session permutation, and local polish may never modify.

(`SessionPieceMask` is omitted because every scheduled piece has at least one player — validated
above — so a second occurrence of the same piece in a session always intersects
`SessionPlayerWords`. The self-bit in `conflictMask` serves the MRV conflict-degree tie-break.)

### 3.2 Lexicographic goal cost vector (D-3)

Locks are not part of the cost. Pinned cells (D-8) are placed before the search starts and are
excluded from every move, so they are hard invariants. The cost vector only ranks schedules that
already respect them.

Every candidate schedule is evaluated into an ordered integer cost vector (`ScheduleCost`, lower
is better):

- `cost[0] = -PlacedPieceSessions` — placing as many requested piece-sessions as possible always comes first.
- **Repair mode** (`PriorSchedule` non-empty, V-3): `MinimalChangesFromPrior` is forced into
  position 1, directly after `cost[0]`, whatever the user's goal list says; it cannot be disabled
  or moved down. The remaining enabled goals follow in user order. Fresh plans use the user's
  list as-is. This makes V-3's "as few changes as possible" a guarantee of the mode, not a preference.
- For each remaining enabled goal in order:
  - `FewestWaitingGaps` → `+TotalWaitingGaps`
  - `FewestIdleSessions` → `+TotalIdleSessions`
  - `FewestSessionsUsed` → `+ActiveSessionsUsed`
  - `MinimalChangesFromPrior` → `+ChangedAssignments`
  - `PreferBackToBackRepeats` → `-AdjacentRepeatPairs`

`ChangedAssignments` is the multiset difference between unlocked prior `(piece, session, room)`
placements and the new schedule: a prior placement missing from the new schedule counts once; a
room-only move counts as one change (V-3).

Using `System.Numerics.BitOperations`, each player's daily session bitmask (`ulong bits`,
supporting up to 64 sessions per day; the request constructor rejects more) yields exact gap
counts in O(1):

- Off-duty guard: if `bits == 0` (the player has no rehearsals scheduled that day), `waitingGaps = 0` and `idleSessions = 0`. Only players participating in at least one rehearsal on that day accrue `idleSessions`.
- Otherwise (`bits != 0`):
  - `span = (63 - BitOperations.LeadingZeroCount(bits)) - BitOperations.TrailingZeroCount(bits) + 1`
  - `rehearsals = BitOperations.PopCount(bits)`
  - `waitingGaps = span - rehearsals`
  - `idleSessions = SessionCount - rehearsals`

Sessions a player is unavailable in count as idle like any other free session; the off-duty
guard keeps players who do not rehearse at all out of the cost entirely.

### 3.3 Unified 4-stage planning and repair algorithm

One unified pipeline handles fresh daily scheduling (D-1–D-8), multi-session pieces (A-5),
availability & cancellations (V-1, V-2), and minimal-perturbation schedule repair (V-3).

**1. Preprocessing & pin locking (D-8, W-6)**

- Locks follow W-6's scope rule. A whole locked day is never re-planned: the app reports absence
  or cancellation conflicts on it instead of building a request. On unlocked days, the request builder
  removes cancelled pieces (V-2) from `Pieces`, `Pins` and `PriorSchedule` — releasing their
  session pins and day pins, reported — and post-concert pieces (A-7). A pin that conflicts with
  a newly recorded player absence (V-1) is unlocked here, only for the conflicting unit, and
  flagged for repair. An absence never releases a day pin: if the piece cannot be placed in any
  session that day, the conflict is reported as a shortfall (W-8).
- Expand each `PieceDemand` with `SessionsNeeded = k` into `k` work units `(PieceIndex, OccurrenceIndex)`.
  `SessionsNeeded` is the day total including pinned and prior placements. Prior placements are
  matched to work units as a multiset by `(piece, session, room)`; up to `SessionsNeeded` are
  kept. Surplus unlocked prior placements are displaced deterministically (latest session first)
  and become owed (V-4).
- Place and lock all remaining `Pins`.
- Precompute `BitSet[] conflictMask` per piece (`PlayerMask[a].Intersects(PlayerMask[b]) || a == b`).

**2. Seeded dynamic-MRV search & warm-start repair (V-3)**

Run across `Options.Seeds` (default 24 deterministic seeds):

- Fresh schedule (`PriorSchedule` empty): at each search depth, dynamically select the next
  unplaced work unit via Minimum Remaining Values (fewest currently legal sessions, breaking
  ties by conflict degree, player count, and seeded jitter). Branch over valid sessions, trying
  already-occupied sessions first; among empty sessions with identical availability masks and
  duration, try at most one — but only when the permutation stage runs exhaustively (≤ 8
  unpinned sessions), because this reduction relies on stage 3 being able to swap them back.
  Above that, branch all empty sessions. Stop at `MaxBacktrackStepsPerSeed`; if the budget
  expires, retain the lowest-cost partial assignment and fill remaining feasible units greedily.
- Daily repair (`PriorSchedule` non-empty): seed 0 keeps every conflict-free assignment from
  `PriorSchedule` in its original `(Session, Room)` and runs dynamic-MRV backtracking only for
  displaced/new work units. Subsequent seeds unfreeze a small seeded subset (15–30%) of unpinned
  prior assignments around conflicted sessions so neighboring pieces can shift when needed. The
  forced `MinimalChangesFromPrior` (3.2) ranks stability directly after placement count.

**3. Candidate selection, session permutation & local-search polish**

Permutation and polish run once per retained candidate, not per seed: the seed results are ranked
by raw cost and deduplicated by canonical signature (stage 4), and the best 8 distinct candidates
enter this stage.

- A session permutation π may only permute unpinned sessions and is valid only if every piece
  moved into session `s` has zero unavailable players in `s`
  (`!SessionUnavailablePlayers[s].Intersects(piece.PlayerMask)`).
- Evaluate all valid permutations of unpinned sessions exhaustively up to 8 unpinned sessions
  (8! = 40 320), or by pairwise session swaps until nothing improves above 8, picking the clock-time order that minimizes the
  active lexicographic cost vector.
- Local search: `LocalSearchIterations` full sweeps of 1-move and 2-swap neighbourhoods on
  unpinned units (respecting availability), early stop when no move strictly improves the
  lexicographic cost. Moves are scored by a full cost evaluation; on the D-7 fixture a whole run
  stays well under one second, so incremental deltas are left as a later optimisation.
- Ejection: for each unplaced unit, a placed unit is moved to another session so the unplaced one
  can take its slot. This lets local search raise the placement count when a day has more pieces
  than room-sessions.

**4. Canonical deduplication, bottleneck diagnostics & suggestions (D-4, D-5, D-6)**

- Deduplication (D-4): two sessions are interchangeable iff both are unpinned, share the same
  `SessionDurationMinutes` and have identical `SessionUnavailablePlayers` masks. The signature is
  therefore candidate-independent: for interchangeable groups, sort their sorted `PieceIndex`
  multisets lexicographically; keep other sessions at their slot index; ignore rooms (identical
  room swaps count as the same). After polish, dedup runs again; the lowest-cost candidate per
  signature survives (its room layout is the cheapest), and the best `MaxSuggestions` (6) are
  returned, best first.
- Bottleneck explanations (D-5): for each unplaced work unit, emit concrete diagnostics from
  cheap, sound bounds — per player, the number of unplaced pieces they play in versus the
  sessions they are available for ("Anna plays in 9 pieces that cannot overlap, but the day has
  only 7 sessions"); total demand versus rooms × sessions ("12 pieces chosen, room capacity for
  8"); and per-session failure reasons (availability vs occupancy). No general clique search:
  maximum clique is NP-hard, and the per-player bound already explains the realistic bottlenecks.
- One-click additions (D-6): for each returned suggestion, list unplaced pieces that fit in at
  least one session with a free room, zero player/availability conflicts, and fewer than
  `MaxPerDay` sessions that day (A-5).

### 3.4 Performance and determinism (D-7)

- Step budgets bound work, not wall time. The constants are tuned against the D-7 fixture
  (60 players, 30 pieces, 4 rooms, 7 sessions) and guarded by a performance regression test with
  margin; delta scoring and top-8 polish are what make the budget reachable.
- Seeds may run in parallel, but results are reduced in seed order (cost, then seed index), never
  completion order. Search order never depends on string-keyed collection iteration: dense
  indices only, ordinal comparers everywhere.
- "Try again" (D-7) supplies a fresh seed list derived from a per-project attempt counter kept in
  app settings (not in the project file); the core stays deterministic.
- Determinism holds for completed runs. A cancelled course run returns the best schedule so far,
  which depends on when it was cancelled.

## 4. Course and week planner (`Trubadix.Core.Planning`)

Course and week scheduling (W-1 to W-9) sits on top of the day solver and uses no extra
dependency. It works top-down in two stages and feeds day-level failures back up.

| Stage | Decides | Method |
| --- | --- | --- |
| 1. Allocation | How many sessions each piece gets on each day of the window | Seeded greedy + local search over a small integer table |
| 2. Day check | Session and room for every allocated session | The day solver (section 3), per changed day |

The window is the whole course (W-1) or one week (W-2). Days outside the window, days in the past
(W-4, today comes from `TimeProvider`) and locked days (W-6) are fixed: their scheduled sessions
are counted, never changed.

### 4.1 Data structures

```csharp
namespace Trubadix.Core.Planning;

public enum CourseGoal
{
    SpreadEvenly,            // W-5
    DenserBeforeConcert,     // W-5, A-7; pieces without a concert date are ignored
    EvenPlayerLoad,          // W-5
    MinimalChangesFromPrior, // W-5, V-4
}

public sealed record CourseGoalPreference(CourseGoal Goal, bool Enabled);

public sealed record CoursePieceDemand(
    PieceIndex Piece,
    string PieceId,
    int TotalSessions,      // A-5
    int MaxPerDay,          // A-5
    DateOnly? ConcertDate,  // A-7
    BitSet PlayerMask);

public sealed record PlanningDay(
    DateOnly Date,
    int SessionCount,
    int RoomCount,
    IReadOnlyList<int> SessionDurationMinutes,
    IReadOnlyList<BitSet> SessionUnavailablePlayers, // V-1, from clock-time windows
    BitSet CancelledPieces,                          // V-2
    IReadOnlyList<PieceIndex> PinnedPieces,          // W-6: piece locked to this day
    IReadOnlyList<PinnedSlot> Pins,                  // D-8: piece locked to a session
    bool IsFixed,                                    // Past or locked day inside the window (W-4, W-6)
    IReadOnlyList<int> FixedSessions);               // Per piece: sessions on a fixed day; they count, never move

public sealed record CoursePlanningRequest(
    IReadOnlyList<PlanningDay> Window,
    IReadOnlyList<CoursePieceDemand> Pieces,
    IReadOnlyList<int> SessionsFixedOutsideWindow,   // Per piece: past, locked (also inside the window) and other-week sessions
    IReadOnlyList<DatedAssignment> PriorSchedule,    // Existing schedule in the window; empty for a fresh plan
    IReadOnlyList<CourseGoalPreference> CourseGoals, // W-5, user-ordered
    IReadOnlyList<GoalPreference> DayGoals,          // D-3, used inside each day
    SolverOptions Options);

public sealed record DatedAssignment(DateOnly Date, PriorAssignment Assignment);
```

### 4.2 Stage 1: allocation

The unknown is a table `x[piece, day]` with `0 ≤ x ≤ MaxPerDay`. Each piece should reach
`TotalSessions − SessionsFixedOutsideWindow` within the window.

Locked days and pieces pinned to a day (W-6) are fixed before the search and excluded from every
move, like pins in the day solver (3.2). `MinimalChangesFromPrior` only scores what is left.
Locked days are never re-solved; if a recorded absence or cancellation makes a placement on a
locked day impossible, validation reports it instead of changing the day (W-6).

Hard limits per day (cheap necessary conditions, checked on every move):

- `Σ x[·, day] ≤ RoomCount × SessionCount`
- for every player: sessions of their pieces on that day `≤` sessions they are available for
- `x = 0` for pieces cancelled that day; `x ≥ 1` for pieces pinned to that day (unlocked days
  only — locked days are fixed). Cancellation wins over a day pin; the released day pin is
  reported (W-6, V-2). An absence never releases a day pin; an infeasible day pin is reported as
  a shortfall (W-8), never silently dropped.
- `x = 0` on days after the piece's `ConcertDate` (A-7). A concert before the window leaves the
  piece at 0 and is reported as a shortfall with that reason.

Cost vector (lexicographic, lower is better, same mechanism as 3.2):

- `−AllocatedSessions`
- each enabled `CourseGoal` in user order:
  - `SpreadEvenly` → per piece, squared deviations from the ideal distance `(D + 1) / (k + 1)`,
    where `D` is the number of rehearsal days in the window and `k` the piece's sessions in it.
    The distances are the consecutive rehearsal-day gaps plus the two boundary gaps (window start
    → first session, last session → right boundary). The right boundary is the earlier of window
    end and concert date. Fixed days inside the window count for spacing but never move. The
    boundary terms give single-session pieces a position (the middle) and prevent clumping at the
    edges.
  - `DenserBeforeConcert` → sum over sessions of rehearsal days left until the piece's concert;
    pieces without a concert date are ignored. The hard post-concert limit above keeps this goal
    from placing anything after the concert.
  - `EvenPlayerLoad` → sum over players and days of the squared deviation from the player's mean
    daily load, computed over the days they are available for at least one session; fixed
    sessions count toward the load.
  - `MinimalChangesFromPrior` → the multiset difference of `(piece, day)` counts between prior
    and new allocation — sessions whose day differs. Intra-day stability is handled by the day
    solver's repair mode (3.2), not here.

Search: per seed, place pieces most-constrained first (fewest feasible days, then most players)
on the cheapest feasible day, then run move-one and swap-two local search on unlocked days,
accepting only strict improvements.

### 4.3 Stage 2: day check and feedback

For every day whose allocation changed, the day solver runs with `SessionsNeeded = x[piece, day]`,
that day's existing placements as `PriorSchedule` (repair mode, forced minimal changes), and a
reduced seed list (4 seeds) for speed. The request builder strips cancelled pieces (V-2) and post-concert
pieces (A-7) per day and reports released locks. Sessions it cannot place are taken back: that
piece–day combination gets a lower limit, and stage 1 re-allocates them on other days. The loop
ends when every allocated session is placed, nothing improves, or after 10 rounds. A final pass
runs the day solver with the full seed list for every changed day (repair mode where prior
placements exist) and keeps the best schedule per day. Course and week scheduling return one
schedule per day; the six alternatives of D-4 are offered when a single day is scheduled.

### 4.4 Shortfall, owed rehearsals and proposals

Shortfall (W-8): a piece that stays below its total is reported with the binding limit from
stage 1 (e.g. "Anna needs 22 sessions but is available for 18 in this week") or the day solver's
bottleneck diagnostics (D-5).

Owed (V-4, W-7): `owed = TotalSessions − sessions scheduled on all days of the course` (past days
included, not only the current window). It is computed, never stored.

Proposals (V-4): after a day repair, owed sessions are offered one by one. For each, the days
after the repaired day are tried in date order, skipping locked days (W-6), days where the piece
is cancelled (V-2), days where it already has `MaxPerDay` sessions (A-5) and days after its
concert (A-7). Past days never come up, because they lie before the repaired day (W-4). Each
candidate day runs the day solver in repair mode: every existing placement stays frozen, only
free room-sessions are used. The first fit becomes a proposal (piece, date, session, room).
Accepted proposals become placements; rejected ones stay owed. A session with no fitting day
stays owed and is listed as a shortfall (W-8).

### 4.5 Performance and determinism

Course scheduling runs on a background thread with `IProgress<CoursePlanningProgress>` (day and
round, plus the share of day checks done) and a `CancellationToken`; cancelling returns the best
schedule so far (W-9). Progress is reported at least once per day check, so the UI never looks
stuck. W-9 sets no time limit: allocation tables are tiny (30 pieces × 10 days), so stage 1 takes
milliseconds; the time goes into stage 2, bounded by the reduced seed list, the round limit and
the day solver's budgets. The same request and seed list always
give the same course schedule for completed runs (3.4).

## 5. File format

A project is one indented UTF-8 JSON file (`*.trubadix.json`, P-1). The file mirrors the domain:
entities are flat lists with stable ids, and every connection between them is a relation in a
list of its own (A-6). Nothing is nested inside an entity except its own fields.

| Group | Lists | Content |
| --- | --- | --- |
| Settings | `calendar`, `dayTemplate`, `goals`, `courseGoals`, `numberColors` | Project dates and rehearsal days (P-6), the default day (D-1), the ordered day goals (D-3) and course/week goals (W-5), one colour per number, used for section and position numbers alike (C-1) |
| Entities | `players`, `pieces`, `instruments` | A player is only `id` + `name`. A piece has `id`, `name`, `color`, `totalSessions`, `maxPerDay` and an optional `concertDate`. An instrument has `id`, `code`, `label`, `color`; the list's order is the export order (S-2, R-7). |
| Relations | `assignments` | Who plays in which piece, with the optional seat (`instrumentId`, `section`, `position`) (A-3, S-1). Later relations such as `coachings` are added the same way. |
| Events | `changes` | Daily changes, with a `kind` discriminator: `playerAbsence` (clock-time windows, V-1) and `pieceCancelled` (V-2). |
| Schedules | `days` | One entry per scheduled day: an optional `override` of the day template, `locked` (W-6), plus `pinnedPieces` (W-6), `pins` (D-8), `placements` and `activities` (R-2, R-4, R-6), each a flat list. |

```json
{
  "formatVersion": 2,
  "name": "Summer course 2027",
  "calendar": { "start": "2027-07-05", "end": "2027-07-16", "weekdays": ["Mon", "Tue", "Wed", "Thu", "Fri"],
                "excludedDates": ["2027-07-12"] },
  "dayTemplate": { "rooms": 4, "start": "09:00", "morningSessions": 4, "morningMinutes": 50,
                   "lunchMinutes": 60, "afternoonSessions": 3, "afternoonMinutes": 50 },
  "goals": [{ "goal": "fewestWaitingGaps", "on": true }, { "goal": "fewestSessionsUsed", "on": true }],
  "courseGoals": [{ "goal": "spreadEvenly", "on": true }, { "goal": "evenPlayerLoad", "on": true },
                  { "goal": "denserBeforeConcert", "on": false }, { "goal": "minimalChangesFromPrior", "on": true }],
  "numberColors": [{ "number": 1, "color": "#fdd5d5" }],
  "players": [{ "id": "p1", "name": "Anna" }, { "id": "p2", "name": "Ben" }],
  "pieces": [{ "id": "k1", "name": "Mozart K. 525", "color": "#d9f2e3", "totalSessions": 8, "maxPerDay": 2,
               "concertDate": "2027-07-16" }],
  "instruments": [{ "id": "vl", "code": "vl", "label": "violin", "color": "#cfe3f7" }],
  "assignments": [
    { "playerId": "p1", "pieceId": "k1", "instrumentId": "vl", "section": 1, "position": 2 },
    { "playerId": "p2", "pieceId": "k1" }
  ],
  "changes": [
    { "kind": "playerAbsence", "date": "2027-07-06", "playerId": "p1",
      "windows": [{ "from": "10:50", "to": "14:40" }], "note": "lesson" },
    { "kind": "pieceCancelled", "date": "2027-07-07", "pieceId": "k1" }
  ],
  "days": [
    {
      "date": "2027-07-05",
      "override": { "rooms": 3 },
      "locked": false,
      "pinnedPieces": [],
      "pins": [{ "pieceId": "k1", "session": 1, "room": 1 }],
      "placements": [{ "session": 1, "room": 1, "pieceId": "k1" }, { "session": 2, "room": 1, "pieceId": "k1" }],
      "activities": [{ "session": 3, "playerId": "p2", "text": "self study" }]
    }
  ]
}
```

Rules

- Ids are short random strings, assigned once and never reused. Relations refer to entities by id
  only, never by name, so renaming a player or piece touches one line.
- Sessions and rooms are numbered from 1 within their day, as they appear on screen and in Excel.
  `Trubadix.Core` uses 0-based indices (`SessionIndex`, `RoomIndex`). The conversion lives in
  exactly one place, the project file reader and writer in `Trubadix.Infrastructure`, which the prototype
  importer also uses; a round-trip test guards it.
- Request building (`Trubadix.Core.Scheduling`) filters day requests: cancelled pieces (V-2) and pieces whose concert lies
  before the day (A-7) are excluded from `Pieces`, `Pins` and `PriorSchedule`, and released locks
  are reported. A whole locked day (W-6) is never re-planned; absence or cancellation conflicts
  on it are reported, not applied. Pieces without players are listed as needing parts, not
  scheduled (D-2).
- Absences use clock times instead of session indices, so they stay correct when a day's override
  changes the number or length of sessions. Mapping rule: a player is unavailable in a session
  when an absence window overlaps the session's rehearsal part (the block minus its trailing
  fixed 10-minute break, D-1); an absence covering only the break does not block the session. The mask is
  recomputed whenever the day's frame changes.
- Cascade rules (A-4): removing a player removes their assignments, absence windows and activity
  notes; removing a piece removes its assignments, placements, pins, `pinnedPieces` entries and
  cancellations.
- Activity notes (R-4) survive schedule changes; a note whose player is no longer free in that
  session is flagged for review and excluded from the export's free-player list.
- `override` holds only the fields that differ from `dayTemplate`.
- Derived values are not stored: owed sessions (V-4), shortfalls (W-8) and waiting gaps are
  computed on open.
- Stable output: keys in a fixed order, entity lists sorted by id, relation lists sorted by their
  keys (e.g. `pieceId`, then `playerId`), all with ordinal comparison. Two saves of an unchanged
  project are byte-identical across machines, and a diff shows only what changed. UI lists sort
  by name with the current culture (A-2); that never feeds the solver or the file.
- Validation on open: a relation that points to a missing id is reported by name and left out.
  S-3 applies only when instrument, section and position are all set; the first seat in sort
  order is kept, later conflicting seats are reported by name and left out. The rest of the
  project still opens.
- Safe saving: the previous file is copied to the backup folder (P-4), the new content is written
  to a temporary file in the same folder and then moved over the original in one step. A crash or
  a full disk never leaves a half-written project. The backup folder keeps the last 20 versions
  per project; older ones are pruned.

Prototype files (version 1, P-5)

| Version 1 | Version 2 |
| --- | --- |
| pieces without `color` | a colour assigned as for new pieces (C-8), in piece order |
| `pieces[].playerIds` and `pieces[].seats` | `assignments`, one entry per player and piece |
| `sets` entry with id `instruments` | `instruments`. Other sets are dropped without a message: they never had any effect in the prototype. |
| `settings.venues`, `sessionMinutes`, `morningSessions`, `afternoonSessions` | `dayTemplate.rooms`, `morningMinutes` and `afternoonMinutes` (both from `sessionMinutes`), session counts; start time 09:00, lunch 60 min |
| — | `pieces[].totalSessions` 1, `maxPerDay` 1; default `courseGoals` |
| `numberColors` map | `numberColors` list, one entry per valid map entry (number key, colour value), sorted by number. Invalid entries are skipped, as the prototype did. |
| — (the prototype kept schedules in memory only) | `days` starts empty; there is nothing to import |
| — | `calendar` starts empty; the user sets the dates after opening |

Why JSON and not a database

The data is small (a course is a few hundred KB) and is held in memory for the solver anyway, so a
database would speed nothing up. A single readable file is what P-1 asks for: it can be copied,
shared, diffed and repaired by hand. It also syncs safely through OneDrive or iCloud, where an open
SQLite file and its `-wal`/`-shm` side files can be corrupted. An embedded graph database adds a
heavy dependency for a graph that a few dictionaries handle. Because the file is already split
into entities and relations, moving to SQLite later is a mechanical step if several organisers
ever need to edit at the same time.

## 6. Release and installation

Same pipeline as Idefix and Otis: `<Version>` in `Directory.Build.props` is the single source;
`develop` produces nightly pre-releases, merges into `main` produce stable releases; Velopack
handles install and update. New: a second job on a `macos-latest` runner publishes `osx-arm64` and
`osx-x64` and packs them with `vpk pack` into a `.pkg` / zipped `.app`.

macOS specifics that shape the install guide:

- The `.pkg` cannot carry delta payloads, so the first update after a `.pkg` install is always a
  full download.
- Updates to a bundle in `/Applications` request elevation via AppleScript; the install guide
  recommends `~/Applications` for the unsigned audience, which updates without an admin prompt.
- Velopack's own guidance requires signing and notarization before shipping; the unsigned route
  below is deliberately off that supported path and stays gated on real-Mac verification.

Can people install it on a Mac without an Apple developer licence?

Yes, but not from the `.exe`, and not without friction.

A Windows `.exe` never runs on macOS. The Mac needs its own build (`.app` in a `.zip`, or a
`.pkg`), produced by the macOS job above and attached to the same GitHub release.

Without an Apple Developer ID (99 USD/year) the app cannot be notarised. When downloaded from a
browser, macOS Gatekeeper then blocks the first launch with "Apple could not verify…". Since
macOS 15 the old right-click → Open shortcut no longer works. The user has to:

1. try to open the app once and dismiss the warning,
2. open System Settings → Privacy & Security, scroll down and click Open Anyway,
3. confirm with their Mac password (needs admin rights).

Alternatively, in Terminal: `xattr -dr com.apple.quarantine ~/Applications/Trubadix.app` (the recommended location above).

On Apple Silicon every binary must carry at least an ad-hoc signature or it will not start at
all. The .NET and Velopack tooling applies one by default — this costs nothing and is not the
same as a Developer ID.

Velopack's in-app updates should not trigger the warning again, because files the app downloads
itself are not marked as quarantined. This needs to be verified on a real Mac before release.

In managed environments (e.g. school or company Macs) "Open Anyway" may be disabled by IT; then
only a notarised app works.

Practical recommendation: ship unsigned for a small, known group with a one-page install guide
with screenshots; buy the Apple Developer ID when the app reaches people you cannot help in
person.

Windows has a milder version of the same issue: an unsigned installer shows SmartScreen ("Windows
protected your PC" → More info → Run anyway). The free SignPath Foundation signing already drafted
for Idefix would remove that for open-source releases.

## 7. App behaviour notes

Requirements the core does not answer, and where they live:

| Req | Mechanism |
| --- | --- |
| P-2 | Settings JSON under `Environment.SpecialFolder.LocalApplicationData`: last project path and the "Try again" attempt counter (3.4). |
| P-3 | App-level dirty tracking; a save/discard/cancel prompt before closing, opening another project, or starting a new one. |
| A-1, A-2 | Paste parser: one name per line, trimmed, duplicates skipped case-insensitively. Display lists sort by name with the current culture; file output stays ordinal by id. |
| G-3 | `.resw` resources with `x:Uid`; cultures `en-GB` (default and fallback) and `de-CH`. Dates, times and numbers use the active culture in the UI and Excel; the project file stays culture-invariant (ISO dates, `HH:mm`). Should — follows the first release. |
| G-6 | Reduced motion behind the platform interface: Windows `SystemParametersInfo(SPI_GETCLIENTAREAANIMATION)`, macOS `defaults read com.apple.universalaccess reduceMotion`. A click skips the animation; the artwork is original. |
| C-8 | Automatic piece colours in `Trubadix.Core`: candidates are pastel colours in OKLCH with fixed lightness and chroma (light enough for dark text, C-6) at evenly spaced hues; beyond about 12 pieces a second, slightly darker lightness level doubles the candidates. A new piece takes the candidate with the largest smallest OKLab distance to all existing piece colours, ties broken by lowest hue, so the result is deterministic. A pasted list is coloured one name after another in paste order. User-chosen colours count as existing colours and are never changed. |
| R-7 | Excel rows sort by the instrument list's order (S-2), then section, position, name. |
| R-8 | Per-player export reuses the Excel row layout, one page per player. Should — follows the first release. |