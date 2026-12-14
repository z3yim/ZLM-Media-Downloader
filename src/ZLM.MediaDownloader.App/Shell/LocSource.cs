using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App;

/// <summary>Bindable view of <see cref="Loc"/>: {l:T key} binds to this[key]; everything refreshes when the language changes.</summary>
public sealed class LocSource : INotifyPropertyChanged
{
    public static LocSource Instance { get; } = new();
    private LocSource() => Loc.Changed += () =>
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FlowDirection)));
    };

    public string this[string key] => Loc.T(key);
    public FlowDirection FlowDirection => Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>XAML: Text="{l:T home.title}".</summary>
[MarkupExtensionReturnType(typeof(object))]
public sealed class T(string key) : MarkupExtension
{
    public string Key { get; set; } = key;
    public override object ProvideValue(IServiceProvider sp) =>
        new Binding($"[{Key}]") { Source = LocSource.Instance, Mode = BindingMode.OneWay }.ProvideValue(sp);
}
