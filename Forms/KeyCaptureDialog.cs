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

        _messageLabel.Text = "\u767b\u9332\u3059\u308b\u30ad\u30fc\u3092\u62bc\u3057\u3066\u304f\u3060\u3055\u3044\u3002\nF13 \uff5e F24 \u3092\u63a8\u5968\u3057\u307e\u3059\u3002";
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

        if (ScrollKeyPolicy.IsProhibited(virtualKeyCode))
        {
            _messageLabel.Text = $"{KeyName.FromVirtualKey(virtualKeyCode)} \u306f\u767b\u9332\u3067\u304d\u307e\u305b\u3093\u3002\nCtrl / Shift / Alt / Windows / Esc \u4ee5\u5916\u306e\u30ad\u30fc\u3092\u62bc\u3057\u3066\u304f\u3060\u3055\u3044\u3002";
            System.Media.SystemSounds.Beep.Play();
            return;
        }

        if (ScrollKeyPolicy.NeedsCaution(virtualKeyCode) && !ConfirmCautionKey(virtualKeyCode))
        {
            _messageLabel.Text = "\u5225\u306e\u30ad\u30fc\u3092\u62bc\u3057\u3066\u304f\u3060\u3055\u3044\u3002";
            return;
        }

        _completed = true;
        VirtualKeyCode = virtualKeyCode;
        _messageLabel.Text = $"\u767b\u9332: {KeyName.FromVirtualKey(virtualKeyCode)}";
        DialogResult = DialogResult.OK;
        Close();
    }

    private bool ConfirmCautionKey(int virtualKeyCode)
    {
        var keyName = KeyName.FromVirtualKey(virtualKeyCode);
        _keyboardHook.KeyEvent -= OnHookKeyEvent;
        try
        {
            var result = MessageBox.Show(
                $"{keyName} \u306f\u3001\u6587\u5b57\u5165\u529b\u3001IME \u5165\u529b\u3001\u30b7\u30e7\u30fc\u30c8\u30ab\u30c3\u30c8\u3001\u753b\u9762\u64cd\u4f5c\u306a\u3069\u3068\u885d\u7a81\u3059\u308b\u53ef\u80fd\u6027\u304c\u3042\u308a\u307e\u3059\u3002\n\n\u6587\u5b57\u30fb\u6570\u5b57\u30fb\u8a18\u53f7\u30ad\u30fc\u306f\u3001\u9ad8\u901f\u30bf\u30a4\u30d4\u30f3\u30b0\u4e2d\u306b\u5165\u529b\u9806\u304c\u524d\u5f8c\u3059\u308b\u5834\u5408\u304c\u3042\u308a\u307e\u3059\u3002\n\u30b9\u30af\u30ed\u30fc\u30eb\u30e2\u30fc\u30c9\u30ad\u30fc\u306b\u306f F13 \uff5e F24 \u3092\u63a8\u5968\u3057\u307e\u3059\u3002\n\n\u3053\u306e\u30ad\u30fc\u3092\u767b\u9332\u3057\u307e\u3059\u304b\uff1f",
                "GlideShifter",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            return result == DialogResult.Yes;
        }
        finally
        {
            if (!_completed && !IsDisposed)
            {
                _keyboardHook.KeyEvent += OnHookKeyEvent;
            }
        }
    }
}
