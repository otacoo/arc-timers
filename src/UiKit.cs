using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ArcTimers
{
    internal static class Theme
    {
        private static bool _isDark;
        private static bool _hasDetectedTheme;

        public static bool IsDark
        {
            get { return _isDark; }
        }

        public static Color Background
        {
            get { return _isDark ? Color.FromArgb(23, 25, 29) : Color.FromArgb(244, 245, 247); }
        }

        public static Color Surface
        {
            get { return _isDark ? Color.FromArgb(32, 35, 41) : Color.White; }
        }

        public static Color Border
        {
            get { return _isDark ? Color.FromArgb(52, 57, 65) : Color.FromArgb(221, 225, 230); }
        }

        public static Color Text
        {
            get { return _isDark ? Color.FromArgb(236, 238, 241) : Color.FromArgb(25, 28, 32); }
        }

        public static Color Muted
        {
            get { return _isDark ? Color.FromArgb(156, 163, 174) : Color.FromArgb(107, 114, 128); }
        }

        public static Color Accent
        {
            get { return _isDark ? Color.FromArgb(255, 138, 76) : Color.FromArgb(242, 101, 34); }
        }

        public static Color AccentHover
        {
            get { return _isDark ? Color.FromArgb(255, 162, 107) : Color.FromArgb(217, 83, 15); }
        }

        public static Color AccentDown
        {
            get { return _isDark ? Color.FromArgb(240, 115, 50) : Color.FromArgb(190, 70, 10); }
        }

        public static Color AccentSoft
        {
            get { return _isDark ? Color.FromArgb(48, 37, 28) : Color.FromArgb(255, 242, 233); }
        }

        public static Color PrimaryButton
        {
            get { return _isDark ? Color.FromArgb(224, 94, 36) : Color.FromArgb(242, 101, 34); }
        }

        public static Color PrimaryButtonHover
        {
            get { return _isDark ? Color.FromArgb(240, 116, 62) : Color.FromArgb(217, 83, 15); }
        }

        public static Color PrimaryButtonDown
        {
            get { return _isDark ? Color.FromArgb(200, 82, 29) : Color.FromArgb(190, 70, 10); }
        }

        public static Color AccentText
        {
            get { return _isDark ? Color.FromArgb(255, 162, 107) : Color.FromArgb(184, 67, 15); }
        }

        public static Color MatchText
        {
            get { return _isDark ? Color.FromArgb(255, 162, 107) : Color.FromArgb(182, 64, 12); }
        }

        public static Color Danger
        {
            get { return _isDark ? Color.FromArgb(255, 138, 128) : Color.FromArgb(179, 38, 30); }
        }

        public static Color HoverSoft
        {
            get { return _isDark ? Color.FromArgb(44, 49, 56) : Color.FromArgb(248, 249, 250); }
        }

        public static Color InputSurface
        {
            get { return _isDark ? Color.FromArgb(27, 30, 35) : Color.White; }
        }

        public static Color ListHeader
        {
            get { return _isDark ? Color.FromArgb(28, 32, 38) : Color.FromArgb(249, 250, 251); }
        }

        public static Color Highlight
        {
            get { return _isDark ? Color.FromArgb(48, 55, 65) : Color.FromArgb(237, 240, 243); }
        }

        public static Color BubbleBackground
        {
            get { return _isDark ? Color.FromArgb(39, 43, 50) : Color.FromArgb(255, 252, 241); }
        }

        public static Color BubbleBorder
        {
            get { return _isDark ? Color.FromArgb(60, 67, 77) : Color.FromArgb(226, 216, 195); }
        }

        public static Color BubbleTitle
        {
            get { return _isDark ? Color.FromArgb(242, 244, 247) : Color.FromArgb(25, 28, 32); }
        }

        public static Color BubbleBody
        {
            get { return _isDark ? Color.FromArgb(177, 184, 195) : Color.FromArgb(88, 94, 103); }
        }

        public static Color MenuBackground
        {
            get { return Surface; }
        }

        public static Color MenuBorder
        {
            get { return Border; }
        }

        public static Color MenuHighlight
        {
            get { return HoverSoft; }
        }

        public static Color MenuText
        {
            get { return Text; }
        }

        public static Color MenuMuted
        {
            get { return Muted; }
        }

        public static readonly Font Body = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        public static readonly Font BodyBold = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        public static readonly Font Small = new Font("Segoe UI", 8.25f, FontStyle.Regular);
        public static readonly Font SmallBold = new Font("Segoe UI", 8.25f, FontStyle.Bold);
        public static readonly Font Title = new Font("Segoe UI", 18f, FontStyle.Bold);
        public static readonly Font DialogTitle = new Font("Segoe UI", 15f, FontStyle.Bold);
        public static readonly Font Subtitle = new Font("Segoe UI", 9.5f, FontStyle.Regular);

        public static void Initialize()
        {
            RefreshFromSystem();
        }

        /// <summary>Reads the Windows app theme. Returns true only when the theme changed.</summary>
        public static bool RefreshFromSystem()
        {
            bool dark = DetectSystemDark();
            bool changed = _hasDetectedTheme && dark != _isDark;
            _isDark = dark;
            _hasDetectedTheme = true;
            return changed;
        }

        private static bool DetectSystemDark()
        {
            string preference = Environment.GetEnvironmentVariable("ARCTIMERS_THEME");
            if (!string.IsNullOrEmpty(preference))
            {
                if (string.Equals(preference, "dark", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                if (string.Equals(preference, "light", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            try
            {
                if (SystemInformation.HighContrast)
                {
                    return false;
                }

                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                           @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object value = key.GetValue("AppsUseLightTheme");
                        if (value is int)
                        {
                            return (int)value == 0;
                        }
                    }
                }
            }
            catch
            {
                // Theme detection is best effort.
            }

            return false;
        }
    }

    internal sealed class CardPanel : Panel
    {
        public CardPanel()
        {
            BackColor = Theme.Surface;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw,
                true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(Theme.Border))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }
    }

    internal sealed class DoubleBufferedListView : ListView
    {
        private const int LvmSetExtendedListViewStyle = 0x1036;
        private const int LvsExDoubleBuffer = 0x00010000;

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(
            IntPtr hWnd,
            int message,
            IntPtr wParam,
            IntPtr lParam);

        public DoubleBufferedListView()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.AllPaintingInWmPaint,
                true);
            UpdateStyles();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                SendMessage(
                    Handle,
                    LvmSetExtendedListViewStyle,
                    (IntPtr)LvsExDoubleBuffer,
                    (IntPtr)LvsExDoubleBuffer);
            }
            catch
            {
                // Native double buffering is an optional polish.
            }
        }
    }

    internal static class Ui
    {
        public static Label Label(string text, Font font, Color color)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Font = font,
                ForeColor = color,
                BackColor = Color.Transparent
            };
        }

        public static Button PrimaryButton(string text, int width, int height)
        {
            return MakeButton(text, true, width, height);
        }

        public static Button SecondaryButton(string text, int width, int height)
        {
            return MakeButton(text, false, width, height);
        }

        private static Button MakeButton(string text, bool primary, int width, int height)
        {
            var button = new Button
            {
                Text = text,
                Size = new Size(width, height),
                Font = Theme.Body,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                Cursor = Cursors.Hand,
                TabStop = true
            };

            if (primary)
            {
                button.BackColor = Theme.PrimaryButton;
                button.ForeColor = Color.White;
                button.FlatAppearance.BorderSize = 0;
                button.FlatAppearance.MouseOverBackColor = Theme.PrimaryButtonHover;
                button.FlatAppearance.MouseDownBackColor = Theme.PrimaryButtonDown;
            }
            else
            {
                button.BackColor = Theme.Surface;
                button.ForeColor = Theme.Text;
                button.FlatAppearance.BorderSize = 1;
                button.FlatAppearance.BorderColor = Theme.Border;
                button.FlatAppearance.MouseOverBackColor = Theme.HoverSoft;
                button.FlatAppearance.MouseDownBackColor = Color.FromArgb(237, 240, 243);
            }

            return button;
        }

        public static CheckBox CheckBox(string text)
        {
            return new CheckBox
            {
                Text = text,
                AutoSize = true,
                Font = Theme.Body,
                ForeColor = Theme.Text,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 22, 0),
                UseVisualStyleBackColor = false
            };
        }

        public static LinkLabel Link(string text)
        {
            var link = new LinkLabel
            {
                Text = text,
                AutoSize = true,
                Font = Theme.Body,
                BackColor = Color.Transparent,
                LinkColor = Theme.Accent,
                ActiveLinkColor = Theme.AccentHover,
                VisitedLinkColor = Theme.Accent
            };

            return link;
        }

        public static void ThemeListView(DoubleBufferedListView list, bool customRows)
        {
            if (list == null)
            {
                return;
            }

            list.OwnerDraw = true;
            list.DrawColumnHeader += (sender, e) =>
            {
                using (var background = new SolidBrush(Theme.ListHeader))
                {
                    e.Graphics.FillRectangle(background, e.Bounds);
                }

                TextRenderer.DrawText(
                    e.Graphics,
                    e.Header.Text,
                    Theme.SmallBold,
                    new Rectangle(
                        e.Bounds.Left + 8,
                        e.Bounds.Top,
                        Math.Max(0, e.Bounds.Width - 12),
                        e.Bounds.Height),
                    Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                using (var pen = new Pen(Theme.Border))
                {
                    e.Graphics.DrawLine(
                        pen,
                        e.Bounds.Left,
                        e.Bounds.Bottom - 1,
                        e.Bounds.Right - 1,
                        e.Bounds.Bottom - 1);
                }
            };

            if (customRows)
            {
                list.DrawItem += (sender, e) =>
                {
                    e.DrawDefault = false;
                    bool selected = e.Item.Selected;
                    using (var background = new SolidBrush(selected ? Theme.Highlight : Theme.Surface))
                    {
                        e.Graphics.FillRectangle(background, e.Bounds);
                    }
                };

                list.DrawSubItem += (sender, e) =>
                {
                    e.DrawDefault = false;
                    bool selected = e.Item.Selected;
                    using (var background = new SolidBrush(selected ? Theme.Highlight : Theme.Surface))
                    {
                        e.Graphics.FillRectangle(background, e.Bounds);
                    }

                    TextRenderer.DrawText(
                        e.Graphics,
                        e.SubItem.Text,
                        e.Item.Font,
                        new Rectangle(
                            e.Bounds.Left + 8,
                            e.Bounds.Top,
                            Math.Max(0, e.Bounds.Width - 12),
                            e.Bounds.Height),
                        e.Item.ForeColor,
                        TextFormatFlags.Left
                        | TextFormatFlags.VerticalCenter
                        | TextFormatFlags.EndEllipsis
                        | TextFormatFlags.NoPrefix);
                };
            }
            else
            {
                // Let the native ListView draw rows. The custom header and native
                // double buffering give us theming without partial-row repaint glitches.
                list.DrawItem += (sender, e) => { e.DrawDefault = true; };
                list.DrawSubItem += (sender, e) => { e.DrawDefault = true; };
            }

            ApplyExplorerTheme(list);
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string appName, string idList);

        private static void ApplyExplorerTheme(Control control)
        {
            if (control == null)
            {
                return;
            }

            if (control.IsHandleCreated)
            {
                ApplyExplorerTheme(control.Handle);
            }
            else
            {
                control.HandleCreated += (sender, args) => ApplyExplorerTheme(control.Handle);
            }
        }

        private static void ApplyExplorerTheme(IntPtr handle)
        {
            try
            {
                SetWindowTheme(handle, Theme.IsDark ? "DarkMode_Explorer" : "Explorer", null);
            }
            catch
            {
                // Optional visual improvement only.
            }
        }

        public static string ShortCountdown(TimeSpan remaining)
        {
            if (remaining <= TimeSpan.Zero)
            {
                return "now";
            }

            if (remaining.TotalDays >= 1)
            {
                return ((int)remaining.TotalDays) + "d " + remaining.Hours + "h";
            }

            if (remaining.TotalHours >= 1)
            {
                return ((int)remaining.TotalHours) + "h " + remaining.Minutes.ToString("00") + "m";
            }

            int minutes = (int)Math.Floor(remaining.TotalMinutes);
            return minutes < 1 ? "<1m" : minutes + "m";
        }

        public static string InText(MapCondition condition, DateTime nowUtc)
        {
            if (condition == null)
            {
                return string.Empty;
            }

            if (nowUtc >= condition.EndUtc)
            {
                return "ended";
            }

            if (nowUtc >= condition.StartUtc)
            {
                return "live now";
            }

            return "in " + ShortCountdown(condition.StartUtc - nowUtc);
        }

        public static string TimeText(DateTime localTime)
        {
            DateTime today = DateTime.Today;
            if (localTime.Date == today)
            {
                return localTime.ToString("HH:mm");
            }

            if (localTime.Date == today.AddDays(1))
            {
                return "Tomorrow " + localTime.ToString("HH:mm");
            }

            return localTime.ToString("ddd HH:mm");
        }

        public static string SeverityText(string severity)
        {
            if (string.IsNullOrEmpty(severity))
            {
                return string.Empty;
            }

            string lower = severity.Trim().ToLowerInvariant();
            if (lower == "major")
            {
                return "Major";
            }

            if (lower == "minor")
            {
                return "Minor";
            }

            return char.ToUpperInvariant(lower[0]) + lower.Substring(1);
        }

        public static string Truncate(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text) || maxLength <= 0)
            {
                return string.Empty;
            }

            if (text.Length <= maxLength)
            {
                return text;
            }

            if (maxLength == 1)
            {
                return "\u2026";
            }

            return text.Substring(0, maxLength - 1) + "\u2026";
        }

        public static void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Log.Warn("Could not open " + url + ": " + ex.Message);
            }
        }
    }

    internal static class AppIcons
    {
        private static readonly object Sync = new object();
        private static readonly Dictionary<int, Icon> Cache = new Dictionary<int, Icon>();

        public static Icon Get(int size)
        {
            if (size < 8)
            {
                size = 8;
            }

            lock (Sync)
            {
                Icon cached;
                if (Cache.TryGetValue(size, out cached))
                {
                    return cached;
                }

                Icon icon = null;
                try
                {
                    using (var stream = typeof(AppIcons).Assembly
                               .GetManifestResourceStream("ArcTimers.app.ico"))
                    {
                        if (stream != null)
                        {
                            icon = new Icon(stream, new Size(size, size));
                        }
                    }
                }
                catch
                {
                    icon = null;
                }

                if (icon == null)
                {
                    icon = SystemIcons.Application;
                }

                Cache[size] = icon;
                return icon;
            }
        }
    }
}
