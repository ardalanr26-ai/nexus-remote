using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Nexus.App.Pages;

internal static class Ui
{
    public static Brush B(string key) => (Brush)Application.Current.FindResource(key);

    public static TextBlock Text(string s, double size = 13, string brush = "Text", FontWeight? weight = null, bool display = false)
    {
        var t = new TextBlock { Text = s, FontSize = size, Foreground = B(brush), TextWrapping = TextWrapping.Wrap };
        if (weight is { } w) t.FontWeight = w;
        if (display) t.FontFamily = (FontFamily)Application.Current.FindResource("Display");
        return t;
    }

    public static TextBlock Title(string s) => Text(s.ToUpperInvariant(), 22, "Text", FontWeights.Bold, true);

    public static Border Card(string heading, UIElement body, double minWidth = 0)
    {
        var sp = new StackPanel();
        sp.Children.Add(Text(heading.ToUpperInvariant(), 11, "Accent", FontWeights.SemiBold, true));
        sp.Children.Add(new Border { Height = 10 });
        sp.Children.Add(body);
        return new Border
        {
            Background = B("Panel"), BorderBrush = B("Border"), BorderThickness = new Thickness(1),
            CornerRadius = (CornerRadius)Application.Current.FindResource("Radius"),
            Padding = new Thickness(18), Margin = new Thickness(0, 0, 14, 14), MinWidth = minWidth, Child = sp
        };
    }

    public static StackPanel Rows(params (string Label, string Value)[] rows)
    {
        var sp = new StackPanel();
        foreach (var (l, v) in rows)
        {
            var g = new Grid { Margin = new Thickness(0, 3, 0, 3) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.Children.Add(Text(l, 12, "TextDim"));
            var val = Text(v, 12); Grid.SetColumn(val, 1); g.Children.Add(val);
            sp.Children.Add(g);
        }
        return sp;
    }

    public static IReadOnlyList<string> LocalIPv4()
    {
        var result = new List<string>();
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            foreach (var ua in nic.GetIPProperties().UnicastAddresses)
                if (ua.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ua.Address))
                    result.Add(ua.Address.ToString());
        }
        return result;
    }
}

public sealed class PlaceholderPage : UserControl
{
    public PlaceholderPage(string title, string phase, string description)
    {
        var sp = new StackPanel();
        sp.Children.Add(Ui.Title(title));
        sp.Children.Add(Ui.Card("In development — " + phase,
            Ui.Text(description + "\n\nThis module is not implemented yet and has no active controls.", 13, "TextDim"), 420));
        Content = sp;
    }
}
