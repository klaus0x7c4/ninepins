# 0009. Localization with resx resources and the Resx markup extension

- Status: Accepted
- Date: 2026-10-10

## Context

The UI is multilingual (German and English) from the start (Q4). The user should be able to switch
the language at runtime, without restarting the app. Texts are also created in view models
(messages, enum values) and must follow a language change as well.

## Decision

- Texts live in resx files in `src/NinePins.Desktop/I18n/`: `Texts.resx` (neutral = English,
  `NeutralLanguage` en-US) and `Texts.de.resx` (German). No designer classes are generated; keys are
  plain strings.
- `ILocalizer` (implemented by `Localizer` → `ResourceLocalizer` → `LocalizerBase`) provides the
  texts for its `CurrentUICulture` and raises `PropertyChanged` when the culture changes.
- XAML uses the `Resx` markup extension (static key, bound key, prefix, format arguments). It creates
  bindings on `ILocalizer.CurrentUICulture`, so all texts update immediately on a language change.
  It uses Avalonia's markup extension duck typing (no `MarkupExtension` base class, typed
  `BindingBase ProvideValue()`) and positional constructor arguments, so up to two format arguments
  are written inline (`{i18n:Resx Key, {Binding Arg0}, {Binding Arg1}}`). Arguments to be localized
  are nested `Resx` extensions (Avalonia supports nested multi-bindings).
- View models expose texts as `ILocalizable` (`Localized`, `NotLocalized`, `LocalizedLines`) instead
  of finished strings; enum values are localized as `EnumName.ValueName`.
- A value `%OtherKey%` forwards to another key, e.g. to share glossary terms.
- Key naming convention (Q39) and usage: see `src/NinePins.Desktop/I18n/Resx.Readme.md`.
- Only the UI language is set by the app (`CurrentUICulture`); date and number formats follow the
  user's regional settings (`CurrentCulture`, Q40). The match report gets its own culture, passed
  in when the report is created, default `de-DE` (Q41).
- The localizer is set once at startup as `Resx.Localizer` (static, needed by the markup extension)
  and registered in the DI container as `ILocalizer` for view models (ADR-0008).

## Consequences

- Language switch at runtime without restart; translators only edit resx files.
- Keys are not checked at compile time: a missing key shows the key itself and logs a warning.
- `Resx.Localizer` is a static accessor next to DI; it must be set before any XAML is loaded.
- Additional languages need a further `Texts.<culture>.resx` and an entry in
  `Localizer.SupportedCultures`.
