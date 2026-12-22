using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace POE2Radar.Overlay.Web;

public class DashboardForm : Form
{
    private readonly WebView2 _webView;
    private readonly string _url;
    private bool _allowClose;
    private bool _placed;   // วางทับหน้าต่างเกมแล้วหรือยัง (หลังจากนั้นเคารพตำแหน่งที่ผู้ใช้ลากไว้)

    public DashboardForm(int port = 7777)
    {
        _url = $"http://localhost:{port}/";

        Text = "POE2Radar — DevTools Dashboard";
        Size = new Size(1240, 800);
        MinimumSize = new Size(920, 620);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(17, 17, 19);
        TopMost = true;   // ลอยเหนือหน้าต่างเกม (เกมต้องเป็นโหมด Windowed / Borderless)

        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = Color.FromArgb(17, 17, 19)
        };

        Controls.Add(_webView);
        Load += OnFormLoad;
    }

    public void PrepareForExit() => _allowClose = true;

    /// <summary>แสดงหน้าต่างทับเกมแล้วรับโฟกัสคีย์บอร์ด (พิมพ์/คลิกตั้งค่าได้ทันทีโดยไม่ต้องสลับหน้าต่าง)
    /// ครั้งแรกจะวางกลางหน้าต่างเกม หลังจากนั้นจำตำแหน่งที่ผู้ใช้ลากไว้ ยกเว้นถ้าหลุดออกนอกเกมจะดึงกลับ</summary>
    public void ShowOverGame(IntPtr gameHwnd)
    {
        if (GameWindowDock.TryGetRect(gameHwnd, out var g))
        {
            var gameRect = Rectangle.FromLTRB(g.Left, g.Top, g.Right, g.Bottom);
            if (!_placed || !gameRect.IntersectsWith(Bounds))
            {
                var w = Math.Min(Width, (int)(gameRect.Width * 0.92));
                var h = Math.Min(Height, (int)(gameRect.Height * 0.92));
                StartPosition = FormStartPosition.Manual;
                Bounds = new Rectangle(gameRect.Left + (gameRect.Width - w) / 2, gameRect.Top + (gameRect.Height - h) / 2, w, h);
                _placed = true;
            }
        }
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        TopMost = true;
        Show();
        GameWindowDock.ForceForeground(Handle);
        Activate();
    }

    /// <summary>ซ่อนหน้าต่างแล้วคืนโฟกัสให้เกมทันที (Auto-Flask จะกลับมาทำงาน เพราะเกมเป็นหน้าต่างหลักอีกครั้ง)</summary>
    public void HideToGame(IntPtr gameHwnd)
    {
        Hide();
        GameWindowDock.ForceForeground(gameHwnd);
    }

    private async void OnFormLoad(object? sender, EventArgs e)
    {
        try
        {
            var userDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "POE2Radar", "WebView2");

            var env = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
            await _webView.EnsureCoreWebView2Async(env);

            _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            _webView.CoreWebView2.Settings.IsStatusBarEnabled = false;
            _webView.Source = new Uri(_url);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"ไม่สามารถโหลดหน้าแดชบอร์ดได้: {ex.Message}", "POE2Radar",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_allowClose && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        base.OnFormClosing(e);
    }
}