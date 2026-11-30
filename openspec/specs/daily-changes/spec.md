# daily-changes Specification

## Purpose
Keep the plan useful on the day itself, when people are absent, have lessons or forget their music.

## Requirements

### Requirement: Absences
A player SHALL be markable as absent for clock-time windows on a day, with an optional note. A window
blocks a session only when it overlaps the session's rehearsal part; an absence covering only the
10-minute break does not block it. Absences are stored as clock times so they stay right when a day's
frame changes.

#### Scenario: Break only
- **WHEN** Anna is away from 09:40 to 09:50 and the first session runs 09:00–09:50
- **THEN** Anna can still rehearse in the first session

### Requirement: Cancelled pieces
A piece SHALL be cancellable for one day without removing it from the project. A cancellation releases
the piece's session and day locks on that day, except on a day locked as a whole, where the conflict is
reported; the app says what was released.

#### Scenario: Cancellation with a lock
- **WHEN** a locked piece is cancelled on an unlocked day
- **THEN** the piece is not scheduled that day and a message says its lock was released

### Requirement: Repair
After changes, the day SHALL be re-scheduled from its existing schedule, keeping locked slots and
changing as few placements as possible; in repair, "fewest changes" ranks directly after placing as
many sessions as possible, whatever the goal list says. A room-only move counts as a change.

#### Scenario: One absence
- **WHEN** one player becomes absent in one session of a full day
- **THEN** the repaired schedule changes at most a few placements and keeps the rest

### Requirement: Owed sessions
Sessions that no longer fit SHALL become owed. Trubadix SHALL propose a slot for each on a later day
that is not locked, where the piece is not cancelled, below its daily maximum and not after its
concert; the organiser accepts or rejects each proposal. Without a fitting day, the session stays owed.

#### Scenario: Proposal
- **WHEN** a repair leaves one session of a piece unplaced
- **THEN** a free room-session on a later day is proposed and accepting it adds the placement
