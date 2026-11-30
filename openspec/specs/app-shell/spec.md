# app-shell Specification

## Purpose
Make Trubadix feel like one calm, local app on Windows and macOS.

## Requirements

### Requirement: Offline and private
Trubadix SHALL work fully offline. The only network access SHALL be the update check. No telemetry,
no account.

#### Scenario: No network
- **WHEN** the computer is offline
- **THEN** every feature except the update check works

### Requirement: Both platforms, one app
Trubadix SHALL run on Windows 10/11 and macOS (Apple Silicon and Intel) from the same Uno Skia
desktop app.

#### Scenario: Same screens
- **WHEN** a project is opened on Windows and on a Mac
- **THEN** both show the same screens and schedules

### Requirement: Languages
The interface SHALL be British English and Swiss German, each with its own date, time and number
formats. Without a choice, Trubadix follows the system language. A changed language SHALL take effect
after a restart. Project files SHALL stay language-independent.

#### Scenario: Dates
- **WHEN** the interface is British English
- **THEN** 16 July 2027 shows as 16/07/2027, and as 16.07.2027 in Swiss German

### Requirement: Local settings
Settings (language, nightly opt-in, recent projects, the "Try again" counter per project, the last
update check) SHALL be plain JSON in a `Trubadix.Data` folder under the user's local application
data, apart from the program folder, so uninstalling never deletes them. `TRUBADIX_DATA_DIR` MAY
override the folder for development.

#### Scenario: Corrupt settings
- **WHEN** the settings file cannot be read
- **THEN** Trubadix starts with default settings

### Requirement: Startup animation
A short pixel-art animation of a bard playing a lute SHALL play while the app starts (about two
seconds). The artwork SHALL be original. A click skips it, and it SHALL be left out when the system
asks for reduced motion (Windows client-area animations off, macOS "Reduce motion").

#### Scenario: Reduced motion
- **WHEN** Windows animations are switched off
- **THEN** Trubadix opens without the animation

### Requirement: Errors are visible
A screen that fails to open SHALL show the error instead of the previous screen, and unexpected errors
SHALL be written to `logs/crash.log` in the data folder.

#### Scenario: Failing screen
- **WHEN** a section throws while opening
- **THEN** its message is shown in the content area and logged
