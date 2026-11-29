# Trubadix — Business specification

Status: draft for review · rev 2 · Based on the web prototype "Rehearsal Planner" (`foc-test`, commit `8e7de9a`) · 2026-11-29

Trubadix builds rehearsal schedules for orchestras and ensemble courses. This document describes
what it should do, for everyone who organises rehearsals. How it is built is in the
[technical specification](technical-specification.md).

## 1. In one paragraph

A course has many musicians, a repertoire of pieces, and a few rehearsal rooms. Each piece requires
its own ensemble or section lineup. Trubadix works out which pieces can rehearse at the same
time in different rooms, so that no musician is scheduled in two rooms at once and players have
as few waiting gaps as possible. It schedules a whole course, one week or a single day, and
quickly repairs a day's schedule when late changes happen. The resulting rehearsal schedule can
be reviewed, adjusted, and handed out as an Excel file.

## 2. Words we use

| Word | Meaning |
| --- | --- |
| Project | One course, academy, or concert project, possibly several weeks long. Everything below belongs to a project and is saved in one file. |
| Player | A musician. A player is stored simply as a name; instruments, repertoire assignments, coaches, and availability are relations to other things. |
| Piece | A work (or movement) in the repertoire to rehearse, with its assigned players, how many rehearsal sessions it needs over the course, and how many it may get on one day. |
| Seat | A player's place in one piece: instrument, section (e.g. 1st/2nd violin), and position (the player's own seat number). It can differ from piece to piece. |
| Room | A rehearsal room or hall. Pieces in different rooms can rehearse in parallel during the same session. |
| Session | A scheduled rehearsal block in a day (default 50 min: 40 min rehearsal plus a 10 min break at the end). All rooms run in parallel during a session. |
| Schedule | Which piece rehearses on which day, in which session, and in which room. |
| Free session | A session in which a player has no rehearsal scheduled. |
| Waiting gap | A free session between two of a player's rehearsals on the same day. |
| Conflict | Two pieces that share at least one player. They can never be scheduled in the same session. |
| Owed rehearsal | A session a piece still needs but does not have scheduled — pushed out of a day by a change, or never placed. Computed as the required total minus the sessions scheduled across the whole course. |
| Change | Something that happens after scheduling: a player is absent or scratched, has a lesson, forgot their sheet music; a piece is cancelled. |

## 3. How people use it

Before the course

- Create a project, give it a name, and set its dates and rehearsal days.
- Add players and repertoire. Type names, or paste a column copied from Excel.
- Assign parts (who plays what) — from a piece, from a player, or in a grid of players × pieces.
- Set seats — instrument, section, and position per player and piece.
- Give things colours that carry meaning for you (pieces, section and position numbers, instruments).
- Set the day's frame: rehearsal rooms, start time, morning/afternoon sessions, session lengths, lunch break.
- Schedule the whole course, then refine week by week.

Every day of the course

- Open today, enter what changed (Anna is absent this morning, Ben has a lesson at 10:00).
- Re-schedule the day. Trubadix suggests a repaired schedule that changes as little as
  possible from the existing one. Rehearsals that no longer fit become owed, and Trubadix
  proposes slots for them on later days.
- Review: swap rooms, fill in missing seats, note what free players do (coaching,
  self-study, sectional), and check every player's daily timeline.
- Export to Excel and hand it out.

## 4. Business requirements

Each requirement has an ID so it can be referred to in discussions and tests.
Must = needed for the first desktop release. Should = wanted, can follow.
(new) marks behaviour that the prototype does not have yet.

### 4.1 Projects and files

| ID | Requirement | Priority |
| --- | --- | --- |
| P-1 | A project is one readable file on disk (`*.trubadix.json`). The user chooses where it lives; copying the file is enough to move or share a project. | Must |
| P-2 | The app reopens the last project on start. | Must |
| P-3 | Unsaved changes are never lost silently: the app asks before closing, opening another project, or starting a new one. | Must |
| P-4 | Before each save, the previous version is kept in a backup folder next to the file; the last 20 versions per project are kept, older ones are pruned. (new) | Should |
| P-5 | Files from the web prototype can be opened. | Must |
| P-6 | A project has a name, a start and end date, and its rehearsal days (e.g. Mon–Fri, minus holidays). (new) | Must |

