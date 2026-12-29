using Pixel.Settings.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Foundation;

namespace Pixel.Settings;

/// <summary>
/// The window Windows' list of installed apps opens to uninstall an Android app. Windows has
/// already asked, so it uninstalls at once, shows how it ended, and closes itself after
/// success. Light Mica, like the settings window.
/// </summary>
public partial class UninstallAppWindow : Window
{
    private readonly UninstallAppViewModel _vm;
    private UninstallPage? _told;

    private UninstallAppWindow(string package)
    {
        _vm = new UninstallAppViewModel(
            new ProcessPixelCli(ProcessPixelCli.Locate(AppContext.BaseDirectory)), App.Text, package);
        InitializeComponent();
        var caption = App.Text.Get("UninstallWindow_Caption");
        WindowChrome.Setup(this, TitleBar,
            Path.Combine(AppContext.BaseDirectory, "Assets", "logo.ico"),
            caption,
            width: 460, height: 340, minWidth: 460, minHeight: 200,
            resizable: false, maximizable: false,
            onActivated: active =>
            {
                CaptionTitle.Opacity = active ? 1 : 0.5;
                TitleBarIcon.Opacity = active ? 1 : TitleBarLook.DimmedIconOpacity;
            });
        CaptionTitle.Text = caption;
        ProgressDetail.Text = App.Text.Get("UninstallWindow_BusyDetail");
        Marquee(ProgressMarquee);
        _vm.PropertyChanged += (_, _) => Render();
        Render();
        // Android finishes an uninstall it has begun, so the window stays until it says
        // how it went: the caption's close button is held back with the rest.
        AppWindow.Closing += (_, e) =>
        {
            if (_vm.Page == UninstallPage.Progress)
            {
                e.Cancel = true;
            }
        };
        Root.KeyDown += (_, e) =>
        {
            // Enter and Escape both close, as the default and cancel button did.
            if (e.Key is Windows.System.VirtualKey.Enter or Windows.System.VirtualKey.Escape
                && _vm.Page != UninstallPage.Progress)
            {
                Close();
                e.Handled = true;
            }
        };
        // Windows has already asked the user, so the uninstall starts as soon as the window shows.
        Root.Loaded += async (_, _) =>
        {
            FitHeight();
            await _vm.RunAsync();
            if (_vm.ClosesItself)
            {
                // Long enough to read that it is done, then the window goes by itself.
                await Task.Delay(TimeSpan.FromSeconds(2.5));
                Close();
            }
        };
    }

    /// <summary>Opens a window that uninstalls <paramref name="package"/>.</summary>
    public static UninstallAppWindow Open(string package)
    {
        var window = new UninstallAppWindow(package);
        window.Activate();
        return window;
    }

    /// <summary>WinUI has no size-to-content: the window's height follows its content.</summary>
    private void FitHeight()
    {
        Root.Measure(new Size(460, double.PositiveInfinity));
        var height = Math.Clamp(Root.DesiredSize.Height, 200, 720);
        var scale = Root.XamlRoot?.RasterizationScale ?? 1;
        AppWindow.Resize(new Windows.Graphics.SizeInt32(
            (int)Math.Round(460 * scale), (int)Math.Round(height * scale)));
    }

    private static Visibility VisibilityOf(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

    private void Render()
    {
        var page = _vm.Page;
        HeroTitle.Text = _vm.Title;
        HeroPackage.Text = _vm.Package;
        VersionChip.Text = _vm.VersionChip;
        VersionBorder.Visibility = VisibilityOf(_vm.VersionChip.Length > 0);
        SizeChip.Text = _vm.SizeChip;
        SizeBorder.Visibility = VisibilityOf(_vm.SizeChip.Length > 0);
        Chips.Visibility = VisibilityOf(_vm.VersionChip.Length > 0 || _vm.SizeChip.Length > 0);
        AppIcon.Source = IconImage(_vm.App?.IconPng);

        ProgressPanel.Visibility = VisibilityOf(page == UninstallPage.Progress);
        ResultPanel.Visibility = VisibilityOf(page is UninstallPage.Done or UninstallPage.Failed);
        ProgressTitle.Text = _vm.ProgressTitle;

        var good = page == UninstallPage.Done;
        ResultBadge.Fill = (Brush)Application.Current.Resources[
            good ? "AccentFillColorDefaultBrush" : "SystemFillColorCriticalBrush"];
        ResultGlyph.Glyph = good ? "\uE73E" : "\uE711";
        ResultTitle.Text = _vm.ResultTitle;
        ResultText.Text = _vm.ResultText;
        CloseButton.IsEnabled = page != UninstallPage.Progress;

        // The result replaces the progress without moving the focus, so a screen reader is
        // told how it ended, once, and the focus goes to the button that closes the window.
        if (page != _told && page is UninstallPage.Done or UninstallPage.Failed)
        {
            _told = page;
            Announce.Say(Root, AccessibleText.Notice(App.Text, _vm.ResultTitle, _vm.ResultText),
                important: page == UninstallPage.Failed);
            DispatcherQueue.TryEnqueue(() => CloseButton.Focus(FocusState.Programmatic));
            FitHeight();
        }
    }

    /// <summary>The app's icon, or the product's logo without one.</summary>
    private static ImageSource IconImage(byte[]? png)
    {
        if (png is { Length: > 0 })
        {
            try
            {
                var image = new BitmapImage();
                using var stream = new MemoryStream(png);
                image.SetSource(stream.AsRandomAccessStream());
                return image;
            }
            catch (Exception e) when (e is NotSupportedException or IOException or ArgumentException)
            {
                // An image Windows cannot decode shows as the product's logo.
            }
        }
        return new BitmapImage(new Uri("ms-appx:///Assets/logo.png"));
    }

    private void OnClose(object sender, RoutedEventArgs e)
    {
        if (_vm.Page != UninstallPage.Progress)
        {
            Close();
        }
    }

    /// <summary>Fills a 3 px strip with an indicator that slides across it, for a step that
    /// has no measure, in the progress bar's colours.</summary>
    private static void Marquee(ProgressStrip strip)
    {
        var track = new Border
        {
            Height = 1,
            VerticalAlignment = VerticalAlignment.Center,
            Background = (Brush)Application.Current.Resources["ControlStrokeColorDefaultBrush"],
        };
        var indicator = new Border
        {
            Width = 120,
            Height = 3,
            CornerRadius = new CornerRadius(1.5),
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = (Brush)Application.Current.Resources["AccentFillColorDefaultBrush"],
            RenderTransform = new TranslateTransform { X = -120 },
        };
        strip.Children.Add(track);
        strip.Children.Add(indicator);
        strip.SizeChanged += (_, _) =>
        {
            var slide = new DoubleAnimation
            {
                From = -120,
                To = Math.Max(strip.ActualWidth, 1),
                Duration = new Duration(TimeSpan.FromSeconds(1.6)),
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            };
            Storyboard.SetTarget(slide, indicator.RenderTransform);
            Storyboard.SetTargetProperty(slide, "X");
            var board = new Storyboard();
            board.Children.Add(slide);
            board.Begin();
        };
    }
}
