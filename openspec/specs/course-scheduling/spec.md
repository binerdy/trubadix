# course-scheduling Specification

## Purpose
Spread every piece's rehearsals over the days of a course or a week, then plan each day, without
touching what is already fixed.

## Requirements

### Requirement: Course calendar
A project SHALL have a first and last day, rehearsal weekdays and days off. Weeks run Monday to
Sunday.

#### Scenario: Day off
- **WHEN** Monday 12 July is a day off
- **THEN** no session is scheduled on it

### Requirement: Whole course and one week
Trubadix SHALL distribute each piece's needed sessions over the rehearsal days of the chosen window
(the whole course or one week) and produce a complete schedule for every day in it, following all day
rules and every recorded absence. Re-scheduling a week SHALL leave all other weeks exactly as they
are.

#### Scenario: Week re-plan
- **WHEN** week 2 is re-scheduled after an absence
- **THEN** every day of week 1 is unchanged

### Requirement: Fixed days
Days in the past and days locked as a whole SHALL never be changed; their sessions count towards each
piece's total. A conflict on a locked day SHALL be reported, not applied.

#### Scenario: Locked day
- **WHEN** a locked day is inside the window
- **THEN** its placements are identical after scheduling

### Requirement: Concert date
No session of a piece SHALL be scheduled after its concert date. A piece whose concert lies before the
window SHALL be reported as a shortfall with that reason.

#### Scenario: Concert on Thursday
- **WHEN** a piece's concert is on Thursday
- **THEN** none of its sessions is on Friday

### Requirement: Course goals
Course and week scheduling SHALL use their own ordered list of goals, set like the day goals: spread
a piece's sessions evenly, more sessions closer to the concert, even load per player and day, fewest
changes to the existing schedule. Within each day, the day goals apply.

#### Scenario: Spreading
- **WHEN** a piece needs 2 sessions over 10 days with spreading switched on
- **THEN** the two sessions are not on neighbouring days

### Requirement: Shortfalls and overview
If the window cannot hold every piece's sessions, the pieces that fall short SHALL be named with how
many sessions are missing and why. An overview SHALL show, per piece, sessions needed, scheduled and
still open.

#### Scenario: Overbooked player over the course
- **WHEN** a player's pieces need more sessions than the player is available for
- **THEN** the shortfall names that player

### Requirement: Progress, cancel, preview
Scheduling SHALL run without a time limit while showing which day and round it works on and how far
along it is; the app stays responsive and the run can be cancelled, keeping the best schedule so far.
The result SHALL be shown as a preview that is applied or discarded.

#### Scenario: Cancel
- **WHEN** the organiser cancels after three day checks
- **THEN** the preview shows the days scheduled so far and says the run stopped early
