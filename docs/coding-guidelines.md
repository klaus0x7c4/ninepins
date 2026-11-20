# Coding Guidelines

The baseline are the common [.NET / C# coding conventions](https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/coding-conventions).
This document only lists **project decisions** and deviations from that baseline.

Formatting, naming and similar style rules are not described here: they are configured in
[`.editorconfig`](../.editorconfig) and checked by the IDE and the build. The build treats all
warnings as errors (`TreatWarningsAsErrors`, `EnforceCodeStyleInBuild` in
[`Directory.Build.props`](../Directory.Build.props)). Summary of the configured rules:

- UTF-8 without BOM, LF line endings, 4 spaces (2 for project/XML files).
- File-scoped namespaces.
- Private fields: `_camelCase`. Constants and `static readonly` fields (used like constants):
  `PascalCase`.
- Accessibility modifiers are always written explicitly.
- `var` may be used everywhere.

## Design

- **Extensibility where the domain requires it** (open/closed principle), e.g.:
  - **Game systems** (120 / 100 / 200 throws, later more): one class per game system behind a
    common interface – no `switch` on the game system spread across the code.
  - **Report layouts**: one class per layout (ADR-0007).
  - **Lane control** (later stage): connected through an interface.
- Otherwise: **no abstractions in advance** (YAGNI). Introduce an interface or extension point
  when a second implementation or a test actually needs it.
- **Persistence:** NHibernate's `ISession` is the repository and unit of work – use it directly.
  No `IRepository<T>`, per-entity repositories or unit-of-work wrappers (ADR-0013).
- **Schema changes:** a new or changed entity is mapped by the conventions (ADR-0014) and needs a
  new migration in `NinePins.NHib/Migrations` with literal values, numbered with its creation time
  `yyyyMMddHHmm`; never edit a released migration. The schema validation test checks that mapping
  and migrations match.
- **Domain logic lives in `NinePins.Contracts`** (scoring, age groups, validation of domain
  rules) and is testable without database and UI. The UI and the persistence layer do not
  calculate results themselves.

## Visibility

- Members and types are **as restrictive as possible**: `private` by default, `internal` for
  everything not used outside its project, `public` only for real API.
- Classes are `sealed` unless they are designed for inheritance.
- Exception: entities in `NinePins.Contracts` must stay NHibernate-compatible (not sealed,
  `virtual` members, protected parameterless constructor; ADR-0004).

## Exceptions

- **Throw early:** validate arguments and domain rules where they enter (e.g.
  `ArgumentNullException.ThrowIfNull`, `ArgumentOutOfRangeException.ThrowIfNegative`).
- **Domain rules** (user input errors) throw `DomainValidationException` with a `ValidationError`
  code; entities are always valid. Programming errors (null, undefined enum values) throw the
  usual argument exceptions (ADR-0011).
- **Catch late:** only where the exception can really be handled, or at the UI boundary, where it
  is logged and shown to the user as an understandable, localized message.
- A **global handler** catches and logs everything unexpected. It cannot help with exceptions
  thrown during Avalonia's layout or binding (measure, a window resize): the error dialog needs a
  working layout pass itself, and an exception from the window procedure ends the process. So
  code the UI calls during layout must not throw: property getters bound in views, converters,
  and `ToString()` of items in `ItemsSource` (controls such as `ComboBox` call it for text search).
- **Records** whose public properties can throw (e.g. `Choice<T>.RequiredValue`) override
  `ToString()`: the generated one reads every public property.
- No empty `catch` blocks; no `catch (Exception)` without logging or rethrowing (`throw;`, not
  `throw ex;`).

## MVVM (Avalonia, CommunityToolkit.Mvvm)

- No logic in code-behind; views only bind to their view model.
- View models do not reference Avalonia controls.
- Use the CommunityToolkit source generators (`[ObservableProperty]`, `[RelayCommand]`) instead
  of hand-written properties and commands.
- UI texts only through the localization infrastructure (ADR-0009, `I18n/Resx.Readme.md`).
- Colors only through the theme brushes in `Themes/Colors.axaml`. A new color pair or control
  state is checked for contrast in the light and the dark theme (at least 4.5:1 for text, 3:1 for
  large text, icons and borders; ADR-0016), including selection, hover, focus and disabled.

## Dependency injection

- Constructor injection only; no service locator, no static access to the container.

## Date and time

- `DateOnly` for dates without time (birth date, season start/end).
- Do not use `DateTime.Now` / `DateTimeOffset.Now` / `DateTime.Today` in logic: inject
  `TimeProvider`, so date-dependent rules (e.g. age groups) can be tested with fixed dates.

## Async

- No `async void` except for event handlers. A task that is not awaited, e.g. started from a property
  change, is started with `ReportErrors()` (`Infrastructure/TaskExtensions`), so its exception reaches the
  global error handler; never discard it with `_ = …`.
- No blocking on tasks (`.Result`, `.Wait()`).

## Nullable reference types

- Nullable warnings are errors. Do not suppress them with `!` unless there is a reason, and
  then add a comment explaining it.

## Logging

- Use message templates with placeholders, not string interpolation:
  `_logger.LogInformation("Saved match report {MatchId}", match.Id)`.
- **No personal data in log files** (names, birth dates, pass numbers, photos): the PC is shared
  by several clubs. Log identifiers instead.

## Tests

- xUnit; naming `Method_Scenario_ExpectedResult`.
- Domain rules (scoring, ties, age groups) are covered by unit tests, including boundary cases.
- Test data is invented – never real personal data from `docs/resources/`.
