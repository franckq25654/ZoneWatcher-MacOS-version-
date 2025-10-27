using Avalonia;
using Avalonia.ReactiveUI;
using System;

namespace ZoneWatcher
{
    class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            DotNetEnv.Env.Load();
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        public static AppBuilder BuildAvaloniaApp()
            => AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .LogToTrace()
                .UseReactiveUI();
    }
}
