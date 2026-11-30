# release-pipeline Specification

## Purpose
Ship tested builds for Windows and macOS automatically and keep installed apps up to date.

## Requirements

### Requirement: Pull request and branch validation
Every pull request and every push to `develop` or `main` SHALL build the solution and run all tests on
Windows and macOS.

#### Scenario: Failing test on macOS
- **WHEN** a test fails only on macOS
- **THEN** the CI check fails

### Requirement: Single version source
`<Version>` in `Directory.Build.props` SHALL be the only place the product version is defined, in the
form `MAJOR.MINOR.PATCH`.

#### Scenario: Malformed version
- **WHEN** `<Version>` is `0.1`
- **THEN** every workflow that reads it fails with a message naming the expected format

### Requirement: Release gate on pull requests into main
A pull request into `main` SHALL fail CI when the tag `v<Version>` already exists.

#### Scenario: Forgotten version bump
- **WHEN** `v0.1.0` is released and a pull request into `main` still has `<Version>` 0.1.0
- **THEN** CI fails and asks to bump the version on `develop`

### Requirement: Packages for three platforms
Releases SHALL contain Velopack packages for Windows x64 and for macOS on Apple Silicon and Intel, as
separate channels in one GitHub release. Windows packages are signed when a certificate secret is
configured. macOS packages are not notarised; they carry the ad-hoc signature Apple Silicon needs.

#### Scenario: One release
- **WHEN** a release is published
- **THEN** it holds the Windows installer and both macOS packages

### Requirement: Stable release
Every push to `main` SHALL read `<Version>` and, when `v<Version>` does not exist, test, package and
publish it. When the tag exists, the workflow SHALL skip without failing.

#### Scenario: Merge releases the new version
- **WHEN** `<Version>` 0.2.0 reaches `main` and `v0.2.0` does not exist
- **THEN** the release `v0.2.0` is published from that commit

### Requirement: Nightly pre-release
A scheduled workflow SHALL package `develop` daily as `v<Version>-nightly.<run>` when it changed in the
last 24 hours, and SHALL refuse when `v<Version>` is already released.

#### Scenario: Version not bumped after a release
- **WHEN** `v0.1.0` is released and `develop` still has `<Version>` 0.1.0
- **THEN** the nightly fails and asks to bump the version

### Requirement: Auto-update
The installed app SHALL check GitHub Releases at startup and every four hours, download a newer
release in the background and install it when the app exits; a banner offers "Restart now". The time
and result of the last check SHALL be shown in Settings, and failures SHALL be written to
`logs/update.log`. Nightly releases are offered only to users who opted in.

#### Scenario: Offline check
- **WHEN** the update check fails because the computer is offline
- **THEN** the failure is logged, Settings shows it, and an already downloaded update stays ready
