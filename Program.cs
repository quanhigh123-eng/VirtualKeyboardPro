using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace VirtualKeyboardPro;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new KeyboardForm());
    }
}

internal sealed class KeyboardForm : Form
{
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool BringWindowToTop(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hWnd);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int valueSize);
    [DllImport("dwmapi.dll")] private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS margins);
    [StructLayout(LayoutKind.Sequential)] private struct MARGINS { public int Left, Right, Top, Bottom; }
    [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [StructLayout(LayoutKind.Sequential)] private struct INPUT { public uint type; public InputUnion U; }
    [StructLayout(LayoutKind.Explicit)] private struct InputUnion { [FieldOffset(0)] public KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)] private struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public UIntPtr dwExtraInfo; }
    private const uint INPUT_KEYBOARD = 1, KEYEVENTF_UNICODE = 0x0004, KEYEVENTF_KEYUP = 0x0002;

    private readonly NotifyIcon tray;
    private readonly System.Windows.Forms.Timer targetTimer;
    private readonly Font keyFont = new("Segoe UI", 10F);
    private IntPtr targetWindow;
    private bool upperCase;
    private readonly FlowLayoutPanel keys = new() { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = true, Padding = new Padding(5) };
    private readonly Label status = new() { AutoSize = true, Text = "🐾 Ready — choose a text field, then tap a key!", ForeColor = Color.FromArgb(126, 45, 83) };

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            int backdrop = 3;
            int rounded = 2;
            DwmSetWindowAttribute(Handle, 38, ref backdrop, sizeof(int));
            DwmSetWindowAttribute(Handle, 33, ref rounded, sizeof(int));
            var margins = new MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 };
            DwmExtendFrameIntoClientArea(Handle, ref margins);
        }
    }

    public KeyboardForm()
    {
        Text = "Virtual Keyboard Pro";
        Width = 410; Height = 590; MinimumSize = new Size(340, 420);
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = true; BackColor = Color.FromArgb(255, 237, 245);
        Font = new Font("Segoe UI", 9F);

        var header = new Panel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(10, 7, 8, 4), BackColor = Color.FromArgb(255, 205, 224) };
        header.Controls.Add(new Label { Text = "🐱 Virtual Keyboard Pro", AutoSize = true, Font = new Font("Segoe UI Semibold", 11F), ForeColor = Color.FromArgb(126, 45, 83) });
        header.Controls.Add(new Label { Text = "ฅ^•ﻌ•^ฅ   meow mode activated", AutoSize = true, Location = new Point(12, 31), Font = new Font("Segoe UI", 8F), ForeColor = Color.FromArgb(153, 76, 111) });
        var pin = new CheckBox { Text = "Always on top", Checked = true, AutoSize = true, Dock = DockStyle.Right, ForeColor = Color.FromArgb(126, 45, 83) };
        pin.CheckedChanged += (_, _) => TopMost = pin.Checked;
        header.Controls.Add(pin);

        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(6), WrapContents = false, BackColor = Color.FromArgb(255, 220, 234) };
        AddAction(footer, "⌫ Backspace", () => SendVirtualKey(0x08));
        AddAction(footer, "Space", () => SendText(" "));
        AddAction(footer, "Enter", () => SendVirtualKey(0x0D));
        AddAction(footer, upperCase ? "ABC" : "abc", () => { upperCase = !upperCase; RebuildKeys(); });

        var settings = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 38, Padding = new Padding(8, 3, 4, 2), WrapContents = false, BackColor = Color.FromArgb(255, 228, 239) };
        var startup = new CheckBox { Text = "Start with Windows", AutoSize = true, Checked = IsStartupEnabled() };
        startup.CheckedChanged += (_, _) => SetStartup(startup.Checked);
        settings.Controls.Add(startup);
        var hide = new Button { Text = "Minimize to tray", AutoSize = true, FlatStyle = FlatStyle.Flat, Margin = new Padding(18, 0, 0, 0) };
        hide.Click += (_, _) => Hide();
        settings.Controls.Add(hide);

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(5), BackColor = Color.FromArgb(255, 237, 245) };
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 23));
        body.Controls.Add(new Label { Text = "🎀 Vietnamese characters  •  Letters  •  Symbols  •  🐾", ForeColor = Color.FromArgb(153, 76, 111), AutoSize = true }, 0, 0);
        body.Controls.Add(keys, 0, 1);
        body.Controls.Add(status, 0, 2);

        Controls.Add(body); Controls.Add(settings); Controls.Add(footer); Controls.Add(header);

        var menu = new ContextMenuStrip();
        menu.Items.Add("Open keyboard", null, (_, _) => { Show(); WindowState = FormWindowState.Normal; Activate(); });
        menu.Items.Add("Exit", null, (_, _) => { tray.Visible = false; Application.Exit(); });
        tray = new NotifyIcon { Text = "Virtual Keyboard Pro", Icon = SystemIcons.Application, ContextMenuStrip = menu, Visible = true };
        tray.DoubleClick += (_, _) => { Show(); WindowState = FormWindowState.Normal; Activate(); };

        targetTimer = new System.Windows.Forms.Timer { Interval = 150 };
        targetTimer.Tick += (_, _) =>
        {
            var foreground = GetForegroundWindow();
            if (foreground == IntPtr.Zero || foreground == Handle || !IsWindow(foreground)) return;
            GetWindowThreadProcessId(foreground, out var pid);
            if (pid != (uint)Environment.ProcessId) targetWindow = foreground;
        };
        targetTimer.Start();
        Resize += (_, _) => { if (WindowState == FormWindowState.Minimized) Hide(); };
        FormClosing += (_, _) => { targetTimer.Stop(); tray.Visible = false; };
        RebuildKeys();
    }

    private void RebuildKeys()
    {
        keys.SuspendLayout();
        foreach (Control oldKey in keys.Controls) oldKey.Dispose();
        keys.Controls.Clear();
        var alphabet = upperCase ? "ABCDEFGHIJKLMNOPQRSTUVWXYZ" : "abcdefghijklmnopqrstuvwxyz";
        foreach (var c in alphabet) AddKey(c.ToString(), 39, 38);
        AddBreak();
        string[] groups = { "áàảãạ", "ắằẳẵặ", "ấầẩẫậ", "éèẻẽẹ", "ếềểễệ", "íìỉĩị", "óòỏõọ", "ốồổỗộ", "ớờởỡợ", "úùủũụ", "ứừửữự", "ýỳỷỹỵ" };
        foreach (var group in groups)
            foreach (var c in group) AddKey(upperCase ? char.ToUpperInvariant(c).ToString() : c.ToString(), 37, 35);
        AddBreak();
        foreach (var value in new[] { "ă", "â", "ê", "ô", "ơ", "ư", "đ", "Ă", "Â", "Ê", "Ô", "Ơ", "Ư", "Đ", ".", ",", "?", "!", "'", "\"" })
            AddKey(upperCase ? value.ToUpperInvariant() : value, 43, 36);
        keys.ResumeLayout();
    }

    private void AddBreak()
    {
        if (keys.Controls.Count > 0) keys.SetFlowBreak(keys.Controls[keys.Controls.Count - 1], true);
    }

    private void AddKey(string value, int width, int height)
    {
        var button = new Button { Text = value, Width = width, Height = height, Margin = new Padding(2), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(255, 250, 253), ForeColor = Color.FromArgb(126, 45, 83), Font = keyFont, TabStop = false };
        button.FlatAppearance.BorderColor = Color.FromArgb(244, 169, 199);
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 215, 231);
        button.FlatAppearance.MouseDownBackColor = Color.FromArgb(250, 187, 214);
        button.FlatAppearance.BorderSize = 1;
        button.Click += (_, _) => SendText(value);
        keys.Controls.Add(button);
    }

    private static void AddAction(FlowLayoutPanel panel, string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true, Height = 32, FlatStyle = FlatStyle.Flat, Margin = new Padding(3), BackColor = Color.FromArgb(255, 245, 250), ForeColor = Color.FromArgb(126, 45, 83) };
        button.FlatAppearance.BorderColor = Color.FromArgb(244, 169, 199);
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 215, 231);
        button.Click += (_, _) => action();
        panel.Controls.Add(button);
    }

    private bool FocusTargetWindow()
    {
        if (targetWindow == IntPtr.Zero || !IsWindow(targetWindow)) return false;
        var targetThread = GetWindowThreadProcessId(targetWindow, out _);
        var currentThread = GetCurrentThreadId();
        var attached = targetThread != 0 && targetThread != currentThread
            && AttachThreadInput(currentThread, targetThread, true);
        try
        {
            BringWindowToTop(targetWindow);
            SetForegroundWindow(targetWindow);
            return GetForegroundWindow() == targetWindow;
        }
        finally
        {
            if (attached) AttachThreadInput(currentThread, targetThread, false);
        }
    }

    private void SendText(string value)
    {
        if (targetWindow == IntPtr.Zero) { status.Text = "Click the target app first, then click a key here."; return; }
        if (!FocusTargetWindow()) { status.Text = "Could not focus the target app. Click its text field, then try again."; return; }
        var inputs = new INPUT[value.Length * 2];
        for (var i = 0; i < value.Length; i++)
        {
            var codeUnit = value[i];
            inputs[i * 2] = new INPUT { type = INPUT_KEYBOARD, U = new InputUnion { ki = new KEYBDINPUT { wScan = codeUnit, dwFlags = KEYEVENTF_UNICODE } } };
            inputs[i * 2 + 1] = new INPUT { type = INPUT_KEYBOARD, U = new InputUnion { ki = new KEYBDINPUT { wScan = codeUnit, dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP } } };
        }
        var sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        status.Text = sent == inputs.Length ? "Typed: " + value : "Windows accepted only part of the input.";
    }

    private void SendVirtualKey(ushort key)
    {
        if (targetWindow == IntPtr.Zero) return;
        if (!FocusTargetWindow()) { status.Text = "Could not focus the target app."; return; }
        var inputs = new[]
        {
            new INPUT { type = INPUT_KEYBOARD, U = new InputUnion { ki = new KEYBDINPUT { wVk = key } } },
            new INPUT { type = INPUT_KEYBOARD, U = new InputUnion { ki = new KEYBDINPUT { wVk = key, dwFlags = KEYEVENTF_KEYUP } } }
        };
        SendInput(2, inputs, Marshal.SizeOf<INPUT>());
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            targetTimer.Stop();
            targetTimer.Dispose();
            tray.Visible = false;
            tray.Dispose();
            keyFont.Dispose();
        }
        base.Dispose(disposing);
    }

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private static bool IsStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue("VirtualKeyboardPro") is string;
    }

    private static void SetStartup(bool enabled)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, true) ?? Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled) key.SetValue("VirtualKeyboardPro", "\"" + Application.ExecutablePath + "\"");
        else key.DeleteValue("VirtualKeyboardPro", false);
    }
}
