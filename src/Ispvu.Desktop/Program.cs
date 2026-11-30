using System.IO.Pipes;
using Avalonia;
using Avalonia.Threading;

namespace Ispvu.Desktop;

internal static class Program
{
    private const string InstanceMutexName = "ISPvu.Desktop.Singleton";
    private const string ActivationPipeName = "ISPvu.Desktop.Activation";

    [STAThread]
    public static void Main(string[] args)
    {
        Velopack.VelopackApp.Build().Run();
        using var instanceMutex = new Mutex(true, InstanceMutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            SignalExistingInstance();
            return;
        }

        using var activationCancellation = new CancellationTokenSource();
        var activationListener = ListenForActivationAsync(activationCancellation.Token);

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

        activationCancellation.Cancel();
        try { activationListener.GetAwaiter().GetResult(); }
        catch (OperationCanceledException) { }
    }

    private static void SignalExistingInstance()
    {
        try
        {
            using var client = new NamedPipeClientStream(".", ActivationPipeName, PipeDirection.Out);
            client.Connect(1200);
            client.WriteByte(1);
        }
        catch
        {
            // The first instance may still be starting. Its tray icon will appear momentarily.
        }
    }

    private static async Task ListenForActivationAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await using var server = new NamedPipeServerStream(
                    ActivationPipeName,
                    PipeDirection.In,
                    1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous);
                await server.WaitForConnectionAsync(cancellationToken);
                var buffer = new byte[1];
                await server.ReadExactlyAsync(buffer, cancellationToken);
                Dispatcher.UIThread.Post(() => (Application.Current as App)?.ShowMainWindow());
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch
            {
                await Task.Delay(250, cancellationToken);
            }
        }
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
