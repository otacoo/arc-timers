using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace ArcTimers
{
    internal sealed class SettingsForm : Form
    {
        private readonly TrayApp _app;
        private readonly ToolTip _toolTip;

        private DropdownField _regionBox;
        private Label _statusLabel;
        private Button _refreshButton;
        private CardPanel _rulesCard;
        private Label _rulesHint;
        private DoubleBufferedListView _rulesList;
        private Label _rulesEmpty;
        private Button _addRuleButton;
        private Button _editRuleButton;
        private Button _removeRuleButton;
        private CheckBox _pauseCheck;
        private CheckBox _startupCheck;
        private Label _upcomingTitle;
        private Label _upcomingHint;
        private DoubleBufferedListView _upcomingList;
        private PictureBox _logo;

        private bool _loadingUi;
        private bool _refreshingUi;
        private bool _uiDirty = true;
        private bool _minimizeClosePending;

        public SettingsForm(TrayApp app)
        {
            _app = app;
            _toolTip = new ToolTip
            {
                AutoPopDelay = 8000,
                InitialDelay = 400,
                ReshowDelay = 100
            };

            Text = "ARC Timers";
            Icon = AppIcons.Get(32);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            BackColor = Theme.Background;
            Font = Theme.Body;
            ClientSize = new Size(840, 660);
            MinimumSize = new Size(740, 640);
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            ShowInTaskbar = true;
            DoubleBuffered = true;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Background,
                Padding = new Padding(20, 16, 20, 14),
                ColumnCount = 1,
                RowCount = 13
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            AddRow(root, 58f);
            AddRow(root, 8f);
            AddRow(root, 56f);
            AddRow(root, 8f);
            AddRow(root, 218f);
            AddRow(root, 6f);
            AddRow(root, 30f);
            AddRow(root, 6f);
            AddRow(root, 24f);
            AddRow(root, 4f);
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            AddRow(root, 8f);
            AddRow(root, 30f);

            Panel header = BuildHeader();
            CardPanel regionCard = BuildRegionCard();
            _rulesCard = BuildRulesCard();
            FlowLayoutPanel options = BuildOptions();
            TableLayoutPanel upcomingHeader = BuildUpcomingHeader();
            _upcomingList = BuildUpcomingList();
            TableLayoutPanel footer = BuildFooter();

            root.Controls.Add(header, 0, 0);
            root.Controls.Add(regionCard, 0, 2);
            root.Controls.Add(_rulesCard, 0, 4);
            root.Controls.Add(options, 0, 6);
            root.Controls.Add(upcomingHeader, 0, 8);
            root.Controls.Add(_upcomingList, 0, 10);
            root.Controls.Add(footer, 0, 12);

            Controls.Add(root);

            _app.ScheduleChanged += OnScheduleChanged;
            _app.ClockTick += OnClockTick;

            RefreshUi();
        }

        private static void AddRow(TableLayoutPanel panel, float height)
        {
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        }

        private Panel BuildHeader()
        {
            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Background,
                ColumnCount = 3,
                RowCount = 1,
                Margin = Padding.Empty
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 58f));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _logo = new PictureBox
            {
                Size = new Size(48, 48),
                SizeMode = PictureBoxSizeMode.StretchImage,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, 10, 0)
            };
            _logo.Image = AppIcons.Get(96).ToBitmap();

            var titles = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Background,
                Margin = Padding.Empty
            };

            var title = Ui.Label("ARC Timers", Theme.Title, Theme.Text);
            title.Location = new Point(0, 0);

            var subtitle = Ui.Label(
                "Map condition alerts for ARC Raiders",
                Theme.Subtitle,
                Theme.Muted);
            subtitle.Location = new Point(2, 35);

            titles.Controls.Add(title);
            titles.Controls.Add(subtitle);

            LinkLabel siteLink = Ui.Link("map conditions");
            siteLink.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            siteLink.Margin = new Padding(10, 6, 0, 0);
            siteLink.LinkClicked += (sender, args) =>
                Ui.OpenUrl("https://arcraiders.com/map-conditions");
            _toolTip.SetToolTip(siteLink, "Open the official ARC Raiders map conditions page");

            header.Controls.Add(_logo, 0, 0);
            header.Controls.Add(titles, 1, 0);
            header.Controls.Add(siteLink, 2, 0);
            return header;
        }

        private CardPanel BuildRegionCard()
        {
            var card = new CardPanel { Dock = DockStyle.Fill, Margin = Padding.Empty };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Padding = new Padding(14, 10, 14, 10),
                ColumnCount = 4,
                RowCount = 1
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 224f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 94f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var label = Ui.Label("REGION", Theme.SmallBold, Theme.Muted);
            label.Anchor = AnchorStyles.Left;
            label.Margin = new Padding(0, 0, 12, 0);

            _regionBox = new DropdownField
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 2, 10, 2),
                Font = Theme.Body
            };
            foreach (string key in RegionCatalog.Keys)
            {
                _regionBox.Items.Add(RegionCatalog.Name(key));
            }

            _regionBox.SelectedIndexChanged += RegionSelectionChanged;
            _toolTip.SetToolTip(_regionBox, "The ARC Raiders server region whose schedule you play on");

            _refreshButton = Ui.SecondaryButton("Refresh", 84, 30);
            _refreshButton.Margin = new Padding(0, 0, 10, 0);
            _refreshButton.Anchor = AnchorStyles.Left;
            _refreshButton.Click += (sender, args) =>
            {
                if (!_app.IsRefreshing)
                {
                    _ = _app.RefreshAsync();
                }
            };
            _toolTip.SetToolTip(_refreshButton, "Fetch the latest schedule from arcraiders.com");

            _statusLabel = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                AutoEllipsis = true,
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                BackColor = Color.Transparent,
                Margin = Padding.Empty
            };

            layout.Controls.Add(label, 0, 0);
            layout.Controls.Add(_regionBox, 1, 0);
            layout.Controls.Add(_refreshButton, 2, 0);
            layout.Controls.Add(_statusLabel, 3, 0);
            card.Controls.Add(layout);
            return card;
        }

        private CardPanel BuildRulesCard()
        {
            var card = new CardPanel { Dock = DockStyle.Fill, Margin = Padding.Empty };

            var section = Ui.Label("ALERTS", Theme.SmallBold, Theme.Muted);
            section.Location = new Point(14, 12);

            _rulesHint = new Label
            {
                AutoSize = true,
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                BackColor = Color.Transparent,
                Text = "Double-click a rule to edit",
                Location = new Point(70, 12)
            };

            _rulesList = new DoubleBufferedListView
            {
                View = View.Details,
                FullRowSelect = true,
                HideSelection = false,
                MultiSelect = false,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
                BorderStyle = BorderStyle.None,
                Font = Theme.Body,
                BackColor = Theme.Surface,
                ForeColor = Theme.Text,
                ShowItemToolTips = true,
                Location = new Point(14, 36),
                Size = new Size(600, 130)
            };
            _rulesList.Columns.Add("Event", 200);
            _rulesList.Columns.Add("Map", 220);
            _rulesList.Columns.Add("Notify before", 200);
            Ui.ThemeListView(_rulesList, true);
            _rulesList.SelectedIndexChanged += (sender, args) => UpdateRuleButtons();
            _rulesList.DoubleClick += (sender, args) => EditSelectedRule();

            _rulesEmpty = new Label
            {
                AutoSize = false,
                BackColor = Theme.Surface,
                ForeColor = Theme.Muted,
                Font = Theme.Body,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "No alerts yet." + Environment.NewLine
                       + "Click \"Add alert\" to get notified before a map event starts.",
                Visible = false
            };

            _addRuleButton = Ui.PrimaryButton("Add alert", 104, 30);
            _addRuleButton.Click += (sender, args) => ShowRuleDialog(null, false);

            _editRuleButton = Ui.SecondaryButton("Edit", 76, 30);
            _editRuleButton.Click += (sender, args) => EditSelectedRule();

            _removeRuleButton = Ui.SecondaryButton("Remove", 80, 30);
            _removeRuleButton.Click += (sender, args) => RemoveSelectedRule();

            card.Controls.Add(section);
            card.Controls.Add(_rulesHint);
            card.Controls.Add(_rulesList);
            card.Controls.Add(_rulesEmpty);
            card.Controls.Add(_addRuleButton);
            card.Controls.Add(_editRuleButton);
            card.Controls.Add(_removeRuleButton);
            card.Resize += (sender, args) => LayoutRulesCard();

            return card;
        }

        private FlowLayoutPanel BuildOptions()
        {
            var options = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Background,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 5, 0, 0),
                Margin = Padding.Empty
            };

            _pauseCheck = Ui.CheckBox("Pause alerts");
            _pauseCheck.CheckedChanged += PauseChanged;
            _toolTip.SetToolTip(_pauseCheck, "Stop all notifications without closing ARC Timers");

            _startupCheck = Ui.CheckBox("Start with Windows");
            _startupCheck.CheckedChanged += StartupChanged;
            _toolTip.SetToolTip(_startupCheck, "Launch ARC Timers quietly when you sign in to Windows");

            options.Controls.Add(_pauseCheck);
            options.Controls.Add(_startupCheck);
            return options;
        }

        private TableLayoutPanel BuildUpcomingHeader()
        {
            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Background,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 370f));
            header.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _upcomingTitle = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = Theme.SmallBold,
                ForeColor = Theme.Muted,
                BackColor = Color.Transparent,
                AutoEllipsis = true,
                Margin = Padding.Empty,
                Text = "UPCOMING"
            };

            _upcomingHint = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                BackColor = Color.Transparent,
                AutoEllipsis = true,
                Margin = Padding.Empty,
                Text = "Orange rows match your alerts - double-click to add one"
            };

            header.Controls.Add(_upcomingTitle, 0, 0);
            header.Controls.Add(_upcomingHint, 1, 0);
            return header;
        }

        private DoubleBufferedListView BuildUpcomingList()
        {
            var list = new DoubleBufferedListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                HideSelection = true,
                MultiSelect = false,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
                BorderStyle = BorderStyle.None,
                Font = Theme.Body,
                BackColor = Theme.Surface,
                ForeColor = Theme.Text,
                ShowItemToolTips = true,
                Margin = Padding.Empty
            };
            list.Columns.Add("Starts", 110);
            list.Columns.Add("In", 85);
            list.Columns.Add("Map", 200);
            list.Columns.Add("Event", 230);
            list.Columns.Add("Type", 65);
            Ui.ThemeListView(list, false);
            list.Resize += (sender, args) => FitUpcomingColumns();
            list.DoubleClick += (sender, args) => CreateRuleFromSelectedEvent();
            return list;
        }

        private TableLayoutPanel BuildFooter()
        {
            var footer = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Background,
                ColumnCount = 3,
                RowCount = 1,
                Margin = Padding.Empty
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var left = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Background,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 8, 0, 0),
                Margin = Padding.Empty
            };

            Label version = Ui.Label("v1.1.1 - unofficial fan tool", Theme.Small, Theme.Muted);
            version.Margin = new Padding(0, 0, 12, 0);

            LinkLabel githubLink = Ui.Link("GitHub repo");
            githubLink.Font = Theme.Small;
            githubLink.Margin = new Padding(0, 0, 12, 0);
            githubLink.LinkClicked += (sender, args) =>
                Ui.OpenUrl("https://github.com/otacoo/arc-timers");
            _toolTip.SetToolTip(githubLink, "https://github.com/otacoo/arc-timers");

            LinkLabel exitLink = Ui.Link("Exit");
            exitLink.Font = Theme.Small;
            exitLink.Margin = Padding.Empty;
            exitLink.LinkClicked += (sender, args) => _app.ExitApplication();
            _toolTip.SetToolTip(exitLink, "Close ARC Timers completely");

            left.Controls.Add(version);
            left.Controls.Add(githubLink);
            left.Controls.Add(exitLink);

            Button testButton = Ui.SecondaryButton("Test notification", 132, 30);
            testButton.Anchor = AnchorStyles.Right;
            testButton.Margin = new Padding(8, 0, 0, 0);
            testButton.Click += (sender, args) => _app.ShowTestNotification();
            _toolTip.SetToolTip(testButton, "Show a sample desktop notification");

            Button hideButton = Ui.PrimaryButton("Hide to tray", 118, 30);
            hideButton.Anchor = AnchorStyles.Right;
            hideButton.Margin = new Padding(8, 0, 0, 0);
            hideButton.Click += (sender, args) => Close();
            _toolTip.SetToolTip(hideButton, "Keep ARC Timers running in the notification area");

            footer.Controls.Add(left, 0, 0);
            footer.Controls.Add(testButton, 1, 0);
            footer.Controls.Add(hideButton, 2, 0);
            return footer;
        }

        private void LayoutRulesCard()
        {
            if (_rulesCard == null || _rulesList == null)
            {
                return;
            }

            const int pad = 14;
            const int top = 36;
            const int bottom = 52;

            _rulesHint.Left = Math.Max(70, _rulesCard.ClientSize.Width - _rulesHint.Width - pad);
            _rulesList.SetBounds(
                pad,
                top,
                Math.Max(100, _rulesCard.ClientSize.Width - pad * 2),
                Math.Max(48, _rulesCard.ClientSize.Height - top - bottom));

            int buttonTop = Math.Max(top + 20, _rulesCard.ClientSize.Height - 42);
            _addRuleButton.Location = new Point(pad, buttonTop);
            _editRuleButton.Location = new Point(pad + 112, buttonTop);
            _removeRuleButton.Location = new Point(pad + 196, buttonTop);

            int emptyWidth = Math.Min(430, Math.Max(220, _rulesList.Width - 60));
            _rulesEmpty.SetBounds(
                _rulesList.Left + (_rulesList.Width - emptyWidth) / 2,
                _rulesList.Top + Math.Max(0, (_rulesList.Height - 58) / 2),
                emptyWidth,
                58);
            _rulesEmpty.BringToFront();

            FitRulesColumns();
        }

        private void FitRulesColumns()
        {
            if (_rulesList == null || _rulesList.Columns.Count < 3)
            {
                return;
            }

            int width = _rulesList.ClientSize.Width - 4;
            if (width < 200)
            {
                return;
            }

            int notify = Math.Max(150, (int)(width * 0.28));
            int eventWidth = Math.Max(160, (int)(width * 0.34));
            int map = Math.Max(120, width - notify - eventWidth);

            _rulesList.Columns[0].Width = eventWidth;
            _rulesList.Columns[1].Width = map;
            _rulesList.Columns[2].Width = notify;
        }

        private void FitUpcomingColumns()
        {
            if (_upcomingList == null || _upcomingList.Columns.Count < 5)
            {
                return;
            }

            int width = _upcomingList.ClientSize.Width - 4;
            if (width < 300)
            {
                return;
            }

            int start = Math.Max(100, (int)(width * 0.14));
            int inColumn = Math.Max(96, (int)(width * 0.12));
            int type = Math.Max(62, (int)(width * 0.09));
            int rest = Math.Max(220, width - start - inColumn - type);
            int map = (int)(rest * 0.44);
            int eventWidth = rest - map;

            _upcomingList.Columns[0].Width = start;
            _upcomingList.Columns[1].Width = inColumn;
            _upcomingList.Columns[2].Width = map;
            _upcomingList.Columns[3].Width = eventWidth;
            _upcomingList.Columns[4].Width = type;
        }

        private void RefreshUi()
        {
            if (_refreshingUi || IsDisposed)
            {
                return;
            }

            _refreshingUi = true;
            try
            {
                ApplySettingsToControls();
                RebuildRulesList();
                RebuildUpcomingList();
                UpdateStatus();
                _upcomingTitle.Text = "UPCOMING - " + _app.RegionName.ToUpperInvariant();
                _uiDirty = false;
            }
            finally
            {
                _refreshingUi = false;
            }
        }

        private void ApplySettingsToControls()
        {
            bool previous = _loadingUi;
            _loadingUi = true;
            try
            {
                _regionBox.SelectedIndex = FindRegionIndex(_app.Settings.Region);
                _pauseCheck.Checked = _app.Settings.Paused;
                _startupCheck.Checked = StartupRegistrar.IsEnabled();
            }
            finally
            {
                _loadingUi = previous;
            }
        }

        private static int FindRegionIndex(string key)
        {
            for (int index = 0; index < RegionCatalog.Keys.Length; index++)
            {
                if (string.Equals(RegionCatalog.Keys[index], key, StringComparison.OrdinalIgnoreCase))
                {
                    return index;
                }
            }

            return 0;
        }

        private void RebuildRulesList()
        {
            int selected = _rulesList.SelectedIndices.Count > 0
                ? _rulesList.SelectedIndices[0]
                : 0;

            _rulesList.BeginUpdate();
            try
            {
                _rulesList.Items.Clear();
                foreach (AlertRule rule in _app.Settings.Rules)
                {
                    var item = new ListViewItem(
                        string.IsNullOrEmpty(rule.ConditionName) ? "Any event" : rule.ConditionName);
                    item.SubItems.Add(string.IsNullOrEmpty(rule.MapName) ? "Any map" : rule.MapName);
                    item.SubItems.Add(rule.DescribeLeads());
                    item.Tag = rule;
                    item.ToolTipText = "You will be notified " + rule.DescribeLeads().ToLowerInvariant() + ".";
                    _rulesList.Items.Add(item);
                }
            }
            finally
            {
                _rulesList.EndUpdate();
            }

            if (_rulesList.Items.Count > 0)
            {
                int index = Math.Min(selected, _rulesList.Items.Count - 1);
                _rulesList.Items[index].Selected = true;
                _rulesList.Items[index].Focused = true;
                _rulesList.EnsureVisible(index);
            }

            bool empty = _rulesList.Items.Count == 0;
            _rulesEmpty.Visible = empty;
            if (empty)
            {
                _rulesEmpty.BringToFront();
            }

            UpdateRuleButtons();
            FitRulesColumns();
        }

        private void RebuildUpcomingList()
        {
            int topIndex = 0;
            try
            {
                if (_upcomingList.TopItem != null)
                {
                    topIndex = _upcomingList.TopItem.Index;
                }
            }
            catch
            {
            }

            DateTime now = DateTime.UtcNow;
            _upcomingList.BeginUpdate();
            try
            {
                _upcomingList.Items.Clear();
                List<MapCondition> events = _app.GetUpcomingEvents(150);
                foreach (MapCondition condition in events)
                {
                    var item = new ListViewItem(Ui.TimeText(condition.StartUtc.ToLocalTime()));
                    item.SubItems.Add(Ui.InText(condition, now));
                    item.SubItems.Add(condition.MapName);
                    item.SubItems.Add(condition.ConditionName);
                    item.SubItems.Add(Ui.SeverityText(condition.Severity));

                    bool matched = AlertEngine.IsCovered(condition, _app.Settings.Rules);
                    Font rowFont = matched ? Theme.BodyBold : Theme.Body;
                    Color rowColor = matched ? Theme.MatchText : Theme.Text;
                    item.Font = rowFont;
                    item.ForeColor = rowColor;
                    item.UseItemStyleForSubItems = true;

                    foreach (ListViewItem.ListViewSubItem subItem in item.SubItems)
                    {
                        subItem.Font = rowFont;
                        subItem.ForeColor = rowColor;
                    }

                    item.Tag = condition;
                    item.ToolTipText =
                        condition.ConditionName + " on " + condition.MapName + Environment.NewLine
                        + "Starts " + condition.StartUtc.ToLocalTime().ToString("ddd HH:mm")
                        + ", ends " + condition.EndUtc.ToLocalTime().ToString("HH:mm");
                    _upcomingList.Items.Add(item);
                }
            }
            finally
            {
                _upcomingList.EndUpdate();
            }

            if (topIndex > 0 && _upcomingList.Items.Count > 0)
            {
                try
                {
                    _upcomingList.TopItem = _upcomingList.Items[
                        Math.Min(topIndex, _upcomingList.Items.Count - 1)];
                }
                catch
                {
                }
            }

            FitUpcomingColumns();
        }

        private void UpdateCountdowns()
        {
            DateTime now = DateTime.UtcNow;
            var changed = new List<KeyValuePair<ListViewItem, string>>();

            foreach (ListViewItem item in _upcomingList.Items)
            {
                var condition = item.Tag as MapCondition;
                if (condition == null || item.SubItems.Count < 2)
                {
                    continue;
                }

                string text = Ui.InText(condition, now);
                if (!string.Equals(item.SubItems[1].Text, text, StringComparison.Ordinal))
                {
                    changed.Add(new KeyValuePair<ListViewItem, string>(item, text));
                }
            }

            if (changed.Count == 0)
            {
                return;
            }

            _upcomingList.BeginUpdate();
            try
            {
                foreach (var update in changed)
                {
                    update.Key.SubItems[1].Text = update.Value;
                }
            }
            finally
            {
                _upcomingList.EndUpdate();
            }
        }

        private void UpdateStatus()
        {
            _statusLabel.Text = _app.StatusText;
            _statusLabel.ForeColor = _app.StatusIsError ? Theme.Danger : Theme.Muted;
            _refreshButton.Enabled = !_app.IsRefreshing;
        }

        private void UpdateRuleButtons()
        {
            bool hasSelection = _rulesList != null && _rulesList.SelectedIndices.Count > 0;
            _editRuleButton.Enabled = hasSelection;
            _removeRuleButton.Enabled = hasSelection;
        }

        private void OnScheduleChanged(object sender, EventArgs e)
        {
            _uiDirty = true;
            if (Visible)
            {
                RefreshUi();
            }
        }

        private void OnClockTick(object sender, EventArgs e)
        {
            if (!Visible)
            {
                return;
            }

            if (_uiDirty)
            {
                RefreshUi();
                return;
            }

            UpdateCountdowns();
            UpdateStatus();
        }

        private void RegionSelectionChanged(object sender, EventArgs e)
        {
            if (_loadingUi)
            {
                return;
            }

            int index = _regionBox.SelectedIndex;
            if (index < 0 || index >= RegionCatalog.Keys.Length)
            {
                return;
            }

            string key = RegionCatalog.Keys[index];
            if (string.Equals(key, _app.Settings.Region, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _app.Settings.Region = key;
            _app.NotifySettingsChanged();
        }

        private void PauseChanged(object sender, EventArgs e)
        {
            if (_loadingUi || _app.Settings.Paused == _pauseCheck.Checked)
            {
                return;
            }

            _app.Settings.Paused = _pauseCheck.Checked;
            _app.NotifySettingsChanged();
        }

        private void StartupChanged(object sender, EventArgs e)
        {
            if (_loadingUi)
            {
                return;
            }

            try
            {
                StartupRegistrar.SetEnabled(_startupCheck.Checked);
            }
            catch (Exception ex)
            {
                bool previous = _loadingUi;
                _loadingUi = true;
                try
                {
                    _startupCheck.Checked = !_startupCheck.Checked;
                }
                finally
                {
                    _loadingUi = previous;
                }

                MessageBox.Show(
                    this,
                    "Could not update the Windows startup setting." + Environment.NewLine
                    + Environment.NewLine + ex.Message,
                    "ARC Timers",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        private void ShowRuleDialog(AlertRule initial, bool edit)
        {
            AlertRule seed = initial;
            if (seed == null)
            {
                seed = new AlertRule
                {
                    LeadMinutes = new List<int> { 10, 5, 1 }
                };
            }

            using (var dialog = new RuleForm(
                       _app.KnownMaps,
                       _app.KnownConditions,
                       seed,
                       edit ? "Edit alert" : "New alert"))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result == null)
                {
                    return;
                }

                if (edit)
                {
                    int index = _rulesList.SelectedIndices.Count > 0
                        ? _rulesList.SelectedIndices[0]
                        : -1;

                    if (index < 0 || index >= _app.Settings.Rules.Count)
                    {
                        return;
                    }

                    _app.Settings.Rules[index] = dialog.Result;
                }
                else
                {
                    _app.Settings.Rules.Add(dialog.Result);
                }

                _app.NotifySettingsChanged();
            }
        }

        private void EditSelectedRule()
        {
            int index = _rulesList.SelectedIndices.Count > 0
                ? _rulesList.SelectedIndices[0]
                : -1;

            if (index < 0 || index >= _app.Settings.Rules.Count)
            {
                return;
            }

            ShowRuleDialog(_app.Settings.Rules[index].Clone(), true);
        }

        private void RemoveSelectedRule()
        {
            int index = _rulesList.SelectedIndices.Count > 0
                ? _rulesList.SelectedIndices[0]
                : -1;

            if (index < 0 || index >= _app.Settings.Rules.Count)
            {
                return;
            }

            AlertRule rule = _app.Settings.Rules[index];
            string target = string.IsNullOrEmpty(rule.ConditionName)
                ? "every event"
                : rule.ConditionName;

            DialogResult answer = MessageBox.Show(
                this,
                "Remove the alert for " + target + "?" + Environment.NewLine + Environment.NewLine
                + "You can add it again at any time.",
                "Remove alert",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);

            if (answer != DialogResult.Yes)
            {
                return;
            }

            _app.Settings.Rules.RemoveAt(index);
            _app.NotifySettingsChanged();
        }

        private void CreateRuleFromSelectedEvent()
        {
            if (_upcomingList.SelectedItems.Count == 0)
            {
                return;
            }

            var condition = _upcomingList.SelectedItems[0].Tag as MapCondition;
            if (condition == null)
            {
                return;
            }

            ShowRuleDialog(
                new AlertRule
                {
                    MapName = condition.MapName,
                    ConditionName = condition.ConditionName,
                    LeadMinutes = new List<int> { 10, 5, 1 }
                },
                false);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.ApplyTitleBarTheme(this);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            NativeMethods.ApplyTitleBarTheme(this);
            if (_uiDirty)
            {
                RefreshUi();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Visible
                && WindowState == FormWindowState.Minimized
                && !_minimizeClosePending)
            {
                _minimizeClosePending = true;
                BeginInvoke(new MethodInvoker(() =>
                {
                    if (!IsDisposed)
                    {
                        Close();
                    }
                }));
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_app.IsExiting && e.CloseReason == CloseReason.UserClosing)
            {
                _app.OnSettingsHidden();
            }

            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _app.ScheduleChanged -= OnScheduleChanged;
                _app.ClockTick -= OnClockTick;
                _toolTip.Dispose();

                if (_logo != null && _logo.Image != null)
                {
                    Image image = _logo.Image;
                    _logo.Image = null;
                    image.Dispose();
                }
            }

            base.Dispose(disposing);
        }

    }
}
