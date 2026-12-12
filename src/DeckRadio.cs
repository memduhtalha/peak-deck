// Song recognition: the key, the menu and the small window for the access key.
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace RetroDeck
{
    partial class Deck
    {
        void Identify()
        {
            if (!radio.On || !radio.Playing) { Say(T("ONLY FOR RADIO|NUR BEIM RADIO")); return; }
            if (!radio.Ear.Ready) { Later(AskForKey); return; }
            radio.Identify();
            Notice(T("LISTENING ...|HÖRE ZU ..."));
        }

        MenuItem EarMenu()
        {
            var ear = radio.Ear;
            var menu = Item("Song recognition|Songerkennung", ear.Ready && ear.Auto, null);
            menu.Items.Add(Item("Which song is this? (H)|Welcher Song ist das? (H)", false, Identify));
            var auto = Item("Recognize automatically when the station does not tell|Automatisch erkennen, wenn der Sender nichts anzeigt", ear.Auto, () => { ear.Auto = settings.Ear = !ear.Auto; });
            auto.IsEnabled = ear.Ready;
            menu.Items.Add(auto);
            menu.Items.Add(new Separator());
            menu.Items.Add(Item(ear.Ready ? "Change the access key ...|Zugangsschlüssel ändern ..." : "Set up ...|Einrichten ...", false, () => Later(AskForKey)));
            if (ear.Ready) { var used = Item(T("Requests so far: |Bisherige Abfragen: ") + ear.Asked, false, null); used.IsEnabled = false; menu.Items.Add(used); }
            return menu;
        }

        Window BuildKeyWindow(out TextBox box)
        {
            var text = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 14), LineHeight = 20 };
            text.Inlines.Add(new Run(T("Song recognition uses the service AudD and needs your own access key (API token).|Die Songerkennung nutzt den Dienst AudD und braucht deinen eigenen Zugangsschlüssel (API-Token).")));
            text.Inlines.Add(new LineBreak());
            text.Inlines.Add(new Run(T("The first 300 requests are free, after that AudD charges for them. PEAK asks about once per song.|Die ersten 300 Abfragen sind kostenlos, danach verlangt AudD Geld dafür. PEAK fragt etwa einmal pro Song.")));
            text.Inlines.Add(new LineBreak());
            text.Inlines.Add(new Run(T("For each request, 11 seconds of the radio program are sent to AudD, never your microphone.|Pro Abfrage gehen 11 Sekunden vom Radioprogramm an AudD, nie dein Mikrofon.")));
            text.Inlines.Add(new LineBreak());
            var link = new Hyperlink(new Run(T("Get a key at AudD|Schlüssel bei AudD holen"))) { Foreground = new SolidColorBrush(light.Color) };
            link.Click += (s, e) => { try { Process.Start(Recognizer.SignUp); } catch (System.ComponentModel.Win32Exception) { } };
            text.Inlines.Add(link);

            var entry = box = new TextBox { Padding = new Thickness(8, 6, 8, 6), FontSize = 14, Background = Solid("#14161B"), Foreground = Brushes.White, CaretBrush = Brushes.White, BorderBrush = Solid("#555B66"), MaxLength = 200 };
            var save = new Button { Content = T("Save|Speichern"), IsDefault = true, MinWidth = 100, Padding = new Thickness(12, 5, 12, 5), Margin = new Thickness(0, 14, 8, 0) };
            var cancel = new Button { Content = T("Cancel|Abbrechen"), IsCancel = true, MinWidth = 100, Padding = new Thickness(12, 5, 12, 5), Margin = new Thickness(0, 14, 0, 0) };
            var remove = new Button { Content = T("Remove the key|Schlüssel entfernen"), Padding = new Thickness(12, 5, 12, 5), Margin = new Thickness(0, 14, 8, 0), Visibility = radio.Ear.Ready ? Visibility.Visible : Visibility.Collapsed };
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            row.Children.Add(remove); row.Children.Add(save); row.Children.Add(cancel);
            var all = new StackPanel { Margin = new Thickness(22) };
            all.Children.Add(text);
            all.Children.Add(new TextBlock { Text = T("Access key|Zugangsschlüssel"), Margin = new Thickness(0, 0, 0, 4), Foreground = Solid("#A9B0BC") });
            all.Children.Add(entry); all.Children.Add(row);
            var window = new Window { Title = T("Song recognition|Songerkennung"), Content = all, Width = 500, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterScreen, Topmost = settings.Top,
                Background = Solid("#1E2127"), Foreground = Solid("#E6E9EE"), FontFamily = new FontFamily("Segoe UI"), FontSize = 13, ShowInTaskbar = false };
            save.Click += (s, e) => {
                if (entry.Text.Trim().Length == 0) { entry.Focus(); return; }
                radio.Ear.SetKey(entry.Text);
                window.Close();
                Notice(T("SONG RECOGNITION ON|SONGERKENNUNG AN"));
                if (radio.On && radio.Playing) radio.Identify();
            };
            remove.Click += (s, e) => { radio.Ear.SetKey(""); window.Close(); Notice(T("KEY REMOVED|SCHLÜSSEL ENTFERNT")); };
            window.Loaded += (s, e) => { Keyboard.Focus(entry); };
            return window;
        }

        void AskForKey()
        {
            TextBox box;
            var window = BuildKeyWindow(out box);
            if (IsVisible) window.Owner = this;
            window.ShowDialog();
        }
    }
}
