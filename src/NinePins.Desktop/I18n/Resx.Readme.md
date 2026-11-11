# HowTo: Use Resx

Texts live in `Texts.resx` (neutral = English) and `Texts.de.resx` (German). In the examples below,
`i18n` is the XAML namespace `xmlns:i18n="using:NinePins.Desktop.I18n"`.

## Lookup rules

- A missing key shows the key itself and logs a warning, once per key.
- A value `%OtherKey%` forwards to `OtherKey` (chains are allowed, cycles are detected).
- Enum values are looked up as `EnumName.ValueName`, e.g. `MyEnum.SomeValue`.
- Format arguments (`{0}`, `{1:N1}`, …) are formatted with `CultureInfo.CurrentCulture`, i.e. the
  user's regional settings and not the UI language (Q40). An invalid format string is shown
  unformatted and logged.

## Key naming convention

| Kind | Pattern | Example |
|---|---|---|
| Text in a view | `<View>.<Element>` | `SettingsView.ClubName`, `MainView.Title` |
| Additional texts of an element | `<View>.<Element>.<Kind>` | `SettingsView.ClubName.Tooltip`, `SettingsView.ClubName.Watermark` |
| Messages from view models | `<View>.<Message>` | `MatchReportView.LineupIncomplete` |
| Generic UI words | `Common.<Text>` | `Common.Save`, `Common.Cancel` |
| Domain terms (glossary) | `Term.<GlossaryName>` | `Term.TotalPins`, `Term.ClearingPins` |
| Enum values (fixed by code) | `<EnumName>.<Value>` | `Gender.Female`, `ValidationError.NameRequired` |

- English identifiers in PascalCase (`Title`, not `Titel`), domain terms named as in `docs/glossary.md`.
- `<View>` is the view's class name, so keys can be found by searching for it.
- `Common` only for texts with the same meaning everywhere in both languages; if in doubt, keep the
  text view-specific (e.g. "Open" is "Öffnen" as a button but "Offen" as a state).
- Domain terms are translated once under `Term.*`; views use them directly or forward to them
  (`MatchReportView.TotalPinsHeader` = `%Term.TotalPins%`).
- Keys with format placeholders (`{0}`) get no special suffix.
- Texts depending on a count get one key per plural category: `<Key>.One` and `<Key>.Other`
  (e.g. `MasterDataView.ItemCount.One` = `{0} entry`), see 9.

## Setup

Set the localizer once on application startup, before any XAML is loaded:
```csharp
Resx.Localizer = new Localizer(logger); // any ILocalizer implementation
```
Until then `Resx` uses a `NoopLocalizer`, which shows the keys (e.g. in the designer).

## Use cases

### 1. Static key
```xml
<TextBlock Text="{i18n:Resx YourStaticKey}"/>
<!-- or -->
<TextBlock Text="{i18n:Resx Key=YourStaticKey}"/>
```

### 2. Dynamic key
```xml
<TextBlock Text="{i18n:Resx KeyBinding={Binding DynamicKey}}"/>
```
Always name `KeyBinding`: there is deliberately no positional constructor taking a binding, because
the IDE XAML language service cannot tell it apart from the `string` key constructor (MC3009
"multiple constructors that take '1' arguments").
The bound value may be a string key, an enum value or an `ILocalizable` (see 8.).

### 3. Key with prefix
The prefix is joined to the key (static or bound) with a `.`, e.g. Prefix="Foo" and key "Bar" becomes
"Foo.Bar". Useful if the bound value is not an enum but should use a common prefix.
```xml
<TextBlock Text="{i18n:Resx KeyBinding={Binding SomeCode}, Prefix=MyCodes}"/>
```

### 4. Formatted text with static key
Example: `YourStaticKey` = `Used {0} of {1}`, `Used` = 5, `Count` = 10 → "Used 5 of 10".

Up to two bound arguments are passed directly after the key (positional constructor arguments):
```xml
<TextBlock Text="{i18n:Resx YourStaticKey, {Binding Used}, {Binding Count}}"/>
```
More arguments or fixed values need the element syntax:
```xml
<TextBlock>
    <TextBlock.Text>
        <i18n:Resx Key="YourStaticKey">
            <i18n:ResxArg Binding="{Binding Used}"/>
            <i18n:ResxArg Value="10"/>
        </i18n:Resx>
    </TextBlock.Text>
</TextBlock>
```

### 5. Formatted text with arguments to be localized
An argument to be localized is a nested `Resx` (static or dynamic key); it follows a language
change as well.
```xml
<TextBlock Text="{i18n:Resx YourStaticKey, {i18n:Resx OtherKey1}, {i18n:Resx KeyBinding={Binding OtherKey2}}}"/>
<!-- element syntax -->
<i18n:ResxArg Binding="{i18n:Resx OtherKey1}"/>
```

### 6. Formatted text with dynamic key
Combine 2. (or 3.) with the arguments from 4. / 5. in element syntax.
```xml
<TextBlock>
    <TextBlock.Text>
        <i18n:Resx KeyBinding="{Binding DynamicKey}">
            <i18n:ResxArg Binding="{Binding Count}"/>
        </i18n:Resx>
    </TextBlock.Text>
</TextBlock>
```

### 7. Styles, setters and DataGrid columns
```xml
<Grid>
    <Grid.Styles>
        <Style Selector="TextBlock">
            <Setter Property="Text" Value="{i18n:Resx KeyBinding={Binding YourKey}}"/>
        </Style>
    </Grid.Styles>
    <TextBlock/>
</Grid>

<DataGrid ItemsSource="{Binding YourItemsSource}" AutoGenerateColumns="False">
    <DataGrid.Columns>
        <DataGridTextColumn Binding="{i18n:Resx KeyBinding={Binding YourKey}}"/>
    </DataGrid.Columns>
</DataGrid>
```

### 8. Texts created in code (view models)
Use `ILocalizable` for texts which must follow a language change, and bind them with
`KeyBinding` (2.):
```csharp
Message = new Localized("PlayerAdded", playerName);          // format key with arguments
Message = new NotLocalized(userInput);                       // fixed text
var lines = new LocalizedLines("• ");                         // one line per entry, with line prefix
lines.Add("MissingResult", laneNumber);
lines.Add(new Localized("MissingPlayer", position));
```
Arguments of `Localized` which are `ILocalizable` are localized as well.

To get a text directly, use the `ILocalizer` (`localizer["Key"]`, `localizer.Get(value)`).

### 9. Texts depending on a count (plural)
Never choose between singular and plural in code (`count == 1 ? … : …`); use `LocalizedPlural`:
```csharp
ItemCountText = new LocalizedPlural("MasterDataView.ItemCount", count); // {0} = count, further args follow
```
It selects `<Key>.One` or `<Key>.Other` by the Unicode CLDR plural rule of the UI language. German
and English only have these two categories (0 is "other"). A language with more categories (e.g.
Polish) needs its rule and categories in `LocalizedPlural` – or a switch to ICU MessageFormat; the
callers stay unchanged. A test checks that every `<Key>.One` has all categories in all languages.
