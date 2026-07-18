using GlideShifter.Forms;
using GlideShifter.Hooks;
using GlideShifter.Models;
using GlideShifter.Services;

namespace GlideShifter;

internal sealed class AppContext : ApplicationContext
{
    private const int TapReplayMaxMilliseconds = 350;
    private readonly LogService _log;
    private readonly SingleInstanceService _singleInstance;
    private readonly SettingsService _settingsService;
    private readonly StartupService _startupService;
    private readonly KeyboardHook _keyboardHook = new();
    private readonly MouseHook _mouseHook = new();
    private readonly ScrollWorker _scrollWorker;
    private readonly SynchronizationContext _uiContext;
    private readonly NotifyIcon _notifyIcon;
    private readonly Icon _trayIcon;
    private readonly System.Windows.Forms.Timer _safetyTimer;
    private readonly System.Windows.Forms.Timer _cursorPinTimer;
    private AppSettings _settings;
    private SettingsForm? _settingsForm;
    private bool _scrollModeActive;
    private bool _scrollKeyDown;
    private bool _paused;
    private bool _settingsOpen;
    private bool _shuttingDown;
    private bool _scrollModeUsedForScroll;
    private DateTimeOffset _scrollModeStartedAt;

    public AppContext(LogService log, SingleInstanceService singleInstance)
    {
        _log = log;
        _singleInstance = singleInstance;
        _settingsService = new SettingsService(log);
        _startupService = new StartupService(log);
        _settings = _settingsService.Load();
        _settings.StartWithWindows = _startupService.IsEnabled();
        _scrollWorker = new ScrollWorker(_settings);
        _uiContext = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();

        _singleInstance.ShowSettingsRequested += (_, _) => _uiContext.Post(_ => ShowSettings(), null);

        _keyboardHook.KeyEvent += OnKeyEvent;
        _mouseHook.MouseMove += OnMouseMove;
        _keyboardHook.Install();
        _mouseHook.Install();

        _trayIcon = CreateTrayIcon();
        _notifyIcon = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = BuildTrayText(),
            Visible = true,
            ContextMenuStrip = BuildTrayMenu()
        };
        _notifyIcon.DoubleClick += (_, _) => ShowSettings();
        _safetyTimer = new System.Windows.Forms.Timer { Interval = 50 };
        _safetyTimer.Tick += (_, _) => SafetyTick();
        _safetyTimer.Start();
        _cursorPinTimer = new System.Windows.Forms.Timer { Interval = 1 };
        _cursorPinTimer.Tick += (_, _) => CursorPinTick();
        _cursorPinTimer.Start();

