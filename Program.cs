using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace PomodoroWidget;

static class Program
{
    private const string MutexName = "Local\\PomodoroWidget_SingleInstance_Mutex";

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc enumProc, IntPtr lParam);
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    private const int SW_RESTORE = 9;

    private static IntPtr FindProcessWindow(int pid)
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows((hWnd, lParam) =>
        {
            GetWindowThreadProcessId(hWnd, out uint processId);
            if (processId == pid && IsWindowVisible(hWnd))
            {
                found = hWnd;
                return false;
            }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    [STAThread]
    static void Main()
    {
        try
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

            using var mutex = new System.Threading.Mutex(true, MutexName, out bool isNewInstance);
            if (!isNewInstance)
            {
                var current = Process.GetCurrentProcess();
                var existing = Process.GetProcessesByName(current.ProcessName)
                    .FirstOrDefault(p => p.Id != current.Id);

                if (existing != null)
                {
                    var hWnd = existing.MainWindowHandle != IntPtr.Zero
                        ? existing.MainWindowHandle
                        : FindProcessWindow(existing.Id);

                    if (hWnd != IntPtr.Zero)
                    {
                        ShowWindow(hWnd, SW_RESTORE);
                        SetForegroundWindow(hWnd);
                    }
                    return;
                }
            }

            ApplicationConfiguration.Initialize();
            Application.Run(new WidgetForm());
        }
        catch (Exception ex)
        {
            var logFile = Path.Combine(AppContext.BaseDirectory, "startup.log");
            File.AppendAllText(logFile, $"[{DateTime.Now}] FATAL: {ex}\r\n");
            MessageBox.Show($"Erro ao iniciar o Pomodoro Widget:\n{ex.Message}", "Pomodoro Widget", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}

public class WidgetForm : Form
{
    private readonly WebView2 _web = new();
    private uint _webViewBrowserPid;

    // Mensagens de "arrastar janela" e "redimensionar bordas" (Win32)
    private const int WM_NCLBUTTONDOWN = 0xA1;
    private const int HTCAPTION = 0x2;
    private const int HTLEFT = 10;
    private const int HTRIGHT = 11;
    private const int HTTOP = 12;
    private const int HTTOPLEFT = 13;
    private const int HTTOPRIGHT = 14;
    private const int HTBOTTOM = 15;
    private const int HTBOTTOMLEFT = 16;
    private const int HTBOTTOMRIGHT = 17;
    private const int WM_NCHITTEST = 0x84;
    private const int RESIZE_BORDER = 6;

    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", SetLastError = true)] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
    [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr hWnd, uint gaFlags);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private const uint GA_ROOTOWNER = 3;

    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_ROUND = 2;
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

    public WidgetForm()
    {
        // --- Janela estilo widget sem barra e sem bordas brancas ---
        FormBorderStyle = FormBorderStyle.None;
        Text = "Pomodoro Widget";
        ClientSize = new System.Drawing.Size(310, 310);
        MinimumSize = new System.Drawing.Size(220, 220);
        ShowInTaskbar = true;
        TopMost = true;              // sempre no topo
        StartPosition = FormStartPosition.Manual;
        BackColor = System.Drawing.Color.FromArgb(30, 30, 46);

        try
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, "icon.ico");
            if (File.Exists(iconPath))
            {
                Icon = new System.Drawing.Icon(iconPath);
            }
            else
            {
                Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
        }
        catch { }

        var wa = Screen.PrimaryScreen!.WorkingArea;
        Location = new System.Drawing.Point(wa.Right - Width - 20, wa.Top + 40);

        _web.Dock = DockStyle.Fill;
        _web.DefaultBackgroundColor = System.Drawing.Color.FromArgb(30, 30, 46);
        Controls.Add(_web);

        Load += async (_, _) =>
        {
            int preference = DWMWCP_ROUND;
            DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
            int darkMode = 1;
            DwmSetWindowAttribute(Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));

            await InitWebAsync();
        };

        FormClosed += (_, _) =>
        {
            try { _web.Dispose(); } catch { }
        };

        // Minimiza automaticamente ao clicar fora do widget
        Deactivate += (_, _) =>
        {
            BeginInvoke(() =>
            {
                if (IsDisposed || WindowState == FormWindowState.Minimized) return;

                var fg = GetForegroundWindow();
                if (fg != IntPtr.Zero)
                {
                    if (fg == Handle || GetAncestor(fg, GA_ROOTOWNER) == Handle)
                        return;

                    GetWindowThreadProcessId(fg, out uint fgPid);
                    if (fgPid == (uint)Environment.ProcessId ||
                        (_webViewBrowserPid != 0 && fgPid == _webViewBrowserPid))
                        return;
                }

                WindowState = FormWindowState.Minimized;
            });
        };
    }

    protected override CreateParams CreateParams
    {
        get
        {
            const int CS_DROPSHADOW = 0x00020000;
            var cp = base.CreateParams;
            cp.ClassStyle |= CS_DROPSHADOW;
            return cp;
        }
    }

    private async Task InitWebAsync()
    {
        var udf = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PomodoroWidget");

        CoreWebView2Environment? env = null;

        for (int attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                env = await CoreWebView2Environment.CreateAsync(null, udf);
                break;
            }
            catch (COMException ex) when (ex.HResult == unchecked((int)0x800700AA))
            {
                // Se 0x800700AA ocorrer (recurso ocupado por encerramento abrupto anterior)
                CleanOrphanedWebViewProcesses();
                await Task.Delay(500);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Erro ao inicializar WebView2:\n{ex.Message}",
                    "Pomodoro Widget",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                Close();
                return;
            }
        }

        if (env == null)
        {
            try
            {
                env = await CoreWebView2Environment.CreateAsync(null, udf);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Não foi possível carregar o ambiente do aplicativo:\n{ex.Message}",
                    "Pomodoro Widget",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                Close();
                return;
            }
        }

        await _web.EnsureCoreWebView2Async(env);

        var core = _web.CoreWebView2;
        _webViewBrowserPid = core.BrowserProcessId;

        _web.DefaultBackgroundColor = System.Drawing.Color.FromArgb(30, 30, 46);

        var webDir = Path.Combine(AppContext.BaseDirectory, "web");
        core.SetVirtualHostNameToFolderMapping("app", webDir,
            CoreWebView2HostResourceAccessKind.Allow);

        core.WebMessageReceived += OnWebMessage;
        core.Settings.AreDefaultContextMenusEnabled = false;
        core.Settings.AreDevToolsEnabled = false;

        core.Navigate("https://app/index.html");
    }

    private static void CleanOrphanedWebViewProcesses()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -Command \"Get-CimInstance Win32_Process | Where-Object { $_.Name -eq 'msedgewebview2.exe' -and $_.CommandLine -like '*PomodoroWidget*' } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }\"",
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            using var proc = Process.Start(psi);
            proc?.WaitForExit(2000);
        }
        catch { }
    }

    private void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        string msg;
        try { msg = e.TryGetWebMessageAsString(); }
        catch { msg = e.WebMessageAsJson.Trim('"'); }

        switch (msg)
        {
            case "minimize":
                WindowState = FormWindowState.Minimized;
                break;
            case "close":
                try { _web.Dispose(); } catch { }
                Application.Exit();
                break;
            case "toggleTop:on":
                TopMost = true;
                break;
            case "toggleTop:off":
                TopMost = false;
                break;
            case "drag":
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
                break;
            case "resize:left":
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTLEFT, 0);
                break;
            case "resize:right":
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTRIGHT, 0);
                break;
            case "resize:top":
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTTOP, 0);
                break;
            case "resize:bottom":
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTBOTTOM, 0);
                break;
            case "resize:top-left":
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTTOPLEFT, 0);
                break;
            case "resize:top-right":
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTTOPRIGHT, 0);
                break;
            case "resize:bottom-left":
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTBOTTOMLEFT, 0);
                break;
            case "resize:bottom-right":
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTBOTTOMRIGHT, 0);
                break;
        }
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);

        if (m.Msg == WM_NCHITTEST && (int)m.Result == 1) // 1 == HTCLIENT
        {
            var pt = PointToClient(Cursor.Position);
            bool left = pt.X <= RESIZE_BORDER;
            bool right = pt.X >= ClientSize.Width - RESIZE_BORDER;
            bool top = pt.Y <= RESIZE_BORDER;
            bool bottom = pt.Y >= ClientSize.Height - RESIZE_BORDER;

            if (top && left) m.Result = (IntPtr)HTTOPLEFT;
            else if (top && right) m.Result = (IntPtr)HTTOPRIGHT;
            else if (bottom && left) m.Result = (IntPtr)HTBOTTOMLEFT;
            else if (bottom && right) m.Result = (IntPtr)HTBOTTOMRIGHT;
            else if (left) m.Result = (IntPtr)HTLEFT;
            else if (right) m.Result = (IntPtr)HTRIGHT;
            else if (top) m.Result = (IntPtr)HTTOP;
            else if (bottom) m.Result = (IntPtr)HTBOTTOM;
        }
    }
}
