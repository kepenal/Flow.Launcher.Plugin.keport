using System.Windows;
using System.Windows.Controls;

namespace Keport;

public sealed class SettingsView : UserControl
{
    private readonly Settings _settings;
    private readonly Action _save;

    public SettingsView(Settings settings, Action save)
    {
        _settings = settings;
        _save = save;
        Build();
    }

    private void Build()
    {
        var language = Main.Language(_settings);
        string T(string key) => Texts.Get(language, key);
        var stack = new StackPanel { Margin = new Thickness(70, 10, 18, 10) };

        stack.Children.Add(Label(T("s_language")));
        var choice = new ComboBox
        {
            ItemsSource = new[] { "English", "Türkçe", "Auto" },
            SelectedItem = _settings.Language,
            Width = 160,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        choice.SelectionChanged += (_, _) =>
        {
            if (choice.SelectedItem is not string value) return;
            _settings.Language = value;
            _save();
            Dispatcher.BeginInvoke(Build);
        };
        stack.Children.Add(choice);

        Text(stack, T("s_server"), _settings.ApiUrl, v => _settings.ApiUrl = v);
        Text(stack, T("s_ports"), _settings.CommonPorts, v => _settings.CommonPorts = v);
        stack.Children.Add(Label(T("s_footer")));
        Content = stack;
    }

    private static TextBlock Label(string text)
    {
        var label = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 6) };
        label.SetResourceReference(TextBlock.ForegroundProperty, "Color05B");
        return label;
    }

    private void Text(Panel stack, string label, string value, Action<string> set)
    {
        stack.Children.Add(Label(label));
        var box = new TextBox { Text = value, Width = 360, HorizontalAlignment = HorizontalAlignment.Left };
        box.TextChanged += (_, _) =>
        {
            set(box.Text);
            _save();
        };
        stack.Children.Add(box);
    }
}
