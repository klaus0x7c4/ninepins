# 0011. Domain validation with always-valid entities and error codes

- Status: Accepted
- Date: 2026-10-12

## Context

The entities in `NinePins.Contracts` have rules (required names, maximum lengths, date ranges,
players per team matching the game system, one registration per team and season, …). Violations
caused by user input must be shown as **localized** messages (German/English, ADR-0009), while
`NinePins.Contracts` has no dependency on the UI resources. The coding guidelines ask to throw
early and catch late.

Alternatives considered:
- **DataAnnotations** (`[Required]`, `[MaxLength]`, `IValidatableObject`) on the entities: reports
  all errors at once, but entities may be invalid until someone calls the validator, messages are
  strings (localization would need resources in `Contracts`), and rules across fields or objects
  become special cases.
- **`Validate()` method** returning a list of errors: same drawback of possibly invalid entities.

## Decision

- Entities are **always valid**: constructors, property setters and methods check the domain rules
  and throw a **`DomainValidationException`** if a rule is violated; the entity keeps its previous
  state.
- The exception carries a **`ValidationError`** code (enum) and optional format arguments (e.g.
  the maximum length). The UI shows the localized text of the resource key
  `ValidationError.<Value>` (key convention `EnumName.Value`), formatted with the arguments.
  The exception message is English and only meant for log files; arguments contain no personal
  data.
- Programming errors (null references, undefined enum values) throw the usual
  `ArgumentNullException` / `ArgumentOutOfRangeException`, not `DomainValidationException`.
- Texts are trimmed; optional texts that are empty become `null`.
- Limits are public constants of the entity (e.g. `Player.MaxNameLength`), so view models (M4) can
  validate form fields live (e.g. with `ObservableValidator`) using the same values, and the
  persistence mapping (M2) can use them for column lengths.
- Rules that need other data from the database (unique pass number, a single venue per
  installation, delete protection) are checked by the persistence/application layer when saving
  (M2/M4), with codes from the same enum.
- The `DataAnnotations` attributes of the early draft are removed from the master data entities.

## Consequences

- An invalid entity cannot be created, neither in the UI nor in the scoring engine or tests.
- All domain rules live in `NinePins.Contracts` and are unit-tested without framework.
- Only the first violated rule of an operation is reported; showing all field errors of a form at
  once is the job of the view model (M4), which partly duplicates simple checks (required, length)
  but shares the limits.
- Entities use setter methods (e.g. `Season.SetPeriod`, `League.SetGameSystem`) where several
  values must be validated together.
- A test checks that every `ValidationError` value has a text in all UI languages.
