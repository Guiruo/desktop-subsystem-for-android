using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Pixel.Settings.Core;

namespace Pixel.Settings.Pages;

/// <summary>How Android reaches the network, the root certificates added to this PC that
/// Android trusts, and developer mode: how adb reaches Android through this PC's loopback
/// address.</summary>
public partial class NetworkPage : Page
{
    /// <summary>Reads where adb auto-connect stands while the page is shown.</summary>
    private readonly DispatcherTimer _adbTimer = new() { Interval = TimeSpan.FromSeconds(3) };

    private static SettingsViewModel ViewModel => App.Settings;

    public NetworkPage()
    {
        InitializeComponent();
        DataContext = ViewModel;
        _adbTimer.Tick += PollingTimers.Once(ViewModel.PollAdbAutoConnectAsync);
        PollingTimers.Attach(this, _adbTimer);
        Loaded += async (_, _) =>
        {
            await ViewModel.LoadAsync();
            await ViewModel.RefreshNetworkAsync();
        };
    }

    private async void OnRefresh(object sender, RoutedEventArgs e) => await ViewModel.RefreshNetworkAsync();

    private async void OnAdvancedNetworkingToggled(object sender, RoutedEventArgs e) =>
        await ViewModel.SetAdvancedNetworkingAsync(AdvancedNetworkingSwitch.IsChecked == true);

    private async void OnHostCertificatesToggled(object sender, RoutedEventArgs e) =>
        await ViewModel.SetHostCertificatesAsync(HostCertificatesSwitch.IsChecked == true);

    private async void OnDeveloperModeToggled(object sender, RoutedEventArgs e) =>
        await ViewModel.SetDeveloperModeAsync(DeveloperModeSwitch.IsChecked == true);

    private async void OnAdbAutoConnectToggled(object sender, RoutedEventArgs e) =>
        await ViewModel.SetAdbAutoConnectAsync(AdbAutoConnectSwitch.IsChecked == true);

    /// <summary>Copies the adb command, and shows a check mark on the button for a moment. The
    /// clipboard can be held by another program, and then the button stays as it was.</summary>
    private async void OnCopyAdbCommand(object sender, RoutedEventArgs e)
    {
        if (!Shell.CopyText(AdbCommand.Text))
        {
            return;
        }
        // The check mark is only seen; a screen reader says it in words.
        Announce.Say(AdbCopyButton, App.Text.Get("A11y_Copied"));
        await Shell.ShowCopiedAsync(AdbCopyButton);
    }

    private async void OnAdbPortChanged(object sender, RoutedEventArgs e) =>
        await ViewModel.SetAdbPortAsync(AdbPortBox.Text);

    private async void OnAdbPortKeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Enter)
        {
            await ViewModel.SetAdbPortAsync(AdbPortBox.Text);
        }
    }
}
