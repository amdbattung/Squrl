using System.Diagnostics;

namespace Squrl.WindowsHost;

public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _notifyIcon;
    private readonly Process _squrlProcess;
    private readonly ProcessJob _processJob;
    private readonly NativeWindow _window;
    private readonly string _url;
    private readonly CancellationTokenSource _shutdownCts = new();

    private bool _isReady;
    private bool _isExiting;
    
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(2)
    };

    public TrayApplicationContext(
        Process squrlProcess,
        ProcessJob processJob,
        string url)
    {
        _squrlProcess = squrlProcess;
        _processJob = processJob;
        
        _squrlProcess.EnableRaisingEvents = true;
        _squrlProcess.Exited += SqurlProcessExited;
        
        _window = new TrayWindow();
        _url = url;

        _notifyIcon = new NotifyIcon
        {
            Text = "Squrl - Starting...",
            Icon = SystemIcons.Application,
            Visible = true
        };

        _notifyIcon.MouseUp += OnNotifyIconRightClick;
        _notifyIcon.DoubleClick += (_, _) => OpenSqurl();

        _ = WaitForSqurlAsync();
    }

    private void OnNotifyIconRightClick(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right)
        {
            return;
        }
        ShowMenu();
    }
    
    private void ShowMenu()
    {
        NativeTrayMenu.Show(
            _window.Handle,
            new NativeTrayMenu.Item( 
                "Open Squrl",
                OpenSqurl,
                Enabled: _isReady),
            new NativeTrayMenu.Item( 
                "",
                IsSeparator: true),
            new NativeTrayMenu.Item( 
                "Exit",
                () => _ = ExitAsync()));
    }

    private async Task WaitForSqurlAsync()
    {
        while (!_shutdownCts.IsCancellationRequested)
        {
            if (_squrlProcess.HasExited)
            {
                _notifyIcon.Text = "Squrl - Stopped";

                MessageBox.Show(
                    "Squrl.exe stopped before the server became ready.",
                    "Squrl",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                return;
            }

            try
            {
                using HttpResponseMessage response =
                    await HttpClient.GetAsync(
                        _url,
                        HttpCompletionOption.ResponseHeadersRead,
                        _shutdownCts.Token);

                if (response.IsSuccessStatusCode)
                {
                    _isReady = true;

                    _notifyIcon.Text = "Squrl - Running";

                    OpenSqurl();

                    return;
                }

                // Server responded, but with an error.
                _notifyIcon.Text = $"Squrl - HTTP {(int)response.StatusCode}";
            }
            catch (HttpRequestException)
            {
                // Server isn't ready yet.
            }
            catch (TaskCanceledException)
            {
                if (_shutdownCts.IsCancellationRequested)
                {
                    return;
                }

                // Request timed out. Keep trying.
            }

            try
            {
                await Task.Delay(
                    TimeSpan.FromMilliseconds(500),
                    _shutdownCts.Token);
            }
            catch (TaskCanceledException)
            {
                return;
            }
        }
    }

    private void OpenSqurl()
    {
        if (!_isReady)
        {
            MessageBox.Show(
                "Squrl is still starting. Please try again in a moment.",
                "Squrl",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = _url,
            UseShellExecute = true
        });
    }

    private async Task ExitAsync()
    {
        if (_isExiting)
        {
            return;
        }

        _isExiting = true;
        
        await _shutdownCts.CancelAsync();

        try
        {
            _notifyIcon.Visible = false;

            if (!_squrlProcess.HasExited)
            {
                _squrlProcess.CloseMainWindow();

                if (!await WaitForExitAsync(_squrlProcess, TimeSpan.FromSeconds(5)))
                {
                    _squrlProcess.Kill(entireProcessTree: true);
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.ToString(),
                "Squrl Shutdown Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            _squrlProcess.Dispose();
            _notifyIcon.Dispose();
            _window.DestroyHandle();
            _shutdownCts.Dispose();

            Application.ExitThread();
        }
    }

    private static async Task<bool> WaitForExitAsync(Process process, TimeSpan timeout)
    {
        using CancellationTokenSource cts = new CancellationTokenSource(timeout);

        try
        {
            await process.WaitForExitAsync(cts.Token);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
    
    private void SqurlProcessExited(
        object? sender,
        EventArgs e)
    {
        ExitThread();
    }
    
    protected override void ExitThreadCore()
    {
        _squrlProcess.Exited -= SqurlProcessExited;

        // Ensure the server is stopped when the tray exits normally.
        if (!_squrlProcess.HasExited)
        {
            try
            {
                _squrlProcess.Kill(entireProcessTree: true);
            }
            catch
            {
                // Process may have already exited.
            }
        }

        _processJob.Dispose();

        base.ExitThreadCore();
    }
    
    private sealed class TrayWindow : NativeWindow
    {
        public TrayWindow()
        {
            CreateHandle(new CreateParams());
        }
    }
}