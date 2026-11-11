using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Metadata;

namespace NinePins.Desktop.I18n;

/// <summary>
/// markup extension for localized texts; Avalonia recognizes it by its <see cref="ProvideValue"/> method
/// (duck typing), so it does not derive from MarkupExtension
/// </summary>
public class Resx : IMultiValueConverter
{
    /// <summary>
    /// localizer used by all Resx instances; set it once at startup before any XAML is loaded, bindings
    /// created earlier keep the previous instance
    /// </summary>
    public static ILocalizer Localizer { get; set { field = value ?? throw new ArgumentNullException(nameof(value)); } }

    static Resx()
    {
        //Designer instance
        Localizer = new NoopLocalizer();
    }

    [DefaultValue(null)]
    public string? Key { get; set; }

    /// <summary>
    /// joined to the key (static or bound) with a '.', e.g. Prefix="Foo" and key "Bar" becomes "Foo.Bar"
    /// </summary>
    [DefaultValue(null)]
    public string? Prefix { get; set; }

    [DefaultValue(null)]
    public BindingBase? KeyBinding { get; set; }

    [Content]
    public List<ResxArg> Args { get; }

    public Resx() : this(null) { }

    /// <summary>
    /// static key: Text="{i18n:Resx Key}"; a dynamic key is set by name, Text="{i18n:Resx KeyBinding={Binding DynamicKey}}",
    /// there is deliberately no constructor taking only a binding (the IDE XAML language service reports
    /// one-argument constructor overloads as ambiguous, MC3009)
    /// </summary>
    public Resx(string? key)
    {
        Key = key;
        Args = [];
    }

    /// <summary>
    /// static key with one format argument: Text="{i18n:Resx Key, {Binding Arg0}}"
    /// </summary>
    public Resx(string key, BindingBase arg0) : this(key)
    {
        Args.Add(new ResxArg { Binding = arg0 });
    }

    /// <summary>
    /// static key with two format arguments: Text="{i18n:Resx Key, {Binding Arg0}, {Binding Arg1}}"
    /// </summary>
    public Resx(string key, BindingBase arg0, BindingBase arg1) : this(key, arg0)
    {
        Args.Add(new ResxArg { Binding = arg1 });
    }

    /// <summary>
    /// returns a binding; typed as object because the IDE XAML language service rejects a BindingBase return
    /// value for non-object properties such as TextBlock.Text (MC3104), the XAML compiler applies the binding
    /// at runtime
    /// </summary>
    public object ProvideValue()
    {
        BindingBase resultBinding;
        if (!string.IsNullOrEmpty(Key))
        {
            resultBinding = new Binding(nameof(ILocalizer.CurrentUICulture))
            {
                Source = Localizer,
                Mode = BindingMode.OneWay,
                Converter = new KeyConverter(Localizer, string.IsNullOrEmpty(Prefix) ? Key : Prefix + "." + Key)
            };
            if (Args.Count != 0)
            {
                var multibinding = new MultiBinding
                {
                    Converter = this,
                    Mode = BindingMode.OneWay,
                    Bindings = { resultBinding }
                };
                foreach (var arg in Args)
                {
                    multibinding.Bindings.Add(arg.Binding);
                }
                resultBinding = multibinding;
            }
        }
        else if (KeyBinding != null)
        {
            var multibinding = new MultiBinding
            {
                Converter = this,
                Mode = BindingMode.OneWay,
                Bindings = { KeyBinding }
            };
            foreach (var arg in Args)
            {
                multibinding.Bindings.Add(arg.Binding);
            }
            multibinding.Bindings.Add(new Binding(nameof(ILocalizer.CurrentUICulture)) { Source = Localizer });   // just to get changing localizations

            resultBinding = multibinding;
        }
        else
        {
            throw new InvalidOperationException("Resx markup extension requires either Key or KeyBinding to be set.");
        }

        return resultBinding;
    }

    object? IMultiValueConverter.Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values[0] == AvaloniaProperty.UnsetValue)     // happens in datagrid
            return BindingOperations.DoNothing;

        string? localized;
        if (!string.IsNullOrEmpty(Key))
        {
            localized = (string?)values[0];  // static key (with prefix), the binding has already localized it
        }
        else
        {
            localized = string.IsNullOrEmpty(Prefix)
                ? Localizer.Get(values[0])
                : Localizer.Get(Prefix, System.Convert.ToString(values[0], CultureInfo.InvariantCulture));
        }

        if (Args.Count > 0 && localized != null)
        {
            object?[] formatargs = new object[Args.Count];
            for (int i = 0; i < Args.Count; i++)
            {
                formatargs[i] = values[i + 1];
            }
            localized = Localizer.Format(localized, formatargs);
        }

        return localized;
    }

    private class KeyConverter(ILocalizer localize, string key) : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return localize[key];
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}

/// <summary>
/// format argument of <see cref="Resx"/> in element syntax: either a fixed <see cref="Value"/> or a
/// <see cref="Binding"/>; an argument to be localized is a nested <see cref="Resx"/> as binding
/// </summary>
public class ResxArg
{
    private BindingBase? _binding;

    [DefaultValue(null)]
    public object? Value { get; set; }

    /// <summary>
    /// the binding for the argument; if not set, a binding to <see cref="Value"/>
    /// </summary>
    [DefaultValue(null)]
    public BindingBase Binding
    {
        get { return _binding ?? new Binding { Source = Value }; }
        set { _binding = value; }
    }
}
