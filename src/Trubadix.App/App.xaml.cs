using Trubadix.App.Services;
using Trubadix.App.ViewModels;
using Trubadix.App.Views;
using Trubadix.Infrastructure.Storage;

namespace Trubadix.App;

public sealed partial class TrubadixApplication : Application
{
    private Window? window;

    public TrubadixApplication()
    {
        Strings.Initialize(new SettingsStore(DataDirectory.Resolve()).Load().Language);
        Uno.UI.FeatureConfiguration.Font.DefaultTextFontFamily = "ms-appx:///Uno.Fonts.Inter/Fonts/Inter.ttf";
        this.InitializeComponent();
        this.UnhandledException += (_, e) => CrashLog.Write(e.Exception);
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        this.window = new Window { Title = "Trubadix" };
        var services = new AppServices(this.window.DispatcherQueue);
        var shell = new ShellPage(new ShellViewModel(services));
        this.window.Content = shell;
        var closing = false;
        this.window.AppWindow.Closing += async (_, e) =>
        {
            if (closing)
            {
                return;
            }

            e.Cancel = true;
            if (await shell.ConfirmCloseAsync())
            {
                closing = true;
                this.window.Close();
            }
        };
        this.window.AppWindow.Resize(new Windows.Graphics.SizeInt32(1360, 860));
        this.window.Activate();
        services.StartUpdateChecks();
    }
}
