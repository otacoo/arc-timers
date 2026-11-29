using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ArcTimers
{
    /// <summary>
    /// A small themed replacement for ComboBox. It opens a ContextMenuStrip
    /// instead of a native drop-down, which keeps the popup dark in dark mode.
    /// </summary>
    internal sealed class DropdownField : Control
    {
        private readonly ContextMenuStrip _menu;
        private readonly List<string> _items = new List<string>();
        private int _selectedIndex = -1;
        private bool _hover;

        public DropdownField()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.Selectable,
                true);

            Font = Theme.Body;
            ForeColor = Theme.Text;
            BackColor = Theme.InputSurface;
            Cursor = Cursors.Hand;
            TabStop = true;
            Height = 30;
            AccessibleRole = AccessibleRole.ComboBox;

            _menu = new ContextMenuStrip
            {
                Renderer = new ThemedMenuRenderer(),
                ShowImageMargin = true,
                ShowCheckMargin = true,
                Font = Theme.Body,
                BackColor = Theme.MenuBackground,
                ForeColor = Theme.MenuText
            };
            _menu.Closed += (sender, args) => Invalidate();
        }

        public event EventHandler SelectedIndexChanged;

        public List<string> Items
        {
            get { return _items; }
        }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                int next = value;
                if (next < -1)
                {
                    next = -1;
                }

                if (next >= _items.Count)
                {
                    next = -1;
                }

                if (_selectedIndex == next)
                {
                    Invalidate();
                    return;
                }

                _selectedIndex = next;
                Text = next >= 0 ? _items[next] : string.Empty;
                Invalidate();

                EventHandler handler = SelectedIndexChanged;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
        }

        public string SelectedItem
        {
            get
            {
                return _selectedIndex >= 0 && _selectedIndex < _items.Count
                    ? _items[_selectedIndex]
                    : null;
            }
        }

        public int FindStringExact(string value)
        {
            if (value == null)
            {
                return -1;
            }

            for (int index = 0; index < _items.Count; index++)
            {
                if (string.Equals(_items[index], value, StringComparison.OrdinalIgnoreCase))
                {
                    return index;
                }
            }

            return -1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var background = new SolidBrush(_hover ? Theme.HoverSoft : Theme.InputSurface))
            {
                e.Graphics.FillRectangle(background, ClientRectangle);
            }

            using (var border = new Pen(Focused ? Theme.Accent : Theme.Border))
            {
                e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }

            int arrowX = Width - 16;
            int arrowY = Height / 2;
            using (var arrow = new Pen(Theme.Muted, 1.7f))
            {
                arrow.StartCap = LineCap.Round;
                arrow.EndCap = LineCap.Round;
                e.Graphics.DrawLines(arrow, new[]
                {
                    new Point(arrowX - 5, arrowY - 2),
                    new Point(arrowX, arrowY + 3),
                    new Point(arrowX + 5, arrowY - 2)
                });
            }

            string text = SelectedItem ?? string.Empty;
            var textBounds = new Rectangle(
                10,
                0,
                Math.Max(0, Width - 38),
                Height);
            TextRenderer.DrawText(
                e.Graphics,
                text,
                Font,
                textBounds,
                SelectedItem == null ? Theme.Muted : Theme.Text,
                TextFormatFlags.Left
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
            {
                OpenMenu();
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Down || keyData == Keys.Up)
            {
                return true;
            }

            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down)
            {
                MoveSelection(1);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Up)
            {
                MoveSelection(-1);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Space)
            {
                OpenMenu();
                e.Handled = true;
            }

            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        private void MoveSelection(int delta)
        {
            if (_items.Count == 0)
            {
                return;
            }

            int next = _selectedIndex;
            if (next < 0)
            {
                next = delta > 0 ? 0 : _items.Count - 1;
            }
            else
            {
                next += delta;
                if (next < 0)
                {
                    next = _items.Count - 1;
                }
                else if (next >= _items.Count)
                {
                    next = 0;
                }
            }

            SelectedIndex = next;
        }

        private void OpenMenu()
        {
            if (_items.Count == 0)
            {
                return;
            }

            _menu.Items.Clear();
            for (int index = 0; index < _items.Count; index++)
            {
                int choice = index;
                var item = new ToolStripMenuItem(_items[index])
                {
                    Checked = index == _selectedIndex
                };
                item.Click += (sender, args) => SelectedIndex = choice;
                _menu.Items.Add(item);
            }

            _menu.MinimumSize = new Size(Math.Max(Width, 140), 0);
            _menu.Show(this, new Point(0, Height));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _menu.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
