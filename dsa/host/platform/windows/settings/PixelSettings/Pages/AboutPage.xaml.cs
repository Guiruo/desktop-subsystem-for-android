using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Pixel.Settings.Pages;

public partial class AboutPage : Page
{
    /// <summary>This app's version, as the installer build stamps it.</summary>
    private static string AppVersion =>
        typeof(App).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            .Split('+')[0]
        ?? typeof(App).Assembly.GetName().Version?.ToString()
        ?? "";

    public AboutPage()
    {
        InitializeComponent();
        DataContext = App.Settings;
        // This fork carries its own name in every language (Brand), and its own publisher;
        // no upstream author or project name is shown. The licence line names the licence
        // only. Set in code because the string tables still carry the old names.
        ProductName.Text = Brand.ProductName(App.Text);
        ProductPublisher.Text = Brand.ForkName;
        AppVersionCardTitle.Text = Brand.IsChinese
            ? $"{Brand.ForkName} 版本"
            : "Pixel Settings version";
        ServiceVersionCardTitle.Text = Brand.IsChinese ? "Pixel 服务版本" : "Pixel service version";
        LicenseDescription.Text = Brand.IsChinese
            ? "本软件以 Apache License 2.0 许可发布。打开随附各组件的许可证。"
            : "Licensed under the Apache License 2.0. Open the licences of every component it ships.";
        AppVersionText.Text = AppVersion;
        HeaderVersion.Text = AppVersion;
        Loaded += async (_, _) => await App.Settings.LoadAsync();
    }

    private void OnOpenLicenses(object sender, RoutedEventArgs e) => Shell.OpenFolder(Shell.LicenseFolder);
}