### 4.2 Players, repertoire, and part assignments

| ID | Requirement | Priority |
| --- | --- | --- |
| A-1 | Players and pieces can be added one by one or as a pasted list (one name per line); duplicate names are skipped, comparing trimmed names without regard to case. | Must |
| A-2 | Lists are sorted alphabetically, following the interface language's sorting rules. | Must |
| A-3 | Part assignments can be edited from the piece, from the player, and in a players × pieces grid with frozen header row and name column. | Must |
| A-4 | Removing a player removes their part assignments, seats, availability entries and activity notes; removing a piece removes its assignments and every placement, pin, day lock and cancellation of it. The app asks first. | Must |
| A-5 | Each piece specifies how many rehearsal sessions it needs over the whole course (default 1) and the most it may get on one day (default 1). The daily maximum applies however a day is scheduled: course, week, single day, repair or one-click addition. (new) | Must |
| A-6 | A player has only a name. Everything else about a player (instruments, pieces, availability, later coaches) is stored as a relation, not as a player field. | Must |
| A-7 | A piece can have an optional concert date. No session is scheduled after it; the goal "more rehearsals before the concert" (W-5) uses it. A piece whose concert lies before the scheduling window is reported as a shortfall with that reason. (new) | Should |

### 4.3 Seats

| ID | Requirement | Priority |
| --- | --- | --- |
| S-1 | For each player in each piece, an instrument, a section number, and a position number can be set. All are optional. | Must |
| S-2 | Instruments come from an editable list. Default: violin, viola, cello, double bass, harp, harpsichord, oboe, flute, clarinet (codes vl, vla, c, db, h, hsch, ob, fl, cl). The list's order is the export order (R-7). | Must |
| S-3 | Within a piece, no two players may share the same instrument + section + position (vl 1.1 and vl 2.1 are fine; two vl 1.1 are not). The rule applies only when all three are set; partial seats never conflict. The app explains the conflict instead of saving it. | Must |
| S-4 | Seats can be edited from the piece view, the player view, and the daily schedule review. | Must |

### 4.4 Colours

Colours in Trubadix carry meaning. One of the people who schedules with it links colours to
meaning, and to sounds as well: hearing a note brings up a colour, and seeing a colour brings up a
note. For her a colour is information, as important as a name. Colour is therefore a core feature.

| ID | Requirement | Priority |
| --- | --- | --- |
| C-1 | Pieces and numbers can each be given a colour. A number has one colour wherever it appears, as a section or as a position number ("1" looks the same in section 1 and position 1). (prototype) | Must |
| C-2 | Instruments can be given a colour too. (new) | Must |
| C-3 | The default palette is soft pastel and harmonised; every colour can be changed freely. | Must |
| C-4 | A colour is shown the same way everywhere the thing appears: lists, grid, schedules, timelines, review. | Must |
| C-5 | The Excel export uses the same colours as cell fills. (new) | Must |
| C-6 | Text stays readable on every colour, in light and dark appearance (text colour adapts automatically). | Must |
| C-7 | Colours are never the only way something is shown — names and numbers stay visible, so the schedule also works when printed in black and white. | Must |
| C-8 | Every piece gets its own colour automatically when it is created, pasted or imported. The colour is picked from the pastel palette (C-3) to be as easy as possible to tell apart from the colours of all other pieces in the project. The user can change it at any time; Trubadix never recolours a piece on its own. (new) | Must |

### 4.5 Scheduling a day

