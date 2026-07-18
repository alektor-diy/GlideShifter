using GlideShifter.Hooks;
using GlideShifter.Models;
using GlideShifter.Services;

namespace GlideShifter.Forms;

internal sealed class KeyCaptureDialog : Form
{
    private readonly LogService _log;
    private readonly KeyboardHook _keyboardHook = new();
    private readonly Label _messageLabel = new();
    private bool _completed;

    public KeyCaptureDialog(LogService log)
    {
        _log = log;
        Text = "\u30ad\u30fc\u3092\u767b\u9332";
        Font = new Font("Yu Gothic UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(340, 140);
        KeyPreview = true;

        _messageLabel.Text = "\u767b\u9332\u3059\u308b\u30ad\u30fc\u3092\u62bc\u3057\u3066\u304f\u3060\u3055\u3044\u3002\nWindows \u30ad\u30fc\u5358\u4f53\u306f\u767b\u9332\u3067\u304d\u307e\u305b\u3093\u3002";
        _messageLabel.Dock = DockStyle.Fill;
        _messageLabel.TextAlign = ContentAlignment.MiddleCenter;

        var cancelButton = new Button
        {
            Text = "\u30ad\u30e3\u30f3\u30bb\u30eb",
            DialogResult = DialogResult.Cancel,
            Width = 100,
            Anchor = AnchorStyles.Right
        };

        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 1,
            RowCount = 2
        };
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        panel.Controls.Add(_messageLabel, 0, 0);
        panel.Controls.Add(cancelButton, 0, 1);
        Controls.Add(panel);

        CancelButton = cancelButton;
        Shown += (_, _) => InstallCaptureHook();
        FormClosed += (_, _) => _keyboardHook.Dispose();
        KeyDown += (_, e) =>
        {
            if (!_completed)
            {
                CompleteCapture(e.KeyValue);
                e.SuppressKeyPress = true;
            }
        };
    }

    public int? VirtualKeyCode { get; private set; }

    private void InstallCaptureHook()
    {
        try
        {
            _keyboardHook.KeyEvent += OnHookKeyEvent;
            _keyboardHook.Install();
        }
        catch (Exception ex)
        {
            _log.Error("Key capture hook could not be installed. Falling back to form key events.", ex);
            _messageLabel.Text = "\u767b\u9332\u3059\u308b\u30ad\u30fc\u3092\u62bc\u3057\u3066\u304f\u3060\u3055\u3044\u3002";
        }
    }

    private bool OnHookKeyEvent(KeyboardHookEventArgs e)
    {
        if (_completed || !e.IsKeyDown)
        {
            return true;
        }

        BeginInvoke(() => CompleteCapture(e.VirtualKeyCode));
        return true;
    }

    private void CompleteCapture(int virtualKeyCode)
    {
        if (_completed)
        {
            return;
        }

        if (virtualKeyCode is NativeMethods.VK_LWIN or NativeMethods.VK_RWIN)
        {
            _messageLabel.Text = "Windows \u30ad\u30fc\u5358\u4f53\u306f\u767b\u9332\u3067\u304d\u307e\u305b\u3093\u3002\u5225\u306e\u30ad\u30fc\u3092\u62bc\u3057\u3066\u304f\u3060\u3055\u3044\u3002";
            return;
        }

        _completed = true;
        VirtualKeyCode = virtualKeyCode;
        _messageLabel.Text = $"\u767b\u9332: {KeyName.FromVirtualKey(virtualKeyCode)}";
        DialogResult = DialogResult.OK;
        Close();
    }
}
