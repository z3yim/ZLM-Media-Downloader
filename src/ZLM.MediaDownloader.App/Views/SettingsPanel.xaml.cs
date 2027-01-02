using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Zlm.Ui;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App.Views;

/// <summary>One of our links as the template draws it (Zlm/ZlmSocialData.cs).</summary>
public sealed record SocialItem(string Id, string Name, string Url, Brush Glow, Geometry Mark);

public partial class SettingsPanel
{
    public SettingsPanel()
    {
        InitializeComponent();
        Links.ItemsSource = SocialData.Links.Select(l => new SocialItem("Social_" + l.Id, $"{l.Name}  {l.Handle}", l.Url, GlowOf(l.Glow), Geometry.Parse(l.Path))).ToArray();
        LinksTitle.Text = Loc.IsRtl ? SocialData.TitleAr : SocialData.TitleEn;
        Loaded += (_, _) => Loc.Changed += Reword;
        Unloaded += (_, _) => Loc.Changed -= Reword;
    }

    private void Reword() => LinksTitle.Text = Loc.IsRtl ? SocialData.TitleAr : SocialData.TitleEn;

    private static Brush GlowOf(uint[] colours)
    {
        static Color C(uint v) => Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v);
        var b = new LinearGradientBrush([.. colours.Select((c, i) => new GradientStop(C(c), colours.Length == 1 ? 0 : i / (colours.Length - 1.0)))], new Point(0, 0), new Point(1, 1));
        b.Freeze();
        return b;
    }

    private static SocialItem ItemOf(object button) => (SocialItem)((Button)button).DataContext;
    private void OpenLink(object sender, RoutedEventArgs e) => Ui.Open(ItemOf(sender).Url);
    private void CopyLink(object sender, MouseButtonEventArgs e) { Ui.Copy(ItemOf(sender).Url); e.Handled = true; }
    private void Lift(object sender, MouseEventArgs e) { var on = ((Button)sender).IsMouseOver; Motion.Lift((Button)sender, on ? -2 : 0, on ? 1.06 : 1); }
    private void Push(object sender, MouseButtonEventArgs e) => Motion.Lift((Button)sender, 0, 0.96);
}
