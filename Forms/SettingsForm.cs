using GlideShifter.Models;
using GlideShifter.Services;

namespace GlideShifter.Forms;

internal sealed class SettingsForm : Form
{
    private readonly SettingsService _settingsService;
    private readonly StartupService _startupService;
    private readonly LogService _log;
    private readonly Label _keyValueLabel = new();
    private readonly NumericUpDown _sensitivityInput = new();
    private readonly NumericUpDown _thresholdInput = new();
    private readonly CheckBox _reverseCheckBox = new();
    private readonly CheckBox _reverseHorizontalCheckBox = new();
    private readonly CheckBox _startupCheckBox = new();
    private readonly ToolTip _toolTip = new()
    {
        AutoPopDelay = 10000,
        InitialDelay = 300,
        ReshowDelay = 100,
        ShowAlways = true
    };
    private AppSettings _workingSettings;

    public SettingsForm(
        AppSettings settings,
        SettingsService settingsService,
        StartupService startupService,
        LogService log)
    {
        _workingSettings = settings.Clone();
        _settingsService = settingsService;
        _startupService = startupService;
        _log = log;

        Text = "GlideShifter \u8a2d\u5b9a";
        Font = new Font("Yu Gothic UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(480, 300);
        AutoScaleMode = AutoScaleMode.Dpi;

        Controls.Add(BuildLayout());
        LoadValues();
    }

    public event EventHandler<AppSettings>? SettingsSaved;

    private Control BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 2,
            RowCount = 7
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _keyValueLabel.AutoSize = true;
        _keyValueLabel.TextAlign = ContentAlignment.MiddleLeft;
        var captureButton = new Button { Text = "\u30ad\u30fc\u3092\u767b\u9332", AutoSize = true };
        captureButton.Click += (_, _) => CaptureKey();
        var keyPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        keyPanel.Controls.Add(captureButton);
        keyPanel.Controls.Add(_keyValueLabel);

        ConfigureNumber(_sensitivityInput, 0.1M, 20M, 0.1M, 1);
        ConfigureNumber(_thresholdInput, 1M, 200M, 1M, 0);

        _reverseCheckBox.Text = "\u7e26\u30b9\u30af\u30ed\u30fc\u30eb\u53cd\u8ee2";
        _reverseHorizontalCheckBox.Text = "\u6a2a\u30b9\u30af\u30ed\u30fc\u30eb\u53cd\u8ee2";
        _startupCheckBox.Text = "\u30b5\u30a4\u30f3\u30a4\u30f3\u6642\u306b\u81ea\u52d5\u8d77\u52d5\u3059\u308b";

        root.Controls.Add(CreateLabelWithInfo(
            "\u30b9\u30af\u30ed\u30fc\u30eb\u30e2\u30fc\u30c9\u30ad\u30fc",
            "\u3053\u306e\u30ad\u30fc\u3092\u62bc\u3057\u3066\u3044\u308b\u9593\u3060\u3051\u3001\u30de\u30a6\u30b9\u4e0a\u4e0b\u79fb\u52d5\u3092\u30b9\u30af\u30ed\u30fc\u30eb\u306b\u5909\u63db\u3057\u307e\u3059\u3002F13 \uff5e F24 \u3092\u63a8\u5968\u3057\u307e\u3059\u3002\u6587\u5b57\u30fb\u6570\u5b57\u30ad\u30fc\u306f\u9ad8\u901f\u30bf\u30a4\u30d4\u30f3\u30b0\u4e2d\u306b\u5165\u529b\u9806\u304c\u524d\u5f8c\u3059\u308b\u5834\u5408\u304c\u3042\u308a\u307e\u3059\u3002"), 0, 0);
        root.Controls.Add(keyPanel, 1, 0);
        root.Controls.Add(CreateLabelWithInfo(
            "\u30b9\u30af\u30ed\u30fc\u30eb\u611f\u5ea6",
            "\u30de\u30a6\u30b9\u306e\u79fb\u52d5\u91cf\u306b\u304b\u3051\u308b\u500d\u7387\u3067\u3059\u3002\u5927\u304d\u304f\u3059\u308b\u307b\u3069\u5c11\u306a\u3044\u79fb\u52d5\u3067\u5927\u304d\u304f\u30b9\u30af\u30ed\u30fc\u30eb\u3057\u307e\u3059\u3002"), 0, 1);
        root.Controls.Add(_sensitivityInput, 1, 1);
        root.Controls.Add(CreateLabelWithInfo(
            "\u79fb\u52d5\u91cf\u306e\u3057\u304d\u3044\u5024",
            "\u3053\u306e\u91cf\u307e\u3067\u79fb\u52d5\u304c\u305f\u307e\u308b\u3068 1 \u56de\u5206\u306e\u30db\u30a4\u30fc\u30eb\u5165\u529b\u3092\u9001\u308a\u307e\u3059\u3002\u5c0f\u3055\u304f\u3059\u308b\u307b\u3069\u53cd\u5fdc\u304c\u65e9\u304f\u3001\u5927\u304d\u304f\u3059\u308b\u307b\u3069\u63a7\u3048\u3081\u306b\u306a\u308a\u307e\u3059\u3002"), 0, 2);
        root.Controls.Add(_thresholdInput, 1, 2);
        root.Controls.Add(new Label(), 0, 3);
        root.Controls.Add(CreateCheckBoxWithInfo(
            _reverseCheckBox,
            "\u30c1\u30a7\u30c3\u30af\u3059\u308b\u3068\u3001\u4e0a\u4e0b\u79fb\u52d5\u306b\u5bfe\u3059\u308b\u30b9\u30af\u30ed\u30fc\u30eb\u65b9\u5411\u3092\u53cd\u8ee2\u3057\u307e\u3059\u3002\u30c8\u30e9\u30c3\u30af\u30dc\u30fc\u30eb\u306e\u611f\u899a\u306b\u5408\u308f\u305b\u3066\u8abf\u6574\u3057\u3066\u304f\u3060\u3055\u3044\u3002"), 1, 3);
        root.Controls.Add(new Label(), 0, 4);
        root.Controls.Add(CreateCheckBoxWithInfo(
            _reverseHorizontalCheckBox,
            "\u30c1\u30a7\u30c3\u30af\u3059\u308b\u3068\u3001\u5de6\u53f3\u79fb\u52d5\u306b\u5bfe\u3059\u308b\u6a2a\u30b9\u30af\u30ed\u30fc\u30eb\u65b9\u5411\u3092\u53cd\u8ee2\u3057\u307e\u3059\u3002\u30a2\u30d7\u30ea\u306b\u3088\u3063\u3066\u6a2a\u30b9\u30af\u30ed\u30fc\u30eb\u65b9\u5411\u306e\u611f\u899a\u304c\u7570\u306a\u308b\u5834\u5408\u304c\u3042\u308a\u307e\u3059\u3002"), 1, 4);
        root.Controls.Add(new Label(), 0, 5);
        root.Controls.Add(CreateCheckBoxWithInfo(
            _startupCheckBox,
            "\u30c1\u30a7\u30c3\u30af\u3059\u308b\u3068\u3001\u6b21\u56de\u4ee5\u964d Windows \u306b\u30b5\u30a4\u30f3\u30a4\u30f3\u3057\u305f\u3068\u304d\u81ea\u52d5\u3067 GlideShifter \u3092\u8d77\u52d5\u3057\u307e\u3059\u3002\u73fe\u5728\u306e\u30e6\u30fc\u30b6\u30fc\u306e\u307f\u306b\u9069\u7528\u3055\u308c\u307e\u3059\u3002"), 1, 5);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 14, 0, 0)
        };
        var saveButton = new Button { Text = "\u4fdd\u5b58", Width = 90 };
        var cancelButton = new Button { Text = "\u30ad\u30e3\u30f3\u30bb\u30eb", DialogResult = DialogResult.Cancel, Width = 90 };
        var resetButton = new Button { Text = "\u521d\u671f\u5024\u306b\u623b\u3059", Width = 110 };
        saveButton.Click += (_, _) => SaveSettings();
        cancelButton.Click += (_, _) => Close();
        resetButton.Click += (_, _) => ResetDefaults();
        buttons.Controls.Add(saveButton);
        buttons.Controls.Add(cancelButton);
        buttons.Controls.Add(resetButton);

        root.SetColumnSpan(buttons, 2);
        root.Controls.Add(buttons, 0, 6);
        AcceptButton = saveButton;
        CancelButton = cancelButton;

        return root;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _toolTip.Dispose();
        }

        base.Dispose(disposing);
    }

    private void LoadValues()
    {
        _keyValueLabel.Text = $"\u73fe\u5728\u306e\u8a2d\u5b9a: {_workingSettings.ScrollKeyName}";
        _sensitivityInput.Value = (decimal)_workingSettings.Sensitivity;
        _thresholdInput.Value = (decimal)_workingSettings.Threshold;
        _reverseCheckBox.Checked = _workingSettings.ReverseVertical;
        _reverseHorizontalCheckBox.Checked = _workingSettings.ReverseHorizontal;
        _startupCheckBox.Checked = _workingSettings.StartWithWindows;
    }

    private void CaptureKey()
    {
        using var dialog = new KeyCaptureDialog(_log);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.VirtualKeyCode is null)
        {
            return;
        }

        _workingSettings.ScrollKey = dialog.VirtualKeyCode.Value;
        _workingSettings.ScrollKeyName = KeyName.FromVirtualKey(_workingSettings.ScrollKey);
        _keyValueLabel.Text = $"\u73fe\u5728\u306e\u8a2d\u5b9a: {_workingSettings.ScrollKeyName}";
    }

    private void SaveSettings()
    {
        try
        {
            _workingSettings.Sensitivity = (double)_sensitivityInput.Value;
            _workingSettings.Threshold = (double)_thresholdInput.Value;
            _workingSettings.ReverseVertical = _reverseCheckBox.Checked;
            _workingSettings.ReverseHorizontal = _reverseHorizontalCheckBox.Checked;
            _workingSettings.StartWithWindows = _startupCheckBox.Checked;
            _workingSettings.Normalize();
            _startupService.SetEnabled(_workingSettings.StartWithWindows);
            _settingsService.Save(_workingSettings);
            SettingsSaved?.Invoke(this, _workingSettings.Clone());
            Close();
        }
        catch (Exception ex)
        {
            _log.Error("Failed to save settings.", ex);
            MessageBox.Show(
                "\u8a2d\u5b9a\u3092\u4fdd\u5b58\u3067\u304d\u307e\u305b\u3093\u3067\u3057\u305f\u3002\u5165\u529b\u5185\u5bb9\u3092\u78ba\u8a8d\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
                "GlideShifter",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private void ResetDefaults()
    {
        _workingSettings = new AppSettings();
        LoadValues();
    }

    private Control CreateLabelWithInfo(string text, string toolTipText)
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight
        };

        var label = new Label
        {
            Text = text,
            AutoSize = true,
            Margin = new Padding(0, 8, 4, 0),
            TextAlign = ContentAlignment.MiddleLeft
        };
        var info = CreateInfoIcon(toolTipText);

        panel.Controls.Add(label);
        panel.Controls.Add(info);
        return panel;
    }

    private Control CreateCheckBoxWithInfo(CheckBox checkBox, string toolTipText)
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight
        };

        checkBox.AutoSize = true;
        checkBox.Margin = new Padding(0, 8, 4, 0);
        panel.Controls.Add(checkBox);
        panel.Controls.Add(CreateInfoIcon(toolTipText));
        return panel;
    }

    private Control CreateInfoIcon(string toolTipText)
    {
        var info = new InfoIcon
        {
            Width = 18,
            Height = 18,
            Margin = new Padding(0, 8, 0, 0),
            Cursor = Cursors.Help
        };

        _toolTip.SetToolTip(info, toolTipText);
        return info;
    }

    private static void ConfigureNumber(NumericUpDown input, decimal minimum, decimal maximum, decimal increment, int decimalPlaces)
    {
        input.Minimum = minimum;
        input.Maximum = maximum;
        input.Increment = increment;
        input.DecimalPlaces = decimalPlaces;
        input.Width = 100;
        input.Anchor = AnchorStyles.Left;
    }

    private sealed class InfoIcon : Control
    {
        public InfoIcon()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.UserPaint,
                true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var outline = new Pen(SystemColors.Highlight, 1.4F);
            using var infoFont = new Font(Font, FontStyle.Bold);
            var bounds = new Rectangle(1, 1, Width - 3, Height - 3);
            e.Graphics.DrawEllipse(outline, bounds);

            TextRenderer.DrawText(
                e.Graphics,
                "i",
                infoFont,
                ClientRectangle,
                SystemColors.Highlight,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
