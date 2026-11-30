# seats Specification

## Purpose
Record where each player sits in each piece, so the schedule and the export say who sits where.

## Requirements

### Requirement: Seat per piece
For each player in each piece, an instrument, a section number and a position number MAY be set. A
player's seat can differ from piece to piece.

#### Scenario: Different seats
- **WHEN** Anna plays viola 1.2 in one piece and violin 2.1 in another
- **THEN** both seats are kept

### Requirement: No double seats
Within a piece, no two players SHALL share the same instrument, section and position. The rule
applies only when all three are set; partial seats never clash. A clash SHALL be explained by naming
the player who has the seat, and SHALL NOT be saved.

#### Scenario: Clash
- **WHEN** Ben is given vl 1.1 and Anna already has vl 1.1 in the same piece
- **THEN** Trubadix says the seat is taken by Anna and keeps Ben's previous seat

#### Scenario: Different section
- **WHEN** Ben is given vl 2.1 and Anna has vl 1.1
- **THEN** the seat is saved

### Requirement: Instrument list
Instruments SHALL come from an editable list (code, label, optional colour). The default list is
violin, viola, cello, double bass, harp, harpsichord, oboe, flute, clarinet (vl, vla, c, db, h, hsch,
ob, fl, cl). The list's order is the export order. Removing an instrument clears it from seats.

#### Scenario: Export order
- **WHEN** viola is moved above violin
- **THEN** violas are listed before violins in each room of the Excel export

### Requirement: Editing in three places
Seats SHALL be editable from the piece view, the player view and the day review; missing instruments
or positions SHALL be marked in the review.

#### Scenario: Missing seat
- **WHEN** a scheduled piece has a player without a position
- **THEN** the room in the day review says how many seats are incomplete
