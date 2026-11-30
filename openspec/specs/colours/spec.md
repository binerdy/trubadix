# colours Specification

## Purpose
Colours carry meaning for the people who plan with Trubadix, so they are consistent, chosen with
care, and never the only carrier of information.

## Requirements

### Requirement: What has a colour
Pieces, numbers and instruments SHALL each have a colour. A number SHALL have one colour wherever it
appears, as a section or as a position.

#### Scenario: Number colour
- **WHEN** the number 1 is pink
- **THEN** section 1 and position 1 are both pink

### Requirement: Distinct colours for new pieces
Every piece SHALL get its own pastel colour when it is created, pasted or imported, chosen to be as
far as possible from the colours of all other pieces. The choice SHALL be deterministic. The user can
change it at any time; Trubadix SHALL never recolour a piece on its own.

#### Scenario: Thirty pieces
- **WHEN** 30 pieces are added
- **THEN** each gets a colour, the first 24 are all different, and the same 30 names give the same colours again

### Requirement: Same colour everywhere
A colour SHALL look the same everywhere its thing appears: lists, grid, suggestions, review,
timelines and the Excel export, where it is the cell fill.

#### Scenario: Excel
- **WHEN** a day is exported
- **THEN** each piece cell has the piece's colour as fill

### Requirement: Readable text
Text on a colour SHALL reach a contrast ratio of at least 4.5:1, in light and dark appearance, with the
text colour chosen automatically.

#### Scenario: Mid grey
- **WHEN** a piece is coloured #808080
- **THEN** its name is drawn in a dark ink that reaches 4.5:1

### Requirement: Colour is never the only signal
Names and numbers SHALL stay visible wherever a colour is shown, so a black-and-white printout still
works.

#### Scenario: Printout
- **WHEN** the Excel export is printed in black and white
- **THEN** every room still names its piece and every seat its numbers