| ID | Requirement | Priority |
| --- | --- | --- |
| D-1 | A day has a number of rehearsal rooms (default 4), a start time, morning sessions (default 4), a lunch break, afternoon sessions (default 3), and a session length for the morning and the afternoon (default 50 min incl. break each). Every session ends with a fixed 10-minute break, included in its length. The project sets the default; any single day can differ. | Must |
| D-2 | Hard constraints: no player in two pieces during the same session; at most one piece per room per session; no player scheduled during a time window they are marked unavailable for. Pieces without any assigned players are not scheduled; the app lists them as needing parts. | Must |
| D-3 | Scheduling as many piece-sessions as possible always comes first. After that, the user sets an ordered list of goals, where each goal can be moved up or down and switched on or off. Default: (1) fewest waiting gaps for players, (2) fewest sessions used across the day. In schedule repair (V-3), "fewest changes to the existing schedule" is forced into second place, directly after the placement count; it cannot be switched off or moved down, and the other goals keep the user's order. | Must |
| D-4 | Up to six genuinely different schedule options are shown at once, best first. Schedules that differ only in interchangeable session order or identical room swaps count as the same. | Must |
| D-5 | If not everything fits, the app names the pieces left out and explains the bottleneck, e.g. "Anna plays in 9 pieces that cannot overlap, but the day has only 7 sessions", or "12 pieces chosen, room capacity for 8". | Must |
| D-6 | For each suggestion, the app lists further pieces that would still fit without a conflict and have not reached their daily maximum (A-5), and adds the chosen ones with one click. | Should |
| D-7 | Generating schedules for a realistic day (≈ 60 players, 30 pieces, 4 rooms, 7 sessions) takes under two seconds. "Try again" gives different options. | Must |
| D-8 | Locking (pins): individual piece placements can be locked to a specific session (and optionally room) so re-scheduling and schedule repair never move them. Two things override a lock, and the app says so in both cases: a recorded absence (V-1) unlocks the affected placement, and a cancellation (V-2) removes the piece from the day including its locks. Neither applies on a day locked as a whole (W-6). (new) | Must |

### 4.6 Scheduling a course or week

| ID | Requirement | Priority |
| --- | --- | --- |
| W-1 | Whole course: Trubadix distributes every piece's sessions (A-5) over the rehearsal days of the project (P-6) and produces a complete schedule for every day, with sessions and rooms, following all day rules (D-2) and every recorded absence (V-1). (new) | Must |
| W-2 | One week: a single week can be re-scheduled on its own; all other weeks stay exactly as they are. (new) | Must |
| W-3 | One day can still be scheduled or repaired on its own (4.5, 4.7), inside the course schedule. | Must |
| W-4 | Days in the past are never changed by any re-scheduling. | Must |
| W-5 | Course and week scheduling have their own ordered list of goals, set by the user like D-3 (move up or down, switch on or off): spread a piece's sessions evenly, more sessions closer to the piece's concert date, even rehearsal load per player and day, fewest changes to the existing schedule. Within each day, the day goals (D-3) apply. When a day inside the plan is re-solved, its existing placements are passed to the day scheduler as the prior schedule, so sessions and rooms move as little as possible too (V-3). (new) | Must |
| W-6 | Locking works on three levels: a piece in a session (D-8), a piece on a day, and a whole day. Re-scheduling never moves locked items. A locked day is never re-scheduled; if a change makes one of its placements impossible, the app reports the conflict instead of changing the day. A piece locked to a day that is cancelled there (V-2) is released and reported. An absence never releases a piece locked to a day; if the piece cannot be placed in any session that day, the conflict is reported as a shortfall (W-8). (new) | Must |
| W-7 | A course or week overview shows, per piece, how many sessions it needs, how many are scheduled and how many are owed. (new) | Must |
| W-8 | If the course cannot hold every piece's sessions, the app names the pieces that fall short, by how many sessions, and why (as in D-5). (new) | Must |
| W-9 | Scheduling a course or week may take a while; there is no time limit. While it runs, the app shows progress (which day and which round it is working on, and how far along it is), stays responsive, and can be cancelled. Cancelling keeps the best schedule found so far. (new) | Must |

### 4.7 Daily changes & schedule repair

