namespace Pixel.Setup
{
    using System;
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
        [STAThread]
        private static int Main()
        {
            WinRT.ComWrappersSupport.InitializeComWrappers();
            ManagedBootstrapperApplication.Run(new SetupApplication());
            return 0;
        }
    }
}
