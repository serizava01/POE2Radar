using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using POE2Radar.Overlay.Config;
using POE2Radar.Overlay.Web;
using Timer = System.Windows.Forms.Timer;
using System.ComponentModel;

namespace POE2Radar.Overlay.UI;

/// <summary>
/// Full WinForms Control Center housing Radar Display, Monster HP Bars, Terrain & Calibration,
/// Auto-Flask, Ground/Monolith/Exchange settings, and Display Rules in one window.
/// </summary>
public sealed class ControlCenterForm : Form
{
    private readonly RadarSettings _settings;
    private readonly DisplayRules _rules;
    private readonly Func<int> _getPid;
    private readonly Func<bool> _getInGame;
    private readonly Action _saveSettings;

    private readonly Label _lblStatus;
    private readonly Timer _statusTimer;

    // Display tab controls
    private CheckBox _chkShowMonsters = null!;
    private CheckBox _chkShowTerrain = null!;
    private CheckBox _chkShowPlayerBlip = null!;
    private CheckBox _chkAlwaysShow = null!;
    private CheckBox _chkShowPath = null!;
    private CheckBox _chkUseCurated = null!;
    private CheckBox _chkHideJunk = null!;
    private NumericUpDown _numFpsCap = null!;
    private NumericUpDown _numClusterGap = null!;
    private ComboBox _cmbCorner = null!;

    // HP bars & Calibration tab controls
    private CheckBox _chkHpNormal = null!;
    private CheckBox _chkHpMagic = null!;
    private CheckBox _chkHpRare = null!;
    private CheckBox _chkHpUnique = null!;
    private NumericUpDown _numHpHeight = null!;
    private NumericUpDown _numHpOffsetY = null!;
    private NumericUpDown _numHpWNormal = null!;
    private NumericUpDown _numHpWMagic = null!;
    private NumericUpDown _numHpWRare = null!;
    private NumericUpDown _numHpWUnique = null!;
    private NumericUpDown _numScaleMul = null!;
    private NumericUpDown _numOffX = null!;
    private NumericUpDown _numOffY = null!;
    private TextBox _txtTerrainIntColor = null!;
    private NumericUpDown _numTerrainIntOp = null!;
    private TextBox _txtTerrainEdgeColor = null!;
    private NumericUpDown _numTerrainEdgeOp = null!;

    // Auto-flask tab controls
    private CheckBox _chkAutoFlask = null!;
    private ComboBox _cmbFlaskMode = null!;
    private NumericUpDown _numLifePct = null!;
    private NumericUpDown _numEsPct = null!;
    private NumericUpDown _numManaPct = null!;
    private NumericUpDown _numLifeKey = null!;
    private NumericUpDown _numManaKey = null!;
    private NumericUpDown _numLifeCd = null!;
    private NumericUpDown _numManaCd = null!;

    // Value & Modules tab controls
    private CheckBox _chkGroundEnabled = null!;
    private CheckBox _chkAnchorTags = null!;
    private TextBox _txtLeague = null!;
    private NumericUpDown _numUniqueMin = null!;
    private NumericUpDown _numCurrencyMin = null!;
    private NumericUpDown _numOtherMin = null!;
    private NumericUpDown _numHighlightMin = null!;
    private CheckBox _chkMonoEnabled = null!;
    private CheckBox _chkMonoPanel = null!;
    private CheckBox _chkMonoCollected = null!;
    private NumericUpDown _numMonoMinVal = null!;
    private CheckBox _chkExEnabled = null!;
    private NumericUpDown _numExMaxRows = null!;

    // Rules tab controls
    private ListView _lvRules = null!;

    public ControlCenterForm(
        RadarSettings settings,
        DisplayRules rules,
        Func<int> getPid,
        Func<bool> getInGame,
        Action saveSettings)
    {
        _settings = settings;
        _rules = rules;
        _getPid = getPid;
        _getInGame = getInGame;
        _saveSettings = saveSettings;

        Text = "POE2Radar - Control Center";
        Size = new Size(920, 620);
        MinimumSize = new Size(840, 540);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(24, 24, 28);
        ForeColor = Color.FromArgb(235, 235, 240);
        Font = new Font("Segoe UI", 9.5f, System.Drawing.FontStyle.Regular);

        var topPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 46,
            BackColor = Color.FromArgb(32, 32, 38),
            Padding = new Padding(12, 8, 12, 8)
        };

