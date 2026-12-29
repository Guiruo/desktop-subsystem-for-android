using System.Globalization;
using Pixel.Settings.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.UI;

namespace Pixel.ApkInstaller;

/// <summary>
/// The window an APK opens in: what the file says about the app, then its install. Light
/// Mica, like the settings window, with its own icon and name in the title bar.
/// </summary>
public partial class InstallerWindow : Window
{
    private readonly ApkInstallViewModel _vm;
    private bool _closed;
    private ApkIcon? _drawnIcon;
    private bool _iconShown;
    private ApkInstallPage? _shownPage;
    /// <summary>The page the keyboard focus was last placed on, null before the first.</summary>
    private ApkInstallPage? _focusedPage;
    /// <summary>The result last told to a screen reader, so each one is told once.</summary>
    private string _announced = "";
    /// <summary>The button Enter presses and the one Escape presses, as the page sets them.</summary>
    private Button? _defaultButton;
    private Button? _cancelButton;

    private InstallerWindow(string path)
    {
        _vm = new ApkInstallViewModel(
            new ProcessPixelRunner(ProcessPixelCli.Locate(AppContext.BaseDirectory)), App.Text, path);
        InitializeComponent();
        var title = Brand.WindowTitle(App.Text);
        // 600 by 580 preferred, not resizable or maximizable as before; on a screen too
        // small for that it opens smaller, inside the work area. The height then follows
        // the content, up to the placed height (FitHeight), and the details scroll inside.
        Pixel.Settings.WindowChrome.Setup(this, TitleBar,
            System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "apk-installer.ico"),
            title,
            width: 600, height: 580, minWidth: 480, minHeight: 420,
            resizable: false, maximizable: false,
            onActivated: active =>
            {
                // The title dims while another window has the focus, as Windows' own do,
                // and the icon's tile with it.
                TitleBarTitle.Opacity = active ? 1 : 0.5;
                TitleBarIcon.Opacity = active ? 1 : TitleBarLook.DimmedIconOpacity;
                AppIconTile.Background = (Brush)Application.Current.Resources[
                    active ? "AppIconTileActiveBackground" : "AppIconTileInactiveBackground"];
                AppIconTile.BorderBrush = (Brush)Application.Current.Resources[
                    active ? "AppIconTileActiveBorder" : "AppIconTileInactiveBorder"];
            });
        TitleBarTitle.Text = title;
        // Memory goes back to Windows while the window is minimised or hidden.
        Pixel.Settings.WorkingSetTrim.Attach(this);
        // A WinUI Window has no Resources of its own: the chip's word lives in the
        // application's, where the template's ThemeResource finds it.
        Application.Current.Resources["SensitiveText"] = App.Text.Get("ApkWindow_Sensitive");
        ReadingText.Text = App.Text.Get("ApkWindow_Reading");
        // The bar is named for what it shows, so a screen reader says "Reading the file".
        AutomationProperties.SetName(ReadingProgress, ReadingText.Text);
        PackageLabel.Text = _vm.PackageLabel;
        PublisherLabel.Text = _vm.PublisherLabel;
        VersionLabel.Text = _vm.VersionLabel;
        SourceLabel.Text = _vm.SourceLabel;
        LaunchWhenReady.Content = App.Text.Get("ApkWindow_LaunchWhenReady");
        LaunchWhenReady.IsChecked = _vm.LaunchWhenReady;
        LaunchWhenReady.Checked += (_, _) => _vm.LaunchWhenReady = true;
        LaunchWhenReady.Unchecked += (_, _) => _vm.LaunchWhenReady = false;
        CancelButton.Content = App.Text.Get("ApkWindow_Cancel");
        CloseButton.Content = App.Text.Get("ApkWindow_Close");
        OpenButton.Content = App.Text.Get("ApkWindow_Open");
        _vm.PropertyChanged += (_, _) => Render();
        Render();
        Root.Loaded += async (_, _) =>
        {
            FitHeight();
            await _vm.LoadAsync();
        };
        Root.KeyDown += (_, e) =>
        {
            // Enter presses the screen's main button; Escape its way out. A button with the
            // focus already takes Enter and Space itself, so only a press elsewhere counts.
            if (e.Key == Windows.System.VirtualKey.Enter && _defaultButton is { IsEnabled: true } main
                && FocusManager.GetFocusedElement(Root.XamlRoot) is not Button)
            {
                RaiseClick(main);
                e.Handled = true;
            }
            else if (e.Key == Windows.System.VirtualKey.Escape && _cancelButton is { } way)
            {
                RaiseClick(way);
                e.Handled = true;
            }
        };
        Closed += (_, _) =>
        {
            _closed = true;
            // Closing during an install stops it, as Cancel does.
            if (_vm.IsBusy)
            {
                _vm.Cancel();
            }
        };
    }

    /// <summary>Opens a window for the APK at <paramref name="path"/>.</summary>
    public static InstallerWindow Open(string path)
    {
        var window = new InstallerWindow(path);
        window.Activate();
        return window;
    }

    private static void RaiseClick(Button button)
    {
        if (FrameworkElementAutomationPeer.FromElement(button) is ButtonAutomationPeer peer)
        {
            peer.Invoke();
        }
    }

    /// <summary>WinUI has no size-to-content: the height follows the content, between the
    /// smallest the window opens at and the 580 it prefers; past that the details scroll.</summary>
    private void FitHeight()
    {
        if (_closed)
        {
            return;
        }
        Root.Measure(new Windows.Foundation.Size(600, double.PositiveInfinity));
        var height = Math.Clamp(Root.DesiredSize.Height, 420, 580);
        var scale = Root.XamlRoot?.RasterizationScale ?? 1;
        var size = new Windows.Graphics.SizeInt32(
            (int)Math.Round(600 * scale), (int)Math.Round(height * scale));
        if (Math.Abs(AppWindow.Size.Height - size.Height) > 1)
        {
            AppWindow.Resize(size);
        }
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.AcceptedOperation = e.DataView.Contains(StandardDataFormats.StorageItems)
            ? DataPackageOperation.Copy
            : DataPackageOperation.None;
        e.Handled = true;
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (!e.DataView.Contains(StandardDataFormats.StorageItems))
        {
            return;
        }
        var deferral = e.GetDeferral();
        try
        {
            var items = await e.DataView.GetStorageItemsAsync();
            foreach (var apk in items.OfType<StorageFile>()
                         .Select(file => file.Path).Where(InstallViewModel.IsApk))
            {
                Open(apk);
            }
        }
        finally
        {
            deferral.Complete();
        }
    }

    private static Visibility VisibilityOf(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

    private void Render()
    {
        if (_closed)
        {
            return;
        }
        if (_vm.Launched)
        {
            // The app opened by itself, as "Launch when ready" asked: the installer is done.
            _closed = true;
            Close();
            return;
        }
        var page = _vm.Page;
        // A step that is left lets go of its controls' state: the heap is compacted once idle.
        if (_shownPage is { } shown && shown != page)
        {
            Pixel.Settings.WorkingSetTrim.PageLeft(this);
        }
        _shownPage = page;
        var read = _vm.Apk is not null;
        HeroTitle.Text = _vm.HeroTitle;
        HeroPackage.Text = _vm.PackageValue;
        PublisherText.Text = _vm.PublisherValue;
        ToolTipService.SetToolTip(PublisherText, _vm.PublisherLine);
        VersionChip.Text = _vm.VersionValue;
        SourceText.Text = _vm.SourceValue;
        ToolTipService.SetToolTip(SourceText, _vm.SourceLine);
        DetailRows.Visibility = VisibilityOf(read);
        // A screen reader says each line whole, its label with its value.
        AutomationProperties.SetName(HeroPackage, _vm.PackageLine);
        AutomationProperties.SetName(PublisherText, _vm.PublisherLine);
        AutomationProperties.SetName(VersionChip, _vm.VersionLine);
        AutomationProperties.SetName(SourceText, _vm.SourceLine);
        // The icon is drawn once for each icon the file gives; one that cannot be drawn, or
        // none, never takes the place of one already shown.
        if (!ReferenceEquals(_vm.Apk?.Icon, _drawnIcon))
        {
            _drawnIcon = _vm.Apk?.Icon;
            if (IconElement(_drawnIcon) is { } drawn)
            {
                _iconShown = true;
                AppIcon.Children.Clear();
                AppIcon.Children.Add(drawn);
            }
        }
        if (!_iconShown && AppIcon.Children.Count == 0)
        {
            AppIcon.Children.Add(new Image
            {
                Source = new BitmapImage(new Uri("ms-appx:///Assets/apk-installer.png")),
                Stretch = Stretch.Uniform,
            });
        }
        // The icon is the app's own once the file gives one, and a screen reader says whose.
        AutomationProperties.SetName(AppIcon, _iconShown ? _vm.IconName : Title);

        var showDetails = page is ApkInstallPage.Details or ApkInstallPage.Progress;
        SummaryPanel.Visibility = VisibilityOf(showDetails);
        SummaryBox.Visibility = VisibilityOf(_vm.Summary.Length > 0);
        SummaryTitle.Text = _vm.SummaryTitle;
        SummaryText.Text = _vm.Summary;
        // Android refuses what is blocked; the rest is for the user to know.
        SummaryBadge.Glyph = _vm.IsBlocked ? "\uE783" : "\uE946";
        SummaryBadge.Foreground = (Brush)Application.Current.Resources[
            _vm.IsBlocked ? "SystemFillColorCriticalBrush" : "SystemFillColorAttentionBrush"];
        SummaryBox.Background = (Brush)Application.Current.Resources[
            _vm.IsBlocked ? "InfoBarErrorSeverityBackgroundBrush" : "InfoBarInformationalSeverityBackgroundBrush"];
        CompatibilityBox.Visibility = VisibilityOf(_vm.CompatibilityWarning.Length > 0);
        CompatibilityTitle.Text = _vm.CompatibilityTitle;
        CompatibilityText.Text = _vm.CompatibilityWarning;

        ReadingPanel.Visibility = VisibilityOf(page == ApkInstallPage.Reading);
        DetailsPanel.Visibility = VisibilityOf(showDetails);
        ResultPanel.Visibility = VisibilityOf(page is ApkInstallPage.Done or ApkInstallPage.Failed);

        FactList.ItemsSource = _vm.Facts;
        PermissionsHeader.Text = _vm.PermissionsHeader;
        PermissionPreview.ItemsSource = _vm.PermissionPreview;
        PermissionList.ItemsSource = _vm.Permissions;
        PermissionPreview.Visibility = VisibilityOf(!_vm.IsExpanded);
        PermissionList.Visibility = VisibilityOf(_vm.IsExpanded);
        ExpandedPanel.Visibility = VisibilityOf(_vm.IsExpanded);
        MoreLink.Content = _vm.MoreLabel;
        MoreLink.IsExpanded = _vm.IsExpanded;

        LaunchWhenReady.Visibility = VisibilityOf(page is ApkInstallPage.Reading or ApkInstallPage.Details);
        LaunchWhenReady.IsEnabled = !_vm.IsBlocked;
        ProgressPanel.Visibility = VisibilityOf(page == ApkInstallPage.Progress);
        ProgressTitle.Text = _vm.ProgressTitle;
        ProgressDetail.Text = _vm.ProgressDetail;
        Progress.IsIndeterminate = _vm.ProgressPercent is null;
        Progress.Value = _vm.ProgressPercent ?? 0;
        // In the user's number format: 30%, 30 % or %30.
        ProgressPercent.Text = _vm.ProgressPercent is { } percent
            ? (percent / 100.0).ToString("P0", CultureInfo.CurrentCulture)
            : "";
        // The bar is named for the step it measures: "Installing Foo", "Starting Android".
        AutomationProperties.SetName(Progress,
            _vm.ProgressTitle.Length > 0 ? _vm.ProgressTitle : ReadingText.Text);

        var good = page == ApkInstallPage.Done;
        ResultGlyph.Glyph = good ? "\uE930" : "\uE783";
        ResultGlyph.Foreground = (Brush)Application.Current.Resources[
            good ? "SystemFillColorSuccessBrush" : "SystemFillColorCriticalBrush"];
        ResultTitle.Text = _vm.ResultTitle;
        ResultText.Text = _vm.ResultText;

        InstallButton.Content = _vm.InstallButton;
        InstallButton.Visibility = VisibilityOf(page is ApkInstallPage.Reading or ApkInstallPage.Details);
        InstallButton.IsEnabled = _vm.CanInstall;
        CancelButton.Visibility = VisibilityOf(page is ApkInstallPage.Reading or ApkInstallPage.Details or ApkInstallPage.Progress);
        CancelButton.IsEnabled = page != ApkInstallPage.Progress || _vm.CanCancel;
        OpenButton.Visibility = VisibilityOf(_vm.CanOpen);
        CloseButton.Visibility = VisibilityOf(page is ApkInstallPage.Done or ApkInstallPage.Failed);

        // Enter presses the screen's main button; Escape its way out.
        _defaultButton = _vm.CanInstall ? InstallButton
            : _vm.CanOpen ? OpenButton
            : page == ApkInstallPage.Failed ? CloseButton
            : null;
        _cancelButton = CancelButton.Visibility == Visibility.Visible ? CancelButton : CloseButton;

        // A new page: the keyboard focus goes to its first control, so it is not left on a
        // button the page has just hidden.
        if (_focusedPage != page)
        {
            _focusedPage = page;
            DispatcherQueue.TryEnqueue(FocusFirstControl);
        }
        DispatcherQueue.TryEnqueue(FitHeight);
        // Installed, updated, or why not: a screen reader is told, once for each result.
        if (page is ApkInstallPage.Done or ApkInstallPage.Failed)
        {
            var words = ScreenReader.Announcement(_vm.ResultTitle, _vm.ResultText);
            if (words != _announced)
            {
                _announced = words;
                Announce(words);
            }
        }
    }

    /// <summary>Puts the keyboard focus on the page's first control: the button Enter presses,
    /// else the first button the page shows.</summary>
    private void FocusFirstControl()
    {
        if (_closed)
        {
            return;
        }
        var first = ScreenReader.FirstControl(
            Buttons.Children.OfType<Button>(),
            b => b.Visibility == Visibility.Visible && b.IsEnabled,
            b => ReferenceEquals(b, _defaultButton));
        first?.Focus(FocusState.Programmatic);
    }

    /// <summary>Tells a screen reader the words with a UI Automation notification.</summary>
    private void Announce(string words)
    {
        if (words.Length == 0)
        {
            return;
        }
        DispatcherQueue.TryEnqueue(() =>
        {
            var peer = FrameworkElementAutomationPeer.FromElement(Root)
                ?? FrameworkElementAutomationPeer.CreatePeerForElement(Root);
            peer?.RaiseNotificationEvent(AutomationNotificationKind.ActionCompleted,
                AutomationNotificationProcessing.ImportantMostRecent, words, "PixelApkInstallResult");
        });
    }

    /// <summary>The app's icon at the tile's size (84 px): its image, its vector drawable, or
    /// its adaptive icon's layers masked to a rounded square as a launcher shows them. Null
    /// when the icon cannot be drawn.</summary>
    private static FrameworkElement? IconElement(ApkIcon? icon)
    {
        try
        {
            if (icon?.Png is { } png)
            {
                return PngImage(png);
            }
            if (icon?.Vector is { } whole)
            {
                // The viewport, not the paths, is the image: a clear square of the full size.
                return VectorCanvas(whole, 108) is { } canvas ? Scaled(canvas, 84.0 / 108) : null;
            }
            if (icon is { IsAdaptive: true })
            {
                // Each layer is 108 dp; the middle 72 dp show, masked to a rounded square.
                var host = new Grid
                {
                    Width = 84,
                    Height = 84,
                    Clip = RoundedSquareClip(84, 12),
                };
                var drawn = false;
                foreach (var layer in new[] { icon.Background, icon.Foreground })
                {
                    FrameworkElement? element = null;
                    if (layer?.Color is { } argb)
                    {
                        element = new Border
                        {
                            Width = 108,
                            Height = 108,
                            Background = new SolidColorBrush(Argb(argb)),
                        };
                        drawn = true;
                    }
                    else if (layer?.Png is { } image)
                    {
                        element = PngImage(image, 108);
                        drawn = true;
                    }
                    else if (layer?.Vector is { } vector && VectorCanvas(vector, 108) is { } canvas)
                    {
                        element = canvas;
                        drawn = true;
                    }
                    else if (ReferenceEquals(layer, icon.Background))
                    {
                        // A background the window cannot draw shows white, as a launcher's
                        // default does; the foreground is still drawn on it.
                        element = new Border
                        {
                            Width = 108,
                            Height = 108,
                            Background = new SolidColorBrush(Microsoft.UI.Colors.White),
                        };
                    }
                    if (element is not null)
                    {
                        // The middle 72 of 108, scaled to the 84 px tile.
                        element.HorizontalAlignment = HorizontalAlignment.Left;
                        element.VerticalAlignment = VerticalAlignment.Top;
                        element.RenderTransform = new CompositeTransform
                        {
                            ScaleX = 84.0 / 72,
                            ScaleY = 84.0 / 72,
                            TranslateX = -18 * 84.0 / 72,
                            TranslateY = -18 * 84.0 / 72,
                        };
                        host.Children.Add(element);
                    }
                }
                // A white square alone is not the app's icon.
                return drawn ? host : null;
            }
        }
        catch (Exception e) when (e is NotSupportedException or IOException or ArgumentException
            or InvalidOperationException)
        {
            // An image Windows cannot decode is not drawn.
        }
        return null;
    }

    /// <summary>A rounded square of <paramref name="size"/> px with corners of
    /// <paramref name="radius"/> px, to clip the adaptive icon's layers as a launcher masks
    /// them. WinUI's rectangle geometry has no corner radius, so the outline is drawn with
    /// lines and quarter arcs instead.</summary>
    private static PathGeometry RoundedSquareClip(double size, double radius)
    {
        var far = size - radius;
        var arc = new Windows.Foundation.Size(radius, radius);
        var figure = new PathFigure
        {
            StartPoint = new Windows.Foundation.Point(radius, 0),
            IsClosed = true,
        };
        figure.Segments.Add(new LineSegment { Point = new Windows.Foundation.Point(far, 0) });
        figure.Segments.Add(new ArcSegment
        {
            Point = new Windows.Foundation.Point(size, radius),
            Size = arc,
            SweepDirection = SweepDirection.Clockwise,
        });
        figure.Segments.Add(new LineSegment { Point = new Windows.Foundation.Point(size, far) });
        figure.Segments.Add(new ArcSegment
        {
            Point = new Windows.Foundation.Point(far, size),
            Size = arc,
            SweepDirection = SweepDirection.Clockwise,
        });
        figure.Segments.Add(new LineSegment { Point = new Windows.Foundation.Point(radius, size) });
        figure.Segments.Add(new ArcSegment
        {
            Point = new Windows.Foundation.Point(0, far),
            Size = arc,
            SweepDirection = SweepDirection.Clockwise,
        });
        figure.Segments.Add(new LineSegment { Point = new Windows.Foundation.Point(0, radius) });
        figure.Segments.Add(new ArcSegment
        {
            Point = new Windows.Foundation.Point(radius, 0),
            Size = arc,
            SweepDirection = SweepDirection.Clockwise,
        });
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }

    private static FrameworkElement Scaled(FrameworkElement element, double scale)
    {
        element.HorizontalAlignment = HorizontalAlignment.Left;
        element.VerticalAlignment = VerticalAlignment.Top;
        element.RenderTransform = new ScaleTransform { ScaleX = scale, ScaleY = scale };
        return element;
    }

    private static Image PngImage(byte[] png, double size = 84)
    {
        var image = new BitmapImage();
        using var stream = new MemoryStream(png);
        image.SetSource(stream.AsRandomAccessStream());
        return new Image
        {
            Source = image,
            Width = size,
            Height = size,
            Stretch = Stretch.Uniform,
        };
    }

    private static Color Argb(uint argb) =>
        Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);

    /// <summary>A vector drawable on a canvas of <paramref name="size"/> px, scaled from its
    /// viewport less its inset. A path WinUI cannot read is left out; null when none is drawn.</summary>
    private static Canvas? VectorCanvas(ApkVector vector, double size)
    {
        var inner = size * (1 - 2 * vector.Inset);
        var canvas = new Canvas { Width = size, Height = size };
        foreach (var path in vector.Paths)
        {
            try
            {
                var geometry = (Geometry)Microsoft.UI.Xaml.Markup.XamlBindingHelper.ConvertValue(
                    typeof(Geometry), AndroidPathData.ToPathMarkup(path.Data));
                if (geometry is PathGeometry pathGeometry)
                {
                    pathGeometry.FillRule = path.EvenOdd ? FillRule.EvenOdd : FillRule.Nonzero;
                }
                var t = path.Transform;
                var shape = new Microsoft.UI.Xaml.Shapes.Path
                {
                    Data = geometry,
                    Fill = path.Fill is { } f ? new SolidColorBrush(Argb(f)) : null,
                    Stroke = path.Stroke is { } s && path.StrokeWidth > 0
                        ? new SolidColorBrush(Argb(s))
                        : null,
                    StrokeThickness = path.StrokeWidth,
                    RenderTransform = new MatrixTransform
                    {
                        Matrix = new Microsoft.UI.Xaml.Media.Matrix(
                            inner / vector.Width * t[0], inner / vector.Width * t[1],
                            inner / vector.Height * t[2], inner / vector.Height * t[3],
                            size * vector.Inset + inner / vector.Width * t[4],
                            size * vector.Inset + inner / vector.Height * t[5]),
                    },
                };
                canvas.Children.Add(shape);
            }
            catch (Exception e) when (e is FormatException or InvalidOperationException or ArgumentException)
            {
                // Path data WinUI's parser does not take.
            }
        }
        return canvas.Children.Count > 0 ? canvas : null;
    }

    /// <summary>More or Less: opens the full list, or folds it back to the first permissions
    /// with the list scrolled back to its top. The link keeps the keyboard focus.</summary>
    private void OnMore(object sender, RoutedEventArgs e)
    {
        _vm.ToggleExpanded();
        if (!_vm.IsExpanded)
        {
            DetailsScroller.ChangeView(null, 0, null);
        }
    }

    private async void OnInstall(object sender, RoutedEventArgs e) => await _vm.InstallAsync();

    private async void OnOpen(object sender, RoutedEventArgs e)
    {
        OpenButton.IsEnabled = false;
        var why = await _vm.OpenAsync();
        OpenButton.IsEnabled = true;
        if (why is null)
        {
            Close();
        }
        else
        {
            ResultText.Text = why;
            // The focus goes back to Launch, which was off while it tried, and a screen reader
            // is told why the app did not open.
            OpenButton.Focus(FocusState.Programmatic);
            _announced = why;
            Announce(why);
        }
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        if (_vm.IsBusy)
        {
            _vm.Cancel();
        }
        else
        {
            Close();
        }
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
