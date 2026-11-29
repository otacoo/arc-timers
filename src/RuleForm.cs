using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace ArcTimers
{
    internal sealed class RuleForm : Form
    {
        private readonly DropdownField _mapBox;
        private readonly DropdownField _eventBox;
        private readonly TextBox _leadBox;
        private readonly Label _previewLabel;
        private readonly Label _errorLabel;

        public AlertRule Result { get; private set; }

        public RuleForm(
            IEnumerable<string> maps,
            IEnumerable<string> conditions,
            AlertRule initial,
            string heading)
        {
            AlertRule seed = initial == null ? new AlertRule() : initial.Clone();

            Text = heading + " - ARC Timers";
            Icon = AppIcons.Get(32);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            BackColor = Theme.Surface;
            Font = Theme.Body;
            ClientSize = new Size(520, 404);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;

            var title = Ui.Label(heading, Theme.DialogTitle, Theme.Text);
            title.Location = new Point(24, 16);

            var subtitle = Ui.Label(
                "Choose what to watch and how early you want to know.",
                Theme.Subtitle,
                Theme.Muted);
            subtitle.Location = new Point(26, 50);

            var mapLabel = Ui.Label("MAP", Theme.SmallBold, Theme.Muted);
            mapLabel.Location = new Point(24, 88);

            _mapBox = new DropdownField
            {
                Location = new Point(24, 105),
                Width = 220,
                Height = 30,
                Font = Theme.Body
            };

            var eventLabel = Ui.Label("EVENT", Theme.SmallBold, Theme.Muted);
            eventLabel.Location = new Point(270, 88);

            _eventBox = new DropdownField
            {
                Location = new Point(270, 105),
                Width = 226,
                Height = 30,
                Font = Theme.Body
            };

            var leadLabel = Ui.Label("NOTIFY ME BEFORE IT STARTS", Theme.SmallBold, Theme.Muted);
            leadLabel.Location = new Point(24, 148);

            _leadBox = new TextBox
            {
                Location = new Point(24, 166),
                Width = 472,
                Font = Theme.Body,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Theme.InputSurface,
                ForeColor = Theme.Text
            };

            var hint = new Label
            {
                Location = new Point(24, 197),
                Size = new Size(472, 34),
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                BackColor = Color.Transparent,
                Text = "Minutes before the event starts. Use commas for more than one alert, "
                       + "for example 10, 5, 1. Use 0 to be notified when it starts."
            };

            var preview = new CardPanel
            {
                Location = new Point(24, 237),
                Size = new Size(472, 68),
                BackColor = Theme.AccentSoft
            };

            _previewLabel = new Label
            {
                Location = new Point(12, 10),
                Size = new Size(448, 48),
                Font = Theme.Body,
                ForeColor = Theme.Text,
                BackColor = Color.Transparent
            };

            preview.Controls.Add(_previewLabel);

            _errorLabel = new Label
            {
                Location = new Point(24, 315),
                Size = new Size(472, 20),
                Font = Theme.Small,
                ForeColor = Theme.Danger,
                BackColor = Color.Transparent,
                Text = string.Empty
            };

            var saveButton = Ui.PrimaryButton("Save alert", 120, 32);
            saveButton.Location = new Point(376, 352);
            saveButton.Click += SaveClicked;

            var cancelButton = Ui.SecondaryButton("Cancel", 80, 32);
            cancelButton.Location = new Point(288, 352);
            cancelButton.DialogResult = DialogResult.Cancel;

            AcceptButton = saveButton;
            CancelButton = cancelButton;

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(mapLabel);
            Controls.Add(_mapBox);
            Controls.Add(eventLabel);
            Controls.Add(_eventBox);
            Controls.Add(leadLabel);
            Controls.Add(_leadBox);
            Controls.Add(hint);
            Controls.Add(preview);
            Controls.Add(_errorLabel);
            Controls.Add(saveButton);
            Controls.Add(cancelButton);

            PopulateChoices(maps, conditions, seed);
            _leadBox.Text = seed.NormalizedLeads().Count == 0
                ? "10, 5, 1"
                : string.Join(", ", seed.NormalizedLeads()
                    .Select(value => value.ToString(CultureInfo.InvariantCulture))
                    .ToArray());

            _mapBox.SelectedIndexChanged += (sender, args) => UpdatePreview();
            _eventBox.SelectedIndexChanged += (sender, args) => UpdatePreview();
            _leadBox.TextChanged += (sender, args) =>
            {
                _errorLabel.Text = string.Empty;
                UpdatePreview();
            };

            UpdatePreview();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.ApplyTitleBarTheme(this);
        }

        private void PopulateChoices(
            IEnumerable<string> maps,
            IEnumerable<string> conditions,
            AlertRule seed)
        {
            _mapBox.Items.Add("Any map");
            foreach (string map in (maps ?? Enumerable.Empty<string>())
                         .Where(value => !string.IsNullOrWhiteSpace(value))
                         .Distinct(StringComparer.OrdinalIgnoreCase)
                         .OrderBy(value => value, StringComparer.OrdinalIgnoreCase))
            {
                _mapBox.Items.Add(map);
            }

            if (!string.IsNullOrEmpty(seed.MapName) && _mapBox.FindStringExact(seed.MapName) < 0)
            {
                _mapBox.Items.Add(seed.MapName);
            }

            _eventBox.Items.Add("Any event");
            foreach (string condition in (conditions ?? Enumerable.Empty<string>())
                         .Where(value => !string.IsNullOrWhiteSpace(value))
                         .Distinct(StringComparer.OrdinalIgnoreCase)
                         .OrderBy(value => value, StringComparer.OrdinalIgnoreCase))
            {
                _eventBox.Items.Add(condition);
            }

            if (!string.IsNullOrEmpty(seed.ConditionName) && _eventBox.FindStringExact(seed.ConditionName) < 0)
            {
                _eventBox.Items.Add(seed.ConditionName);
            }

            int mapIndex = string.IsNullOrEmpty(seed.MapName)
                ? 0
                : _mapBox.FindStringExact(seed.MapName);
            _mapBox.SelectedIndex = mapIndex < 0 ? 0 : mapIndex;

            int conditionIndex = string.IsNullOrEmpty(seed.ConditionName)
                ? 0
                : _eventBox.FindStringExact(seed.ConditionName);
            _eventBox.SelectedIndex = conditionIndex < 0 ? 0 : conditionIndex;
        }

        private void UpdatePreview()
        {
            if (_previewLabel == null)
            {
                return;
            }

            List<int> leads;
            string error;
            TryParseLeads(_leadBox.Text, out leads, out error);

            string map = SelectedMap;
            string condition = SelectedCondition;

            string target;
            if (string.IsNullOrEmpty(condition))
            {
                target = string.IsNullOrEmpty(map)
                    ? "every map event"
                    : "every event on " + map;
            }
            else
            {
                target = condition + (string.IsNullOrEmpty(map) ? " on any map" : " on " + map);
            }

            _previewLabel.Text = leads.Count == 0
                ? "Enter at least one lead time to see a preview."
                : "You will be notified " + DescribeLeads(leads) + " for " + target + ".";
        }

        private static string DescribeLeads(List<int> leads)
        {
            List<int> positive = leads.Where(value => value > 0).ToList();
            bool atStart = leads.Contains(0);

            string phrase = string.Empty;
            if (positive.Count > 0)
            {
                phrase = JoinHuman(
                             positive.Select(value =>
                                 value.ToString(CultureInfo.InvariantCulture)).ToList())
                         + " min before it starts";
            }

            if (!atStart)
            {
                return phrase;
            }

            return phrase.Length == 0
                ? "when it starts"
                : phrase + ", and again when it starts";
        }

        private static string JoinHuman(List<string> values)
        {
            if (values.Count == 0)
            {
                return string.Empty;
            }

            if (values.Count == 1)
            {
                return values[0];
            }

            if (values.Count == 2)
            {
                return values[0] + " and " + values[1];
            }

            return string.Join(", ", values.Take(values.Count - 1).ToArray())
                   + " and " + values[values.Count - 1];
        }

        private string SelectedMap
        {
            get
            {
                return _mapBox.SelectedIndex <= 0
                    ? string.Empty
                    : Convert.ToString(_mapBox.SelectedItem, CultureInfo.InvariantCulture);
            }
        }

        private string SelectedCondition
        {
            get
            {
                return _eventBox.SelectedIndex <= 0
                    ? string.Empty
                    : Convert.ToString(_eventBox.SelectedItem, CultureInfo.InvariantCulture);
            }
        }

        private void SaveClicked(object sender, EventArgs e)
        {
            List<int> leads;
            string error;
            if (!TryParseLeads(_leadBox.Text, out leads, out error))
            {
                _errorLabel.Text = error;
                _leadBox.Focus();
                return;
            }

            Result = new AlertRule
            {
                MapName = SelectedMap,
                ConditionName = SelectedCondition,
                LeadMinutes = leads
            };

            DialogResult = DialogResult.OK;
            Close();
        }

        internal static bool TryParseLeads(string text, out List<int> leads, out string error)
        {
            leads = new List<int>();
            error = string.Empty;

            string[] parts = (text ?? string.Empty).Split(
                new[] { ',', ';', ' ', '\t' },
                StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 0)
            {
                error = "Enter at least one lead time.";
                return false;
            }

            var values = new List<int>();
            foreach (string part in parts)
            {
                int value;
                if (!int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
                {
                    error = "Use whole numbers only, for example 10, 5, 1.";
                    return false;
                }

                if (value < 0 || value > 720)
                {
                    error = "Lead times must be between 0 and 720 minutes.";
                    return false;
                }

                values.Add(value);
            }

            leads = values.Distinct().OrderByDescending(value => value).ToList();
            if (leads.Count > 8)
            {
                error = "Use no more than 8 lead times per alert.";
                leads.Clear();
                return false;
            }

            return true;
        }
    }
}
