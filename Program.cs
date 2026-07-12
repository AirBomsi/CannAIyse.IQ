using Avalonia;
using System;
using Velopack;

namespace CannAlyse.Client;

class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        // Velopack initialisieren (für Windows Packaging + Auto-Updates)
        VelopackApp.Build().Run();

        BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            // Hinweis: WithDeveloperTools() aus Avalonia.DiagnosticsSupport nicht direkt verfügbar / Build-Konflikt.
            // Für Dev: .UseAvaloniaDiagnostics() oder manuell starten. Temporär deaktiviert für sauberen Build.
            // .UseDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
