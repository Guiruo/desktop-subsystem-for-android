using Pixel.Settings.Pages;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

namespace Pixel.Settings;

public partial class MainWindow : Window
{
    private static readonly Dictionary<string, Type> Pages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["general"] = typeof(GeneralPage),
        ["memory"] = typeof(MemoryPage),
        ["apps"] = typeof(AppsPage),
        ["background"] = typeof(BackgroundPage),
        ["display"] = typeof(DisplayPage),
        ["updates"] = typeof(UpdatesPage),
        // The Android page is part of Updates now; its old name still opens it.
        ["android"] = typeof(UpdatesPage),
        ["network"] = typeof(NetworkPage),
        ["advanced"] = typeof(AdvancedPage),
        ["device"] = typeof(DeviceIdentityPage),
        ["about"] = typeof(AboutPage),
        ["widgets"] = typeof(WidgetsPage),
        ["games"] = typeof(GamesPage),
        ["logs"] = typeof(LogsPage),
    };

    private string _shown = "";
    private double _pageSide;

    public MainWindow()
    {
        App.Settings.IsAdministrator = Shell.IsAdministrator();
        InitializeComponent();
        // A large window, centred in the work area; on a screen too small for that it opens
        // smaller, inside the work area, so its title bar can be grabbed.
        WindowChrome.Setup(this, TitleBar,
            Path.Combine(AppContext.BaseDirectory, "Assets", "logo.ico"),
            Brand.AppName(App.Text),
            width: 1180, height: 760, minWidth: 640, minHeight: 360,
            onActivated: active =>
            {
                // The title dims while another window has the focus, as Windows' own do.
                TitleBarTitle.Opacity = active ? 1 : 0.5;
                TitleBarIcon.Opacity = active
                    ? 1
                    : Pixel.Settings.Core.TitleBarLook.DimmedIconOpacity;
            });
        TitleBarTitle.Text = Brand.AppName(App.Text);
        PaneAppName.Text = Brand.AppName(App.Text);
        PaneAppSubtitle.Text = Brand.IsChinese ? "Pixel 设置" : "Pixel for Windows";
        InstallBar.DataContext = App.Install;
        App.Install.PropertyChanged += (_, _) => InstallBar.Severity = App.Install.Severity switch
        {
            Pixel.Settings.Core.InstallSeverity.Success => InfoBarSeverity.Success,
            Pixel.Settings.Core.InstallSeverity.Error => InfoBarSeverity.Error,
            _ => InfoBarSeverity.Informational,
        };
        // Pages sit 56 px from the edges in a wide window and 36 px in a narrow one, as the
        // Settings app's do; 1008 px is WinUI's wide breakpoint.
        Root.SizeChanged += (_, e) => ApplyPageMargins(e.NewSize.Width);
        // Memory goes back to Windows while the window is minimised or hidden, and the heap
        // is compacted after each page change, once the page left has let go of its controls.
        WorkingSetTrim.Attach(this);
        ContentFrame.Navigated += (_, _) => WorkingSetTrim.PageLeft(this);
        Closed += (_, _) => App.MainWindow = null;
        // A task window's App info names its app: the Apps page opens at that app's row.
        if (Pixel.Settings.Core.StartArguments.AppOf(Environment.GetCommandLineArgs()) is { } app)
        {
            App.Apps.Highlight(app);
        }
        Select(StartPage());
        _ = App.Settings.LoadAsync();
    }

    private void ApplyPageMargins(double width)
    {
        // The margins are app resources, and setting one makes every page element that uses
        // it look it up and lay itself out again. A resize sends a size change for each
        // step, so they are set only when the window crosses the breakpoint.
        var side = Pixel.Settings.Core.PageMargins.Side(width);
        if (side == _pageSide)
        {
            return;
        }
        _pageSide = side;
        Application.Current.Resources["PageHeaderMargin"] = new Thickness(side, 16, side, 20);
        Application.Current.Resources["PageContentMargin"] = new Thickness(side, 0, side, 24);
    }

    /// <summary>Shows the page named <paramref name="key"/> and selects its pane item.</summary>
    private void Select(string key)
    {
        foreach (var item in Navigation.MenuItems.OfType<NavigationViewItem>()
                     .Concat(Navigation.FooterMenuItems.OfType<NavigationViewItem>()))
        {
            if (item.Tag as string == key)
            {
                Navigation.SelectedItem = item;
                return;
            }
        }
        Show(key);
    }

    private void OnSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs e)
    {
        if (e.SelectedItem is NavigationViewItem { Tag: string key })
        {
            Show(key);
        }
    }

    private void Show(string key)
    {
        if (key == _shown || !Pages.TryGetValue(key, out var page))
        {
            return;
        }
        _shown = key;
        // The page arrives with the Settings app's own drill-in motion.
        ContentFrame.Navigate(page, null, new DrillInNavigationTransitionInfo());
    }

    /// <summary>Shows a drop is welcome while it holds files and no install runs. The files'
    /// names are only read on the drop itself, where each APK opens in the APK Installer
    /// and any other file is named in the bar, as before.</summary>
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
            var files = items.OfType<StorageFile>().Select(file => file.Path).ToList();
            foreach (var apk in files.Where(Pixel.Settings.Core.InstallViewModel.IsApk))
            {
                if (Shell.OpenApkInstaller(apk) is { } why)
                {
                    await Shell.Tell(App.Text.Get("ApkWindow_Caption"), why);
                }
            }
            var others = files.Where(f => !Pixel.Settings.Core.InstallViewModel.IsApk(f)).ToList();
            if (others.Count > 0)
            {
                await App.Install.DropAsync(others);
            }
        }
        finally
        {
            deferral.Complete();
        }
    }

    /// <summary>The page to open with: <c>--page memory</c> (general, memory, apps, background,
    /// display, updates, network, advanced, device, about, widgets, games or logs) opens another
    /// than General, and <c>--app com.example.notes</c> alone opens Apps, where that app's
    /// row is.</summary>
    private static string StartPage()
    {
        var args = Environment.GetCommandLineArgs();
        for (var i = 1; i + 1 < args.Length; i++)
        {
            if (args[i] == "--page" && Pages.ContainsKey(args[i + 1]))
            {
                return args[i + 1].ToLowerInvariant() == "android" ? "updates" : args[i + 1].ToLowerInvariant();
            }
        }
        return Pixel.Settings.Core.StartArguments.AppOf(args) is null ? "general" : "apps";
    }
}
