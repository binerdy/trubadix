# players-and-pieces Specification

## Purpose
Capture who is on the course, what they play, and how much rehearsal each piece needs, with as
little typing as possible.

## Requirements

### Requirement: Adding by typing or pasting
Players and pieces SHALL be added one by one or as a pasted list (one name per line or per Excel
cell). Names SHALL be trimmed, and duplicates SHALL be skipped ignoring case, also against existing
names.

#### Scenario: Pasted column with a duplicate
- **WHEN** "Anna", "Ben" and "anna" are pasted while "Clara" exists
- **THEN** Anna and Ben are added once each

### Requirement: Sorted lists
Lists of players and pieces SHALL be sorted by name with the rules of the interface language.

#### Scenario: Swiss German sorting
- **WHEN** the interface is Swiss German
- **THEN** "Ärni" sorts next to "Arni", not after "Z"

### Requirement: Who plays what
Assignments SHALL be editable from a piece, from a player, and in a players × pieces grid with a fixed
header row and name column.

#### Scenario: Grid
- **WHEN** the organiser ticks a box in the grid
- **THEN** the player is in the piece everywhere in Trubadix

### Requirement: Removing with everything attached
Removing a player SHALL remove their assignments, seats, absences and activity notes. Removing a piece
SHALL remove its assignments and every placement, lock and cancellation of it. The app SHALL ask
first.

#### Scenario: Removing a piece
- **WHEN** a scheduled and locked piece is removed
- **THEN** no day contains it any more

### Requirement: Rehearsal need per piece
Each piece SHALL have the number of sessions it needs over the course (default 1), the most it may
get on one day (default 1), and an optional concert date. The daily maximum SHALL apply however a day
is scheduled.

#### Scenario: Daily maximum
- **WHEN** a piece needs 4 sessions with at most 2 per day
- **THEN** no schedule gives it 3 sessions on one day
