using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AcLightsOut.Ui
{
    /// <summary>White rounded card with a hairline border.</summary>
    internal class Card : Panel
    {
        public Card()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.Card;
            FillColor = Theme.Card;
            BorderColor = Theme.Border;
            Radius = Theme.S(16);
            Padding = new Padding(Theme.S(20), Theme.S(16), Theme.S(20), Theme.S(16));
            Margin = new Padding(0, 0, 0, Theme.S(12));
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Dock = DockStyle.Fill;
        }

        public int Radius { get; set; }
        public Color FillColor { get; set; }
        public Color BorderColor { get; set; }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Page);
            Theme.Smooth(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.Round(r, Radius))
            using (var fill = new SolidBrush(FillColor))
            using (var pen = new Pen(BorderColor))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }
        }
    }

    /// <summary>Panel with a diagonal gradient, used for the header.</summary>
    internal sealed class GradientPanel : Panel
    {
        public GradientPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.HeaderTop;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Width <= 0 || Height <= 0)
            {
                return;
            }
            using (var brush = new LinearGradientBrush(ClientRectangle, Theme.HeaderTop, Theme.HeaderBottom, 20f))
            {
                e.Graphics.FillRectangle(brush, ClientRectangle);
            }
        }
    }

    internal enum PillKind
    {
        Primary,
        Secondary,
        Danger,
        Beer,
        HeaderOff,
        HeaderOn
    }

    /// <summary>Rounded button drawn by hand, with hover, pressed, focus and disabled states.</summary>
    internal sealed class PillButton : Control, IButtonControl
    {
        private bool _hover;
        private bool _down;

        public PillButton(PillKind kind, float points = 10f)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            // Clicks are raised from our own mouse-up below; WinForms' StandardClick also requires
            // WindowFromPoint to return this control, which drops clicks when an overlay sits under the cursor.
            SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, false);
            Kind = kind;
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = true;
            Font = Theme.Font(points, kind == PillKind.Primary || kind == PillKind.Beer ? FontStyle.Bold : FontStyle.Regular);
            Height = Theme.S(kind == PillKind.HeaderOff || kind == PillKind.HeaderOn ? 30 : 40);
            Padding = new Padding(Theme.S(18), 0, Theme.S(18), 0);
            Margin = new Padding(0, 0, Theme.S(10), 0);
        }

        public PillKind Kind { get; set; }
        public DialogResult DialogResult { get; set; }

        public void NotifyDefault(bool value)
        {
        }

        public void PerformClick()
        {
            if (Enabled && Visible)
            {
                OnClick(EventArgs.Empty);
            }
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            FitWidth();
            Invalidate();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            FitWidth();
        }

        private void FitWidth()
        {
            var text = TextRenderer.MeasureText(Text ?? "", Font);
            Width = text.Width + Padding.Horizontal + (Kind == PillKind.Beer ? Theme.S(26) : 0);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            _down = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _down = true;
                Focus();
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            var wasDown = _down;
            _down = false;
            Invalidate();
            if (wasDown && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location))
            {
                PerformClick();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                PerformClick();
                e.Handled = true;
            }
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

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            Color fill, border, text;
            Colors(out fill, out border, out text);

            var inset = Theme.S(2);
            var rect = new RectangleF(inset, inset, Width - inset * 2 - 1, Height - inset * 2 - 1);
            var radius = Kind == PillKind.HeaderOff || Kind == PillKind.HeaderOn || Kind == PillKind.Beer ? rect.Height / 2f : Theme.S(10);
            using (var path = Theme.Round(rect, radius))
            {
                if (fill.A > 0)
                {
                    using (var brush = new SolidBrush(fill))
                    {
                        g.FillPath(brush, path);
                    }
                }
                if (border.A > 0)
                {
                    using (var pen = new Pen(border))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }

            if (Focused && ShowFocusCues && Enabled)
            {
                var ring = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
                using (var path = Theme.Round(ring, radius + inset))
                using (var pen = new Pen(Color.FromArgb(120, Theme.Accent), Theme.S(2)))
                {
                    g.DrawPath(pen, path);
                }
            }

            var textRect = Rectangle.Round(rect);
            if (Kind == PillKind.Beer)
            {
                var size = Theme.S(16);
                DrawBeer(g, new Rectangle(textRect.X + Padding.Left - Theme.S(4), (Height - size) / 2, size, size), text);
                textRect = new Rectangle(textRect.X + Theme.S(22), textRect.Y, textRect.Width - Theme.S(22), textRect.Height);
            }
            TextRenderer.DrawText(g, Text, Font, textRect, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        private void Colors(out Color fill, out Color border, out Color text)
        {
            var active = Enabled;
            switch (Kind)
            {
                case PillKind.Primary:
                    fill = !active ? Theme.Disabled : _down || _hover ? Theme.AccentHover : Theme.Accent;
                    border = Color.Transparent;
                    text = Color.White;
                    break;
                case PillKind.Danger:
                    fill = active && (_hover || _down) ? Theme.DangerSoft : Theme.Card;
                    border = active ? Color.FromArgb(252, 165, 165) : Theme.Border;
                    text = active ? Theme.Danger : Theme.DisabledText;
                    break;
                case PillKind.Beer:
                    fill = _hover || _down ? Theme.AmberHover : Theme.Amber;
                    border = Color.Transparent;
                    text = Theme.AmberText;
                    break;
                case PillKind.HeaderOn:
                    fill = Color.White;
                    border = Color.Transparent;
                    text = Theme.Text;
                    break;
                case PillKind.HeaderOff:
                    fill = _hover ? Color.FromArgb(40, 255, 255, 255) : Color.Transparent;
                    border = Color.FromArgb(70, 255, 255, 255);
                    text = Color.White;
                    break;
                default:
                    fill = !active ? Theme.FieldDisabled : _down || _hover ? Color.FromArgb(248, 250, 252) : Theme.Card;
                    border = active && _hover ? Theme.FieldBorderHover : Theme.FieldBorder;
                    text = active ? Theme.Text : Theme.DisabledText;
                    break;
            }
        }

        private static void DrawBeer(Graphics g, Rectangle r, Color color)
        {
            using (var pen = new Pen(color, Math.Max(1.5f, r.Width / 9f)))
            using (var foam = new SolidBrush(Color.White))
            using (var beer = new SolidBrush(Color.FromArgb(180, color)))
            {
                var body = new RectangleF(r.X, r.Y + r.Height * 0.25f, r.Width * 0.7f, r.Height * 0.72f);
                g.FillRectangle(beer, body.X, body.Y + body.Height * 0.25f, body.Width, body.Height * 0.75f);
                g.FillEllipse(foam, body.X - 1, r.Y + r.Height * 0.05f, body.Width * 0.6f, r.Height * 0.38f);
                g.FillEllipse(foam, body.X + body.Width * 0.35f, r.Y, body.Width * 0.6f, r.Height * 0.42f);
                g.DrawRectangle(pen, body.X, body.Y, body.Width, body.Height);
                g.DrawArc(pen, body.Right - r.Width * 0.12f, body.Y + body.Height * 0.2f, r.Width * 0.4f, body.Height * 0.5f, -90, 180);
            }
        }
    }

    /// <summary>Rounded dropdown field that opens a styled menu of choices.</summary>
    internal sealed class SelectBox : Control
    {
        private readonly List<Choice> _items = new List<Choice>();
        private readonly ContextMenuStrip _menu;
        private int _index = -1;
        private bool _hover;

        public SelectBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, false);
            BackColor = Color.Transparent;
            Font = Theme.Font(10f);
            Height = Theme.S(40);
            Cursor = Cursors.Hand;
            TabStop = true;
            Dock = DockStyle.Fill;
            Margin = new Padding(0, Theme.S(4), 0, 0);
            _menu = new ContextMenuStrip
            {
                Renderer = new MenuRenderer(),
                ShowImageMargin = false,
                ShowCheckMargin = true,
                Font = Theme.Font(10f),
                Padding = new Padding(0, Theme.S(4), 0, Theme.S(4))
            };
        }

        /// <summary>Raised only when the user picks a different item.</summary>
        public event EventHandler SelectionChanged;

        public IReadOnlyList<Choice> Items
        {
            get { return _items; }
        }

        public Choice SelectedItem
        {
            get { return _index >= 0 && _index < _items.Count ? _items[_index] : null; }
        }

        public string SelectedValue
        {
            get { return SelectedItem == null ? null : SelectedItem.Value; }
        }

        /// <summary>Replaces the items, keeping the current value if it still exists.</summary>
        public void SetItems(IEnumerable<Choice> items, string preferred = null)
        {
            var keep = preferred ?? SelectedValue;
            _items.Clear();
            _items.AddRange(items);
            _index = _items.FindIndex(c => c.Value == keep);
            if (_index < 0 && _items.Count > 0)
            {
                _index = 0;
            }
            Invalidate();
        }

        /// <summary>Selects the item with this value; returns false (and changes nothing) if there is none.</summary>
        public bool SelectValue(string value)
        {
            var i = _items.FindIndex(c => c.Value == value);
            if (i < 0)
            {
                return false;
            }
            _index = i;
            Invalidate();
            return true;
        }

        private void Choose(int i)
        {
            if (i < 0 || i >= _items.Count || i == _index)
            {
                return;
            }
            _index = i;
            Invalidate();
            var handler = SelectionChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private bool _pressed;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            _pressed = e.Button == MouseButtons.Left;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            var wasPressed = _pressed;
            _pressed = false;
            if (wasPressed && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location))
            {
                OpenMenu();
            }
        }

        private void OpenMenu()
        {
            if (!Enabled || _items.Count == 0)
            {
                return;
            }
            Focus();
            _menu.Items.Clear();
            for (var i = 0; i < _items.Count; i++)
            {
                var item = new ToolStripMenuItem(_items[i].Text)
                {
                    Checked = i == _index,
                    Tag = i,
                    Padding = new Padding(0, Theme.S(3), 0, Theme.S(3))
                };
                item.Click += (s, a) => Choose((int)((ToolStripItem)s).Tag);
                _menu.Items.Add(item);
            }
            _menu.MinimumSize = new Size(Width, 0);
            _menu.Show(this, new Point(0, Height + Theme.S(2)));
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Up || keyData == Keys.Down || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            switch (e.KeyCode)
            {
                case Keys.Down:
                    Choose(_index + 1);
                    e.Handled = true;
                    break;
                case Keys.Up:
                    Choose(_index - 1);
                    e.Handled = true;
                    break;
                case Keys.Space:
                case Keys.Enter:
                case Keys.F4:
                    OpenMenu();
                    e.Handled = true;
                    break;
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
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

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            var border = !Enabled ? Theme.Border : Focused ? Theme.Accent : _hover ? Theme.FieldBorderHover : Theme.FieldBorder;
            using (var path = Theme.Round(rect, Theme.S(10)))
            using (var fill = new SolidBrush(Enabled ? Theme.Card : Theme.FieldDisabled))
            using (var pen = new Pen(border, Focused && Enabled ? Theme.S(2) : 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }

            var pad = Theme.S(12);
            var chevron = Theme.S(10);
            var textRect = new Rectangle(pad, 0, Width - pad * 2 - chevron - Theme.S(6), Height);
            TextRenderer.DrawText(g, SelectedItem == null ? "" : SelectedItem.Text, Font, textRect,
                Enabled ? Theme.Text : Theme.DisabledText,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            var cx = Width - pad - chevron / 2f;
            var cy = Height / 2f;
            using (var pen = new Pen(Enabled ? Theme.Muted : Theme.DisabledText, Math.Max(1.5f, Theme.S(2) * 0.8f)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLines(pen, new[]
                {
                    new PointF(cx - chevron / 2f, cy - chevron / 4f),
                    new PointF(cx, cy + chevron / 4f),
                    new PointF(cx + chevron / 2f, cy - chevron / 4f)
                });
            }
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

    /// <summary>Rounded text input wrapping a borderless TextBox, with placeholder text.</summary>
    internal sealed class TextField : Control
    {
        private const int EmSetCueBanner = 0x1501;
        private string _placeholder = "";

        public TextField()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = Theme.S(42);
            Dock = DockStyle.Fill;
            Margin = new Padding(0, 0, Theme.S(10), 0);
            Box = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = Theme.Font(10.5f),
                BackColor = Theme.Card,
                ForeColor = Theme.Text
            };
            Box.GotFocus += (s, e) => Invalidate();
            Box.LostFocus += (s, e) => Invalidate();
            Box.HandleCreated += (s, e) => ApplyPlaceholder();
            Controls.Add(Box);
        }

        public TextBox Box { get; private set; }

        public string Placeholder
        {
            get { return _placeholder; }
            set
            {
                _placeholder = value ?? "";
                ApplyPlaceholder();
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private void ApplyPlaceholder()
        {
            if (Box.IsHandleCreated)
            {
                SendMessage(Box.Handle, EmSetCueBanner, (IntPtr)1, _placeholder);
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (Box == null)
            {
                // Setting Height in the constructor lays out before the TextBox exists.
                return;
            }
            var pad = Theme.S(14);
            Box.SetBounds(pad, (Height - Box.PreferredHeight) / 2, Math.Max(10, Width - pad * 2), Box.PreferredHeight);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Box.Focus();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Box.BackColor = Enabled ? Theme.Card : Theme.FieldDisabled;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            var focused = Box.Focused && Enabled;
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.Round(rect, Theme.S(10)))
            using (var fill = new SolidBrush(Enabled ? Theme.Card : Theme.FieldDisabled))
            using (var pen = new Pen(focused ? Theme.Accent : Theme.FieldBorder, focused ? Theme.S(2) : 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }
        }
    }

    /// <summary>Small rounded label used for the AC's current state.</summary>
    internal sealed class Chip : Control
    {
        public Chip(string text, Color fill, Color fore)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = Theme.Font(9f, FontStyle.Bold);
            Fill = fill;
            ForeColor = fore;
            Text = text;
            Margin = new Padding(0, Theme.S(8), Theme.S(6), 0);
            var size = TextRenderer.MeasureText(text, Font);
            Size = new Size(size.Width + Theme.S(20), Theme.S(26));
        }

        public Color Fill { get; private set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.Round(rect, rect.Height / 2f))
            using (var fill = new SolidBrush(Fill))
            {
                g.FillPath(fill, path);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    /// <summary>Numbered circle shown next to each card's title.</summary>
    internal sealed class StepBadge : Control
    {
        public StepBadge(string number)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Text = number;
            Font = Theme.Display(10.5f);
            Size = new Size(Theme.S(30), Theme.S(30));
            Margin = new Padding(0, Theme.S(2), Theme.S(12), 0);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            using (var fill = new SolidBrush(Theme.AccentSoft))
            {
                g.FillEllipse(fill, 0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Theme.Accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    /// <summary>Menu colours that match the rest of the window.</summary>
    internal sealed class MenuRenderer : ToolStripProfessionalRenderer
    {
        public MenuRenderer() : base(new MenuColors())
        {
            RoundedEdges = true;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = Theme.Text;
            base.OnRenderItemText(e);
        }

        private sealed class MenuColors : ProfessionalColorTable
        {
            public override Color MenuItemSelected { get { return Theme.AccentSoft; } }
            public override Color MenuItemBorder { get { return Theme.AccentSoft; } }
            public override Color MenuBorder { get { return Theme.FieldBorder; } }
            public override Color ToolStripDropDownBackground { get { return Theme.Card; } }
            public override Color ImageMarginGradientBegin { get { return Theme.Card; } }
            public override Color ImageMarginGradientMiddle { get { return Theme.Card; } }
            public override Color ImageMarginGradientEnd { get { return Theme.Card; } }
            public override Color CheckBackground { get { return Theme.AccentSoft; } }
            public override Color CheckSelectedBackground { get { return Theme.AccentSoft; } }
            public override Color CheckPressedBackground { get { return Theme.AccentSoft; } }
            public override Color ButtonSelectedBorder { get { return Theme.AccentSoft; } }
        }
    }
}
