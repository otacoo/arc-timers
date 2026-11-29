using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ArcTimers
{
    /// <summary>
    /// A small, non-activating speech-bubble window shown above the notification
    /// area. It deliberately avoids the Windows toast system so it looks and
    /// behaves like a classic popup.
    /// </summary>
    internal sealed class NotificationBubble : Form
    {
        private const int LifeMilliseconds = 9000;
        private const int AnimationIntervalMs = 15;
        private const int AnimationOffset = 16;

        private readonly Label _titleLabel;
        private readonly Label _timingLabel;
        private readonly Label _detailLabel;
        private readonly Label _closeLabel;
        private readonly Timer _lifeTimer;
        private readonly Timer _animationTimer;
        private readonly Action _openSettings;
        private readonly Font _titleFont;
        private readonly Font _closeFont;

        private float _scale = 1f;
        private int _targetTop;

        public NotificationBubble(string title, string timing, string detail, Action openSettings)
        {
            _openSettings = openSettings;

            Text = "ARC Timers alert";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.BubbleBackground;
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint,
                true);
            Cursor = Cursors.Hand;

            _titleFont = new Font("Segoe UI", 11f, FontStyle.Bold);
            _closeFont = new Font("Segoe UI", 14f, FontStyle.Regular);

            _titleLabel = MakeLabel(title, _titleFont, Theme.BubbleTitle);
            _timingLabel = MakeLabel(timing, Theme.BodyBold, Theme.AccentText);
            _detailLabel = MakeLabel(detail, Theme.Small, Theme.BubbleBody);
            _detailLabel.AutoEllipsis = true;

            _closeLabel = new Label
            {
                Text = "\u00D7",
                Font = _closeFont,
                ForeColor = Theme.Muted,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };

            _titleLabel.Click += (sender, args) => OpenSettingsAndClose();
            _timingLabel.Click += (sender, args) => OpenSettingsAndClose();
            _detailLabel.Click += (sender, args) => OpenSettingsAndClose();
            _closeLabel.Click += (sender, args) => CloseBubble();
            _closeLabel.MouseEnter += (sender, args) => _closeLabel.ForeColor = Theme.Accent;
            _closeLabel.MouseLeave += (sender, args) => _closeLabel.ForeColor = Theme.Muted;
            Click += (sender, args) => OpenSettingsAndClose();

            Controls.Add(_titleLabel);
            Controls.Add(_timingLabel);
            Controls.Add(_detailLabel);
            Controls.Add(_closeLabel);

            _lifeTimer = new Timer { Interval = LifeMilliseconds };
            _lifeTimer.Tick += (sender, args) =>
            {
                _lifeTimer.Stop();
                Close();
            };

            _animationTimer = new Timer { Interval = AnimationIntervalMs };
            _animationTimer.Tick += (sender, args) => AnimateIn();
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                parameters.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                parameters.ClassStyle |= 0x00020000; // CS_DROPSHADOW
                return parameters;
            }
        }

        private static Label MakeLabel(string text, Font font, Color color)
        {
            return new Label
            {
                Text = text,
                Font = font,
                ForeColor = color,
                BackColor = Color.Transparent,
                AutoSize = false,
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyLayout();
        }

        private void ApplyLayout()
        {
            _scale = Math.Max(0.75f, Math.Min(3f, DeviceDpi / 96f));

            int width = ScaleValue(404);
            int cardHeight = ScaleValue(92);
            int tailHeight = ScaleValue(12);
            ClientSize = new Size(width, cardHeight + tailHeight);

            int textLeft = ScaleValue(60);
            int textRightMargin = ScaleValue(36);
            int textWidth = Math.Max(80, width - textLeft - textRightMargin);

            _titleLabel.SetBounds(textLeft, ScaleValue(10), textWidth, ScaleValue(23));
            _timingLabel.SetBounds(textLeft, ScaleValue(33), textWidth, ScaleValue(18));
            _detailLabel.SetBounds(textLeft, ScaleValue(53), textWidth, ScaleValue(18));
            _closeLabel.SetBounds(width - ScaleValue(34), ScaleValue(6), ScaleValue(26), ScaleValue(26));

            Rectangle workArea = Screen.PrimaryScreen.WorkingArea;
            int rightMargin = ScaleValue(16);
            int bottomMargin = ScaleValue(16);

            Left = workArea.Right - Width - rightMargin;
            _targetTop = workArea.Bottom - Height - bottomMargin;
            Top = _targetTop + ScaleValue(AnimationOffset);

            UpdateBubbleRegion();
        }

        private void UpdateBubbleRegion()
        {
            using (GraphicsPath path = BuildBubblePath())
            {
                Region oldRegion = Region;
                Region = new Region(path);
                if (oldRegion != null)
                {
                    oldRegion.Dispose();
                }
            }
        }

        private GraphicsPath BuildBubblePath()
        {
            float width = ClientSize.Width;
            float height = ClientSize.Height;
            float tailHeight = ScaleValue(12);
            float cardHeight = height - tailHeight;
            float radius = ScaleValue(10);

            float tailRight = width - ScaleValue(28);
            float tailLeft = width - ScaleValue(66);
            float tailTip = width - ScaleValue(42);

            var path = new GraphicsPath();
            path.AddArc(0, 0, radius * 2, radius * 2, 180, 90);
            path.AddLine(radius * 2, 0, width - radius * 2, 0);
            path.AddArc(width - radius * 2, 0, radius * 2, radius * 2, 270, 90);
            path.AddLine(width, radius * 2, width, cardHeight - radius * 2);
            path.AddArc(width - radius * 2, cardHeight - radius * 2, radius * 2, radius * 2, 0, 90);
            path.AddLine(width - radius * 2, cardHeight, tailRight, cardHeight);
            path.AddLine(tailRight, cardHeight, tailTip, height);
            path.AddLine(tailTip, height, tailLeft, cardHeight);
            path.AddLine(tailLeft, cardHeight, radius * 2, cardHeight);
            path.AddArc(0, cardHeight - radius * 2, radius * 2, radius * 2, 90, 90);
            path.AddLine(0, cardHeight - radius, 0, radius);
            path.CloseFigure();
            return path;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using (GraphicsPath path = BuildBubblePath())
            using (var fill = new SolidBrush(Theme.BubbleBackground))
            {
                e.Graphics.FillPath(fill, path);
            }

            using (GraphicsPath path = BuildBubblePath())
            using (var border = new Pen(Theme.BubbleBorder, Math.Max(1f, _scale)))
            {
                e.Graphics.DrawPath(border, path);
            }

            Icon icon = AppIcons.Get(ScaleValue(32));
            e.Graphics.DrawIcon(icon, new Rectangle(ScaleValue(16), ScaleValue(16), ScaleValue(32), ScaleValue(32)));
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _animationTimer.Start();
            _lifeTimer.Start();
        }

        private void AnimateIn()
        {
            int remaining = Top - _targetTop;
            if (remaining <= 0)
            {
                Top = _targetTop;
                _animationTimer.Stop();
                return;
            }

            Top = Math.Max(_targetTop, Top - ScaleValue(4));
        }

        private void OpenSettingsAndClose()
        {
            _lifeTimer.Stop();
            _animationTimer.Stop();
            Close();

            if (_openSettings != null)
            {
                _openSettings();
            }
        }

        private void CloseBubble()
        {
            _lifeTimer.Stop();
            _animationTimer.Stop();
            Close();
        }

        private int ScaleValue(int value)
        {
            return (int)Math.Round(value * _scale);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (IsHandleCreated)
            {
                UpdateBubbleRegion();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _lifeTimer.Dispose();
                _animationTimer.Dispose();
                _titleFont.Dispose();
                _closeFont.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