        _log.Info("Hooks installed.");
    }

    protected override void ExitThreadCore()
    {
        Shutdown();
        base.ExitThreadCore();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _shuttingDown = true;
            ResetScrollMode(clearKeyState: true);
            _safetyTimer.Stop();
            _safetyTimer.Dispose();
            _cursorPinTimer.Stop();
            _cursorPinTimer.Dispose();
            _scrollWorker.Dispose();
            _keyboardHook.Dispose();
            _mouseHook.Dispose();
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _trayIcon.Dispose();
            _settingsForm?.Dispose();
        }

        base.Dispose(disposing);
    }

    private bool OnKeyEvent(KeyboardHookEventArgs e)
    {
        if (e.IsInjected)
        {
            return false;
        }

        if (_shuttingDown)
        {
            return false;
        }

        if (e is { IsKeyDown: true, VirtualKeyCode: 0x1B })
        {
            ResetScrollMode(clearKeyState: true);
            return false;
        }

        if (_paused || _settingsOpen)
        {
            ResetScrollMode(clearKeyState: true);
            return false;
        }

        if (!IsScrollKey(e.VirtualKeyCode))
        {
            return false;
        }

        if (e.IsKeyDown)
        {
            if (!_scrollKeyDown)
            {
                _scrollKeyDown = true;
                _scrollModeActive = true;
                _scrollModeUsedForScroll = false;
                _scrollModeStartedAt = DateTimeOffset.Now;
                _mouseHook.LockCursorAtCurrentPosition();
                _scrollWorker.SetActive(true);
            }

            return true;
        }

        _scrollKeyDown = false;
        var pressDuration = DateTimeOffset.Now - _scrollModeStartedAt;
        var shouldPassThroughTap =
            !_scrollModeUsedForScroll &&
            pressDuration <= TimeSpan.FromMilliseconds(TapReplayMaxMilliseconds);
        ResetScrollMode();
        if (shouldPassThroughTap)
        {
            _uiContext.Post(_ => NativeMethods.TrySendKeyPress(e.VirtualKeyCode), null);
        }

        return true;
    }

    private bool OnMouseMove(MouseHookEventArgs e)
    {
        if (_shuttingDown || !_scrollModeActive || _paused || _settingsOpen)
        {
            return false;
        }

        if (Math.Abs(e.DeltaY) > 1 || Math.Abs(e.DeltaX) > 1)
        {
            _scrollModeUsedForScroll = true;
        }

        _scrollWorker.AddDelta(e.DeltaX, e.DeltaY);
        return true;
    }

    private bool IsScrollKey(int virtualKeyCode) => virtualKeyCode == _settings.ScrollKey;

    private void ResetScrollMode(bool clearKeyState = false)
    {
        _scrollModeActive = false;
        if (clearKeyState)
        {
            _scrollKeyDown = false;
        }

        _scrollModeUsedForScroll = false;
        _scrollWorker.SetActive(false);
        _mouseHook.UnlockCursor();
    }

    private ContextMenuStrip BuildTrayMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("\u8a2d\u5b9a", null, (_, _) => ShowSettings());
        menu.Items.Add("\u4e00\u6642\u505c\u6b62", null, (_, _) => TogglePaused()).Name = "PauseItem";
        menu.Items.Add("\u30b5\u30a4\u30f3\u30a4\u30f3\u6642\u306b\u81ea\u52d5\u8d77\u52d5", null, (_, _) => ToggleStartup()).Name = "StartupItem";
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("\u30d0\u30fc\u30b8\u30e7\u30f3\u60c5\u5831", null, (_, _) => ShowAbout());
        menu.Items.Add("\u7d42\u4e86", null, (_, _) => Shutdown());
        UpdateTrayMenu(menu);
        return menu;
    }

    private void SafetyTick()
    {
        // KeyUp is the authoritative release signal. Polling GetAsyncKeyState here
        // can falsely release scroll mode for remapped or synthetic keys.
    }

    private void CursorPinTick()
    {
        if (_shuttingDown || !_scrollModeActive || _paused || _settingsOpen)
        {
            return;
        }

        _mouseHook.EnforceCursorLock();
    }

    private void Shutdown()
    {
        if (_shuttingDown)
        {
            return;
        }

        _log.Info("Shutdown requested.");
        _shuttingDown = true;
        ResetScrollMode();
        _keyboardHook.Dispose();
        _mouseHook.Dispose();
        ExitThread();
    }

    private void UpdateTrayMenu(ContextMenuStrip? menu = null)
    {
        var contextMenu = menu ?? _notifyIcon.ContextMenuStrip;
        if (contextMenu is null)
        {
            return;
        }

        if (contextMenu.Items["PauseItem"] is ToolStripMenuItem pauseItem)
        {
            pauseItem.Checked = _paused;
        }

        if (contextMenu.Items["StartupItem"] is ToolStripMenuItem startupItem)
        {
            startupItem.Checked = _settings.StartWithWindows;
        }
    }

    private void TogglePaused()
    {
        _paused = !_paused;
        ResetScrollMode();
        _notifyIcon.Text = BuildTrayText();
        UpdateTrayMenu();
        _log.Info(_paused ? "Paused." : "Resumed.");
    }

    private void ToggleStartup()
    {
        _settings.StartWithWindows = !_settings.StartWithWindows;
        ApplyStartupSetting(_settings.StartWithWindows);
        _settingsService.Save(_settings);
        UpdateTrayMenu();
    }

    private void ShowSettings()
    {
        ResetScrollMode();

        if (_settingsForm is { IsDisposed: false })
        {
            _settingsForm.Activate();
            _settingsForm.WindowState = FormWindowState.Normal;
            return;
        }

        _settingsOpen = true;
        _settingsForm = new SettingsForm(_settings, _settingsService, _startupService, _log);
        _settingsForm.SettingsSaved += (_, newSettings) =>
        {
            ResetScrollMode();
            _settings = newSettings;
            _scrollWorker.UpdateSettings(_settings);
            _notifyIcon.Text = BuildTrayText();
            UpdateTrayMenu();
        };
        _settingsForm.FormClosed += (_, _) =>
        {
            _settingsOpen = false;
            ResetScrollMode();
        };
        _settingsForm.Show();
    }

    private void ApplyStartupSetting(bool enabled)
    {
        try
        {
            _startupService.SetEnabled(enabled);
        }
        catch (Exception ex)
        {
            _log.Error("Failed to update startup setting.", ex);
            MessageBox.Show(
                "\u81ea\u52d5\u8d77\u52d5\u306e\u8a2d\u5b9a\u3092\u66f4\u65b0\u3067\u304d\u307e\u305b\u3093\u3067\u3057\u305f\u3002",
                "GlideShifter",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private void ShowAbout()
    {
        MessageBox.Show(
            "GlideShifter 0.4.0\n\n\u6307\u5b9a\u30ad\u30fc\u3092\u62bc\u3057\u3066\u3044\u308b\u9593\u3060\u3051\u30de\u30a6\u30b9\u79fb\u52d5\u3092\u30b9\u30af\u30ed\u30fc\u30eb\u306b\u5909\u63db\u3057\u307e\u3059\u3002",
            "\u30d0\u30fc\u30b8\u30e7\u30f3\u60c5\u5831",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private string BuildTrayText()
    {
        var state = _paused ? "\u4e00\u6642\u505c\u6b62\u4e2d" : $"\u30ad\u30fc: {_settings.ScrollKeyName}";
        return $"GlideShifter - {state}";
    }

    private static Icon CreateTrayIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using (var graphics = Graphics.FromImage(bitmap))
        using (var background = new SolidBrush(Color.FromArgb(32, 84, 147)))
        using (var accent = new Pen(Color.White, 4))
        {
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);
            graphics.FillEllipse(background, 2, 2, 28, 28);
            graphics.DrawLine(accent, 10, 10, 16, 6);
            graphics.DrawLine(accent, 16, 6, 22, 10);
            graphics.DrawLine(accent, 16, 6, 16, 24);
            graphics.DrawLine(accent, 10, 20, 16, 24);
            graphics.DrawLine(accent, 16, 24, 22, 20);
        }

        var handle = bitmap.GetHicon();
        try
        {
            return (Icon)Icon.FromHandle(handle).Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(handle);
        }
    }
}
