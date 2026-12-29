namespace Pixel.Setup
{
    using System;
    using System.IO;
    using WixToolset.BootstrapperApplicationApi;

    internal static class Program
    {
        /// <summary>
        /// Burn starts this process and talks to it over a pipe; Run returns when the engine
        /// is done with the application. There is no XAML-generated Main: the bootstrapper
        /// application owns the lifecycle, and it starts the WinUI application itself when
        /// (and only when) screens are shown, so a quiet installation, which the service
        /// runs as SYSTEM with no desktop, never touches XAML.
        /// </summary>
        // MTA, not STA: mbanative initializes COM as multi-threaded when it
        // connects to Burn's pipe, and an STA main thread makes that fail with
        // RPC_E_CHANGED_MODE (0x80010106) before any window appears -- Burn
        // then reports only 0x80070080. The WinUI screens run on their own
        // STA thread instead (see SetupApplication.Run).
        [MTAThread]
        private static int Main()
        {
            // A BA that dies before connecting Burn's pipe leaves no window and
            // only 0x80070080 in Burn's log. Leave a trail in %TEMP% from the
            // first managed instruction so a field failure says where it died;
            // no file at all means the process never reached managed code.
            Log("PixelSetup Main entered, base directory " + AppContext.BaseDirectory);
            AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
                Log("unhandled: " + e.ExceptionObject);
            try
            {
                WinRT.ComWrappersSupport.InitializeComWrappers();
                Log("ComWrappers initialized, connecting to the Burn engine");
                ManagedBootstrapperApplication.Run(new SetupApplication());
                Log("Burn engine done");
            }
            catch (Exception e)
            {
                Log("failed: " + e);
                return 1;
            }

            return 0;
        }

        internal static void Log(string message)
        {
            try
            {
                File.AppendAllText(
                    Path.Combine(Path.GetTempPath(), "PixelSetup-crash.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + message + Environment.NewLine);
            }
            catch (Exception)
            {
                // Logging must never take setup down with it.
            }
        }
    }
}
