namespace Pixel.Setup
{
    using System;
    using System.Diagnostics;
    using System.IO;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.UI.Dispatching;
    using Microsoft.UI.Xaml;
    using WixToolset.BootstrapperApplicationApi;
    using ErrorEventArgs = WixToolset.BootstrapperApplicationApi.ErrorEventArgs;
    using StartupEventArgs = WixToolset.BootstrapperApplicationApi.StartupEventArgs;

    /// <summary>
    /// The bootstrapper application: it answers the Burn engine and drives the window.
    /// Engine callbacks arrive on the engine's thread; everything the window shows is handed
    /// to the window's own thread through its dispatcher queue. When nothing is shown, the
    /// same handing-over goes through a hidden window's message loop instead, and WinUI is
    /// never initialized: a quiet installation runs as SYSTEM, with no desktop.
    /// </summary>
    internal sealed class SetupApplication : BootstrapperApplication
    {
        /// <summary>The package's id in bundle.wxs.</summary>
        private const string PackageId = "PixelPackage";

        private const int ErrorSuccess = 0;
        private const int ErrorInstallUserExit = 1602;
        private const int ErrorSuccessRebootInitiated = 1641;
        private const int ErrorSuccessRebootRequired = 3010;
        private const int HresultUserExit = unchecked((int)0x80070642);
        private const int HresultCancelled = unchecked((int)0x800704C7);
        private const int HresultInstallFailure = unchecked((int)0x8007064C);

        private static readonly Regex ActionStart = new Regex(
            @"^Action\s+\d+:\d+:\d+:\s+(?<name>[^.]*)\.\s*(?<text>.*)$",
            RegexOptions.CultureInvariant | RegexOptions.Singleline);

        private readonly object progressLock = new object();

        private IBootstrapperCommand command;
        private IMbaCommand mbaCommand;
        private DispatcherQueue dispatcherQueue;
        private MainWindow window;
        private EnginePump pump;
        private IntPtr parentWindow;

        private volatile bool canceled;
        private volatile bool applying;
        private bool applied;
        private bool installed;
        private bool newerInstalled;
        private bool autoClose;
        private bool restartRequired;
        private bool restartAccepted;
        private int result = ErrorSuccess;
        private string lastError;
        private string layoutDirectory;
        private int phases = 1;
        private int cacheProgress;
        private int executeProgress;

        internal IEngine Engine => this.engine;

        internal Display Display => this.command.Display;

        internal LaunchAction PlannedAction { get; private set; }

        internal string Version { get; private set; }

        /// <summary>The newest Android major the release supports, or null when not known.</summary>
        internal string AndroidMajor { get; private set; }

        /// <summary>Whether this is a preset setup (a17, a16) that fixes the computer to
        /// AndroidMajor, rather than the default one that follows the newest Android.</summary>
        internal bool AndroidPinned { get; private set; }

        /// <summary>Whether the package carries an Android image (else the service downloads one).</summary>
        internal bool BundledImage { get; private set; }

        internal string LayoutDirectory => this.layoutDirectory;

        protected override void OnCreate(CreateEventArgs args)
        {
            base.OnCreate(args);
            this.command = args.Command;
        }

        protected override void OnStartup(StartupEventArgs args)
        {
            // Command line variables (InstallFolder=..., DataFolder=...) are the application's
            // to apply; the engine leaves them alone.
            this.mbaCommand = this.command.ParseCommandLine();
            try
            {
                var dataPath = this.command.BootstrapperApplicationDataPath;
                var data = string.IsNullOrEmpty(dataPath)
                    ? new BootstrapperApplicationData()
                    : new BootstrapperApplicationData(new FileInfo(dataPath));
                this.mbaCommand.SetOverridableVariables(data.Bundle.OverridableVariables, this.engine);
            }
            catch (Exception e)
            {
                this.Log("could not apply the command line variables: " + e.Message);
            }

            this.Version = this.engine.GetVariableVersion("WixBundleVersion");
            this.AndroidMajor = this.ReadVariable("AndroidMajor");
            this.AndroidPinned = this.ReadVariable("AndroidPinned") == "1";
            this.BundledImage = this.ReadVariable("BundledImage") == "1";

            base.OnStartup(args);
        }

