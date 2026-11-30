# day-scheduling Specification

## Purpose
Find, for one day, which pieces rehearse together in which rooms, so nobody is needed twice and
players wait as little as possible.

## Requirements

### Requirement: Day frame
A day SHALL have rooms (default 4), a start time, morning sessions (default 4), a lunch break,
afternoon sessions (default 3) and session lengths for morning and afternoon (default 50 minutes).
Every session SHALL end with a fixed 10-minute break included in its length. The project sets the
usual day; a single day MAY differ.

#### Scenario: Clock times
- **WHEN** the day starts at 09:00 with 50-minute sessions and a 60-minute lunch after four sessions
- **THEN** the fifth session starts at 13:20

### Requirement: Hard rules
No player SHALL be in two pieces in the same session, no session SHALL hold more pieces than rooms,
and no player SHALL be scheduled in a session they are absent for. Pieces without players SHALL be
listed as needing parts, not scheduled.

#### Scenario: Shared player
- **WHEN** two pieces share a player
- **THEN** they are never in the same session

### Requirement: Goal order
Placing as many piece-sessions as possible SHALL always come first. After that, the user's ordered
list of goals applies; each goal can be moved and switched on or off. The default is fewest waiting
gaps, then fewest sessions used.

#### Scenario: No waiting when possible
- **WHEN** a player's two pieces fit into consecutive sessions
- **THEN** the best suggestion has no waiting gap for that player

### Requirement: Suggestions
Up to six genuinely different suggestions SHALL be shown, best first. Suggestions that differ only in
the order of interchangeable sessions or in room numbers count as the same. "Try again" SHALL give
other suggestions; the same request SHALL otherwise give the same suggestions.

#### Scenario: Several options
- **WHEN** a realistic day is scheduled
- **THEN** more than one suggestion is offered, each with its sessions used and waiting gaps

### Requirement: Bottlenecks
If not everything fits, the pieces left out SHALL be named with the reason: a player who needs more
sessions than they are available for, more sessions than rooms × sessions, a piece someone in it can
never attend, or conflicts with other pieces.

#### Scenario: Overbooked player
- **WHEN** Anna plays in 9 pieces and the day has 7 sessions
- **THEN** 2 pieces are left out and Anna is named with 9 needed and 7 available

### Requirement: Further pieces that fit
Each suggestion SHALL list pieces that were not chosen but would still fit into a used session with a
free room, and add the ticked ones with it.

#### Scenario: Free room
- **WHEN** a session has a free room and an unchosen piece shares no players with it
- **THEN** the piece is offered for that session

### Requirement: Locks
A piece placed in a session (and optionally a room) MAY be locked; re-scheduling never moves it. An
absence that makes the lock impossible releases it, and the app says so.

#### Scenario: Absence releases a lock
- **WHEN** a locked piece's player becomes absent in that session
- **THEN** the lock is released, the piece moves, and a message names the piece

### Requirement: Speed
A realistic day (60 players, 30 pieces, 4 rooms, 7 sessions) SHALL be scheduled in under two seconds.

#### Scenario: Performance test
- **WHEN** the realistic fixture is scheduled in a Release build
- **THEN** it finishes in under two seconds
