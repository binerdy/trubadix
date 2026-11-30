# review-and-export Specification

## Purpose
Let the organiser check and adjust a day before handing it out, and hand it out as Excel.

## Requirements

### Requirement: Day review
The review SHALL show every session with its clock time, its rooms with the piece and the seated
players (instrument, section, position), and the free players.

#### Scenario: Session card
- **WHEN** a day is scheduled
- **THEN** each session lists its rooms and who sits where

### Requirement: Room swaps and locks
A piece SHALL be movable to another room in its session, swapping with the piece already there, and
lockable in its session and room.

#### Scenario: Swap
- **WHEN** the piece in room 1 is moved to room 2
- **THEN** the piece that was in room 2 is now in room 1

### Requirement: Activities for free players
Each free player SHALL get an optional activity note per session (self-study, coaching, …). Notes
SHALL survive schedule changes; a note whose player now plays in that session SHALL be flagged and
not exported as a free-player activity.

#### Scenario: Player becomes busy
- **WHEN** a repair puts Anna into the session where she had "self study"
- **THEN** the note is flagged in the review and missing from the export's free players

### Requirement: Timelines
Each player's day SHALL be shown as a row of sessions in the pieces' colours, with waiting gaps
marked.

#### Scenario: Gap
- **WHEN** Ben plays in sessions 1 and 3 only
- **THEN** session 2 is marked as waiting in Ben's row

### Requirement: Saved in the project
Schedules SHALL be saved in the project with room swaps, locks and activities.

#### Scenario: Reopen
- **WHEN** the project is closed and opened again
- **THEN** the day's schedule, swaps, locks and notes are unchanged

### Requirement: Excel export
A day or the whole course SHALL export to Excel (one sheet per day): per session, every room with its
piece and seated players sorted by the instrument list's order, then section, position and name; then
the free players with their activities. Colours SHALL be cell fills with readable text, headers SHALL
be in the interface language, and dates and times in its formats.

#### Scenario: Course export
- **WHEN** a two-week course is exported
- **THEN** the workbook has one sheet per scheduled day, named by its date
