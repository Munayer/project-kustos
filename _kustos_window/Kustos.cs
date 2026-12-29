// Kustos.exe -- a window of Kustos's own, around the page _kustos.py serves.
//
// This file is the whole program. Change it, then in Kustos choose Base ›
// Kustos.exe… (or run  python _kustos.py exe): it is built again in a second,
// by the C# compiler every Windows has (hence C# 5). Kustos itself stays in
// _kustos.py, as text: a change there needs no build, only that the window be
// closed and opened again. It is beside the .exe, unless a _kustos_program.txt
// here says in which folder, as for _kustos.cmd; the base is always this one's.
//
// It holds no data and writes none of Kustos's: it starts _kustos.py, shows
// its page with the engine Windows brings (WebView2), and lets it go when it
// closes. Only this computer's own page is shown; any other address opens in
// the browser. Where the window stood is kept in %LOCALAPPDATA%\Kustos.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly: AssemblyTitle("Kustos")]
[assembly: AssemblyProduct("Kustos")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8")]

static class Program
{
    public static readonly string Here = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
    public static readonly string Prog = FindProgram();
    public static readonly string Parts = Path.Combine(Prog, "_kustos_window");
    public static readonly string Mine = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Kustos");

    static string FindProgram()
    {
        try
        {
            foreach (string line in File.ReadAllLines(Path.Combine(Here, "_kustos_program.txt")))
                return Path.GetFullPath(Path.Combine(Here, line.Trim())).TrimEnd('\\', '/');
        }
        catch (IOException) { }                         // no such file: the program is here
        catch (UnauthorizedAccessException) { }
        catch (ArgumentException) { }                   // a line that is no path
        return Here;
    }

    [STAThread]
    static void Main()
    {
        // Microsoft's two libraries stay with this file, out of the way of the rest
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs e)
        {
            string name = new AssemblyName(e.Name).Name, file = Path.Combine(Parts, name + ".dll");
            return name.StartsWith("Microsoft.Web.WebView2.") && File.Exists(file) ? Assembly.LoadFrom(file) : null;
        };
        Open();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]          // read only once the libraries can be found
    static void Open()
    {
        bool first;
        string key = "Kustos-" + Win.Hash(Here.ToLowerInvariant());
        uint show = Win.RegisterWindowMessage(key);
        using (new Mutex(true, "Local\\" + key, out first))
        {
            if (!first)                                 // one window for each Kustos: the open one comes forward
            {
                Win.AllowSetForegroundWindow(-1);
                Win.PostMessage((IntPtr)0xffff, show, IntPtr.Zero, IntPtr.Zero);
                return;
            }
            Win.SetCurrentProcessExplicitAppUserModelID("Kustos.Window");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new KustosWindow(show));
        }
    }
}

// _kustos.py web, for as long as the window is open. The line it prints says
// where its page is; its input is the leash: when it closes, with the window
// or because the window died, the server stops by itself (web --window).
class Server
{
    public event Action<string> Ready;                  // the page's address
    public event Action<string> Gone;                   // it ended without one, or while in use: what it said
    readonly StringBuilder said = new StringBuilder();
    Process python;
    bool ready;

    public static string FindPython()
    {
        string own = Environment.GetEnvironmentVariable("KUSTOS_PYTHON");
        if (!string.IsNullOrEmpty(own) && File.Exists(own)) return own;
        var places = new List<string> { Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData), "Python", "pythoncore-3.14-64") };   // as _kustos.cmd
        places.AddRange((Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator));
        foreach (string name in new[] { "pythonw.exe", "pyw.exe" })
            foreach (string place in places)
            {
                try
                {
                    var file = new FileInfo(Path.Combine(place.Trim().Trim('"'), name));
                    if (file.Exists && file.Length > 0) return file.FullName;      // an empty one is the Store's stand-in
                }
                catch (ArgumentException) { }           // a PATH entry that is no path
            }
        return null;
    }

    public void Start()
    {
        string exe = FindPython();
        if (exe == null)
        {
            Gone("Python was not found. Install Python 3.10 or newer from python.org.");
            return;
        }
        ready = false;
        lock (said) said.Clear();
        var p = new Process
        {
            EnableRaisingEvents = true,
            StartInfo = new ProcessStartInfo(exe, "\"" + Path.Combine(Program.Prog, "_kustos.py") + "\"" +
                (Program.Prog == Program.Here ? "" : " --base \"" + Program.Here + "\"") + " web --no-open --window")
            {
                WorkingDirectory = Program.Here, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
            }
        };
        p.StartInfo.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
        p.OutputDataReceived += Heard;
        p.ErrorDataReceived += Heard;
        p.Exited += delegate
        {
            p.WaitForExit();                            // its last lines
            if (p == python && !(ready && p.ExitCode == 0)) Gone(Said());     // 0 once ready: a Kustos already served the page
        };
        python = p;
        p.Start();
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
    }

    void Heard(object sender, DataReceivedEventArgs e)
    {
        if (e.Data == null || sender != python) return;
        lock (said) { said.AppendLine(e.Data); if (said.Length > 4000) said.Remove(0, said.Length - 4000); }
        Match m = Regex.Match(e.Data, @"http://127\.0\.0\.1:\d{2,5}/");
        if (m.Success && !ready) { ready = true; Ready(m.Value); }
    }

    public string Said() { lock (said) return said.ToString().Trim(); }

    public void Release()
    {
        Process p = python;
        python = null;
        if (p == null) return;
        try { p.StandardInput.Close(); }
        catch (InvalidOperationException) { }           // it had not started
        catch (IOException) { }                         // it is gone already
    }

    public static bool Answers(string page)
    {
        try
        {
            using (var c = new TcpClient())
                return c.ConnectAsync("127.0.0.1", new Uri(page).Port).Wait(700);
        }
        catch (AggregateException) { return false; }
    }
}

