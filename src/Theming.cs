using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ArcTimers
{
    internal static class NativeMethods
    {
        public const int SwRestore = 9;

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("kernel32.dll")]
        public static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool attach);

        [DllImport("user32.dll")]
        public static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr SetFocus(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern void SwitchToThisWindow(IntPtr hWnd, bool altTab);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd,
            int attribute,
            ref int value,
            int size);

        public static void ApplyTitleBarTheme(Form form)
        {
            if (form == null || !form.IsHandleCreated)
            {
                return;
            }

            int useDark = Theme.IsDark ? 1 : 0;
            try
            {
                // Windows 10 uses attribute 19 on older builds and 20 on newer ones.
                // Sending both is harmless and covers the version differences.
                DwmSetWindowAttribute(form.Handle, 19, ref useDark, sizeof(int));
                DwmSetWindowAttribute(form.Handle, 20, ref useDark, sizeof(int));
            }
            catch
            {
                // Older Windows versions may not support it; the rest of the UI still themes.
            }
        }
    }

    internal sealed class ThemedMenuRenderer : ToolStripProfessionalRenderer
    {
        public ThemedMenuRenderer()
            : base(new ThemedColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (var brush = new SolidBrush(Theme.MenuBackground))
            {
                e.Graphics.FillRectangle(brush, e.AffectedBounds);
            }
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (var pen = new Pen(Theme.MenuBorder))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Theme.MenuText : Theme.MenuMuted;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var item = e.Item as ToolStripMenuItem;
            if (item != null && item.Selected && item.Enabled)
            {
                using (var brush = new SolidBrush(Theme.MenuHighlight))
                {
                    e.Graphics.FillRectangle(
                        brush,
                        new Rectangle(2, 0, Math.Max(0, e.ToolStrip.Width - 4), item.Height));
                }
            }
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (var pen = new Pen(Theme.MenuBorder))
            {
                e.Graphics.DrawLine(pen, 26, y, Math.Max(27, e.Item.Width - 8), y);
            }
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Rectangle bounds = e.ImageRectangle;
            if (bounds.Width < 8 || bounds.Height < 8)
            {
                base.OnRenderItemCheck(e);
                return;
            }

            using (var pen = new Pen(Theme.Accent, 2f))
            {
                pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;

                int left = bounds.Left + 3;
                int right = bounds.Right - 3;
                int top = bounds.Top + 3;
                int bottom = bounds.Bottom - 3;
                int middleX = bounds.Left + bounds.Width / 2;
                int middleY = bounds.Top + bounds.Height / 2;

                e.Graphics.DrawLines(pen, new[]
                {
                    new Point(left, middleY),
                    new Point(middleX, bottom - 1),
                    new Point(right, top)
                });
            }
        }

        private sealed class ThemedColorTable : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground
            {
                get { return Theme.MenuBackground; }
            }

            public override Color ImageMarginGradientBegin
            {
                get { return Theme.MenuBackground; }
            }

            public override Color ImageMarginGradientMiddle
            {
                get { return Theme.MenuBackground; }
            }

            public override Color ImageMarginGradientEnd
            {
                get { return Theme.MenuBackground; }
            }

            public override Color MenuBorder
            {
                get { return Theme.MenuBorder; }
            }

            public override Color MenuItemBorder
            {
                get { return Theme.MenuHighlight; }
            }

            public override Color MenuItemSelected
            {
                get { return Theme.MenuHighlight; }
            }

            public override Color MenuItemSelectedGradientBegin
            {
                get { return Theme.MenuHighlight; }
            }

            public override Color MenuItemSelectedGradientEnd
            {
                get { return Theme.MenuHighlight; }
            }

            public override Color MenuItemPressedGradientBegin
            {
                get { return Theme.MenuHighlight; }
            }

            public override Color MenuItemPressedGradientEnd
            {
                get { return Theme.MenuHighlight; }
            }

            public override Color SeparatorDark
            {
                get { return Theme.MenuBorder; }
            }

            public override Color SeparatorLight
            {
                get { return Theme.MenuBorder; }
            }

            public override Color CheckBackground
            {
                get { return Theme.MenuBackground; }
            }

            public override Color CheckSelectedBackground
            {
                get { return Theme.MenuHighlight; }
            }
        }
    }
}