| ID | Requirement | Priority |
| --- | --- | --- |
| V-1 | Player availability: players can be marked unavailable for specific clock-time windows on a day (e.g. lesson, illness). A window blocks a session when it overlaps the session's rehearsal part; an absence covering only the break does not block the session. (new) | Must |
| V-2 | Cancelled pieces: individual pieces can be cancelled for a day without removing them from the project. Cancellation overrides the locks of that piece, both session locks and day locks (D-8, W-6), except on a day locked as a whole (W-6), where the conflict is reported instead. The app reports what was released. (new) | Must |
| V-3 | Schedule repair: after recording changes (V-1, V-2) or adding pieces, Trubadix repairs the day's existing schedule while preserving locked slots (D-8) and changing as few existing assignments as possible — in repair, "fewest changes" ranks directly after placing as many sessions as possible (D-3). A room-only move counts as a change. (new) | Must |
| V-4 | Owed rehearsals: sessions that repair cannot fit become owed. Trubadix proposes a slot for each on a later day of the course that is not locked (W-6), where the piece is not cancelled (V-2), has not reached its daily maximum (A-5) and whose date is not after the piece's concert (A-7). The organiser accepts or rejects every proposal. If no later day has room, the session stays owed and is reported as a shortfall (W-8). (new) | Must |

### 4.8 Reviewing and exporting

| ID | Requirement | Priority |
| --- | --- | --- |
| R-1 | The daily review shows every session with its clock time, its rehearsal rooms, the seated players with their instruments, sections and positions, and the free players. | Must |
| R-2 | Pieces can swap rooms within a session. | Must |
| R-3 | Missing instruments or seats are highlighted and can be filled in on the spot. | Must |
| R-4 | Each free player can get an activity note per session (self-study, coaching, sectional, …). Notes survive schedule changes; if a change makes the player busy in that session, the note is flagged for review and not exported as a free-player activity. | Must |
| R-5 | Each player's day is shown as a timeline, with waiting gaps marked. | Must |
| R-6 | Schedules are saved in the project with room swaps, locks, and free-session activities. (new — the prototype loses them when you leave the page) | Must |
| R-7 | The Excel export lists, per session, every room with its piece and seated players (sorted by the instrument list's order, then section, position, name), then the free players with their activities, then any unscheduled pieces. | Must |
| R-8 | A one-page-per-player printout or export ("your day"). (new) | Should |

### 4.9 General

| ID | Requirement | Priority |
| --- | --- | --- |
| G-1 | Works fully offline. Nothing is sent anywhere except the update check. No telemetry, no account. | Must |
| G-2 | Runs on Windows 10/11 and macOS (Apple Silicon and Intel). | Must |
| G-3 | Interface in British English (default; the primary user lives in London) and Swiss German. Each language uses its own date, time and number formats (e.g. 16/07/2027 in English, 16.07.2027 in Swiss German). | Should |
| G-4 | Light and dark appearance. | Should |
| G-5 | Updates itself from GitHub Releases. | Must |
| G-6 | Startup animation: a short pixel-art animation of a bard playing a lute while the app loads (about 2 seconds). Original artwork; it must not copy any existing comic character. A click skips it, and it is left out when the system asks for reduced motion. (new) | Must |

## 5. Out of scope for the first release

Room sizes or equipment, several organisers editing at the same time, notifying players, a mobile version.

## 6. Revision notes (rev 2)

Decisions made while resolving the review:

- **Owed** now means any deficit (required total minus scheduled), matching W-7 — not only change-induced sessions.
- **Repair minimality is a mode guarantee**: "fewest changes" is forced directly after the placement count (D-3, V-3); course replans pass each day's prior schedule down so sessions and rooms stay put too (W-5).
- **No rehearsals after a concert date** (A-7); **cancellation overrides locks**, absence unlocks the affected pin, and the app reports both (D-8, V-2, W-6). Locked days are never changed — conflicts on them are reported (W-6).
- **Seat uniqueness** applies only to fully specified seats (S-3); **deletion cascades** are spelled out (A-4); pieces without players are listed, not scheduled (D-2).
- **One colour per number** (C-1), as in the prototype: section and position numbers share it. Seats use **position** only, not desks, so S-3 stays valid.
- The **break is a fixed 10 minutes at the end** of each session block; an absence blocks a session only when it overlaps the rehearsal part (D-1, V-1).
- Activity notes are flagged when a schedule change makes their player busy (R-4).
- **Every piece gets a distinct colour automatically** (C-8); the user can change it.
- One-click additions respect the daily maximum (D-6, A-5); proposals also skip post-concert days (V-4).
- Backups keep the last 20 versions (P-4); Excel rows sort by the instrument list's order (R-7, S-2); paste dedupe ignores case and surrounding spaces (A-1).