class KustosWindow : Form
{
    readonly WebView2 view = new WebView2 { Dock = DockStyle.Fill, Visible = false };
    readonly Label note = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Text = "Kustos" };
    readonly string placeFile = Path.Combine(Program.Mine, "window.txt");
    readonly Server server = new Server();
    readonly uint show;
    string home = "";                                   // http://127.0.0.1:8585/
    int again;                                          // times the server was started anew since it last answered
    bool closing, asking;

    public KustosWindow(uint showMessage)
    {
        show = showMessage;
        Text = "Kustos";
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (ArgumentException) { }
        BackColor = Color.FromArgb(0xf8, 0xf6, 0xf0);
        note.Font = new Font("Times New Roman", 20f);
        note.ForeColor = Color.FromArgb(0x1b, 0x1a, 0x17);
        MinimumSize = new Size(420, 420);
        Controls.Add(view);
        Controls.Add(note);
        TakePlace();
        server.Ready += delegate(string page) { Later(delegate { Show(page); }); };
        server.Gone += delegate(string why) { Later(delegate { Lost(why); }); };
    }

    void Later(MethodInvoker what)                      // the server speaks from another thread
    {
        try { if (IsHandleCreated && !IsDisposed) BeginInvoke(what); }
        catch (InvalidOperationException) { }           // the window went meanwhile
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try
        {
            CoreWebView2Environment.SetLoaderDllFolderPath(Program.Parts);
            CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Program.Mine, "WebView2"), null);
            await view.EnsureCoreWebView2Async(env);
            Rules(view.CoreWebView2);
        }
        catch (Exception ex)                            // no engine: Kustos still opens, in the browser
        {
            Tell("This window needs WebView2, which comes with Windows 11.\n\n" + ex.Message + "\n\nKustos opens in your browser instead.");
        }
        server.Start();
    }

    // What the page may do: be Kustos's page, and nothing else
    void Rules(CoreWebView2 core)
    {
        core.Settings.AreHostObjectsAllowed = false;
        core.Settings.IsWebMessageEnabled = false;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.IsPasswordAutosaveEnabled = false;
        core.Settings.IsGeneralAutofillEnabled = false;
        core.Settings.UserAgent += " KustosWindow";     // the server tells this window from a browser's page
        core.NavigationStarting += delegate(object s, CoreWebView2NavigationStartingEventArgs e)
        {
            if (IsHome(e.Uri) || e.Uri == "about:blank") return;
            e.Cancel = true;
            Outside(e.Uri);
        };
        core.NewWindowRequested += delegate(object s, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;
            Outside(e.Uri);
        };
        core.PermissionRequested += delegate(object s, CoreWebView2PermissionRequestedEventArgs e)
        {
            e.State = CoreWebView2PermissionState.Deny;
        };
        core.ProcessFailed += delegate { Later(delegate { try { view.Reload(); } catch (InvalidOperationException) { } }); };
        core.DocumentTitleChanged += delegate { Text = string.IsNullOrEmpty(core.DocumentTitle) ? "Kustos" : core.DocumentTitle; };
        core.NavigationCompleted += async delegate(object s, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (!e.IsSuccess) return;
            again = 0;
            view.Visible = true;
            note.Visible = false;
            view.Focus();
            // the title bar in the palette of the page
            string got = await core.ExecuteScriptAsync(
                "(s => s.backgroundColor + ' ' + s.color)(getComputedStyle(document.body))");
            MatchCollection n = Regex.Matches(got, @"\d+(?=[,)])");
            if (n.Count >= 6) Win.Bar(Handle, Shade(n, 0), Shade(n, 3));
        };
    }

    static Color Shade(MatchCollection n, int at)
    {
        return Color.FromArgb(int.Parse(n[at].Value), int.Parse(n[at + 1].Value), int.Parse(n[at + 2].Value));
    }

    bool IsHome(string uri)
    {
        return home != "" && uri.StartsWith(home, StringComparison.OrdinalIgnoreCase);
    }

    static void Outside(string uri)                     // the browser, the mail or the phone; never a program or a file
    {
        Uri u;
        if (!Uri.TryCreate(uri, UriKind.Absolute, out u)) return;
        if (Array.IndexOf(new[] { "http", "https", "mailto", "tel", "sms" }, u.Scheme) < 0) return;
        try { Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true }); }
        catch (System.ComponentModel.Win32Exception) { }    // nothing here opens it
    }

    void Show(string page)
    {
        home = page;
        if (view.CoreWebView2 != null) view.CoreWebView2.Navigate(page);
        else Outside(page);                             // in the browser: this window, left open, keeps it served
    }

    void Tell(string text)
    {
        note.Font = new Font("Times New Roman", 13f);
        note.Text = text;
        note.Visible = true;
        note.BringToFront();
    }

    // The server ended by itself. Once or twice it is started again; what is being written stays on the page
    async void Lost(string why)
    {
        if (closing) return;
        if (home != "" && ++again <= 2)
        {
            if (await Asks("!(typeof S !== 'undefined' && S.dirty)")) server.Start();
            return;
        }
        view.Visible = false;
        Tell("Kustos did not start.\n\n" + why);
    }

    protected override void OnActivated(EventArgs e)    // back after the computer slept, say
    {
        base.OnActivated(e);
        if (home == "" || closing || view.CoreWebView2 == null) return;
        string page = home;
        Task.Run(delegate { if (!Server.Answers(page)) Later(delegate { Lost(""); }); });
    }

    async Task<bool> Asks(string script)
    {
        try { return await view.CoreWebView2.ExecuteScriptAsync(script) == "true"; }
        catch (InvalidOperationException) { return true; }
        catch (COMException) { return true; }           // the page is gone: nothing to lose
    }

    // Closing asks the page first: something being written is not lost without a word
    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!closing && !asking && e.CloseReason == CloseReason.UserClosing && view.Visible && view.CoreWebView2 != null)
        {
            e.Cancel = asking = true;                   // a second click closes at once, should the page not answer
            bool yes = await Asks("!(typeof S !== 'undefined' && S.dirty) || confirm(T('Discard the changes made here?'))");
            asking = false;
            if (yes) { closing = true; Later(Close); }  // later: never from inside this same closing
            return;
        }
        closing = true;
        KeepPlace();
        server.Release();
    }

    void TakePlace()
    {
        StartPosition = FormStartPosition.WindowsDefaultLocation;
        Rectangle desk = Screen.PrimaryScreen.WorkingArea;
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))     // 1280 by 820, as large as Windows shows things here
            ClientSize = new Size(Math.Min((int)(1280 * g.DpiX / 96), desk.Width * 9 / 10), Math.Min((int)(820 * g.DpiY / 96), desk.Height * 9 / 10));
        try
        {
            string[] w = File.ReadAllText(placeFile).Split(' ');
            var r = new Rectangle(int.Parse(w[0]), int.Parse(w[1]), int.Parse(w[2]), int.Parse(w[3]));
            foreach (Screen s in Screen.AllScreens)
            {
                Rectangle seen = Rectangle.Intersect(s.WorkingArea, r);
                if (seen.Width < 120 || seen.Height < 120) continue;
                StartPosition = FormStartPosition.Manual;
                Bounds = r;
                if (w.Length > 4 && w[4] == "max") WindowState = FormWindowState.Maximized;
                break;
            }
        }
        catch (Exception) { }                           // the first time, or a file that does not read
    }

    void KeepPlace()
    {
        Rectangle r = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        try
        {
            Directory.CreateDirectory(Program.Mine);
            File.WriteAllText(placeFile, string.Join(" ", r.X, r.Y, r.Width, r.Height, WindowState == FormWindowState.Maximized ? "max" : "normal"));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    protected override void WndProc(ref Message m)
    {
        if (show != 0 && m.Msg == (int)show)            // Kustos.exe opened again: this window comes forward
        {
            if (WindowState == FormWindowState.Minimized) Win.ShowWindow(Handle, 9);
            Activate();
            return;
        }
        if (m.Msg == 0x02E0)                            // WM_DPICHANGED: the size Windows suggests for the other screen
        {
            var r = (Win.Rect)Marshal.PtrToStructure(m.LParam, typeof(Win.Rect));
            Bounds = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        }
        base.WndProc(ref m);
    }
}

static class Win
{
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessage(string name);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr window, uint message, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int process);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr window, int how);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int SetCurrentProcessExplicitAppUserModelID(string id);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window, int what, ref int value, int size);

    public static void Bar(IntPtr window, Color back, Color ink)
    {
        int dark = back.GetBrightness() < 0.5 ? 1 : 0, b = ColorTranslator.ToWin32(back), i = ColorTranslator.ToWin32(ink);
        try
        {
            DwmSetWindowAttribute(window, 20, ref dark, 4); // its buttons light on dark, or dark on light
            DwmSetWindowAttribute(window, 35, ref b, 4);    // Windows 11: the bar and its words
            DwmSetWindowAttribute(window, 36, ref i, 4);
        }
        catch (DllNotFoundException) { }
    }

    public static string Hash(string text)              // a short name for this folder
    {
        uint h = 2166136261;
        foreach (char c in text) h = unchecked((h ^ c) * 16777619);
        return h.ToString("x8");
    }
}
