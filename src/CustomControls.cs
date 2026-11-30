using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NOXCrosshairPro
{
    internal static class DarkPalette
    {
        public static readonly Color BgWindow = Color.FromArgb(13, 17, 23);
        public static readonly Color BgPanel = Color.FromArgb(20, 25, 33);
        public static readonly Color BgCard = Color.FromArgb(27, 33, 43);
        public static readonly Color BgInput = Color.FromArgb(16, 21, 28);
        public static readonly Color BgHover = Color.FromArgb(36, 44, 58);
        public static readonly Color Border = Color.FromArgb(61, 77, 101);
        public static readonly Color BorderHover = Color.FromArgb(72, 86, 108);
        public static readonly Color Accent = Color.FromArgb(0, 230, 118);
        public static readonly Color AccentHover = Color.FromArgb(40, 245, 145);
        public static readonly Color AccentSoft = Color.FromArgb(20, 56, 40);
        public static readonly Color AccentBlue = Color.FromArgb(56, 139, 253);
        public static readonly Color Danger = Color.FromArgb(220, 62, 62);
        public static readonly Color DangerHover = Color.FromArgb(240, 82, 82);
        public static readonly Color Warning = Color.FromArgb(245, 180, 40);
        public static readonly Color TextPrimary = Color.FromArgb(235, 240, 247);
        public static readonly Color TextMuted = Color.FromArgb(166, 183, 205);

        public static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            if (d <= 0 || bounds.Width <= d || bounds.Height <= d)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class DarkCardPanel : Panel
    {
        private int _radius = 8;
        public bool ShowWallpaper { get; set; }

        public DarkCardPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = DarkPalette.BgCard;
        }

        public int CornerRadius
        {
            get { return _radius; }
            set { _radius = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (!ShowWallpaper) g.Clear(Parent != null ? Parent.BackColor : DarkPalette.BgWindow);

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = DarkPalette.RoundedRect(rect, _radius))
            using (SolidBrush bg = new SolidBrush(ShowWallpaper ? Color.FromArgb(210, 10, 19, 34) : BackColor))
            using (Pen border = new Pen(DarkPalette.Border, 1f))
            {
                g.FillPath(bg, path);
                g.DrawPath(border, path);
            }
        }
    }

    internal sealed class DarkSlider : Control
    {
        private int _min = 0;
        private int _max = 100;
        private int _value = 50;
        private string _suffix = "";
        private bool _dragging = false;

        public event EventHandler ValueChanged;

        public DarkSlider()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(260, 28);
            Cursor = Cursors.Hand;
            BackColor = DarkPalette.BgCard;
        }

        public int Minimum
        {
            get { return _min; }
            set { _min = value; if (_value < _min) _value = _min; Invalidate(); }
        }

        public int Maximum
        {
            get { return _max; }
            set { _max = value; if (_value > _max) _value = _max; Invalidate(); }
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int clamped = value;
                if (clamped < _min) clamped = _min;
                if (clamped > _max) clamped = _max;
                if (clamped != _value)
                {
                    _value = clamped;
                    Invalidate();
                    if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                }
            }
        }

        public string Suffix
        {
            get { return _suffix; }
            set { _suffix = value ?? ""; Invalidate(); }
        }

        public void SetSilent(int val)
        {
            int clamped = val;
            if (clamped < _min) clamped = _min;
            if (clamped > _max) clamped = _max;
            _value = clamped;
            Invalidate();
        }

        private Rectangle TrackRect
        {
            get
            {
                int trackW = Math.Max(40, Width - 58);
                return new Rectangle(8, (Height / 2) - 3, trackW, 6);
            }
        }

        private void UpdateFromMouse(int mouseX)
        {
            Rectangle tr = TrackRect;
            if (_max <= _min) return;
            float pct = (float)(mouseX - tr.X) / (float)tr.Width;
            if (pct < 0f) pct = 0f;
            if (pct > 1f) pct = 1f;
            int newVal = _min + (int)Math.Round(pct * (_max - _min));
            Value = newVal;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled) return;
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                UpdateFromMouse(e.X);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging && Enabled)
            {
                UpdateFromMouse(e.X);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragging = false;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!Enabled) return;
            int step = (e.Delta > 0) ? 1 : -1;
            Value = _value + step;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (BackColor.A == 255) g.Clear(BackColor);

            Rectangle tr = TrackRect;
            float pct = (_max > _min) ? (float)(_value - _min) / (float)(_max - _min) : 0f;
            int fillW = Math.Max(0, (int)Math.Round(pct * tr.Width));

            using (GraphicsPath trackPath = DarkPalette.RoundedRect(tr, 3))
            using (SolidBrush trackBg = new SolidBrush(DarkPalette.Border))
            {
                g.FillPath(trackBg, trackPath);
            }

            if (fillW > 2)
            {
                Rectangle fillRect = new Rectangle(tr.X, tr.Y, fillW, tr.Height);
                using (GraphicsPath fillPath = DarkPalette.RoundedRect(fillRect, 3))
                using (SolidBrush accentBrush = new SolidBrush(Enabled ? DarkPalette.Accent : DarkPalette.TextMuted))
                {
                    g.FillPath(accentBrush, fillPath);
                }
            }

            int thumbX = tr.X + fillW;
            int thumbY = tr.Y + (tr.Height / 2);
            Rectangle thumbRect = new Rectangle(thumbX - 7, thumbY - 7, 14, 14);
            using (SolidBrush thumbBrush = new SolidBrush(Enabled ? Color.White : DarkPalette.TextMuted))
            using (Pen thumbBorder = new Pen(Enabled ? DarkPalette.Accent : DarkPalette.Border, 2f))
            {
                g.FillEllipse(thumbBrush, thumbRect);
                g.DrawEllipse(thumbBorder, thumbRect);
            }

            var valueBounds = new Rectangle(tr.Right + 9, Math.Max(0, (Height - 22) / 2), Width - tr.Right - 12, 22);
            using (GraphicsPath valuePath = DarkPalette.RoundedRect(valueBounds, 5))
            using (SolidBrush valueBg = new SolidBrush(DarkPalette.BgInput))
            using (Pen border = new Pen(DarkPalette.Border))
            {
                g.FillPath(valueBg, valuePath);
                g.DrawPath(border, valuePath);
            }
            string txt = _value.ToString() + _suffix;
            using (Font f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (SolidBrush tb = new SolidBrush(Enabled ? DarkPalette.TextPrimary : DarkPalette.TextMuted))
            {
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString(txt, f, tb, valueBounds, sf);
            }
        }
    }

    internal sealed class DarkToggle : Control
    {
        private bool _checked = false;
        private string _label = "";

        public event EventHandler CheckedChanged;

        public DarkToggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(210, 26);
            Cursor = Cursors.Hand;
            BackColor = DarkPalette.BgCard;
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                    if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                }
            }
        }

        public string LabelText
        {
            get { return _label; }
            set { _label = value ?? ""; Invalidate(); }
        }

        public void SetSilent(bool val)
        {
            _checked = val;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (!Enabled) return;
            Checked = !Checked;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (BackColor.A == 255) g.Clear(BackColor);

            Rectangle pill = new Rectangle(2, (Height - 20) / 2, 38, 20);
            Color pillColor = Enabled ? (_checked ? DarkPalette.Accent : DarkPalette.Border) : DarkPalette.Border;
            using (GraphicsPath p = DarkPalette.RoundedRect(pill, 10))
            using (SolidBrush bg = new SolidBrush(pillColor))
            {
                g.FillPath(bg, p);
            }

            int knobX = _checked ? (pill.Right - 17) : (pill.X + 3);
            Rectangle knob = new Rectangle(knobX, pill.Y + 3, 14, 14);
            using (SolidBrush kb = new SolidBrush(Enabled ? Color.White : DarkPalette.TextMuted))
            {
                g.FillEllipse(kb, knob);
            }

            if (!string.IsNullOrEmpty(_label))
            {
                using (Font f = new Font("Segoe UI", 9f, FontStyle.Regular))
                using (SolidBrush tb = new SolidBrush(Enabled ? DarkPalette.TextPrimary : DarkPalette.TextMuted))
                {
                    StringFormat sf = new StringFormat();
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(_label, f, tb, new RectangleF(46, 0, Width - 48, Height), sf);
                }
            }
        }
    }

    internal enum DarkButtonStyle
    {
        Secondary,
        Primary,
        Danger,
        OutlineAccent
    }

    internal sealed class DarkButton : Control
    {
        private bool _hover = false;
        private bool _pressed = false;
        private DarkButtonStyle _style = DarkButtonStyle.Secondary;

        public DarkButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(110, 30);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            BackColor = DarkPalette.BgPanel;
        }

        public DarkButtonStyle ButtonStyle
        {
            get { return _style; }
            set { _style = value; Invalidate(); }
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
            _pressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _pressed = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (BackColor.A == 255) g.Clear(Parent != null && Parent.BackColor.A == 255 ? Parent.BackColor : BackColor);

            Color fill;
            Color textColor;
            Color borderColor;

            if (!Enabled)
            {
                fill = DarkPalette.BgCard;
                textColor = DarkPalette.TextMuted;
                borderColor = DarkPalette.Border;
            }
            else if (_style == DarkButtonStyle.Primary)
            {
                fill = _hover ? DarkPalette.AccentHover : DarkPalette.Accent;
                textColor = Color.FromArgb(10, 14, 18);
                borderColor = fill;
            }
            else if (_style == DarkButtonStyle.Danger)
            {
                fill = _hover ? DarkPalette.DangerHover : DarkPalette.Danger;
                textColor = Color.White;
                borderColor = fill;
            }
            else if (_style == DarkButtonStyle.OutlineAccent)
            {
                fill = _pressed ? DarkPalette.BgInput : (_hover ? Color.FromArgb(24, 68, 48) : DarkPalette.AccentSoft);
                textColor = DarkPalette.Accent;
                borderColor = _hover ? DarkPalette.AccentHover : DarkPalette.Accent;
            }
            else
            {
                fill = _pressed ? DarkPalette.BgInput : (_hover ? DarkPalette.BgHover : DarkPalette.BgCard);
                textColor = DarkPalette.TextPrimary;
                borderColor = _hover ? DarkPalette.BorderHover : DarkPalette.Border;
            }

            Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath path = DarkPalette.RoundedRect(rect, 6))
            using (SolidBrush bg = new SolidBrush(fill))
            using (Pen border = new Pen(borderColor, 1f))
            using (SolidBrush tb = new SolidBrush(textColor))
            {
                g.FillPath(bg, path);
                g.DrawPath(border, path);
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(Text, Font, tb, rect, sf);
            }
        }
    }

    internal sealed class DarkTextBox : Panel
    {
        private readonly TextBox _inner;
        private bool _focused = false;

        public new event EventHandler TextChanged;
        public new event KeyEventHandler KeyDown;
        public new event EventHandler Leave;

        public DarkTextBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = DarkPalette.BgInput;
            Padding = new Padding(8, 5, 8, 4);
            Size = new Size(160, 28);

            _inner = new TextBox();
            _inner.BorderStyle = BorderStyle.None;
            _inner.BackColor = DarkPalette.BgInput;
            _inner.ForeColor = DarkPalette.TextPrimary;
            _inner.Font = new Font("Segoe UI", 9f);
            _inner.Dock = DockStyle.Fill;

            _inner.GotFocus += delegate { _focused = true; Invalidate(); };
            _inner.LostFocus += delegate
            {
                _focused = false;
                Invalidate();
                if (Leave != null) Leave(this, EventArgs.Empty);
            };
            _inner.TextChanged += delegate
            {
                if (TextChanged != null) TextChanged(this, EventArgs.Empty);
            };
            _inner.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (KeyDown != null) KeyDown(this, e);
            };

            Controls.Add(_inner);
        }

        public override string Text
        {
            get { return _inner.Text; }
            set { _inner.Text = value ?? ""; }
        }

        public bool ReadOnly
        {
            get { return _inner.ReadOnly; }
            set
            {
                _inner.ReadOnly = value;
                _inner.BackColor = DarkPalette.BgInput;
                _inner.ForeColor = value ? DarkPalette.TextPrimary : DarkPalette.TextPrimary;
            }
        }

        public Font TextFont
        {
            get { return _inner.Font; }
            set { _inner.Font = value; }
        }

        public void SelectAllText()
        {
            _inner.Focus();
            _inner.SelectAll();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            _inner.Focus();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : DarkPalette.BgCard);

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            Color borderColor = _focused ? DarkPalette.Accent : DarkPalette.Border;
            using (GraphicsPath path = DarkPalette.RoundedRect(rect, 6))
            using (SolidBrush bg = new SolidBrush(DarkPalette.BgInput))
            using (Pen border = new Pen(borderColor, 1f))
            {
                g.FillPath(bg, path);
                g.DrawPath(border, path);
            }
        }
    }

    internal sealed class DarkColorSwatch : Control
    {
        private Color _swatchColor = Color.Lime;
        private bool _selected = false;
        private bool _hover = false;

        public DarkColorSwatch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(60, 26);
            Cursor = Cursors.Hand;
        }

        public Color SwatchColor
        {
            get { return _swatchColor; }
            set { _swatchColor = value; Invalidate(); }
        }

        public bool Selected
        {
            get { return _selected; }
            set { _selected = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : DarkPalette.BgCard);

            Rectangle outer = new Rectangle(1, 1, Width - 3, Height - 3);
            if (_selected)
            {
                using (GraphicsPath op = DarkPalette.RoundedRect(outer, 5))
                using (Pen ring = new Pen(Color.White, 2f))
                {
                    g.DrawPath(ring, op);
                }
                Rectangle inner = new Rectangle(4, 4, Width - 9, Height - 9);
                using (GraphicsPath ip = DarkPalette.RoundedRect(inner, 3))
                using (SolidBrush sb = new SolidBrush(_swatchColor))
                {
                    g.FillPath(sb, ip);
                }
            }
            else
            {
                using (GraphicsPath path = DarkPalette.RoundedRect(outer, 5))
                using (SolidBrush sb = new SolidBrush(Enabled ? _swatchColor : Color.FromArgb(90, _swatchColor)))
                using (Pen bp = new Pen((_hover && Enabled) ? Color.White : DarkPalette.Border, 1f))
                {
                    g.FillPath(sb, path);
                    g.DrawPath(bp, path);
                }
            }
        }
    }

    internal sealed class HotkeyButton : Control
    {
        private Keys _hotkey = Keys.None;
        private bool _listening = false;
        private bool _hover = false;

        public event EventHandler HotkeyChanged;

        public HotkeyButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(150, 30);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            BackColor = DarkPalette.BgPanel;
        }

        public Keys Hotkey
        {
            get { return _hotkey; }
            set { _hotkey = value; Invalidate(); }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Focus();
            _listening = true;
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            _listening = false;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }

        protected override bool IsInputKey(Keys keyData)
        {
            return _listening || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (!_listening)
            {
                base.OnKeyDown(e);
                return;
            }

            e.Handled = true;
            e.SuppressKeyPress = true;

            Keys code = e.KeyCode;
            if (code == Keys.ControlKey || code == Keys.ShiftKey || code == Keys.Menu ||
                code == Keys.LWin || code == Keys.RWin)
            {
                return;
            }

            if (code == Keys.Escape)
            {
                _hotkey = Keys.None;
            }
            else
            {
                _hotkey = code;
            }

            _listening = false;
            Invalidate();
            if (HotkeyChanged != null) HotkeyChanged(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (BackColor.A == 255) g.Clear(Parent != null && Parent.BackColor.A == 255 ? Parent.BackColor : BackColor);

            Color fill = _listening ? DarkPalette.AccentSoft : (_hover ? DarkPalette.BgHover : DarkPalette.BgInput);
            Color border = _listening ? DarkPalette.Accent : (_hover ? DarkPalette.BorderHover : DarkPalette.Border);
            Color txtColor = _listening ? DarkPalette.Accent : DarkPalette.TextPrimary;
            string label = _listening ? "Pressione uma tecla..." : (_hotkey == Keys.None ? "(Desativado)" : _hotkey.ToString());

            Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath path = DarkPalette.RoundedRect(rect, 6))
            using (SolidBrush bg = new SolidBrush(fill))
            using (Pen bp = new Pen(border, 1.2f))
            using (SolidBrush tb = new SolidBrush(txtColor))
            {
                g.FillPath(bg, path);
                g.DrawPath(bp, path);
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(label, Font, tb, rect, sf);
            }
        }
    }

    internal sealed class DarkComboBox : Control
    {
        private readonly List<string> _items = new List<string>();
        private int _selectedIndex = -1;
        private bool _hover = false;
        private bool _isOpen = false;
        private long _lastClosedTick = 0;
        private ToolStripDropDown _dropDown;

        public event EventHandler SelectedIndexChanged;

        public DarkComboBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(180, 28);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            BackColor = DarkPalette.BgPanel;
        }

        public int ItemCount
        {
            get { return _items.Count; }
        }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                int clamped = value;
                if (_items.Count == 0) clamped = -1;
                else if (clamped < -1) clamped = -1;
                else if (clamped >= _items.Count) clamped = _items.Count - 1;

                if (clamped != _selectedIndex)
                {
                    _selectedIndex = clamped;
                    Invalidate();
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                }
            }
        }

        public string SelectedItem
        {
            get
            {
                if (_selectedIndex >= 0 && _selectedIndex < _items.Count)
                {
                    return _items[_selectedIndex];
                }
                return "";
            }
        }

        public void ClearItems()
        {
            _items.Clear();
            _selectedIndex = -1;
            Invalidate();
        }

        public void AddItem(string text)
        {
            _items.Add(text ?? "");
        }

        public void SetSelectedIndexSilent(int idx)
        {
            if (_items.Count == 0) _selectedIndex = -1;
            else if (idx < 0) _selectedIndex = -1;
            else if (idx >= _items.Count) _selectedIndex = _items.Count - 1;
            else _selectedIndex = idx;
            Invalidate();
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

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left) return;

            long now = Environment.TickCount;
            if (Math.Abs(now - _lastClosedTick) < 180)
            {
                return;
            }

            if (_isOpen)
            {
                CloseDropDown();
            }
            else
            {
                OpenDropDown();
            }
        }

        private void CloseDropDown()
        {
            if (_dropDown != null)
            {
                _dropDown.Close();
            }
        }

        private void OpenDropDown()
        {
            if (_items.Count == 0) return;

            int rowHeight = 28;
            int maxVisible = Math.Min(10, _items.Count);
            int popupH = (maxVisible * rowHeight) + 6;
            int popupW = Math.Max(Width, 160);

            DarkDropdownPopup popupList = new DarkDropdownPopup(_items, _selectedIndex, rowHeight, popupW, popupH);
            popupList.ItemChosen += delegate(int idx)
            {
                CloseDropDown();
                SelectedIndex = idx;
            };

            _dropDown = new ToolStripDropDown();
            _dropDown.AutoSize = false;
            _dropDown.Margin = Padding.Empty;
            _dropDown.Padding = Padding.Empty;
            _dropDown.BackColor = DarkPalette.BgPanel;
            _dropDown.DropShadowEnabled = true;
            _dropDown.Size = new Size(popupW, popupH);

            ToolStripControlHost host = new ToolStripControlHost(popupList);
            host.Margin = Padding.Empty;
            host.Padding = Padding.Empty;
            host.AutoSize = false;
            host.Size = new Size(popupW, popupH);
            _dropDown.Items.Add(host);

            _dropDown.Closed += delegate
            {
                _isOpen = false;
                _lastClosedTick = Environment.TickCount;
                Invalidate();
            };

            _isOpen = true;
            Invalidate();
            _dropDown.Show(this, new Point(0, Height + 2));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (BackColor.A == 255) g.Clear(Parent != null && Parent.BackColor.A == 255 ? Parent.BackColor : BackColor);

            Color fill = _isOpen ? DarkPalette.BgCard : (_hover ? DarkPalette.BgHover : DarkPalette.BgInput);
            Color border = _isOpen ? DarkPalette.Accent : (_hover ? DarkPalette.BorderHover : DarkPalette.Border);

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = DarkPalette.RoundedRect(rect, 6))
            using (SolidBrush bg = new SolidBrush(fill))
            using (Pen bp = new Pen(border, 1f))
            {
                g.FillPath(bg, path);
                g.DrawPath(bp, path);
            }

            string text = SelectedItem;
            Rectangle textRect = new Rectangle(10, 0, Math.Max(10, Width - 34), Height);
            using (SolidBrush tb = new SolidBrush(Enabled ? DarkPalette.TextPrimary : DarkPalette.TextMuted))
            {
                StringFormat sf = new StringFormat();
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(text, Font, tb, textRect, sf);
            }

            // Chevron vetorial discreto a direita
            int cx = Width - 16;
            int cy = Height / 2;
            Color arrowCol = _isOpen ? DarkPalette.Accent : DarkPalette.TextMuted;
            using (Pen ap = new Pen(arrowCol, 1.8f))
            {
                ap.StartCap = LineCap.Round;
                ap.EndCap = LineCap.Round;
                if (_isOpen)
                {
                    g.DrawLine(ap, cx - 4, cy + 2, cx, cy - 2);
                    g.DrawLine(ap, cx, cy - 2, cx + 4, cy + 2);
                }
                else
                {
                    g.DrawLine(ap, cx - 4, cy - 2, cx, cy + 2);
                    g.DrawLine(ap, cx, cy + 2, cx + 4, cy - 2);
                }
            }
        }
    }

    internal sealed class DarkDropdownPopup : Control
    {
        private readonly List<string> _items;
        private readonly int _selectedIndex;
        private readonly int _rowHeight;
        private int _hoverIndex = -1;
        private int _scrollOffset = 0;

        public event Action<int> ItemChosen;

        public DarkDropdownPopup(List<string> items, int selectedIndex, int rowHeight, int width, int height)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            _items = items;
            _selectedIndex = selectedIndex;
            _rowHeight = rowHeight;
            Size = new Size(width, height);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            BackColor = DarkPalette.BgPanel;

            int visibleCount = Math.Max(1, (height - 6) / _rowHeight);
            if (_selectedIndex >= visibleCount)
            {
                _scrollOffset = Math.Min(_items.Count - visibleCount, _selectedIndex - visibleCount + 1);
            }
        }

        private int VisibleRows
        {
            get { return Math.Max(1, (Height - 6) / _rowHeight); }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int relY = e.Y - 3;
            int idx = (relY >= 0) ? _scrollOffset + (relY / _rowHeight) : -1;
            if (idx < 0 || idx >= _items.Count) idx = -1;
            if (idx != _hoverIndex)
            {
                _hoverIndex = idx;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndex = -1;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            int relY = e.Y - 3;
            int idx = (relY >= 0) ? _scrollOffset + (relY / _rowHeight) : -1;
            if (idx >= 0 && idx < _items.Count && ItemChosen != null)
            {
                ItemChosen(idx);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int maxScroll = Math.Max(0, _items.Count - VisibleRows);
            if (maxScroll <= 0) return;
            int delta = (e.Delta > 0) ? -1 : 1;
            int next = _scrollOffset + delta;
            if (next < 0) next = 0;
            if (next > maxScroll) next = maxScroll;
            if (next != _scrollOffset)
            {
                _scrollOffset = next;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(DarkPalette.BgPanel);

            int maxRows = VisibleRows;
            int count = Math.Min(maxRows, _items.Count - _scrollOffset);

            for (int r = 0; r < count; r++)
            {
                int idx = _scrollOffset + r;
                bool isSel = (idx == _selectedIndex);
                bool isHov = (idx == _hoverIndex);

                Rectangle rowRect = new Rectangle(3, 3 + (r * _rowHeight), Width - 6, _rowHeight - 2);
                if (isSel)
                {
                    using (GraphicsPath p = DarkPalette.RoundedRect(rowRect, 4))
                    using (SolidBrush sb = new SolidBrush(DarkPalette.AccentSoft))
                    {
                        g.FillPath(sb, p);
                    }
                    using (SolidBrush bar = new SolidBrush(DarkPalette.Accent))
                    {
                        g.FillRectangle(bar, rowRect.X + 2, rowRect.Y + 5, 3, rowRect.Height - 10);
                    }
                }
                else if (isHov)
                {
                    using (GraphicsPath p = DarkPalette.RoundedRect(rowRect, 4))
                    using (SolidBrush sb = new SolidBrush(DarkPalette.BgHover))
                    {
                        g.FillPath(sb, p);
                    }
                }

                Color txtColor = isSel ? DarkPalette.Accent : (isHov ? Color.White : DarkPalette.TextPrimary);
                FontStyle fs = isSel ? FontStyle.Bold : FontStyle.Regular;
                using (Font rf = new Font(Font.FontFamily, Font.Size, fs))
                using (SolidBrush tb = new SolidBrush(txtColor))
                {
                    StringFormat sf = new StringFormat();
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    Rectangle tr = new Rectangle(rowRect.X + 10, rowRect.Y, rowRect.Width - 16, rowRect.Height);
                    g.DrawString(_items[idx], rf, tb, tr, sf);
                }
            }

            // Indicador de scroll se houver mais itens
            if (_items.Count > maxRows)
            {
                int barAreaH = Height - 10;
                int thumbH = Math.Max(16, (int)Math.Round((float)maxRows / _items.Count * barAreaH));
                int maxScroll = _items.Count - maxRows;
                int thumbY = 5 + (int)Math.Round((float)_scrollOffset / maxScroll * (barAreaH - thumbH));
                using (SolidBrush sb = new SolidBrush(DarkPalette.BorderHover))
                {
                    g.FillRectangle(sb, Width - 5, thumbY, 2, thumbH);
                }
            }

            using (Pen border = new Pen(DarkPalette.Accent, 1f))
            {
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }
        }
    }

    internal sealed class DarkColorTable : ProfessionalColorTable
    {
        public override Color MenuBorder { get { return DarkPalette.Border; } }
        public override Color MenuItemBorder { get { return DarkPalette.AccentSoft; } }
        public override Color MenuItemSelected { get { return DarkPalette.BgHover; } }
        public override Color MenuItemSelectedGradientBegin { get { return DarkPalette.BgHover; } }
        public override Color MenuItemSelectedGradientEnd { get { return DarkPalette.BgHover; } }
        public override Color MenuItemPressedGradientBegin { get { return DarkPalette.AccentSoft; } }
        public override Color MenuItemPressedGradientEnd { get { return DarkPalette.AccentSoft; } }
        public override Color ToolStripDropDownBackground { get { return DarkPalette.BgPanel; } }
        public override Color ImageMarginGradientBegin { get { return DarkPalette.BgPanel; } }
        public override Color ImageMarginGradientMiddle { get { return DarkPalette.BgPanel; } }
        public override Color ImageMarginGradientEnd { get { return DarkPalette.BgPanel; } }
        public override Color SeparatorDark { get { return DarkPalette.Border; } }
        public override Color SeparatorLight { get { return DarkPalette.Border; } }
        public override Color CheckBackground { get { return DarkPalette.AccentSoft; } }
        public override Color CheckSelectedBackground { get { return DarkPalette.AccentSoft; } }
    }

    internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColorTable())
        {
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = (e.Item != null && e.Item.Enabled) ? DarkPalette.TextPrimary : DarkPalette.TextMuted;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = DarkPalette.TextMuted;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = e.ImageRectangle;
            using (Pen p = new Pen(DarkPalette.Accent, 2f))
            {
                g.DrawLine(p, r.Left + 3, r.Top + 8, r.Left + 7, r.Top + 12);
                g.DrawLine(p, r.Left + 7, r.Top + 12, r.Left + 13, r.Top + 4);
            }
        }
    }
}