        _lblStatus = new Label
        {
            Dock = DockStyle.Left,
            Width = 560,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(140, 220, 160),
            Text = "Initializing..."
        };

        var btnSaveNow = new Button
        {
            Dock = DockStyle.Right,
            Width = 115,
            Text = "Save Settings",
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(52, 92, 66),
            ForeColor = Color.White
        };
        btnSaveNow.Click += (_, _) => ApplyAllToSettings(save: true);

        var btnHide = new Button
        {
            Dock = DockStyle.Right,
            Width = 95,
            Text = "Hide (RShift)",
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(50, 50, 58),
            ForeColor = Color.White
        };
        btnHide.Click += (_, _) => Hide();

        topPanel.Controls.Add(_lblStatus);
        topPanel.Controls.Add(btnSaveNow);
        topPanel.Controls.Add(btnHide);

        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5f, System.Drawing.FontStyle.Bold)
        };

        tabs.TabPages.Add(BuildDisplayTab());
        tabs.TabPages.Add(BuildHpAndCalibTab());
        tabs.TabPages.Add(BuildFlaskTab());
        tabs.TabPages.Add(BuildModulesTab());
        tabs.TabPages.Add(BuildRulesTab());

        Controls.Add(tabs);
        Controls.Add(topPanel);

        LoadValuesFromSettings();
        RefreshRulesList();

        _statusTimer = new Timer { Interval = 500 };
        _statusTimer.Tick += (_, _) => UpdateStatusLabel();
        _statusTimer.Start();

        FormClosing += (_, e) =>
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }
        };
    }

    private TabPage BuildDisplayTab()
    {
        var page = new TabPage("Radar Display") { BackColor = Color.FromArgb(24, 24, 28), Padding = new Padding(14), AutoScroll = true };

        _chkShowMonsters = MakeCheck("Show Monsters");
        _chkShowTerrain = MakeCheck("Show Walkable Terrain");
        _chkShowPlayerBlip = MakeCheck("Show Player Center Blip");
        _chkAlwaysShow = MakeCheck("Always Show Overlay (Unfocused)");
        _chkShowPath = MakeCheck("Show Navigation Paths");
        _chkUseCurated = MakeCheck("Use Curated Landmarks");
        _chkHideJunk = MakeCheck("Hide Junk Entities");

        _numFpsCap = MakeNum(0, 360, 0);
        _numClusterGap = MakeNum(0, 20, 2);
        _cmbCorner = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbCorner.Items.AddRange(new object[] { "TopLeft", "TopRight", "BottomLeft", "BottomRight" });

        var tglFlask = new PillToggle();
        var tglAlways = new PillToggle();
        var tglPath = new PillToggle();
        var tglGround = new PillToggle();
        var tglMono = new PillToggle();
        var tglExchange = new PillToggle();

        tglFlask.CheckedChanged += (_, _) => { if (_chkAutoFlask != null) _chkAutoFlask.Checked = tglFlask.Checked; _settings.AutoFlaskEnabled = tglFlask.Checked; };
        tglAlways.CheckedChanged += (_, _) => { if (_chkAlwaysShow != null) _chkAlwaysShow.Checked = tglAlways.Checked; _settings.AlwaysShowOverlay = tglAlways.Checked; };
        tglPath.CheckedChanged += (_, _) => { if (_chkShowPath != null) _chkShowPath.Checked = tglPath.Checked; _settings.ShowPath = tglPath.Checked; };
        tglGround.CheckedChanged += (_, _) => { if (_chkGroundEnabled != null) _chkGroundEnabled.Checked = tglGround.Checked; _settings.GroundItems.Enabled = tglGround.Checked; };
        tglMono.CheckedChanged += (_, _) => { if (_chkMonoEnabled != null) _chkMonoEnabled.Checked = tglMono.Checked; _settings.Monoliths.Enabled = tglMono.Checked; };
        tglExchange.CheckedChanged += (_, _) => { if (_chkExEnabled != null) _chkExEnabled.Checked = tglExchange.Checked; _settings.CurrencyExchange.Enabled = tglExchange.Checked; };

        var sldLife = new TrackBar { Minimum = 5, Maximum = 95, TickFrequency = 10, Width = 140 };
        var sldMana = new TrackBar { Minimum = 5, Maximum = 95, TickFrequency = 10, Width = 140 };
        sldLife.ValueChanged += (_, _) => { if (_numLifePct != null) _numLifePct.Value = sldLife.Value; _settings.LifeThresholdPct = sldLife.Value; };
        sldMana.ValueChanged += (_, _) => { if (_numManaPct != null) _numManaPct.Value = sldMana.Value; _settings.ManaThresholdPct = sldMana.Value; };

        Shown += (_, _) =>
        {
            tglFlask.Checked = _settings.AutoFlaskEnabled;
            tglAlways.Checked = _settings.AlwaysShowOverlay;
            tglPath.Checked = _settings.ShowPath;
            tglGround.Checked = _settings.GroundItems.Enabled;
            tglMono.Checked = _settings.Monoliths.Enabled;
            tglExchange.Checked = _settings.CurrencyExchange.Enabled;
            sldLife.Value = Math.Clamp((int)_settings.LifeThresholdPct, sldLife.Minimum, sldLife.Maximum);
            sldMana.Value = Math.Clamp((int)_settings.ManaThresholdPct, sldMana.Minimum, sldMana.Maximum);
        };

        page.Controls.Add(BuildTwoColumnGrid(
            ToggleRow("Auto-Flask (F8 equivalent)", tglFlask), ToggleRow("Always Show Overlay", tglAlways),
            ToggleRow("Navigation Paths", tglPath), ToggleRow("Ground Item Overlay", tglGround),
            ToggleRow("Runeshape Monoliths", tglMono), ToggleRow("Currency Exchange", tglExchange),
            Labeled("Life % Slider:", sldLife), Labeled("Mana % Slider:", sldMana),
            _chkShowMonsters, _chkShowTerrain,
            _chkShowPlayerBlip, _chkUseCurated,
            _chkHideJunk, Labeled("Nav Menu Corner:", _cmbCorner),
            Labeled("FPS Cap (0 = Auto):", _numFpsCap), Labeled("Cluster Gap:", _numClusterGap)
        ));
        return page;
    }

    private static Panel ToggleRow(string label, PillToggle toggle)
    {
        var row = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(4, 2, 4, 2)
        };
        var lbl = new Label
        {
            Text = label,
            Width = 175,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(225, 225, 232)
        };
        row.Controls.Add(lbl);
        row.Controls.Add(toggle);
        return row;
    }

    private TabPage BuildHpAndCalibTab()
    {
        var page = new TabPage("HP Bars & Calibration") { BackColor = Color.FromArgb(24, 24, 28), Padding = new Padding(14) };

        _chkHpNormal = MakeCheck("HP Bar: Normal");
        _chkHpMagic = MakeCheck("HP Bar: Magic");
        _chkHpRare = MakeCheck("HP Bar: Rare");
        _chkHpUnique = MakeCheck("HP Bar: Unique");

        _numHpHeight = MakeNum(1, 30, 5);
        _numHpOffsetY = MakeNum(-200, 200, -30);
        _numHpWNormal = MakeNum(10, 200, 30);
        _numHpWMagic = MakeNum(10, 200, 38);
        _numHpWRare = MakeNum(10, 200, 50);
        _numHpWUnique = MakeNum(10, 200, 64);

        _numScaleMul = MakeNumDecimal(0.1m, 5.0m, 1.0m, 0.05m, 2);
        _numOffX = MakeNumDecimal(-2000m, 2000m, 0m, 5m, 1);
        _numOffY = MakeNumDecimal(-2000m, 2000m, 0m, 5m, 1);

        _txtTerrainIntColor = new TextBox { Width = 95, Text = "#506482" };
        _numTerrainIntOp = MakeNumDecimal(0m, 1m, 0.12m, 0.02m, 2);
        _txtTerrainEdgeColor = new TextBox { Width = 95, Text = "#3CDCFF" };
        _numTerrainEdgeOp = MakeNumDecimal(0m, 1m, 0.71m, 0.02m, 2);

        page.Controls.Add(BuildTwoColumnGrid(
            _chkHpNormal, _chkHpMagic,
            _chkHpRare, _chkHpUnique,
            Labeled("HP Height (px):", _numHpHeight), Labeled("HP Offset Y (px):", _numHpOffsetY),
            Labeled("Width N / M:", FlowRow(_numHpWNormal, _numHpWMagic)), Labeled("Width R / U:", FlowRow(_numHpWRare, _numHpWUnique)),
            Labeled("Map Scale Mul:", _numScaleMul), Labeled("Map Offset X / Y:", FlowRow(_numOffX, _numOffY)),
            Labeled("Terrain Interior:", FlowRow(_txtTerrainIntColor, _numTerrainIntOp)), Labeled("Terrain Edge:", FlowRow(_txtTerrainEdgeColor, _numTerrainEdgeOp))
        ));
        return page;
    }

    private TabPage BuildFlaskTab()
    {
        var page = new TabPage("Auto-Flask") { BackColor = Color.FromArgb(24, 24, 28), Padding = new Padding(14) };

        _chkAutoFlask = MakeCheck("Enable Auto-Flask (F8)");
        _cmbFlaskMode = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbFlaskMode.Items.AddRange(new object[] { "Health", "EnergyShield", "Either" });

        _numLifePct = MakeNum(1, 99, 65);
        _numEsPct = MakeNum(1, 99, 50);
        _numManaPct = MakeNum(1, 99, 30);
        _numLifeKey = MakeNum(0, 255, 0x31);
        _numManaKey = MakeNum(0, 255, 0x32);
        _numLifeCd = MakeNum(200, 30000, 2500);
        _numManaCd = MakeNum(200, 30000, 2000);

        page.Controls.Add(BuildTwoColumnGrid(
            _chkAutoFlask, Labeled("Life Mode:", _cmbFlaskMode),
            Labeled("Life Threshold %:", _numLifePct), Labeled("ES Threshold %:", _numEsPct),
            Labeled("Mana Threshold %:", _numManaPct), new Panel { Height = 1 },
            Labeled("Life Key (VK):", _numLifeKey), Labeled("Mana Key (VK):", _numManaKey),
            Labeled("Life Cooldown (ms):", _numLifeCd), Labeled("Mana Cooldown (ms):", _numManaCd)
        ));
        return page;
    }

    private TabPage BuildModulesTab()
    {
        var page = new TabPage("Prices & Modules") { BackColor = Color.FromArgb(24, 24, 28), Padding = new Padding(14) };

        _chkGroundEnabled = MakeCheck("Ground Item Overlay");
        _chkAnchorTags = MakeCheck("Anchor Values to Tags");
        _txtLeague = new TextBox { Width = 140 };
        _numUniqueMin = MakeNumDecimal(0m, 10000m, 5m, 0.5m, 1);
        _numCurrencyMin = MakeNumDecimal(0m, 10000m, 1m, 0.5m, 1);
        _numOtherMin = MakeNumDecimal(0m, 10000m, 1m, 0.5m, 1);
        _numHighlightMin = MakeNumDecimal(0m, 10000m, 10m, 1m, 1);

        _chkMonoEnabled = MakeCheck("Runeshape Monoliths");
        _chkMonoPanel = MakeCheck("Monolith Reward Panel");
        _chkMonoCollected = MakeCheck("Hide Collected");
        _numMonoMinVal = MakeNumDecimal(0m, 10000m, 0m, 1m, 1);

        _chkExEnabled = MakeCheck("Currency Exchange Panel");
        _numExMaxRows = MakeNum(1, 25, 8);

        page.Controls.Add(BuildTwoColumnGrid(
            _chkGroundEnabled, _chkAnchorTags,
            Labeled("League Override:", _txtLeague), Labeled("Highlight Min Ex:", _numHighlightMin),
            Labeled("Unique Min Ex:", _numUniqueMin), Labeled("Currency Min Ex:", _numCurrencyMin),
            Labeled("Other Min Ex:", _numOtherMin), _chkMonoEnabled,
            _chkMonoPanel, _chkMonoCollected,
            Labeled("Monolith Min Ex:", _numMonoMinVal), _chkExEnabled,
            Labeled("Exchange Max Rows:", _numExMaxRows), new Panel { Height = 1 }
        ));
        return page;
    }

    private TabPage BuildRulesTab()
    {
        var page = new TabPage("Display Rules") { BackColor = Color.FromArgb(24, 24, 28), Padding = new Padding(10) };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));

        _lvRules = new ListView
        {
            Dock = DockStyle.Fill,
            View = System.Windows.Forms.View.Details,
            CheckBoxes = true,
            FullRowSelect = true,
            BackColor = Color.FromArgb(32, 32, 38),
            ForeColor = Color.FromArgb(235, 235, 240)
        };
        _lvRules.Columns.Add("Rule Name", 340);
        _lvRules.Columns.Add("Shape", 120);
        _lvRules.Columns.Add("Color", 110);
        _lvRules.Columns.Add("Size", 80);
        _lvRules.Columns.Add("Hide", 75);

        _lvRules.ItemChecked += (_, e) =>
        {
            if (e.Item?.Tag is DisplayRule rule)
            {
                rule.Enabled = e.Item.Checked;
                _rules.Replace(_rules.All.ToList());
            }
        };

        var btnBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        var btnUp = new Button { Text = "Move Up", Width = 100, Height = 30 };
        var btnDown = new Button { Text = "Move Down", Width = 105, Height = 30 };
        var btnRefresh = new Button { Text = "Reload", Width = 90, Height = 30 };

        btnUp.Click += (_, _) => MoveSelectedRule(-1);
        btnDown.Click += (_, _) => MoveSelectedRule(1);
        btnRefresh.Click += (_, _) => RefreshRulesList();

        btnBar.Controls.AddRange(new Control[] { btnUp, btnDown, btnRefresh });

        layout.Controls.Add(_lvRules, 0, 0);
        layout.Controls.Add(btnBar, 0, 1);
        page.Controls.Add(layout);
        return page;
    }

    private static TableLayoutPanel BuildTwoColumnGrid(params Control[] cells)
    {
        int rows = (cells.Length + 1) / 2;
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = rows,
            AutoScroll = false
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        for (int r = 0; r < rows; r++)
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / rows));

        for (int i = 0; i < cells.Length; i++)
        {
            var c = cells[i];
            c.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            grid.Controls.Add(c, i % 2, i / 2);
        }
        return grid;
    }

    private void MoveSelectedRule(int delta)
    {
        if (_lvRules.SelectedIndices.Count == 0) return;
        int idx = _lvRules.SelectedIndices[0];
        int target = idx + delta;
        var list = _rules.All.ToList();
        if (target < 0 || target >= list.Count) return;

        var item = list[idx];
        list.RemoveAt(idx);
        list.Insert(target, item);
        _rules.Replace(list);
        RefreshRulesList();
        if (target >= 0 && target < _lvRules.Items.Count)
            _lvRules.Items[target].Selected = true;
    }

    private void RefreshRulesList()
    {
        _lvRules.BeginUpdate();
        _lvRules.Items.Clear();
        foreach (var r in _rules.All)
        {
            var lvi = new ListViewItem(r.Name)
            {
                Checked = r.Enabled,
                Tag = r
            };
            lvi.SubItems.Add(r.Shape);
            lvi.SubItems.Add(r.Color);
            lvi.SubItems.Add(r.Size.ToString("0.#"));
            lvi.SubItems.Add(r.Hide ? "Yes" : "No");
            _lvRules.Items.Add(lvi);
        }
        _lvRules.EndUpdate();
    }

    private void LoadValuesFromSettings()
    {
        _chkShowMonsters.Checked = _settings.ShowMonsters;
        _chkShowTerrain.Checked = _settings.ShowTerrain;
        _chkShowPlayerBlip.Checked = _settings.ShowPlayerBlip;
        _chkAlwaysShow.Checked = _settings.AlwaysShowOverlay;
        _chkShowPath.Checked = _settings.ShowPath;
        _chkUseCurated.Checked = _settings.UseCuratedLandmarks;
        _chkHideJunk.Checked = _settings.HideJunk;

        _numFpsCap.Value = Clamp(_numFpsCap, _settings.FpsCap);
        _numClusterGap.Value = Clamp(_numClusterGap, _settings.LandmarkClusterGap);
        _cmbCorner.SelectedItem = _settings.NavMenuCorner is "TopLeft" or "TopRight" or "BottomLeft" or "BottomRight"
            ? _settings.NavMenuCorner
            : "TopLeft";

        _chkHpNormal.Checked = _settings.HpBarNormal;
        _chkHpMagic.Checked = _settings.HpBarMagic;
        _chkHpRare.Checked = _settings.HpBarRare;
        _chkHpUnique.Checked = _settings.HpBarUnique;

        _numHpHeight.Value = Clamp(_numHpHeight, (decimal)_settings.HpBars.Height);
        _numHpOffsetY.Value = Clamp(_numHpOffsetY, (decimal)_settings.HpBars.OffsetY);
        _numHpWNormal.Value = Clamp(_numHpWNormal, (decimal)_settings.HpBars.WidthNormal);
        _numHpWMagic.Value = Clamp(_numHpWMagic, (decimal)_settings.HpBars.WidthMagic);
        _numHpWRare.Value = Clamp(_numHpWRare, (decimal)_settings.HpBars.WidthRare);
        _numHpWUnique.Value = Clamp(_numHpWUnique, (decimal)_settings.HpBars.WidthUnique);

        _numScaleMul.Value = Clamp(_numScaleMul, (decimal)_settings.ScaleMul);
        _numOffX.Value = Clamp(_numOffX, (decimal)_settings.OffX);
        _numOffY.Value = Clamp(_numOffY, (decimal)_settings.OffY);

        _txtTerrainIntColor.Text = _settings.Terrain.InteriorColor;
        _numTerrainIntOp.Value = Clamp(_numTerrainIntOp, (decimal)_settings.Terrain.InteriorOpacity);
        _txtTerrainEdgeColor.Text = _settings.Terrain.EdgeColor;
        _numTerrainEdgeOp.Value = Clamp(_numTerrainEdgeOp, (decimal)_settings.Terrain.EdgeOpacity);

        _chkAutoFlask.Checked = _settings.AutoFlaskEnabled;
        _cmbFlaskMode.SelectedItem = _settings.LifeFlaskMode is "Health" or "EnergyShield" or "Either"
            ? _settings.LifeFlaskMode
            : "Health";
        _numLifePct.Value = Clamp(_numLifePct, (decimal)_settings.LifeThresholdPct);
        _numEsPct.Value = Clamp(_numEsPct, (decimal)_settings.EsThresholdPct);
        _numManaPct.Value = Clamp(_numManaPct, (decimal)_settings.ManaThresholdPct);
        _numLifeKey.Value = Clamp(_numLifeKey, _settings.LifeKey);
        _numManaKey.Value = Clamp(_numManaKey, _settings.ManaKey);
        _numLifeCd.Value = Clamp(_numLifeCd, _settings.LifeCooldownMs);
        _numManaCd.Value = Clamp(_numManaCd, _settings.ManaCooldownMs);

        _chkGroundEnabled.Checked = _settings.GroundItems.Enabled;
        _chkAnchorTags.Checked = _settings.GroundItems.AnchorValuesToTags;
        _txtLeague.Text = _settings.GroundItems.League;
        _numUniqueMin.Value = Clamp(_numUniqueMin, (decimal)_settings.GroundItems.UniqueMinEx);
        _numCurrencyMin.Value = Clamp(_numCurrencyMin, (decimal)_settings.GroundItems.CurrencyMinEx);
        _numOtherMin.Value = Clamp(_numOtherMin, (decimal)_settings.GroundItems.OtherMinEx);
        _numHighlightMin.Value = Clamp(_numHighlightMin, (decimal)_settings.GroundItems.HighlightMinEx);

        _chkMonoEnabled.Checked = _settings.Monoliths.Enabled;
        _chkMonoPanel.Checked = _settings.Monoliths.ShowPanel;
        _chkMonoCollected.Checked = _settings.Monoliths.HideCollected;
        _numMonoMinVal.Value = Clamp(_numMonoMinVal, (decimal)_settings.Monoliths.MinValueEx);

        _chkExEnabled.Checked = _settings.CurrencyExchange.Enabled;
        _numExMaxRows.Value = Clamp(_numExMaxRows, _settings.CurrencyExchange.MaxRows);
    }

    private void ApplyAllToSettings(bool save)
    {
        _settings.ShowMonsters = _chkShowMonsters.Checked;
        _settings.ShowTerrain = _chkShowTerrain.Checked;
        _settings.ShowPlayerBlip = _chkShowPlayerBlip.Checked;
        _settings.AlwaysShowOverlay = _chkAlwaysShow.Checked;
        _settings.ShowPath = _chkShowPath.Checked;
        _settings.UseCuratedLandmarks = _chkUseCurated.Checked;
        _settings.HideJunk = _chkHideJunk.Checked;

        _settings.FpsCap = (int)_numFpsCap.Value;
        _settings.LandmarkClusterGap = (int)_numClusterGap.Value;
        _settings.NavMenuCorner = _cmbCorner.SelectedItem?.ToString() ?? "TopLeft";

        _settings.HpBarNormal = _chkHpNormal.Checked;
        _settings.HpBarMagic = _chkHpMagic.Checked;
        _settings.HpBarRare = _chkHpRare.Checked;
        _settings.HpBarUnique = _chkHpUnique.Checked;

        _settings.HpBars.Height = (float)_numHpHeight.Value;
        _settings.HpBars.OffsetY = (float)_numHpOffsetY.Value;
        _settings.HpBars.WidthNormal = (float)_numHpWNormal.Value;
        _settings.HpBars.WidthMagic = (float)_numHpWMagic.Value;
        _settings.HpBars.WidthRare = (float)_numHpWRare.Value;
        _settings.HpBars.WidthUnique = (float)_numHpWUnique.Value;

        _settings.ScaleMul = (float)_numScaleMul.Value;
        _settings.OffX = (float)_numOffX.Value;
        _settings.OffY = (float)_numOffY.Value;

        _settings.Terrain.InteriorColor = _txtTerrainIntColor.Text.Trim();
        _settings.Terrain.InteriorOpacity = (float)_numTerrainIntOp.Value;
        _settings.Terrain.EdgeColor = _txtTerrainEdgeColor.Text.Trim();
        _settings.Terrain.EdgeOpacity = (float)_numTerrainEdgeOp.Value;

        _settings.AutoFlaskEnabled = _chkAutoFlask.Checked;
        _settings.LifeFlaskMode = _cmbFlaskMode.SelectedItem?.ToString() ?? "Health";
        _settings.LifeThresholdPct = (float)_numLifePct.Value;
        _settings.EsThresholdPct = (float)_numEsPct.Value;
        _settings.ManaThresholdPct = (float)_numManaPct.Value;
        _settings.LifeKey = (int)_numLifeKey.Value;
        _settings.ManaKey = (int)_numManaKey.Value;
        _settings.LifeCooldownMs = (int)_numLifeCd.Value;
        _settings.ManaCooldownMs = (int)_numManaCd.Value;

        _settings.GroundItems.Enabled = _chkGroundEnabled.Checked;
        _settings.GroundItems.AnchorValuesToTags = _chkAnchorTags.Checked;
        _settings.GroundItems.League = _txtLeague.Text.Trim();
        _settings.GroundItems.UniqueMinEx = (double)_numUniqueMin.Value;
        _settings.GroundItems.CurrencyMinEx = (double)_numCurrencyMin.Value;
        _settings.GroundItems.OtherMinEx = (double)_numOtherMin.Value;
        _settings.GroundItems.HighlightMinEx = (double)_numHighlightMin.Value;

        _settings.Monoliths.Enabled = _chkMonoEnabled.Checked;
        _settings.Monoliths.ShowPanel = _chkMonoPanel.Checked;
        _settings.Monoliths.HideCollected = _chkMonoCollected.Checked;
        _settings.Monoliths.MinValueEx = (double)_numMonoMinVal.Value;

        _settings.CurrencyExchange.Enabled = _chkExEnabled.Checked;
        _settings.CurrencyExchange.MaxRows = (int)_numExMaxRows.Value;

        if (save)
        {
            _saveSettings();
            MessageBox.Show("Settings saved.", "POE2Radar", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void UpdateStatusLabel()
    {
        var pid = _getPid();
        var inGame = _getInGame();
        _lblStatus.Text = $"PID: {pid}  |  State: {(inGame ? "In-Game" : "Out of Game / Menu")}  |  RShift: Toggle Form";
        _lblStatus.ForeColor = inGame ? Color.FromArgb(120, 230, 145) : Color.FromArgb(230, 195, 110);
    }

    private static decimal Clamp(NumericUpDown num, decimal val)
        => Math.Clamp(val, num.Minimum, num.Maximum);

    private static CheckBox MakeCheck(string text) => new()
    {
        Text = text,
        AutoSize = true,
        ForeColor = Color.FromArgb(235, 235, 240),
        Margin = new Padding(4, 2, 4, 2)
    };

    private static NumericUpDown MakeNum(int min, int max, int value) => new()
    {
        Minimum = min,
        Maximum = max,
        Value = Math.Clamp(value, min, max),
        Width = 90
    };

    private static NumericUpDown MakeNumDecimal(decimal min, decimal max, decimal value, decimal inc, int decimals) => new()
    {
        Minimum = min,
        Maximum = max,
        Value = Math.Clamp(value, min, max),
        Increment = inc,
        DecimalPlaces = decimals,
        Width = 90
    };

    private static Panel Labeled(string label, Control input)
    {
        var row = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(4, 2, 4, 2)
        };
        var lbl = new Label
        {
            Text = label,
            Width = 175,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(215, 215, 225)
        };
        row.Controls.Add(lbl);
        row.Controls.Add(input);
        return row;
    }

    private static FlowLayoutPanel FlowRow(params Control[] controls)
    {
        var row = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(0)
        };
        foreach (var c in controls)
        {
            c.Margin = new Padding(0, 0, 6, 0);
            row.Controls.Add(c);
        }
        return row;
    }

    private sealed class PillToggle : Control
    {
        private bool _checked;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Checked
        {
            get => _checked;
            set { if (_checked == value) return; _checked = value; CheckedChanged?.Invoke(this, EventArgs.Empty); Invalidate(); }
        }
        public event EventHandler? CheckedChanged;

        public PillToggle()
        {
            Size = new Size(46, 24);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Checked = !_checked;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var trackColor = _checked ? Color.FromArgb(145, 112, 48) : Color.FromArgb(55, 55, 62);
            var knobColor = _checked ? Color.FromArgb(245, 205, 115) : Color.FromArgb(150, 150, 160);

            using var trackBrush = new SolidBrush(trackColor);
            using var knobBrush = new SolidBrush(knobColor);

            int r = Height - 2;
            e.Graphics.FillEllipse(trackBrush, 1, 1, r, r);
            e.Graphics.FillEllipse(trackBrush, Width - r - 1, 1, r, r);
            e.Graphics.FillRectangle(trackBrush, r / 2f, 1, Width - r, r);

            int pad = 3;
            int d = Height - pad * 2;
            int x = _checked ? Width - d - pad : pad;
            e.Graphics.FillEllipse(knobBrush, x, pad, d, d);
        }
    }
}