        /// <summary>The screens' thread: shows the window (unless quiet) and runs until setup ends.</summary>
        protected override void Run()
        {
            bool showWindow = this.command.Display == Display.Full || this.command.Display == Display.Passive;
            this.Log("running the setup screens, display " + this.command.Display + ", action " + this.command.Action +
                     ", Windows build " + Environment.OSVersion.Version.Build +
                     (showWindow ? ", WinUI screens" : ", no window"));
            AppDomain.CurrentDomain.UnhandledException += (sender, e) => this.Log("failed: " + e.ExceptionObject);

            try
            {
                if (showWindow)
                {
                    // WinUI needs an STA thread, but this thread is the Burn
                    // engine's MTA thread (see Program.Main), so the screens
                    // get a dedicated STA thread and this one waits for it.
                    Exception uiFailure = null;
                    var uiThread = new Thread(() =>
                    {
                        try
                        {
                            this.RunScreens();
                        }
                        catch (Exception e)
                        {
                            uiFailure = e;
                        }
                    });
                    uiThread.SetApartmentState(ApartmentState.STA);
                    uiThread.Start();
                    uiThread.Join();
                    if (uiFailure != null)
                    {
                        throw uiFailure;
                    }
                }
                else
                {
                    // The engine wants a parent window for apply even when nothing is shown.
                    this.pump = new EnginePump();
                    this.parentWindow = this.pump.Handle;
                    this.engine.Detect(this.parentWindow);
                    this.pump.RunMessageLoop();
                }
            }
            catch (Exception e)
            {
                this.Log("failed: " + e);
                Program.Log("failed: " + e);
                this.result = HresultInstallFailure;
            }

            int exitCode = this.result;
            if ((exitCode & 0xFFFF0000) == unchecked((int)0x80070000))
            {
                exitCode &= 0xFFFF; // a plain Win32 error, not an HRESULT
            }

            if (exitCode == ErrorSuccess && this.restartRequired)
            {
                exitCode = this.restartAccepted ? ErrorSuccessRebootInitiated : ErrorSuccessRebootRequired;
            }

            this.pump?.Dispose();
            this.engine.Quit(exitCode);
        }

        /// <summary>The WinUI screens, on their own STA thread.</summary>
        private void RunScreens()
        {
            Application.Start(p =>
            {
                this.dispatcherQueue = DispatcherQueue.GetForCurrentThread();
                SynchronizationContext.SetSynchronizationContext(
                    new DispatcherQueueSynchronizationContext(this.dispatcherQueue));
                var app = new App(this);
                try
                {
                    this.window = new MainWindow(this);
                    this.window.Closed += (sender, e) => Application.Current.Exit();
                    this.window.Activate();
                    this.parentWindow = this.window.Handle;
                }
                catch (Exception e)
                {
                    this.OnUiFault(e);
                    return;
                }

                this.engine.Detect(this.parentWindow);
            });
        }

        /// <summary>A fault in the window must not leave the engine waiting forever.</summary>
        internal void OnUiFault(Exception e)
        {
            this.Log("failed: " + e);
            this.result = HresultInstallFailure;
            this.StopScreens();
        }

        /// <summary>Ends the screens' thread, whichever kind it is.</summary>
        private void StopScreens()
        {
            if (this.dispatcherQueue != null)
            {
                this.dispatcherQueue.TryEnqueue(() => Application.Current?.Exit());
            }
            else
            {
                this.pump?.Stop();
            }
        }

        // ---- What the window asks for (on the window's thread) ----

