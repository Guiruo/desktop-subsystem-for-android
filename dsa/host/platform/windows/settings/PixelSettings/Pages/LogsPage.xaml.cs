using System.Collections.Specialized;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Pixel.Settings.Core;

namespace Pixel.Settings.Pages;

public partial class LogsPage : Page
{
    private static LogViewModel ViewModel => App.Logs;

    public LogsPage()
    {
        InitializeComponent();
        DataContext = ViewModel;
        foreach (var priority in LogViewModel.Priorities)
        {
            PriorityBox.Items.Add(new ComboBoxItem { Content = App.Text.Get($"Logs_Priority_{priority}"), Tag = priority });
        }
        PriorityBox.SelectedIndex = Math.Max(0, LogViewModel.Priorities.ToList().IndexOf(ViewModel.Priority));
        // Android reads its log for this page only while the page is shown.
        Loaded += async (_, _) =>
        {
            ViewModel.Lines.CollectionChanged += OnLinesChanged;
            await ViewModel.StartAsync();
        };
        Unloaded += (_, _) =>
        {
            ViewModel.Lines.CollectionChanged -= OnLinesChanged;
            ViewModel.Release();
        };
    }

    /// <summary>Names each row for a screen reader as the line reads as a sentence: the time,
    /// the priority as a word, the tag and the message. Set here, on the container, because
    /// WinUI does not evaluate a Binding in a Style Setter's Value.</summary>
    private void OnLineContainerChanging(ListViewBase sender, ContainerContentChangingEventArgs e)
    {
        if (e.Item is LogLine line)
        {
            AutomationProperties.SetName(e.ItemContainer, line.Spoken(App.Text));
        }
    }

    /// <summary>Keeps the newest line in view while the log is not paused.</summary>
    private void OnLinesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (ViewModel.Paused
            || e.Action is not (NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Reset)
            || LinesList.Items.Count == 0)
        {
            return;
        }
        LinesList.ScrollIntoView(LinesList.Items[^1]);
    }

    /// <summary>Ctrl+C copies the selected lines, as the menu does.</summary>
    private void OnLinesKeyDown(object sender, KeyRoutedEventArgs e)
    {
        var control = Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(
            Windows.System.VirtualKey.Control);
        if (e.Key == Windows.System.VirtualKey.C
            && (control & Windows.UI.Core.CoreVirtualKeyStates.Down) != 0)
        {
            CopySelected();
            e.Handled = true;
        }
    }

    private void OnCopyMenu(object sender, RoutedEventArgs e) => CopySelected();

    /// <summary>Puts the selected lines on the clipboard, each as the log prints it.</summary>
    private void CopySelected()
    {
        var text = ViewModel.CopyText(LinesList.SelectedItems.OfType<LogLine>());
        if (text.Length > 0)
        {
            Shell.CopyText(text);
        }
    }

    private void OnPriorityChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PriorityBox.SelectedItem is ComboBoxItem { Tag: string priority })
        {
            ViewModel.Priority = priority;
        }
    }

    private async void OnSaveDiagnostics(object sender, RoutedEventArgs e)
    {
        var picker = new Windows.Storage.Pickers.FileSavePicker
        {
            SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.DocumentsLibrary,
            SuggestedFileName = $"pixel-diagnostics-{DateTime.Now:yyyyMMdd-HHmmss}",
        };
        picker.FileTypeChoices.Add(App.Text.Get("Logs_SaveDialogFilter"), [".zip"]);
        if (App.MainWindow is { } window)
        {
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WindowChrome.Handle(window));
        }
        if (await picker.PickSaveFileAsync() is { } file)
        {
            await ViewModel.SaveDiagnosticsAsync(file.Path);
        }
    }
}
