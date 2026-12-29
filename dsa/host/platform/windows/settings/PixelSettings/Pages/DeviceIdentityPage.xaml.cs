using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Pixel.Settings.Core;

namespace Pixel.Settings.Pages;

public partial class DeviceIdentityPage : Page
{
    private static DeviceIdentityViewModel ViewModel => App.DeviceIdentity;

    public DeviceIdentityPage()
    {
        InitializeComponent();
        DataContext = ViewModel;
        Loaded += async (_, _) => await ViewModel.LoadAsync();
    }

    private async void OnSave(object sender, RoutedEventArgs e) => await ViewModel.SaveAsync();

    private async void OnReset(object sender, RoutedEventArgs e)
    {
        if (await Shell.Confirm(App.Text.Get("IdentityResetConfirmTitle"), App.Text.Get("IdentityResetConfirmBody"),
                App.Text.Get("IdentityResetButton.Content")))
        {
            await ViewModel.ResetAsync();
        }
    }

    private async void OnRestart(object sender, RoutedEventArgs e) => await ViewModel.RestartAsync();

    /// <summary>Copies every specification as text, a row per line, and shows a check mark on
    /// the button for a moment. The clipboard can be held by another program, and then the
    /// button stays as it was.</summary>
    private async void OnCopySpecs(object sender, RoutedEventArgs e)
    {
        if (!Shell.CopyText(ViewModel.AboutText))
        {
            return;
        }
        // The check mark is only seen; a screen reader says it in words.
        Announce.Say(SpecsCopyButton, App.Text.Get("A11y_Copied"));
        await Shell.ShowCopiedAsync(SpecsCopyButton);
    }
}
