using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Squrl.WindowsHost;

public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _notifyIcon;
    private readonly Process _squrlProcess;
    private readonly ProcessJob _processJob;
    private readonly NativeWindow _window;
    private readonly string _url;
    
    private readonly CancellationTokenSource _shutdownCts = new();
    private readonly CancellationToken _shutdownToken;
    
    private bool _isReady;
    private bool _isExiting;
    private bool _isDisposed;
    
    private const int WmSqurlProcessExited = 0x8001;
    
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
        
        _url = url;

        _shutdownToken = _shutdownCts.Token;
        
        _squrlProcess.EnableRaisingEvents = true;
        _squrlProcess.Exited += SqurlProcessExited;
        
        _window = new TrayWindow(HandleServerStopped);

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
        if (e.Button != MouseButtons.Right || _isExiting)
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
                "Settings",
                OpenSettings,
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
                HandleServerStopped();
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
                    if (_shutdownToken.IsCancellationRequested ||
                        _isExiting)
                    {
                        return;
                    }
                    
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
            catch (ObjectDisposedException)
            {
                // Application is shutting down.
                return;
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
        if (_isExiting)
        {
            return;
        }
        
        if (!_isReady)
        {
            MessageBox.Show(
                "Squrl is still starting. Please try again in a moment.",
                "Squrl",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = _url,
                UseShellExecute = true
            });
        }
        catch (Exception e)
        {
            MessageBox.Show(
                e.Message,
                "Unable to Open Squrl",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
    
    private void OpenSettings()
    {
        if (_isExiting)
        {
            return;
        }

        if (!_isReady)
        {
            MessageBox.Show(
                "Squrl is still starting. Please try again in a moment.",
                "Squrl",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = $"{_url.TrimEnd('/')}/settings",
                UseShellExecute = true
            });
        }
        catch (Exception e)
        {
            MessageBox.Show(
                e.Message,
                "Unable to Open Settings",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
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
        catch (InvalidOperationException)
        {
            // Process may have already exited.
        }
        catch (Exception e)
        {
            MessageBox.Show(
                e.ToString(),
                "Squrl Shutdown Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            ExitThread();
        }
    }

    private static async Task<bool> WaitForExitAsync(Process process, TimeSpan timeout)
    {
        using CancellationTokenSource cts = new(timeout);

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
    
    private void SqurlProcessExited(object? sender, EventArgs e)
    {
        if (_isExiting || _isDisposed)
        {
            return;
        }

        PostMessage(
            _window.Handle,
            WmSqurlProcessExited,
            IntPtr.Zero,
            IntPtr.Zero);
    }
    
    private void HandleServerStopped()
    {
        if (_isExiting)
        {
            return;
        }

        _isExiting = true;

        _ = _shutdownCts.CancelAsync();

        _notifyIcon.Visible = false;

        ExitThread();
    }
    
    protected override void ExitThreadCore()
    {
        if (_isDisposed)
        {
            base.ExitThreadCore();
            return;
        }

        _isDisposed = true;
        _isExiting = true;

        _squrlProcess.Exited -= SqurlProcessExited;
        
        _processJob.Dispose();

        _squrlProcess.Dispose();
        _notifyIcon.Dispose();
        _window.DestroyHandle();
        _shutdownCts.Dispose();

        base.ExitThreadCore();
    }
    
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool PostMessage(
        IntPtr hWnd,
        uint msg,
        IntPtr wParam,
        IntPtr lParam);
    
    private sealed class TrayWindow : NativeWindow
    {
        private readonly Action _onProcessExited;

        public TrayWindow(Action onProcessExited)
        {
            _onProcessExited = onProcessExited;

            CreateHandle(new CreateParams());
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmSqurlProcessExited)
            {
                _onProcessExited();
                return;
            }

            base.WndProc(ref m);
        }
    }
}