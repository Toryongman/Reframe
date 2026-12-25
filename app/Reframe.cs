// Reframe.html을 자체 창에 띄우는 윈도우 껍데기. 화면과 분석은 전부 Reframe.html에 있다.
using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

[assembly: AssemblyTitle("Reframe")]
[assembly: AssemblyProduct("Reframe")]
[assembly: AssemblyVersion("1.0.0.0")]

static class Program
{
    static Stream Resource(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }

    public static byte[] Bytes(string name)
    {
        using (var s = Resource(name)) using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
    }

    [STAThread]
    static void Main()
    {
        // 라이브러리를 exe 안에 넣어 파일 하나로 배포한다
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
            e.Name.StartsWith("Microsoft.Web.WebView2.Core,") ? Assembly.Load(Bytes("core.dll")) : null;
        Application.EnableVisualStyles();
        Open();
    }

    // Main과 나눠 둬야 위 등록이 끝난 뒤에 라이브러리를 찾는다
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void Open() { Application.Run(new Window()); }
}

class Window : Form
{
    const string Home = "https://reframe.local/";
    CoreWebView2Controller view;

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    public Window()
    {
        Text = "Reframe";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor = Color.FromArgb(0x26, 0x26, 0x26);
        AutoScaleMode = AutoScaleMode.None;
        float dpi; using (var g = CreateGraphics()) dpi = g.DpiX / 96;
        var area = Screen.PrimaryScreen.WorkingArea;
        MinimumSize = new Size((int)(420 * dpi), (int)(560 * dpi));
        Size = new Size(Math.Min((int)(1400 * dpi), area.Width), Math.Min((int)(900 * dpi), area.Height));
        StartPosition = FormStartPosition.CenterScreen;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int dark = 1; // 제목 줄도 어둡게: 밝거나 색이 있으면 이미지 색 판단을 방해한다
        DwmSetWindowAttribute(Handle, 20, ref dark, 4);
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        try
        {
            string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Reframe");
            Directory.CreateDirectory(data);
            string loader = Path.Combine(data, "WebView2Loader.dll");
            try { File.WriteAllBytes(loader, Program.Bytes("loader.dll")); }
            catch (IOException) { if (!File.Exists(loader)) throw; } // 이미 켜진 Reframe이 쓰는 중이면 그 파일을 함께 쓴다
            CoreWebView2Environment.SetLoaderDllFolderPath(data);

            var env = await CoreWebView2Environment.CreateAsync(null, data);
            view = await env.CreateCoreWebView2ControllerAsync(Handle);
            view.DefaultBackgroundColor = BackColor;
            var web = view.CoreWebView2;

            // 새로고침·인쇄 같은 브라우저 기능을 끈다. F5를 잘못 눌러 작업이 날아가는 일도 막는다
            web.Settings.AreBrowserAcceleratorKeysEnabled = false;
            web.Settings.AreDefaultContextMenusEnabled = false;
            web.Settings.AreDevToolsEnabled = false;
            web.Settings.IsStatusBarEnabled = false;
            web.Settings.IsZoomControlEnabled = false;

            web.AddWebResourceRequestedFilter(Home + "*", CoreWebView2WebResourceContext.All);
            web.WebResourceRequested += (s, a) =>
            {
                bool page = a.Request.Uri == Home;
                a.Response = env.CreateWebResourceResponse(page ? new MemoryStream(Program.Bytes("page.html")) : null,
                    page ? 200 : 404, page ? "OK" : "Not Found", "Content-Type: text/html; charset=utf-8");
            };
            web.NavigationStarting += (s, a) => { if (a.Uri != Home) a.Cancel = true; };
            web.NewWindowRequested += (s, a) => { a.Handled = true; };
            web.Profile.DefaultDownloadFolderPath = Path.GetTempPath(); // 저장 위치를 고르는 동안 생기는 임시 파일이 다운로드 폴더에 보이지 않게
            web.DownloadStarting += Save;
            web.ProcessFailed += (s, a) =>
            {
                if (a.ProcessFailedKind != CoreWebView2ProcessFailedKind.BrowserProcessExited &&
                    a.ProcessFailedKind != CoreWebView2ProcessFailedKind.RenderProcessExited) return;
                Fail("화면이 예기치 않게 멈췄습니다. Reframe을 다시 실행해 주세요.");
            };
            Fit();
            web.Navigate(Home);
            view.MoveFocus(CoreWebView2MoveFocusReason.Programmatic);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            Fail("Microsoft Edge WebView2 런타임이 필요합니다. Microsoft 홈페이지에서 설치한 뒤 다시 실행해 주세요.");
        }
        catch (Exception error) { Fail("Reframe을 시작하지 못했습니다.\n\n" + error.Message); }
    }

    void Fail(string message)
    {
        if (IsDisposed) return;
        MessageBox.Show(this, message, "Reframe", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Close();
    }

    // 다운로드 폴더로 바로 보내지 않고 저장할 위치를 묻는다
    void Save(object sender, CoreWebView2DownloadStartingEventArgs a)
    {
        a.Handled = true; // 브라우저의 다운로드 알림을 숨긴다
        var wait = a.GetDeferral();
        BeginInvoke((Action)(() =>
        {
            using (wait) using (var dialog = new SaveFileDialog())
            {
                dialog.FileName = Path.GetFileName(a.ResultFilePath);
                dialog.Filter = "PNG 이미지|*.png";
                dialog.DefaultExt = "png";
                if (dialog.ShowDialog(this) != DialogResult.OK) { a.Cancel = true; return; }
                string path = dialog.FileName;
                a.ResultFilePath = path;
                a.DownloadOperation.StateChanged += (s, x) =>
                {
                    if (a.DownloadOperation.State == CoreWebView2DownloadState.Interrupted)
                        MessageBox.Show(this, "저장하지 못했습니다. 다른 위치를 골라 다시 저장해 주세요.\n\n" + path, "Reframe", MessageBoxButtons.OK, MessageBoxIcon.Error);
                };
            }
        }));
    }

    void Fit() { if (view != null && WindowState != FormWindowState.Minimized) view.Bounds = ClientRectangle; }
    protected override void OnResize(EventArgs e) { base.OnResize(e); Fit(); }
    protected override void OnMove(EventArgs e) { base.OnMove(e); if (view != null) view.NotifyParentWindowPositionChanged(); }
    // 창 전환이 끝난 뒤에 넘긴다. 바로 넘기면 다른 창에 있는 동안 뜬 저장 창을 닫은 뒤 Ctrl+V가 먹지 않는다
    protected override void OnActivated(EventArgs e) { base.OnActivated(e); if (view != null) BeginInvoke((Action)(() => view.MoveFocus(CoreWebView2MoveFocusReason.Programmatic))); }
    protected override void OnFormClosed(FormClosedEventArgs e) { if (view != null) view.Close(); base.OnFormClosed(e); }
}