        internal string GetFolder(string variable)
        {
            try
            {
                return this.engine.FormatString(this.engine.GetVariableString(variable));
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        internal void SetFolder(string variable, string path)
        {
            this.engine.SetVariableString(variable, path, false);
        }

        internal void Start(LaunchAction action)
        {
            _ = this.StartAsync(action);
        }

        private async Task StartAsync(LaunchAction action)
        {
            try
            {
                if (action == LaunchAction.Install || action == LaunchAction.Repair)
                {
                    await this.DecideVirtualizationAsync();
                }

                this.PlannedAction = action;
                this.canceled = false;
                this.lastError = null;
                this.window?.ShowProgress(action);
                try
                {
                    this.engine.Plan(action);
                }
                catch (Exception e)
                {
                    this.Log("could not plan: " + e.Message);
                    this.Finish(e.HResult < 0 ? e.HResult : HresultInstallFailure);
                }
            }
            catch (Exception e)
            {
                this.Log("failed: " + e);
                this.Finish(e.HResult < 0 ? e.HResult : HresultInstallFailure);
            }
        }

        /// <summary>Virtualization being off does not stop setup. On the full screens, setup
        /// reads what it can, shows what is off, and asks whether to turn it on now; the package
        /// then turns on, as the system, only the causes the user agreed to that read as off.
        /// A quiet or passive installation asks nothing and changes nothing unless the command
        /// line says PIXEL_ENABLE_VIRTUALIZATION=1.</summary>
        private async Task DecideVirtualizationAsync()
        {
            var commandLine = this.ReadVariable(VirtualizationOffer.Variable);
            bool interactive = this.command.Display == Display.Full && this.window != null;
            var offered = (System.Collections.Generic.IReadOnlyList<string>)Array.Empty<string>();
            bool agreed = false;
            if (interactive && !VirtualizationOffer.IsYes(commandLine))
            {
                var reading = VirtualizationCheck.Read(this.Log);
                offered = VirtualizationOffer.Causes(reading);
                if (offered.Count > 0)
                {
                    agreed = await this.window.AskYesNoAsync(VirtualizationOffer.Question(reading, offered));
                    this.Log("asked whether to turn on " + string.Join(", ", offered) + ": " + (agreed ? "yes" : "no"));
                }
            }

            var value = VirtualizationOffer.PropertyValue(interactive, commandLine, offered, agreed);
            this.engine.SetVariableString(VirtualizationOffer.Variable, value, false);
            this.Log(VirtualizationOffer.Variable + " is " + value);
        }

        /// <summary>Cancel during apply. False when the user chose to keep going.</summary>
        internal async Task<bool> RequestCancelAsync()
        {
            if (!this.applying)
            {
                return true;
            }

            if (this.command.Display == Display.Full && this.window != null &&
                !await this.window.AskYesNoAsync(Text.ConfirmCancel))
            {
                return false;
            }

            this.canceled = true;
            this.window?.ShowCancelling();
            return true;
        }

        /// <summary>The window is closing. False to keep it open until apply ends; the
        /// question is asked without blocking the close, and a yes closes the window
        /// when apply has finished, as the WPF screens did.</summary>
        internal bool CanClose()
        {
            if (this.applying)
            {
                _ = this.ConfirmCloseAsync();
                return false;
            }

            if (!this.applied && this.result == ErrorSuccess)
            {
                this.result = ErrorInstallUserExit;
            }

            return true;
        }

        private async Task ConfirmCloseAsync()
        {
            if (await this.RequestCancelAsync())
            {
                this.autoClose = true;
            }
        }

        /// <summary>The migration screen's answer, passed to the package.</summary>
        internal void DecideMigration(bool migrate)
        {
            this.engine.SetVariableString(MigrationCheck.Variable, migrate ? "1" : "0", false);
            this.Log(MigrationCheck.Variable + " is " + (migrate ? "1" : "0"));
        }

        internal void AcceptRestart()
        {
            this.restartAccepted = true;
        }

        internal void OpenLog()
        {
            Open(this.ReadVariable("WixBundleLog"));
        }

        internal static void Open(string target)
        {
            if (string.IsNullOrEmpty(target))
            {
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose();
            }
            catch (Exception)
            {
                // Nothing to open it with; setup carries on.
            }
        }

        // ---- Detect ----

        protected override void OnDetectBegin(DetectBeginEventArgs args)
        {
            this.installed = args.RegistrationType == RegistrationType.Full;
            base.OnDetectBegin(args);
        }

        protected override void OnDetectRelatedBundle(DetectRelatedBundleEventArgs args)
        {
            if (args.RelationType == RelationType.Upgrade && this.engine.CompareVersions(args.Version, this.Version) > 0)
            {
                this.newerInstalled = true;
            }

            base.OnDetectRelatedBundle(args);
        }

        protected override void OnDetectComplete(DetectCompleteEventArgs args)
        {
            base.OnDetectComplete(args);
            int status = args.Status;
            this.OnWindowThread(() => this.AfterDetect(status));
        }

        private void AfterDetect(int status)
        {
            var display = this.command.Display;
            var action = this.command.Action;
            if (status < 0)
            {
                this.Finish(status);
                return;
            }

            if (action == LaunchAction.Help)
            {
                if (display == Display.Full)
                {
                    this.window.ShowHelp();
                }
                else
                {
                    this.Finish(ErrorSuccess);
                }

                return;
            }

            if (action == LaunchAction.Layout)
            {
                this.StartLayout();
                return;
            }

            if (display != Display.Full)
            {
                this.Start(action == LaunchAction.Unknown ? LaunchAction.Install : action);
                return;
            }

            if (action == LaunchAction.Uninstall && this.installed && this.command.Resume != ResumeType.Arp)
            {
                this.Start(LaunchAction.Uninstall);
            }
            else if (action == LaunchAction.Repair && this.installed)
            {
                this.Start(LaunchAction.Repair);
            }
            else if (this.installed)
            {
                this.window.ShowMaintenance();
            }
            else if (this.newerInstalled)
            {
                this.window.ShowNewer();
            }
            else if (this.ReadVariable(MigrationCheck.Variable) != "1" && MigrationCheck.Read(this.Log).Found)
            {
                // An old DSA installation: offer to migrate its data before installing,
                // so the two subsystems never reach for the same disk. A command line
                // that already said PIXEL_MIGRATE_FROM_DSA=1 skips the question.
                this.window.ShowMigration();
            }
            else
            {
                this.window.ShowInstall();
            }
        }

        private void StartLayout()
        {
            var folder = this.command.LayoutDirectory;
            if (string.IsNullOrEmpty(folder))
            {
                folder = this.command.Display == Display.Full
                    ? FolderPicker.Pick(this.window.Handle, Text.ProgressLayout, Directory.GetCurrentDirectory())
                    : Directory.GetCurrentDirectory();
                if (folder == null)
                {
                    this.result = ErrorInstallUserExit;
                    this.window.Close();
                    return;
                }
            }

            this.layoutDirectory = folder;
            this.engine.SetVariableString("WixBundleLayoutDirectory", folder, false);
            this.Start(LaunchAction.Layout);
        }

        // ---- Plan and apply ----

        protected override void OnPlanMsiPackage(PlanMsiPackageEventArgs args)
        {
            base.OnPlanMsiPackage(args);
            if (args.PackageId == PackageId)
            {
                // Every file of the package replaces the installed one, whatever its version
                // ("a" of REINSTALLMODE), as the package itself asks. Burn otherwise passes
                // REINSTALLMODE="muso" on the command line, which wins over the package's
                // property: a release installed over a development build of the same version
                // then kept that build's programs, since their versions are equal.
                args.FileVersioning = BOOTSTRAPPER_MSI_FILE_VERSIONING.All;
            }
        }

        protected override void OnPlanComplete(PlanCompleteEventArgs args)
        {
            base.OnPlanComplete(args);
            if (args.Status < 0 || this.canceled)
            {
                int status = args.Status < 0 ? args.Status : HresultUserExit;
                this.OnWindowThread(() => this.Finish(status));
                return;
            }

            this.applying = true;
            try
            {
                this.engine.Apply(this.parentWindow);
            }
            catch (Exception e)
            {
                // An engine that refuses to apply calls back no more, so setup ends here.
                this.Log("could not apply: " + e.Message);
                this.applying = false;
                int status = e.HResult < 0 ? e.HResult : HresultInstallFailure;
                this.OnWindowThread(() => this.Finish(status));
            }
        }

        protected override void OnApplyBegin(ApplyBeginEventArgs args)
        {
            lock (this.progressLock)
            {
                this.phases = Math.Max(1, args.PhaseCount);
                this.cacheProgress = 0;
                this.executeProgress = 0;
            }

            this.OnWindowThread(() => this.window?.SetProgress(0, Text.ProgressPreparing));
            base.OnApplyBegin(args);
        }

        protected override void OnCacheAcquireProgress(CacheAcquireProgressEventArgs args)
        {
            this.CacheProgress(args.OverallPercentage);
            args.Cancel = this.canceled;
            base.OnCacheAcquireProgress(args);
        }

        protected override void OnCacheContainerOrPayloadVerifyProgress(CacheContainerOrPayloadVerifyProgressEventArgs args)
        {
            this.CacheProgress(args.OverallPercentage);
            args.Cancel = this.canceled;
            base.OnCacheContainerOrPayloadVerifyProgress(args);
        }

        protected override void OnCachePayloadExtractProgress(CachePayloadExtractProgressEventArgs args)
        {
            this.CacheProgress(args.OverallPercentage);
            args.Cancel = this.canceled;
            base.OnCachePayloadExtractProgress(args);
        }

        protected override void OnCacheVerifyProgress(CacheVerifyProgressEventArgs args)
        {
            this.CacheProgress(args.OverallPercentage);
            args.Cancel = this.canceled;
            base.OnCacheVerifyProgress(args);
        }

        protected override void OnCacheComplete(CacheCompleteEventArgs args)
        {
            this.CacheProgress(100);
            base.OnCacheComplete(args);
        }

        protected override void OnExecuteProgress(ExecuteProgressEventArgs args)
        {
            int percent;
            lock (this.progressLock)
            {
                this.executeProgress = args.OverallPercentage;
                percent = this.Overall();
            }

            this.ShowPercent(percent, null);
            args.Cancel = this.canceled;
            base.OnExecuteProgress(args);
        }

        protected override void OnProgress(ProgressEventArgs args)
        {
            args.Cancel = this.canceled;
            base.OnProgress(args);
        }

        protected override void OnExecutePackageBegin(ExecutePackageBeginEventArgs args)
        {
            if (args.ShouldExecute && !string.Equals(args.PackageId, PackageId, StringComparison.Ordinal))
            {
                // Anything but our package is the bundle of an older version being removed.
                this.ShowPercent(null, Text.ProgressPreviousVersion);
            }

            args.Cancel = this.canceled;
            base.OnExecutePackageBegin(args);
        }

        protected override void OnExecuteMsiMessage(ExecuteMsiMessageEventArgs args)
        {
            if (args.MessageType == InstallMessage.ActionStart)
            {
                var text = DescribeAction(args);
                if (!string.IsNullOrEmpty(text))
                {
                    this.ShowPercent(null, text + "…");
                }
            }

            if (this.canceled)
            {
                args.Result = Result.Cancel;
            }

            base.OnExecuteMsiMessage(args);
        }

        protected override void OnError(ErrorEventArgs args)
        {
            if (this.canceled)
            {
                args.Result = Result.Cancel;
            }
            else if (args.ErrorType == ErrorType.HttpServerAuthentication || args.ErrorType == ErrorType.HttpProxyAuthentication)
            {
                args.Result = Result.TryAgain;
            }
            else
            {
                this.lastError = args.ErrorMessage;
                int buttons = args.UIHint & 0xF;
                // A plain message is shown on the failure screen; one that asks something
                // (retry, ignore) needs an answer now.
                if (this.command.Display == Display.Full && buttons != 0 && this.window != null)
                {
                    var box = buttons == 1 ? MainWindow.DialogButtons.OkCancel
                        : buttons == 3 ? MainWindow.DialogButtons.YesNoCancel
                        : buttons == 4 ? MainWindow.DialogButtons.YesNo
                        : MainWindow.DialogButtons.Ok;
                    var answer = this.window.ShowDialogSync(args.ErrorMessage, box);
                    if (answer != Result.None)
                    {
                        args.Result = answer;
                    }
                }
            }

            base.OnError(args);
        }

        protected override void OnApplyComplete(ApplyCompleteEventArgs args)
        {
            base.OnApplyComplete(args);
            this.applying = false;
            this.applied = true;
            this.result = args.Status;
            this.restartRequired = args.Restart == ApplyRestart.RestartRequired;

            var policy = this.mbaCommand.Restart;
            if (policy == Restart.Always || (this.restartRequired && policy == Restart.Automatic))
            {
                this.restartRequired = true;
                this.restartAccepted = true;
                args.Action = BOOTSTRAPPER_APPLYCOMPLETE_ACTION.Restart;
            }

            int status = args.Status;
            bool promptRestart = this.restartRequired && !this.restartAccepted && policy == Restart.Prompt;
            this.OnWindowThread(() => this.AfterApply(status, promptRestart));
        }

        private void AfterApply(int status, bool promptRestart)
        {
            if (this.window == null)
            {
                this.StopScreens();
                return;
            }

            if (this.command.Display != Display.Full || this.autoClose || this.restartAccepted)
            {
                this.window.Close();
                return;
            }

            if (status >= 0)
            {
                if (this.PlannedAction == LaunchAction.Install)
                {
                    this.LaunchWindowManager();
                }

                this.window.ShowSuccess(this.PlannedAction, promptRestart);
            }
            else
            {
                bool cancelled = status == HresultUserExit || status == HresultCancelled;
                this.window.ShowFailure(this.PlannedAction, cancelled ? null : this.lastError, cancelled, promptRestart);
            }
        }

        private void LaunchWindowManager()
        {
            try
            {
                var installFolder = this.GetFolder("InstallFolder");
                if (string.IsNullOrEmpty(installFolder))
                {
                    installFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Pixel");
                }

                var exePath = Path.Combine(installFolder, "pixel-wm.exe");
                if (File.Exists(exePath))
                {
                    var startInfo = new ProcessStartInfo
                    {
                        FileName = exePath,
                        UseShellExecute = true,
                        WorkingDirectory = installFolder,
                    };
                    Process.Start(startInfo);
                }
            }
            catch (Exception e)
            {
                this.Log("could not launch the window manager: " + e.Message);
            }
        }

        protected override void OnShutdown(ShutdownEventArgs args)
        {
            base.OnShutdown(args);
            if (this.restartAccepted && this.restartRequired)
            {
                this.Log("restarting the computer to finish");
                args.Action = BOOTSTRAPPER_SHUTDOWN_ACTION.Restart;
            }
        }

        // ---- Helpers ----

        /// <summary>Ends setup without applying anything (or after a failure before apply).</summary>
        private void Finish(int status)
        {
            this.result = status;
            if (this.window == null)
            {
                this.StopScreens();
            }
            else if (status < 0 && this.command.Display == Display.Full)
            {
                bool cancelled = status == HresultUserExit || status == HresultCancelled;
                this.window.ShowFailure(this.PlannedAction, cancelled ? null : this.lastError, cancelled, false);
            }
            else
            {
                this.window.Close();
            }
        }

        private void CacheProgress(int overall)
        {
            int percent;
            lock (this.progressLock)
            {
                this.cacheProgress = overall;
                percent = this.Overall();
            }

            this.ShowPercent(percent, null);
        }

        private int Overall() => Math.Min(100, (this.cacheProgress + this.executeProgress) / this.phases);

        private void ShowPercent(int? percent, string detail)
        {
            if (this.window != null)
            {
                this.OnWindowThread(() => this.window.SetProgress(percent, detail));
            }
        }

        /// <summary>The words Windows Installer gives the action it is starting.</summary>
        private static string DescribeAction(ExecuteMsiMessageEventArgs args)
        {
            var match = ActionStart.Match(args.Message ?? string.Empty);
            if (match.Success)
            {
                return match.Groups["text"].Value.Trim();
            }

            return args.Data != null && args.Data.Count > 1 ? args.Data[1]?.Trim() : null;
        }

        private void OnWindowThread(Action action)
        {
            if (this.dispatcherQueue != null)
            {
                this.dispatcherQueue.TryEnqueue(() => action());
            }
            else if (this.pump != null)
            {
                this.pump.Post(action);
            }
            else
            {
                action();
            }
        }

        private string ReadVariable(string name)
        {
            try
            {
                return this.engine.ContainsVariable(name) ? this.engine.GetVariableString(name) : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private void Log(string message)
        {
            this.engine.Log(LogLevel.Standard, "PixelSetup: " + message);
        }
    }
}
