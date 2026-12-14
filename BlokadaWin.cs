// Blokada klawisza Windows w Minecrafcie.
// Gdy na wierzchu jest okno Minecrafta (Java, Bedrock, Lunar, CurseForge, Modrinth),
// klawisze Win (lewy i prawy) oraz Ctrl+Esc nie docieraja do Windows:
// nie otwiera sie Start, nie dzialaja skroty Win+D, Win+Tab, Win+G itd.
// Poza Minecraftem wszystko dziala normalnie.
// Ikona w zasobniku: dwuklik = wlacz/wylacz, prawy przycisk = menu.
// Win+L (blokada ekranu) i Ctrl+Alt+Del sa chronione przez system i zawsze dzialaja.

using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

static class Program
{
    const int WH_KEYBOARD_LL = 13;
    const int WM_KEYDOWN = 0x100, WM_SYSKEYDOWN = 0x104;
    const uint VK_LWIN = 0x5B, VK_RWIN = 0x5C, VK_ESCAPE = 0x1B;
    const int VK_CONTROL = 0x11;

    delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public IntPtr extra; }

    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr hMod, uint threadId);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder sb, int max);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);

    static readonly HookProc proc = Hook; // trzymamy referencje, zeby GC jej nie sprzatnal
    static IntPtr hook = IntPtr.Zero;
    static bool enabled = true;
    static bool lwinBlocked, rwinBlocked;
    static NotifyIcon tray;

    [STAThread]
    static void Main()
    {
        bool fresh;
        using (var mutex = new Mutex(true, "BlokadaWin-Minecraft", out fresh))
        {
            if (!fresh)
            {
                MessageBox.Show("Blokada klawisza Windows już działa (ikona przy zegarze).", "Blokada Win");
                return;
            }

            hook = SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(null), 0);
            if (hook == IntPtr.Zero)
            {
                MessageBox.Show("Nie udało się założyć blokady klawiatury.", "Blokada Win");
                return;
            }

            var menu = new ContextMenuStrip();
            var toggle = new ToolStripMenuItem("Blokada włączona") { Checked = true };
            toggle.Click += delegate { SetEnabled(!enabled, toggle); };
            menu.Items.Add(toggle);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Zamknij", null, delegate { Application.Exit(); });

            tray = new NotifyIcon();
            tray.Icon = SystemIcons.Shield;
            tray.ContextMenuStrip = menu;
            tray.Visible = true;
            tray.DoubleClick += delegate { SetEnabled(!enabled, toggle); };
            UpdateTooltip();

            Application.Run();

            tray.Visible = false;
            tray.Dispose();
            UnhookWindowsHookEx(hook);
        }
    }

    static void SetEnabled(bool on, ToolStripMenuItem toggle)
    {
        enabled = on;
        toggle.Checked = on;
        toggle.Text = on ? "Blokada włączona" : "Blokada wyłączona";
        UpdateTooltip();
        tray.ShowBalloonTip(1500, "Blokada Win", on ? "Włączona — klawisz Windows nie działa w Minecrafcie." : "Wyłączona — klawisz Windows działa wszędzie.", ToolTipIcon.Info);
    }

    static void UpdateTooltip()
    {
        tray.Text = enabled ? "Blokada Win: WŁĄCZONA (Minecraft)" : "Blokada Win: wyłączona";
    }

    static bool MinecraftActive()
    {
        IntPtr w = GetForegroundWindow();
        if (w == IntPtr.Zero) return false;

        var sb = new StringBuilder(256);
        GetWindowText(w, sb, sb.Capacity);
        string title = sb.ToString();

        if (title.IndexOf("Launcher", StringComparison.OrdinalIgnoreCase) >= 0) return false;
        if (title.StartsWith("Minecraft", StringComparison.OrdinalIgnoreCase)) return true;
        if (title.StartsWith("Lunar Client", StringComparison.OrdinalIgnoreCase)) return true;

        // Zapas: gra uruchomiona przez Javę albo Bedrock, nawet z dziwnym tytułem okna
        uint pid;
        GetWindowThreadProcessId(w, out pid);
        try
        {
            string name = Process.GetProcessById((int)pid).ProcessName.ToLowerInvariant();
            return name == "javaw" || name == "java" || name == "minecraft.windows";
        }
        catch { return false; }
    }

    static IntPtr Hook(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var k = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
            int msg = wParam.ToInt32();
            bool down = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN;

            if (k.vkCode == VK_LWIN || k.vkCode == VK_RWIN)
            {
                bool left = k.vkCode == VK_LWIN;
                if (down)
                {
                    if (enabled && MinecraftActive())
                    {
                        if (left) lwinBlocked = true; else rwinBlocked = true;
                        return (IntPtr)1;
                    }
                }
                else
                {
                    // puszczenie klawisza blokujemy tylko, jesli zablokowalismy wcisniecie,
                    // inaczej Windows myslalby, ze Win jest wciaz wcisniety
                    if (left && lwinBlocked) { lwinBlocked = false; return (IntPtr)1; }
                    if (!left && rwinBlocked) { rwinBlocked = false; return (IntPtr)1; }
                }
            }
            else if (k.vkCode == VK_ESCAPE && down && enabled
                     && (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0 && MinecraftActive())
            {
                return (IntPtr)1; // Ctrl+Esc tez otwiera Start
            }
        }
        return CallNextHookEx(hook, nCode, wParam, lParam);
    }
}
