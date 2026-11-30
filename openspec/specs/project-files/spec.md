# project-files Specification

## Purpose
Keep a whole course in one readable file that the organiser owns, can copy between Windows and macOS,
and never loses to a crash.

## Requirements

### Requirement: One project file
A project SHALL be a single UTF-8 JSON file with the extension `.trubadix.json` and a `formatVersion`
of 2. Entities (players, pieces, instruments) SHALL be flat lists with stable ids, and every
connection between them SHALL be a relation in a list of its own. Keys SHALL be written in a fixed
order and lists sorted, so that two saves of the same project are byte-identical. Sessions and rooms
SHALL be numbered from 1 in the file.

#### Scenario: Unchanged project saves identically
- **WHEN** a project is opened and saved without changes
- **THEN** the file content is byte-identical to before

#### Scenario: Renaming touches one line
- **WHEN** a player is renamed
- **THEN** only that player's entry changes in the file, because relations refer to ids

### Requirement: Safe saving and backups
Saving SHALL write to a temporary file in the same folder and then replace the original in one
step. Before each save that changes the file, the previous version SHALL be copied to
`.trubadix-backups` next to it; the last 20 versions per project SHALL be kept.

#### Scenario: Twenty-five saves
- **WHEN** a project is saved 25 times with changes
- **THEN** 20 backups exist and no temporary file is left behind

### Requirement: Validation on open
A relation that points to a missing id SHALL be reported by name and left out. A seat that clashes
with an earlier one (S-3) SHALL be reported and cleared; the assignment stays. Pieces without a valid
colour SHALL get one (C-8). The rest of the project SHALL still open. A file from a newer format SHALL
be refused with a message.

#### Scenario: Missing player
- **WHEN** an assignment refers to a player that is not in the file
- **THEN** the project opens, the assignment is left out and the issue is shown

### Requirement: Prototype import
Files from the web Rehearsal Planner (version 1) SHALL open: player lists and seats become
assignments, the instrument set becomes the instrument list (other sets are dropped silently), the
settings become the day frame, number colours become a list, and every piece needs one session with
at most one per day. The imported project SHALL be saved as a new Trubadix file.

#### Scenario: Prototype file
- **WHEN** the organiser opens a prototype file
- **THEN** all players, pieces, seats and colours appear and saving asks for a new file name

### Requirement: Cross-platform file names
Suggested file names SHALL replace the characters either Windows or macOS refuses
(`< > : " / \ | ? *` and control characters) on every platform.

#### Scenario: Name with a colon
- **WHEN** the project is called "Proben: Sommer"
- **THEN** the suggested file name is "Proben_ Sommer.trubadix.json" on Windows and on macOS

### Requirement: Never lose changes silently
The app SHALL ask before closing, opening another project or starting a new one while there are
unsaved changes, and SHALL show unsaved changes on the Save button. The last project SHALL reopen
on start.

#### Scenario: Closing with changes
- **WHEN** the organiser closes Trubadix after adding a player
- **THEN** Trubadix offers Save, Discard and Cancel
