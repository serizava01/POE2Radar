using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using POE2Radar.Core;
using POE2Radar.Overlay.Web;

namespace POE2Radar.Overlay;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        var pidIndex = Array.IndexOf(args, "--pid");
        if (pidIndex >= 0 && (pidIndex + 1 == args.Length || !int.TryParse(args[pidIndex + 1], out _)))
        {
            MessageBox.Show("--pid requires a numeric game process ID.",
                "POE2Radar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }

        using var process = pidIndex < 0
            ? ProcessHandle.AttachToPoE()
            : ProcessHandle.AttachToProcess(int.Parse(args[pidIndex + 1]));

        // Game not open: exit right away without a dialog (nothing to attach to).
        if (process is null) return 1;

        var reader = new MemoryReader(process);

        var slot = Bootstrap.ResolveGameStateSlot(process, reader);
        if (slot == 0)
        {
            MessageBox.Show("No GameState candidate resolved to an in-game chain.\nMake sure you're loaded into a zone (not at login / character select).",
                "POE2Radar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return 2;
        }

        using var app = new RadarApp(process, reader, slot, inputEnabled: !args.Contains("--no-input"));

        var radarTask = Task.Run(() =>
        {
            try
            {
                app.Run();
            }
            finally
            {
                app.RequestShutdown();
            }
        });

        using var dashboardForm = new DashboardForm(app.Settings.ApiPort);
        app.AttachControlForm(dashboardForm);

        // Close the whole program by itself when the game process goes away.
        Process? gameProcess = null;
        try
        {
            gameProcess = Process.GetProcessById(process.ProcessId);
            gameProcess.EnableRaisingEvents = true;
            gameProcess.Exited += (_, _) =>
            {
                try
                {
                    if (dashboardForm.IsHandleCreated && !dashboardForm.IsDisposed)
                        dashboardForm.BeginInvoke(new Action(() => { dashboardForm.PrepareForExit(); dashboardForm.Close(); }));
                    else
                        Environment.Exit(0);
                }
                catch { Environment.Exit(0); }
            };
            if (gameProcess.HasExited) return 0;   // closed between attach and now
        }
        catch (ArgumentException) { return 0; }    // the process is already gone
        catch (InvalidOperationException) { return 0; }

        try { Application.Run(dashboardForm); }
        finally { gameProcess?.Dispose(); }

        app.RequestShutdown();
        radarTask.Wait(TimeSpan.FromSeconds(3));

        return 0;
    }
}