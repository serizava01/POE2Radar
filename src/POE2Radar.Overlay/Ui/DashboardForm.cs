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

    public DashboardForm(int port = 7777)
    {
        _url = $"http://localhost:{port}/";

        Text = "POE2Radar — DevTools Dashboard";
        Size = new Size(1240, 800);
        MinimumSize = new Size(920, 620);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(17, 17, 19);

        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = Color.FromArgb(17, 17, 19)
        };

        Controls.Add(_webView);
        Load += OnFormLoad;
    }

    public void PrepareForExit() => _allowClose = true;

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