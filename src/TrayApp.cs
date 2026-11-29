using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ArcTimers
{
    internal sealed class TrayApp : ApplicationContext
    {
        private const int TickIntervalMs = 5000;
        private const int DefaultRefreshIntervalMs = 15 * 60 * 1000;
        private const int RetryRefreshIntervalMs = 2 * 60 * 1000;
        private const int BubbleGapMs = 700;

        private readonly AppSettings _settings;
        private readonly AppState _state;
        private readonly ArcApi _api;
        private readonly EventWaitHandle _showSignal;
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _menu;
        private readonly ToolStripMenuItem _nextItem;
        private readonly ToolStripMenuItem _pauseItem;
        private readonly ToolStripMenuItem _refreshItem;
        private readonly System.Windows.Forms.Timer _tickTimer;
        private readonly System.Windows.Forms.Timer _refreshTimer;
        private readonly System.Windows.Forms.Timer _bubbleGapTimer;
        private readonly Queue<NotificationMessage> _bubbles = new Queue<NotificationMessage>();
        private readonly SortedSet<string> _knownMaps =
            new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly SortedSet<string> _knownConditions =
            new SortedSet<string>(StringComparer.OrdinalIgnoreCase);

        private List<MapCondition> _conditions = new List<MapCondition>();
        private SettingsForm _settingsForm;
        private NotificationBubble _currentBubble;
        private DateTime? _lastSuccessUtc;
        private string _lastError;
        private bool _refreshing;
        private bool _exiting;
        private bool _cleanedUp;
        private bool _usingCache;
        private volatile bool _resumeRequested;
        private volatile bool _themeCheckRequested;
        private bool _themeRefreshPending;
        private SynchronizationContext _uiContext;
        private int _tickCount;

        public event EventHandler ScheduleChanged;
        public event EventHandler ClockTick;

        public TrayApp(EventWaitHandle showSignal)
        {
            Theme.Initialize();

            _showSignal = showSignal;
            FirstRun = !SettingsStore.Exists;
            _settings = SettingsStore.Load();
            _state = StateStore.Load();
            _api = new ArcApi();

            RebuildKnownLists();
            LoadCachedSchedule();

            _menu = BuildMenu(out _nextItem, out _pauseItem, out _refreshItem);
            _menu.Renderer = new ThemedMenuRenderer();

            _notifyIcon = new NotifyIcon
            {
                Icon = AppIcons.Get(SystemInformation.SmallIconSize.Width),
                Text = "ARC Timers",
                Visible = true,
                ContextMenuStrip = _menu
            };
            _notifyIcon.MouseDoubleClick += (sender, args) =>
            {
                if (args.Button == MouseButtons.Left)
                {
                    ShowSettings();
                }
            };

            _tickTimer = new System.Windows.Forms.Timer { Interval = TickIntervalMs };
            _tickTimer.Tick += (sender, args) => OnTick();
            _tickTimer.Start();

            _refreshTimer = new System.Windows.Forms.Timer { Interval = DefaultRefreshIntervalMs };
            _refreshTimer.Tick += (sender, args) =>
            {
                if (!_refreshing)
                {
                    _ = RefreshAsync();
                }
            };
            _refreshTimer.Start();

            _bubbleGapTimer = new System.Windows.Forms.Timer { Interval = BubbleGapMs };
            _bubbleGapTimer.Tick += (sender, args) =>
            {
                _bubbleGapTimer.Stop();
                ShowNextBubble();
            };

            Application.Idle += OnFirstIdle;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

            UpdateTrayText();
            Log.Info("ARC Timers started. Region: " + _settings.Region);
        }

        public bool FirstRun { get; private set; }

        public bool IsExiting
        {
            get { return _exiting; }
        }

        public bool IsRefreshing
        {
            get { return _refreshing; }
        }

        public AppSettings Settings
        {
            get { return _settings; }
        }

        public string RegionName
        {
            get { return RegionCatalog.Name(_settings.Region); }
        }

        public List<string> KnownMaps
        {
            get { return _knownMaps.ToList(); }
        }

        public List<string> KnownConditions
        {
            get { return _knownConditions.ToList(); }
        }

        public string StatusText
        {
            get
            {
                if (_refreshing)
                {
                    return "Refreshing...";
                }

                if (!string.IsNullOrEmpty(_lastError))
                {
                    return _lastSuccessUtc.HasValue
                        ? "Offline - cached " + _lastSuccessUtc.Value.ToLocalTime().ToString("HH:mm")
                        : "Offline - retrying";
                }

                if (_lastSuccessUtc.HasValue)
                {
                    if (_usingCache)
                    {
                        return "Cached " + _lastSuccessUtc.Value.ToLocalTime().ToString("HH:mm");
                    }

                    return "Updated " + _lastSuccessUtc.Value.ToLocalTime().ToString("HH:mm")
                           + " - " + UpcomingCount.ToString(CultureInfo.InvariantCulture) + " upcoming";
                }

                return "Loading schedule...";
            }
        }

        public bool StatusIsError
        {
            get { return !string.IsNullOrEmpty(_lastError) && !_refreshing; }
        }

        public int UpcomingCount
        {
            get
            {
                DateTime now = DateTime.UtcNow;
                return _conditions.Count(condition =>
                    string.Equals(condition.Region, _settings.Region, StringComparison.OrdinalIgnoreCase)
                    && condition.StartUtc > now);
            }
        }

        public List<MapCondition> GetUpcomingEvents(int maxCount)
        {
            DateTime now = DateTime.UtcNow;
            return _conditions
                .Where(condition =>
                    string.Equals(condition.Region, _settings.Region, StringComparison.OrdinalIgnoreCase)
                    && condition.EndUtc > now)
                .OrderBy(condition => condition.StartUtc)
                .Take(maxCount)
                .ToList();
        }

        private void OnFirstIdle(object sender, EventArgs e)
        {
            Application.Idle -= OnFirstIdle;
            _uiContext = SynchronizationContext.Current;

            if (_exiting)
            {
                return;
            }

            if (_themeCheckRequested)
            {
                _themeCheckRequested = false;
                HandleSystemThemeCheck();
            }

            _ = RefreshAsync();
        }

        private ContextMenuStrip BuildMenu(
            out ToolStripMenuItem nextItem,
            out ToolStripMenuItem pauseItem,
            out ToolStripMenuItem refreshItem)
        {
            var menu = new ContextMenuStrip();

            var openItem = new ToolStripMenuItem("Open ARC Timers");
            openItem.Font = new Font(openItem.Font, FontStyle.Bold);
            openItem.Click += (sender, args) => ShowSettings();

            nextItem = new ToolStripMenuItem("Loading schedule...") { Enabled = false };

            pauseItem = new ToolStripMenuItem("Pause alerts");
            pauseItem.Click += (sender, args) => TogglePause();

            refreshItem = new ToolStripMenuItem("Refresh schedule");
            refreshItem.Click += (sender, args) =>
            {
                if (!_refreshing)
                {
                    _ = RefreshAsync();
                }
            };

            var exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += (sender, args) => ExitThread();

            menu.Items.Add(openItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(nextItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(pauseItem);
            menu.Items.Add(refreshItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);
            menu.Opening += (sender, args) => SyncMenu();

            return menu;
        }

        private void LoadCachedSchedule()
        {
            DateTime fetchedUtc;
            string cached = ConditionsCache.Load(out fetchedUtc);
            if (string.IsNullOrEmpty(cached))
            {
                return;
            }

            try
            {
                _conditions = _api.Parse(cached);
                _lastSuccessUtc = fetchedUtc;
                _usingCache = true;
                RebuildKnownLists();
                Log.Info("Loaded " + _conditions.Count + " cached condition entries.");
            }
            catch (Exception ex)
            {
                Log.Warn("Cached schedule could not be parsed: " + ex.Message);
            }
        }

        private void RebuildKnownLists()
        {
            _knownMaps.Clear();
            _knownConditions.Clear();

            foreach (string map in Defaults.Maps)
            {
                _knownMaps.Add(map);
            }

            foreach (string condition in Defaults.Conditions)
            {
                _knownConditions.Add(condition);
            }

            foreach (MapCondition item in _conditions)
            {
                if (!string.IsNullOrEmpty(item.MapName))
                {
                    _knownMaps.Add(item.MapName);
                }

                if (!string.IsNullOrEmpty(item.ConditionName))
                {
                    _knownConditions.Add(item.ConditionName);
                }
            }
        }

        public async Task RefreshAsync()
        {
            if (_exiting || _refreshing)
            {
                return;
            }

            _refreshing = true;
            RaiseScheduleChanged();

            try
            {
                string raw = await _api.DownloadAsync();

                if (_exiting)
                {
                    return;
                }

                List<MapCondition> parsed = _api.Parse(raw);
                if (_exiting)
                {
                    return;
                }

                _conditions = parsed;
                _lastSuccessUtc = DateTime.UtcNow;
                _lastError = null;
                _usingCache = false;
                _refreshTimer.Interval = DefaultRefreshIntervalMs;
                ConditionsCache.Save(raw);
                RebuildKnownLists();
                Log.Info("Schedule refreshed. " + parsed.Count + " condition entries.");
                ProcessDueNotifications();
            }
            catch (Exception ex)
            {
                if (!_exiting)
                {
                    _lastError = DescribeError(ex);
                    _refreshTimer.Interval = RetryRefreshIntervalMs;
                    Log.Error("Schedule refresh failed.", ex);
                }
            }
            finally
            {
                _refreshing = false;
                if (!_exiting)
                {
                    UpdateTrayText();
                    RaiseScheduleChanged();
                }
            }
        }

        private static string DescribeError(Exception exception)
        {
            if (exception is TaskCanceledException)
            {
                return "Request timed out";
            }

            if (exception is HttpRequestException)
            {
                return "Can't reach arcraiders.com";
            }

            return "Update failed";
        }

        private void OnTick()
        {
            if (_exiting)
            {
                return;
            }

            try
            {
                if (_showSignal != null && _showSignal.WaitOne(0))
                {
                    ShowSettings();
                }
            }
            catch
            {
            }

            if (_resumeRequested)
            {
                _resumeRequested = false;
                _ = RefreshAsync();
            }

            if (_themeCheckRequested)
            {
                _themeCheckRequested = false;
                HandleSystemThemeCheck();
            }

            if (_themeRefreshPending)
            {
                TryApplyPendingThemeRefresh();
            }

            ProcessDueNotifications();

            _tickCount++;
            if (_tickCount % 6 == 0)
            {
                UpdateTrayText();
                EventHandler handler = ClockTick;
                if (handler != null)
                {
                    try
                    {
                        handler(this, EventArgs.Empty);
                    }
                    catch (Exception ex)
                    {
                        Log.Error("Clock refresh failed.", ex);
                    }
                }
            }
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume)
            {
                _resumeRequested = true;
            }
        }

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category != UserPreferenceCategory.General
                && e.Category != UserPreferenceCategory.Color
                && e.Category != UserPreferenceCategory.VisualStyle)
            {
                return;
            }

            SynchronizationContext context = _uiContext;
            if (context == null)
            {
                _themeCheckRequested = true;
                return;
            }

            context.Post(delegate { HandleSystemThemeCheck(); }, null);
        }

        private void HandleSystemThemeCheck()
        {
            if (_exiting)
            {
                return;
            }

            if (Theme.RefreshFromSystem())
            {
                Log.Info("Windows app theme changed to " + (Theme.IsDark ? "dark" : "light") + ".");
                _themeRefreshPending = true;
                TryApplyPendingThemeRefresh();
            }
        }

        private void TryApplyPendingThemeRefresh()
        {
            if (_exiting || !_themeRefreshPending)
            {
                return;
            }

            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                _themeRefreshPending = false;
                return;
            }

            if (!_settingsForm.Visible)
            {
                SettingsForm hiddenForm = _settingsForm;
                _settingsForm = null;
                try
                {
                    hiddenForm.Dispose();
                }
                catch
                {
                }

                _themeRefreshPending = false;
                return;
            }

            if (!_settingsForm.Enabled)
            {
                // A modal dialog is open. Rebuild once it closes.
                return;
            }

            Rectangle bounds = _settingsForm.Bounds;
            SettingsForm oldForm = _settingsForm;
            _settingsForm = null;
            try
            {
                oldForm.Dispose();
            }
            catch
            {
            }

            ShowSettingsAt(bounds);
            _themeRefreshPending = false;
        }

        private void ProcessDueNotifications()
        {
            if (_exiting
                || _settings.Paused
                || _settings.Rules.Count == 0
                || _conditions.Count == 0)
            {
                return;
            }

            List<DueAlert> due;
            try
            {
                due = AlertEngine.FindDue(
                    _conditions,
                    _settings.Rules,
                    _settings.Region,
                    DateTime.UtcNow,
                    _state.IsNotified);
            }
            catch (Exception ex)
            {
                Log.Error("Could not evaluate due alerts.", ex);
                return;
            }

            if (due.Count == 0)
            {
                return;
            }

            foreach (DueAlert alert in due)
            {
                foreach (int lead in alert.LeadsToMark)
                {
                    _state.MarkNotified(AlertEngine.NotificationKey(alert.Condition, lead));
                }
            }

            StateStore.Save(_state);

            foreach (DueAlert alert in due)
            {
                EnqueueEventNotification(alert.Condition, alert.LeadMinutes);
            }
        }

        private void EnqueueEventNotification(MapCondition condition, int leadMinutes)
        {
            DateTime now = DateTime.UtcNow;
            DateTime startLocal = condition.StartUtc.ToLocalTime();
            double minutesRemaining = (condition.StartUtc - now).TotalMinutes;

            string timing;
            if (minutesRemaining <= 0)
            {
                timing = "Starting now";
            }
            else if (minutesRemaining < 1)
            {
                timing = "Starts in less than a minute";
            }
            else
            {
                int rounded = (int)Math.Ceiling(minutesRemaining);
                timing = "Starts in " + rounded.ToString(CultureInfo.InvariantCulture)
                         + (rounded == 1 ? " minute" : " minutes");
            }

            string detail = condition.MapName + " - " + startLocal.ToString("HH:mm") + " local";
            string severity = Ui.SeverityText(condition.Severity);
            if (severity.Length > 0)
            {
                detail += " - " + severity + " event";
            }

            if (leadMinutes == 0 && minutesRemaining <= 0)
            {
                Log.Info("Start alert: " + condition.ConditionName + " on " + condition.MapName);
            }

            EnqueueBubble(new NotificationMessage(condition.ConditionName, timing, detail));
        }

        private void EnqueueBubble(NotificationMessage message)
        {
            if (_exiting || message == null)
            {
                return;
            }

            _bubbles.Enqueue(message);
            if (_currentBubble == null && !_bubbleGapTimer.Enabled)
            {
                ShowNextBubble();
            }
        }

        private void ShowNextBubble()
        {
            if (_exiting || _currentBubble != null || _bubbles.Count == 0)
            {
                return;
            }

            NotificationMessage message = _bubbles.Dequeue();
            var bubble = new NotificationBubble(
                message.Title,
                message.Timing,
                message.Detail,
                ShowSettings);

            _currentBubble = bubble;
            bubble.FormClosed += (sender, args) =>
            {
                if (ReferenceEquals(_currentBubble, bubble))
                {
                    _currentBubble = null;
                }

                if (_exiting)
                {
                    return;
                }

                if (_bubbles.Count > 0 && !_bubbleGapTimer.Enabled)
                {
                    _bubbleGapTimer.Stop();
                    _bubbleGapTimer.Start();
                }
            };

            bubble.Show();
        }

        private void ClearBubbles()
        {
            _bubbles.Clear();
            _bubbleGapTimer.Stop();

            NotificationBubble bubble = _currentBubble;
            _currentBubble = null;
            if (bubble != null && !bubble.IsDisposed)
            {
                bubble.Close();
            }
        }

        public void ShowTestNotification()
        {
            EnqueueBubble(new NotificationMessage(
                "Test alert",
                "Notifications are working",
                "Alerts appear here, above the notification area."));
        }

        public void NotifySettingsChanged()
        {
            if (_exiting)
            {
                return;
            }

            SettingsStore.Save(_settings);
            ProcessDueNotifications();
            UpdateTrayText();
            _pauseItem.Checked = _settings.Paused;
            RaiseScheduleChanged();
        }

        private void TogglePause()
        {
            _settings.Paused = !_settings.Paused;
            if (_settings.Paused)
            {
                ClearBubbles();
            }

            SettingsStore.Save(_settings);

            if (!_settings.Paused)
            {
                ProcessDueNotifications();
            }

            UpdateTrayText();
            _pauseItem.Checked = _settings.Paused;
            RaiseScheduleChanged();
        }

        private void SyncMenu()
        {
            _pauseItem.Checked = _settings.Paused;
            _pauseItem.Text = _settings.Paused ? "Resume alerts" : "Pause alerts";
            _refreshItem.Enabled = !_refreshing;
            _refreshItem.Text = _refreshing ? "Refreshing..." : "Refresh schedule";

            if (_settings.Paused)
            {
                _nextItem.Text = "Alerts are paused";
            }
            else if (_settings.Rules.Count == 0)
            {
                _nextItem.Text = "No alerts configured";
            }
            else if (_conditions.Count == 0)
            {
                _nextItem.Text = "Waiting for the schedule";
            }
            else
            {
                MapCondition next = AlertEngine.FindNext(
                    _conditions,
                    _settings.Rules,
                    _settings.Region,
                    DateTime.UtcNow);

                _nextItem.Text = next == null
                    ? "No matching events scheduled"
                    : "Next: " + next.ConditionName + " - " + next.MapName
                      + " at " + next.StartUtc.ToLocalTime().ToString("HH:mm");
            }
        }

        private void UpdateTrayText()
        {
            if (_exiting)
            {
                return;
            }

            string text;
            if (_settings.Paused)
            {
                text = "ARC Timers - alerts paused";
            }
            else if (_settings.Rules.Count == 0)
            {
                text = "ARC Timers - no alerts set";
            }
            else if (_conditions.Count == 0)
            {
                text = "ARC Timers - waiting for schedule";
            }
            else
            {
                MapCondition next = AlertEngine.FindNext(
                    _conditions,
                    _settings.Rules,
                    _settings.Region,
                    DateTime.UtcNow);

                text = next == null
                    ? "ARC Timers - no upcoming alerts"
                    : "ARC Timers - " + next.ConditionName + " in "
                      + Ui.ShortCountdown(next.StartUtc - DateTime.UtcNow);
            }

            _notifyIcon.Text = Ui.Truncate(text, 63);
        }

        public void ExitApplication()
        {
            if (!_exiting)
            {
                ExitThread();
            }
        }

        public void ShowSettings()
        {
            if (_exiting)
            {
                return;
            }

            if (Theme.RefreshFromSystem())
            {
                Log.Info("Windows app theme changed to " + (Theme.IsDark ? "dark" : "light") + ".");
                _themeRefreshPending = true;
                TryApplyPendingThemeRefresh();
            }

            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                _settingsForm = CreateSettingsForm();
            }

            if (!_settingsForm.Visible)
            {
                _settingsForm.Show();
            }

            if (_settingsForm.WindowState == FormWindowState.Minimized)
            {
                _settingsForm.WindowState = FormWindowState.Normal;
            }

            ForceSettingsForeground(_settingsForm);
            Log.Info("Settings window opened.");
        }

        private SettingsForm CreateSettingsForm()
        {
            var form = new SettingsForm(this);
            form.FormClosed += (sender, args) =>
            {
                if (ReferenceEquals(_settingsForm, form))
                {
                    _settingsForm = null;
                }
            };
            return form;
        }

        private void ShowSettingsAt(Rectangle bounds)
        {
            if (_exiting)
            {
                return;
            }

            SettingsForm form = CreateSettingsForm();
            bool onScreen = false;
            foreach (Screen screen in Screen.AllScreens)
            {
                if (screen.WorkingArea.IntersectsWith(bounds))
                {
                    onScreen = true;
                    break;
                }
            }

            if (onScreen)
            {
                form.StartPosition = FormStartPosition.Manual;
                form.Bounds = bounds;
            }

            _settingsForm = form;
            form.Show();
            if (form.WindowState == FormWindowState.Minimized)
            {
                form.WindowState = FormWindowState.Normal;
            }

            ForceSettingsForeground(form);
        }

        private static void ForceSettingsForeground(Form form)
        {
            if (form == null || form.IsDisposed)
            {
                return;
            }

            IntPtr handle = form.Handle;
            IntPtr foreground = NativeMethods.GetForegroundWindow();
            uint foregroundProcess;
            uint foregroundThread = foreground == IntPtr.Zero
                ? 0
                : NativeMethods.GetWindowThreadProcessId(foreground, out foregroundProcess);
            uint currentThread = NativeMethods.GetCurrentThreadId();
            bool attached = false;

            try
            {
                if (foregroundThread != 0 && foregroundThread != currentThread)
                {
                    attached = NativeMethods.AttachThreadInput(
                        currentThread,
                        foregroundThread,
                        true);
                }

                NativeMethods.ShowWindow(handle, NativeMethods.SwRestore);
                bool wasTopMost = form.TopMost;
                form.TopMost = true;
                form.Activate();
                NativeMethods.BringWindowToTop(handle);
                NativeMethods.SetForegroundWindow(handle);
                NativeMethods.SetFocus(handle);
                form.TopMost = wasTopMost;
                form.BringToFront();

                if (NativeMethods.GetForegroundWindow() != handle)
                {
                    NativeMethods.SwitchToThisWindow(handle, true);
                }
            }
            catch
            {
                try
                {
                    form.Activate();
                    form.BringToFront();
                }
                catch
                {
                }
            }
            finally
            {
                if (attached)
                {
                    NativeMethods.AttachThreadInput(currentThread, foregroundThread, false);
                }
            }

            try
            {
                form.BeginInvoke(new MethodInvoker(() =>
                {
                    if (!form.IsDisposed)
                    {
                        form.Activate();
                        form.BringToFront();
                        NativeMethods.SetForegroundWindow(form.Handle);
                    }
                }));
            }
            catch
            {
            }
        }

        public void OnSettingsHidden()
        {
            if (_exiting || _settings.TrayHintShown)
            {
                return;
            }

            _settings.TrayHintShown = true;
            SettingsStore.Save(_settings);
            EnqueueBubble(new NotificationMessage(
                "Still running",
                "ARC Timers is in the notification area",
                "Double-click the tray icon to reopen."));
        }

        private void RaiseScheduleChanged()
        {
            if (_exiting)
            {
                return;
            }

            EventHandler handler = ScheduleChanged;
            if (handler == null)
            {
                return;
            }

            try
            {
                handler(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                Log.Error("Could not refresh the settings window.", ex);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Cleanup();
            }

            base.Dispose(disposing);
        }

        private void Cleanup()
        {
            if (_cleanedUp)
            {
                return;
            }

            _cleanedUp = true;
            _exiting = true;

            try
            {
                Application.Idle -= OnFirstIdle;
                SystemEvents.PowerModeChanged -= OnPowerModeChanged;
                SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            }
            catch
            {
            }

            _uiContext = null;

            _tickTimer.Stop();
            _refreshTimer.Stop();
            _bubbleGapTimer.Stop();
            ClearBubbles();
            _tickTimer.Dispose();
            _refreshTimer.Dispose();
            _bubbleGapTimer.Dispose();

            SettingsStore.Save(_settings);
            StateStore.Save(_state);

            try
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
            }
            catch
            {
            }

            try
            {
                _menu.Dispose();
            }
            catch
            {
            }

            if (_settingsForm != null)
            {
                try
                {
                    SettingsForm form = _settingsForm;
                    _settingsForm = null;
                    form.Dispose();
                }
                catch
                {
                }
            }

            try
            {
                _api.Dispose();
            }
            catch
            {
            }
        }

        private sealed class NotificationMessage
        {
            public string Title { get; private set; }
            public string Timing { get; private set; }
            public string Detail { get; private set; }

            public NotificationMessage(string title, string timing, string detail)
            {
                Title = title;
                Timing = timing;
                Detail = detail;
            }
        }
    }
}
