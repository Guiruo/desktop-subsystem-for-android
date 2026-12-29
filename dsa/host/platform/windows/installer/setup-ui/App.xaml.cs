namespace Pixel.Setup
{
    using Microsoft.UI.Xaml;

    /// <summary>
    /// The WinUI application behind the setup screens. The bootstrapper application
    /// (<see cref="SetupApplication"/>) starts it only when screens are shown; a quiet
    /// installation never creates it. The window is made by the bootstrapper application,
    /// which owns the engine conversation, so OnLaunched does nothing.
    /// </summary>
    public partial class App : Application
    {
        private readonly SetupApplication owner;

        internal App(SetupApplication owner)
        {
            this.owner = owner;
            this.InitializeComponent();
            this.UnhandledException += this.OnUnhandledException;
        }

        private void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
        {
            // A fault in the window must not leave the engine waiting forever.
            this.owner.OnUiFault(e.Exception);
            e.Handled = true;
        }
    }
}
