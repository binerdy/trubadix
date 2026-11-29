using Uno.UI.Hosting;
using Velopack;

namespace Trubadix.App;

public static class Program
{
    [STAThread]
    public static void Main()
    {
        // Velopack must run before any UI so install and update hooks can end the process early.
        VelopackApp.Build().Run();
        var host = UnoPlatformHostBuilder.Create()
            .App(() => new TrubadixApplication())
            .UseX11()
            .UseLinuxFrameBuffer()
            .UseMacOS()
            .UseWin32()
            .Build();
        host.Run();
    }
}
