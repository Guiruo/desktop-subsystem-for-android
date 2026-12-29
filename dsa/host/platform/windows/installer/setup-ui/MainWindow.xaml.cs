namespace Pixel.Setup
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.UI;
    using Microsoft.UI.Dispatching;
    using Microsoft.UI.Windowing;
    using Microsoft.UI.Xaml;
    using Microsoft.UI.Xaml.Automation;
    using Microsoft.UI.Xaml.Automation.Peers;
    using Microsoft.UI.Xaml.Automation.Provider;
    using Microsoft.UI.Xaml.Controls;
    using Microsoft.UI.Xaml.Documents;
    using Microsoft.UI.Xaml.Input;
    using Microsoft.UI.Xaml.Media;
    using Microsoft.UI.Xaml.Media.Animation;
    using Microsoft.UI.Xaml.Media.Imaging;
    using Windows.Graphics;
    using Windows.UI;
    using Windows.UI.ViewManagement;
    using WixToolset.BootstrapperApplicationApi;
    using Result = WixToolset.BootstrapperApplicationApi.Result;

    /// <summary>
    /// The one setup window. Every screen shares the title bar, the hero and the footer; a
    /// screen is the panel under the hero and the buttons in the footer. It is a native
    /// WinUI 3 window: light Mica, a custom title bar whose caption buttons stay
    /// transparent over it, and the system's own minimize and close.
    /// </summary>
    public partial class MainWindow : Window
    {
        private const string InstallFolder = "InstallFolder";
        private const string DataFolder = "DataFolder";

        /// <summary>The window's size in logical pixels: large, fixed, centred.</summary>
        private const int WindowWidth = 800;
        private const int WindowHeight = 600;

        private readonly SetupApplication app;
        private readonly SemaphoreSlim dialogGate = new SemaphoreSlim(1, 1);
        private Screen screen;
        private Button defaultButton;
        private Button escapeButton;
        private bool placed;

        internal MainWindow(SetupApplication app)
        {
            this.app = app;
            this.InitializeComponent();

            // The window's language picks the font WinUI falls back to for the characters
            // Segoe UI lacks: Yu Gothic for Japanese, Microsoft YaHei or JhengHei for
            // Chinese, Malgun Gothic for Korean, so each draws in its own forms.
            this.RootGrid.Language = Text.Language.Tag;
            this.Title = Text.WindowCaption;

            this.ExtendsContentIntoTitleBar = true;
            this.SetTitleBar(this.TitleBarArea);
            this.ConfigureWindow();

            var logo = new BitmapImage(new Uri(Path.Combine(AppContext.BaseDirectory, "assets", "logo.png")));
            this.CaptionIcon.Source = logo;
            this.HeroLogo.Source = logo;

            this.RootGrid.KeyDown += this.OnKeyDown;
            this.RootGrid.Loaded += (sender, e) => this.PlaceWindow();
            this.Activated += this.OnActivated;
            this.AppWindow.Closing += this.OnClosing;

            this.Fill();
            this.Show(Screen.Detecting);
        }

        private enum Screen
        {
            Detecting,
            Migration,
            Install,
            Options,
            Maintenance,
            Progress,
            Result,
            Help,
        }

        /// <summary>The buttons a question can offer, as the engine's error hints name them.</summary>
        internal enum DialogButtons
        {
            Ok,
            OkCancel,
            YesNo,
            YesNoCancel,
        }

        internal IntPtr Handle => WinRT.Interop.WindowNative.GetWindowHandle(this);

        /// <summary>Fixed size, minimizable, not maximizable or resizable, as setup was;
        /// the caption buttons transparent over the Mica, in the brand-neutral colours
        /// Windows uses on a light title bar.</summary>
        private void ConfigureWindow()
        {
            if (this.AppWindow.Presenter is OverlappedPresenter presenter)
            {
                presenter.IsResizable = false;
                presenter.IsMaximizable = false;
                presenter.IsMinimizable = true;
            }

            var titleBar = this.AppWindow.TitleBar;
            titleBar.ButtonBackgroundColor = Colors.Transparent;
            titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
            titleBar.ButtonForegroundColor = Color.FromArgb(0xFF, 0x1B, 0x1B, 0x1B);
            titleBar.ButtonInactiveForegroundColor = Color.FromArgb(0xFF, 0x5D, 0x5D, 0x5D);
            titleBar.ButtonHoverBackgroundColor = Color.FromArgb(0x14, 0x00, 0x00, 0x00);
            titleBar.ButtonHoverForegroundColor = Color.FromArgb(0xFF, 0x1B, 0x1B, 0x1B);
            titleBar.ButtonPressedBackgroundColor = Color.FromArgb(0x0F, 0x00, 0x00, 0x00);
            titleBar.ButtonPressedForegroundColor = Color.FromArgb(0xFF, 0x1B, 0x1B, 0x1B);

            // The original author's icon, unchanged, for the taskbar and Alt-Tab.
            this.AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "assets", "logo.ico"));
        }

        /// <summary>Opens large and centred on the display it starts on, inside its work
        /// area however small that is.</summary>
        private void PlaceWindow()
        {
            if (this.placed)
            {
                return;
            }

            this.placed = true;
            double scale = this.RootGrid.XamlRoot?.RasterizationScale ?? 1.0;
            var area = DisplayArea.GetFromWindowId(this.AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
            int width = Math.Min((int)Math.Round(WindowWidth * scale), area.Width);
            int height = Math.Min((int)Math.Round(WindowHeight * scale), area.Height);
            this.AppWindow.Resize(new SizeInt32(width, height));
            this.AppWindow.Move(new PointInt32(
                area.X + ((area.Width - width) / 2),
                area.Y + ((area.Height - height) / 2)));
        }

        // ---- Screens ----

        internal void ShowInstall()
        {
            this.FillLocation();
            this.Show(Screen.Install);
        }

        internal void ShowMigration()
        {
            this.Show(Screen.Migration);
        }

        internal void ShowMaintenance()
        {
            this.MaintenanceLocation.Text = string.Format(Text.InstalledLocation, this.app.GetFolder(InstallFolder));
            this.Show(Screen.Maintenance);
        }

        internal void ShowNewer()
        {
            this.SetResult(Badge.Info, Text.NewerHeader, Text.NewerText, false);
            this.Show(Screen.Result, close: true);
            this.Announce(ScreenReader.Announcement(Text.NewerHeader, Text.NewerText));
        }

        internal void ShowHelp()
        {
            this.Show(Screen.Help, close: true);
        }

        internal void ShowProgress(LaunchAction action)
        {
            this.ProgressTitle.Text =
                action == LaunchAction.Uninstall ? Text.ProgressUninstall
                : action == LaunchAction.Repair ? Text.ProgressRepair
                : action == LaunchAction.Layout ? Text.ProgressLayout
                : Text.ProgressInstall;
            // The bar is named for what it measures, so a screen reader says "Installing, 40".
            AutomationProperties.SetName(this.Progress, this.ProgressTitle.Text);
            this.Progress.Value = 0;
            this.ProgressPercent.Text = "0%";
            this.ProgressDetail.Text = Text.ProgressPreparing;
            this.CancelButton.IsEnabled = true;
            this.Show(Screen.Progress);
        }

        internal void SetProgress(int? percent, string detail)
        {
            if (percent.HasValue)
            {
                this.Progress.Value = percent.Value;
                this.ProgressPercent.Text = percent.Value + "%";
            }

            if (detail != null && this.CancelButton.IsEnabled)
            {
                this.ProgressDetail.Text = detail;
            }
        }

        internal void ShowCancelling()
        {
            this.ProgressDetail.Text = Text.ProgressCancelling;
            this.CancelButton.IsEnabled = false;
        }

        internal void ShowSuccess(LaunchAction action, bool restart)
        {
            string title;
            string text;
            switch (action)
            {
                case LaunchAction.Uninstall:
                    title = Text.SuccessUninstall;
                    text = Text.SuccessUninstallText;
                    break;
                case LaunchAction.Repair:
                    title = Text.SuccessRepair;
                    text = Text.SuccessInstallTextBundledImage;
                    break;
                case LaunchAction.Layout:
                    title = Text.SuccessLayout;
                    text = string.Format(Text.SuccessLayoutText, this.app.LayoutDirectory);
                    break;
                default:
                    title = Text.SuccessInstall;
                    text = this.app.BundledImage ? Text.SuccessInstallTextBundledImage : Text.SuccessInstallText;
                    break;
            }

            this.SetResult(Badge.Success, title, text, restart);
            this.Show(Screen.Result, done: !restart, close: restart, restart: restart);
            this.Announce(ScreenReader.Announcement(title, text, restart ? Text.RestartText : null));
        }

        internal void ShowFailure(LaunchAction action, string message, bool cancelled, bool restart)
        {
            var title = action == LaunchAction.Uninstall ? Text.FailureUninstall : Text.FailureInstall;
            this.SetResult(Badge.Error, title, null, restart);
            var text = this.ResultText.Inlines;
            string announcement;
            if (cancelled)
            {
                text.Add(new Run { Text = Text.FailureCancelled });
                announcement = ScreenReader.Announcement(title, Text.FailureCancelled, restart ? Text.RestartText : null);
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(message))
                {
                    text.Add(new Run { Text = message.Trim() });
                    text.Add(new Run { Text = " " });
                }

                text.Add(new Run { Text = Text.FailureLogBefore });
                text.Add(this.Link(Text.FailureLogLink, this.app.OpenLog));
                text.Add(new Run { Text = Text.FailureLogAfter });
                announcement = ScreenReader.Announcement(title, message,
                    Text.FailureLogBefore + Text.FailureLogLink + Text.FailureLogAfter, restart ? Text.RestartText : null);
            }

            this.Show(Screen.Result, close: true, restart: restart);
            this.Announce(announcement);
        }

        /// <summary>
        /// Tells a screen reader how setup went, once the result screen is laid out: a UI
        /// Automation notification, with the result title's live region as the fallback.
        /// </summary>
        private void Announce(string words)
        {
            this.DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
            {
                var peer = FrameworkElementAutomationPeer.FromElement(this.ResultTitle)
                    ?? FrameworkElementAutomationPeer.CreatePeerForElement(this.ResultTitle);
                if (peer == null)
                {
                    return;
                }

                try
                {
                    peer.RaiseNotificationEvent(
                        AutomationNotificationKind.ActionCompleted,
                        AutomationNotificationProcessing.ImportantMostRecent,
                        words,
                        "PixelSetupResult");
                }
                catch (Exception)
                {
                    AutomationProperties.SetName(this.ResultTitle, words);
                    peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
                }
            });
        }

        /// <summary>
        /// Moves the keyboard focus to the new screen's first control, so that a keyboard or
        /// screen reader user is not left on a button the screen has just hidden.
        /// </summary>
        private void FocusFirstControl(Screen screen)
        {
            var fields = screen == Screen.Options ? new UIElement[] { this.ProgramFolderBox } : new UIElement[0];
            var first = ScreenReader.FirstControl<UIElement>(
                fields,
                this.Footer.Children.OfType<Button>(),
                c => c.Visibility == Visibility.Visible && c.IsEnabled(),
                c => c is Button button && button == this.defaultButton);
            if (first != null)
            {
                first.Focus(FocusState.Programmatic);
            }
        }

        private void Show(Screen screen, bool done = false, bool close = false, bool restart = false)
        {
            this.Hero.Visibility = screen == Screen.Options || screen == Screen.Help ? Visibility.Collapsed : Visibility.Visible;
            this.InstallPanel.Visibility = Vis(screen == Screen.Install || screen == Screen.Detecting);
            this.OptionsPanel.Visibility = Vis(screen == Screen.Options);
            this.MigrationPanel.Visibility = Vis(screen == Screen.Migration);
            this.MaintenancePanel.Visibility = Vis(screen == Screen.Maintenance);
            this.ProgressPanel.Visibility = Vis(screen == Screen.Progress);
            this.ResultPanel.Visibility = Vis(screen == Screen.Result);
            this.HelpPanel.Visibility = Vis(screen == Screen.Help);

            bool passive = this.app.Display != Display.Full;
            this.CancelButton.Visibility = Vis(screen == Screen.Detecting || screen == Screen.Migration || screen == Screen.Install || screen == Screen.Options || screen == Screen.Progress);
            this.SkipMigrationButton.Visibility = Vis(screen == Screen.Migration);
            this.MigrateButton.Visibility = Vis(screen == Screen.Migration);
            // The folders page is a step before installation, so its way out goes back.
            this.CancelButton.Content = screen == Screen.Options ? Text.BackButton : Text.CancelButton;
            this.CloseButton.Visibility = Vis(screen == Screen.Maintenance || close);
            this.UninstallButton.Visibility = Vis(screen == Screen.Maintenance);
            this.RepairButton.Visibility = Vis(screen == Screen.Maintenance);
            this.OkButton.Visibility = Vis(screen == Screen.Options);
            this.RestartButton.Visibility = Vis(restart);
            this.InstallButton.Visibility = Vis(screen == Screen.Detecting || screen == Screen.Install);
            this.InstallButton.IsEnabled = screen == Screen.Install;
            this.ChangeButton.IsEnabled = screen == Screen.Install;
            this.DoneButton.Visibility = Vis(done);

            // Enter presses the screen's main button; Escape its way out. WinUI buttons
            // have no IsDefault/IsCancel, so the window remembers both and answers the keys.
            this.defaultButton =
                screen == Screen.Migration ? this.MigrateButton
                : screen == Screen.Install ? this.InstallButton
                : screen == Screen.Options ? this.OkButton
                : screen == Screen.Maintenance ? this.RepairButton
                : done ? this.DoneButton
                : restart ? this.RestartButton
                : null;
            this.escapeButton = this.CancelButton.Visibility == Visibility.Visible ? this.CancelButton : this.CloseButton;

            if (passive)
            {
                // Passive setup shows progress only: nothing to choose, only Cancel.
                foreach (var button in this.Footer.Children.OfType<Button>().Where(b => b != this.CancelButton))
                {
                    button.Visibility = Visibility.Collapsed;
                }

                this.defaultButton = null;
                this.escapeButton = this.CancelButton;
            }

            this.screen = screen;
            this.AnimateScreen();
            this.FocusFirstControl(screen);
        }

        /// <summary>The new screen rises and fades in, as a Settings page does, unless
        /// Windows is set not to animate.</summary>
        private void AnimateScreen()
        {
            if (!new UISettings().AnimationsEnabled)
            {
                this.ScreenHost.Opacity = 1;
                this.ScreenShift.Y = 0;
                return;
            }

            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var fade = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = new Duration(TimeSpan.FromMilliseconds(260)),
                EasingFunction = ease,
            };
            Storyboard.SetTarget(fade, this.ScreenHost);
            Storyboard.SetTargetProperty(fade, "Opacity");
            var rise = new DoubleAnimation
            {
                From = 14,
                To = 0,
                Duration = new Duration(TimeSpan.FromMilliseconds(320)),
                EasingFunction = ease,
            };
            Storyboard.SetTarget(rise, this.ScreenShift);
            Storyboard.SetTargetProperty(rise, "Y");
            var storyboard = new Storyboard();
            storyboard.Children.Add(fade);
            storyboard.Children.Add(rise);
            storyboard.Begin();
        }

        private enum Badge
        {
            Success,
            Error,
            Info,
        }

        private void SetResult(Badge badge, string title, string text, bool restart)
        {
            this.ResultBadge.Fill = new SolidColorBrush(
                badge == Badge.Success ? Color.FromArgb(0xFF, 0x0F, 0x7B, 0x4A)
                : badge == Badge.Error ? Color.FromArgb(0xFF, 0xC4, 0x2B, 0x1C)
                : Color.FromArgb(0xFF, 0x5D, 0x5D, 0x5D));
            this.ResultGlyph.Stroke = new SolidColorBrush(Colors.White);
            this.ResultGlyph.Data = (Geometry)Microsoft.UI.Xaml.Markup.XamlBindingHelper.ConvertValue(
                typeof(Geometry),
                badge == Badge.Success ? "M3.5,8.5 L6.5,11.5 L12.5,4.5"
                : badge == Badge.Error ? "M5.5,5.5 L10.5,10.5 M10.5,5.5 L5.5,10.5"
                : "M8,7.5 L8,11.5 M8,4.6 L8,4.7");
            this.ResultTitle.Text = title;
            this.ResultText.Inlines.Clear();
            if (text != null)
            {
                this.AddWithCode(this.ResultText.Inlines, text);
            }

            this.ResultRestart.Visibility = Vis(restart);
        }

        // ---- Questions ----

        /// <summary>Asks a yes-or-no question; true when the user says yes.</summary>
        internal async Task<bool> AskYesNoAsync(string message)
        {
            return await this.ShowDialogAsync(message, DialogButtons.YesNo) == Result.Yes;
        }

        /// <summary>Shows a message with the named buttons and answers with the one chosen.
        /// One dialog at a time: a question asked while another is up waits its turn.</summary>
        internal async Task<Result> ShowDialogAsync(string message, DialogButtons buttons)
        {
            await this.dialogGate.WaitAsync();
            try
            {
                var dialog = new ContentDialog
                {
                    Title = Text.WindowCaption,
                    Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                    XamlRoot = this.RootGrid.XamlRoot,
                    DefaultButton = ContentDialogButton.Primary,
                };
                switch (buttons)
                {
                    case DialogButtons.OkCancel:
                        dialog.PrimaryButtonText = Text.OkButton;
                        dialog.CloseButtonText = Text.CancelButton;
                        break;
                    case DialogButtons.YesNo:
                        dialog.PrimaryButtonText = Text.YesButton;
                        dialog.CloseButtonText = Text.NoButton;
                        break;
                    case DialogButtons.YesNoCancel:
                        dialog.PrimaryButtonText = Text.YesButton;
                        dialog.SecondaryButtonText = Text.NoButton;
                        dialog.CloseButtonText = Text.CancelButton;
                        break;
                    default:
                        dialog.PrimaryButtonText = Text.OkButton;
                        break;
                }

                var answer = await dialog.ShowAsync();
                switch (buttons)
                {
                    case DialogButtons.OkCancel:
                        return answer == ContentDialogResult.Primary ? Result.Ok : Result.Cancel;
                    case DialogButtons.YesNo:
                        return answer == ContentDialogResult.Primary ? Result.Yes : Result.No;
                    case DialogButtons.YesNoCancel:
                        return answer == ContentDialogResult.Primary ? Result.Yes
                            : answer == ContentDialogResult.Secondary ? Result.No
                            : Result.Cancel;
                    default:
                        return Result.Ok;
                }
            }
            finally
            {
                this.dialogGate.Release();
            }
        }

        /// <summary>
        /// The engine asks a question on its own thread and needs the answer before it goes
        /// on, as the WPF screens' modal MessageBox gave it: the dialog is shown on the
        /// window's thread and this thread waits for the answer.
        /// </summary>
        internal Result ShowDialogSync(string message, DialogButtons buttons)
        {
            if (this.DispatcherQueue.HasThreadAccess)
            {
                return Result.None;
            }

            using (var answered = new ManualResetEventSlim())
            {
                var result = Result.None;
                this.DispatcherQueue.TryEnqueue(async () =>
                {
                    try
                    {
                        result = await this.ShowDialogAsync(message, buttons);
                    }
                    catch (Exception)
                    {
                        result = Result.None;
                    }
                    finally
                    {
                        answered.Set();
                    }
                });
                answered.Wait();
                return result;
            }
        }

        // ---- Filling in ----

        private void Fill()
        {
            this.CaptionTitle.Text = Text.WindowCaption;
            this.HeroTitle.Text = Text.DisplayName;
            this.HeroPublisher.Text = Text.Publisher;
            this.VersionChip.Text = string.Format(Text.VersionChip, this.app.Version);
            this.ArchitectureChip.Text = Text.Architecture;
            if (string.IsNullOrEmpty(this.app.AndroidMajor))
            {
                this.AndroidChipFrame.Visibility = Visibility.Collapsed;
            }
            else
            {
                this.AndroidChip.Text = string.Format(
                    this.app.AndroidPinned ? Text.AndroidChipPinned : Text.AndroidChip, this.app.AndroidMajor);
            }

            this.FillLocation();
            this.InstallText.Text = this.app.BundledImage ? Text.InstallTextBundledImage : Text.InstallText;
            this.LegalText.Inlines.Add(new Run { Text = Text.LegalBefore });
            this.LegalText.Inlines.Add(this.Link(Text.LegalLink, () => SetupApplication.Open(Text.LicenseUrl)));
            this.LegalText.Inlines.Add(new Run { Text = Text.LegalAfter });
            this.OptionsNote.Text = Text.OptionsDataNote;
            this.MaintenanceText.Text = Text.ModifyText;
            this.MigrationHeader.Text = Text.MigrationHeader;
            this.MigrationText.Text = Text.MigrationText;
            this.HelpText.Text = Text.HelpText;
            this.ResultRestart.Text = Text.RestartText;
            this.LocationHeader.Text = Text.LocationHeader;
            this.OptionsHeader.Text = Text.OptionsHeader;
            this.OptionsProgramLabel.Text = Text.OptionsProgramLabel;
            this.OptionsDataLabel.Text = Text.OptionsDataLabel;
            AutomationProperties.SetName(this.ProgramFolderBox, Text.OptionsProgramLabel);
            AutomationProperties.SetName(this.DataFolderBox, Text.OptionsDataLabel);
            this.HelpHeader.Text = Text.HelpHeader;
            this.ChangeButton.Content = Text.ChangeButton;
            this.BrowseProgram.Content = Text.BrowseButton;
            this.BrowseData.Content = Text.BrowseButton;
            this.CancelButton.Content = Text.CancelButton;
            this.CloseButton.Content = Text.CloseButton;
            this.UninstallButton.Content = Text.UninstallButton;
            this.RepairButton.Content = Text.RepairButton;
            this.OkButton.Content = Text.OkButton;
            this.RestartButton.Content = Text.RestartButton;
            this.SkipMigrationButton.Content = Text.SkipMigrationButton;
            this.MigrateButton.Content = Text.MigrateButton;
            this.InstallButton.Content = Text.InstallButton;
            this.DoneButton.Content = Text.DoneButton;
            // The logo is an image to a screen reader; it says whose it is. The caption's
            // minimize and close are the system's own buttons, named by Windows.
            AutomationProperties.SetName(this.CaptionIcon, Text.Logo);
            AutomationProperties.SetName(this.HeroLogo, Text.Logo);
            // The two Browse buttons and Change keep the words they show, which voice control
            // users say; their help says which folder each one picks.
            AutomationProperties.SetHelpText(this.ChangeButton, Text.LocationHeader);
            AutomationProperties.SetHelpText(this.BrowseProgram, Text.BrowseProgramTitle);
            AutomationProperties.SetHelpText(this.BrowseData, Text.BrowseDataTitle);
            // The progress bar's name until a task names it for what it measures.
            AutomationProperties.SetName(this.Progress, Text.ProgressInstall);
        }

        private void FillLocation()
        {
            this.LocationProgram.Text = this.app.GetFolder(InstallFolder);
            this.LocationData.Text = string.Format(Text.LocationData, this.app.GetFolder(DataFolder));
        }

        private Hyperlink Link(string text, Action open)
        {
            var link = new Hyperlink();
            link.Inlines.Add(new Run { Text = text });
            link.Click += (sender, e) => open();
            return link;
        }

        /// <summary>Adds the text, showing "pixel status" as code in a chip.</summary>
        private void AddWithCode(InlineCollection inlines, string text)
        {
            int at = text.IndexOf(Text.CodeInText, StringComparison.Ordinal);
            if (at < 0)
            {
                inlines.Add(new Run { Text = text });
                return;
            }

            inlines.Add(new Run { Text = text.Substring(0, at) });
            var code = new TextBlock
            {
                Text = Text.CodeInText,
                FontFamily = new FontFamily("Cascadia Mono, Consolas"),
                FontSize = 12,
            };
            var chip = new Border
            {
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(4, 1, 4, 1),
                Background = new SolidColorBrush(Color.FromArgb(0x0F, 0x00, 0x00, 0x00)),
                Child = code,
            };
            inlines.Add(new InlineUIContainer { Child = chip });
            inlines.Add(new Run { Text = text.Substring(at + Text.CodeInText.Length) });
        }

        private static Visibility Vis(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

        // ---- Window events ----

        private void OnActivated(object sender, WindowActivatedEventArgs e)
        {
            // An inactive window's title is dimmed, as Windows does.
            this.TitleBarArea.Opacity = e.WindowActivationState == WindowActivationState.Deactivated ? 0.6 : 1;
        }

        private void OnClosing(AppWindow sender, AppWindowClosingEventArgs e)
        {
            if (!this.app.CanClose())
            {
                e.Cancel = true;
            }
        }

        private void OnKeyDown(object sender, KeyRoutedEventArgs e)
        {
            var button = e.Key == Windows.System.VirtualKey.Enter ? this.defaultButton
                : e.Key == Windows.System.VirtualKey.Escape ? this.escapeButton
                : null;
            if (button != null && button.Visibility == Visibility.Visible && button.IsEnabled)
            {
                e.Handled = true;
                Press(button);
            }
        }

        /// <summary>Presses a button as Enter or Escape would: through its automation peer,
        /// so the same Click handler runs as for a pointer press.</summary>
        private static void Press(Button button)
        {
            var peer = FrameworkElementAutomationPeer.FromElement(button)
                ?? FrameworkElementAutomationPeer.CreatePeerForElement(button);
            if (peer is IInvokeProvider invoke)
            {
                invoke.Invoke();
            }
        }

        private void OnInstall(object sender, RoutedEventArgs e)
        {
            this.app.Start(LaunchAction.Install);
        }

        private void OnMigrate(object sender, RoutedEventArgs e)
        {
            this.app.DecideMigration(true);
            this.ShowInstall();
        }

        private void OnSkipMigration(object sender, RoutedEventArgs e)
        {
            this.app.DecideMigration(false);
            this.ShowInstall();
        }

        private void OnRepair(object sender, RoutedEventArgs e)
        {
            this.app.Start(LaunchAction.Repair);
        }

        private void OnUninstall(object sender, RoutedEventArgs e)
        {
            this.app.Start(LaunchAction.Uninstall);
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            switch (this.screen)
            {
                case Screen.Options:
                    this.ShowInstall();
                    break;
                case Screen.Progress:
                    _ = this.app.RequestCancelAsync();
                    break;
                default:
                    this.Close();
                    break;
            }
        }

        private void OnClose(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void OnRestart(object sender, RoutedEventArgs e)
        {
            this.app.AcceptRestart();
            this.Close();
        }

        private void OnChange(object sender, RoutedEventArgs e)
        {
            this.ProgramFolderBox.Text = this.app.GetFolder(InstallFolder);
            this.DataFolderBox.Text = this.app.GetFolder(DataFolder);
            // Showing the screen puts the focus in its first field.
            this.Show(Screen.Options);
            this.ProgramFolderBox.SelectAll();
        }

        private void OnBrowseProgram(object sender, RoutedEventArgs e)
        {
            _ = this.BrowseAsync(this.ProgramFolderBox, Text.BrowseProgramTitle);
        }

        private void OnBrowseData(object sender, RoutedEventArgs e)
        {
            _ = this.BrowseAsync(this.DataFolderBox, Text.BrowseDataTitle);
        }

        private async Task BrowseAsync(TextBox box, string title)
        {
            try
            {
                var folder = FolderPicker.Pick(this.Handle, title, box.Text);
                if (folder != null)
                {
                    box.Text = folder;
                }
            }
            catch (Exception ex)
            {
                await this.ShowDialogAsync(ex.Message, DialogButtons.Ok);
            }
        }

        private async void OnOptionsOk(object sender, RoutedEventArgs e)
        {
            var program = Clean(this.ProgramFolderBox.Text);
            var data = Clean(this.DataFolderBox.Text);
            if (program == null || data == null)
            {
                await this.ShowDialogAsync(Text.OptionsInvalid, DialogButtons.Ok);
                (program == null ? this.ProgramFolderBox : this.DataFolderBox).Focus(FocusState.Programmatic);
                return;
            }

            this.app.SetFolder(InstallFolder, program);
            this.app.SetFolder(DataFolder, data);
            this.ShowInstall();
        }

        /// <summary>A full local path without a trailing separator, or null.</summary>
        private static string Clean(string path)
        {
            try
            {
                path = (path ?? string.Empty).Trim().Trim('"');
                if (path.Length < 3 || !Path.IsPathRooted(path) || path.StartsWith(@"\\", StringComparison.Ordinal))
                {
                    return null;
                }

                path = Path.GetFullPath(path);
                return path.Length > 3 ? path.TrimEnd('\\') : path;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    internal static class ControlEnabled
    {
        /// <summary>Whether a control can be reached: a Button or TextBox that is enabled.
        /// (UIElement itself has no IsEnabled in WinUI; Control does.)</summary>
        internal static bool IsEnabled(this UIElement element) =>
            !(element is Control control) || control.IsEnabled;
    }
}
