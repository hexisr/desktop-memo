using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DeskNote
{
    internal class RoundButton : Control
    {
        public Color FillColor = Th.Accent;
        public Color TextColor = Color.White;
        public Color GhostBorder = Th.Border;
        public Color GhostHoverFill = Th.Hover;
        public int Radius = 9;
        public bool Ghost = false;

        private bool hover;
        private bool down;

        public RoundButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = Th.F(9.5f, true);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            if (r.Width <= 0 || r.Height <= 0) return;

            using (GraphicsPath path = Th.Round(r, Radius))
            {
                if (Ghost)
                {
                    Color bg = down ? Th.Divider : (hover ? GhostHoverFill : Color.Transparent);
                    if (bg.A > 0)
                    {
                        using (var b = new SolidBrush(bg)) g.FillPath(b, path);
                    }
                    using (var p = new Pen(hover ? Th.Mix(GhostBorder, TextColor, 0.25f) : GhostBorder, 1f))
                        g.DrawPath(p, path);
                }
                else
                {
                    Color c = down ? Th.Shade(FillColor, -18) : (hover ? Th.Shade(FillColor, 10) : FillColor);
                    using (var b = new SolidBrush(c)) g.FillPath(b, path);
                }
            }

            TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), TextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }

    internal class IconButton : Control
    {
        public string Glyph = "\uE711";
        public Color GlyphColor = Th.HeaderSub;
        public Color HoverBack = Color.FromArgb(38, 255, 255, 255);
        public Color HoverGlyph = Th.HeaderText;
        public bool DangerOnHover = false;
        public bool Active = false;
        public Color ActiveColor = Color.FromArgb(255, 255, 255);

        private bool hover;

        public IconButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = Th.IF(10f);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color back = Color.Transparent;
            Color glyph = Active ? ActiveColor : GlyphColor;
            if (hover)
            {
                back = DangerOnHover ? Color.FromArgb(230, 229, 72, 77) : HoverBack;
                glyph = DangerOnHover ? Color.White : HoverGlyph;
            }
            if (back.A > 0)
            {
                using (GraphicsPath path = Th.Round(new RectangleF(0, 0, Width, Height), Th.P(7)))
                using (var b = new SolidBrush(back)) g.FillPath(b, path);
            }
            if (Active && !hover)
            {
                using (var b = new SolidBrush(Color.FromArgb(60, Th.Accent)))
                using (GraphicsPath path = Th.Round(new RectangleF(0, 0, Width, Height), Th.P(7)))
                    g.FillPath(b, path);
            }
            TextRenderer.DrawText(g, Glyph, Th.IF(10f), new Rectangle(0, 0, Width, Height), glyph,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    internal class FieldBox : Panel
    {
        public int Radius = 8;
        public Color FillColor = Color.White;
        public Color BorderColor = Th.Border;
        public Color ActiveBorderColor = Th.Accent;
        public bool Active = false;

        public FieldBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
            BackColor = Color.White;
        }

        public void SetActive(bool on)
        {
            if (Active == on) return;
            Active = on;
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width > 2 && Height > 2)
            {
                try { Region = new Region(Th.Round(new RectangleF(0, 0, Width, Height), Radius)); }
                catch { }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Th.Round(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Radius))
            {
                using (var b = new SolidBrush(FillColor)) g.FillPath(b, path);
                using (var p = new Pen(Active ? ActiveBorderColor : BorderColor, Active ? 1.6f : 1f))
                    g.DrawPath(p, path);
            }
            base.OnPaint(e);
        }
    }

    internal class CardPanel : Panel
    {
        public int Radius = 12;

        public CardPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
            BackColor = Color.White;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width > 2 && Height > 2)
            {
                try { Region = new Region(Th.Round(new RectangleF(0, 0, Width, Height), Radius)); }
                catch { }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Th.Round(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Radius))
            {
                using (var b = new SolidBrush(Th.Card)) g.FillPath(b, path);
                using (var p = new Pen(Th.Border, 1f)) g.DrawPath(p, path);
            }
        }
    }

    internal class DropSelect : Control
    {
        public string[] Options = new string[0];
        public bool Dots = false;
        public event EventHandler SelectionChanged;

        private int selected = -1;
        private bool hover;
        private bool open;

        public DropSelect()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = Th.F(9.5f, false);
        }

        public int SelectedIndex
        {
            get { return selected; }
            set
            {
                int v = value;
                if (v < -1) v = -1;
                if (v >= Options.Length) v = Options.Length - 1;
                if (selected == v) return;
                selected = v;
                Invalidate();
                if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
            }
        }

        public string Value
        {
            get { return selected >= 0 && selected < Options.Length ? Options[selected] : ""; }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            ShowMenu();
        }

        private void ShowMenu()
        {
            if (Options.Length == 0) return;
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = Th.F(9.5f, false);
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = true;
            for (int i = 0; i < Options.Length; i++)
            {
                int idx = i;
                ToolStripMenuItem mi = new ToolStripMenuItem(Options[i]);
                mi.Checked = (i == selected);
                mi.Click += delegate { SelectedIndex = idx; };
                menu.Items.Add(mi);
            }
            open = true;
            Invalidate();
            menu.Closed += delegate { open = false; Invalidate(); };
            menu.Show(this, new Point(0, Height + Th.P(2)));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath path = Th.Round(r, Th.P(9)))
            {
                using (var b = new SolidBrush(Color.White)) g.FillPath(b, path);
                Color bc = (hover || open) ? Th.BorderStrong : Th.Border;
                using (var p = new Pen(bc, 1f)) g.DrawPath(p, path);
            }

            int left = Th.P(13);
            if (Dots)
            {
                int d = Th.P(9);
                using (var b = new SolidBrush(Th.ImportanceColor(selected)))
                    g.FillEllipse(b, left, (Height - d) / 2, d, d);
                left += Th.P(16);
            }

            string text = Value;
            if (text.Length == 0) text = "未设置";
            TextRenderer.DrawText(g, text, Font, new Rectangle(left, 0, Width - left - Th.P(30), Height),
                Th.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(g, "\uE70D", Th.IF(7.5f),
                new Rectangle(Width - Th.P(26), 0, Th.P(18), Height),
                Th.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            base.OnPaint(e);
        }
    }

    internal class KindField : Control
    {
        public event EventHandler TextValueChanged;

        private readonly TextBox box;
        private readonly string[] options;
        private bool hover;
        private bool active;

        public KindField(string[] options)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            this.options = options ?? new string[0];

            box = new TextBox();
            box.BorderStyle = BorderStyle.None;
            box.BackColor = Color.White;
            box.ForeColor = Th.Text;
            box.Font = Th.F(9.5f, false);
            box.TextChanged += delegate { if (TextValueChanged != null) TextValueChanged(this, EventArgs.Empty); };
            box.Enter += delegate { active = true; Invalidate(); };
            box.Leave += delegate { active = false; Invalidate(); };
            Controls.Add(box);
            Height = Th.P(36);
        }

        public string Value
        {
            get { return box.Text; }
            set { box.Text = value == null ? "" : value; }
        }

        public void FocusInput()
        {
            box.Focus();
            box.SelectionStart = box.Text.Length;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (box != null)
            {
                int h = box.PreferredHeight;
                box.SetBounds(Th.P(13), Math.Max(0, (Height - h) / 2), Math.Max(10, Width - Th.P(46)), h);
            }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (e.X > Width - Th.P(34) && options.Length > 0) ShowMenu();
            else FocusInput();
        }

        private void ShowMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = Th.F(9.5f, false);
            menu.ShowImageMargin = false;
            for (int i = 0; i < options.Length; i++)
            {
                string o = options[i];
                ToolStripMenuItem mi = new ToolStripMenuItem(o);
                mi.Click += delegate { Value = o; FocusInput(); };
                menu.Items.Add(mi);
            }
            menu.Show(this, new Point(Width - Th.P(120), Height + Th.P(2)));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath path = Th.Round(r, Th.P(9)))
            {
                using (var b = new SolidBrush(Color.White)) g.FillPath(b, path);
                Color bc = active ? Th.Accent : ((hover) ? Th.BorderStrong : Th.Border);
                using (var p = new Pen(bc, active ? 1.6f : 1f)) g.DrawPath(p, path);
            }
            TextRenderer.DrawText(g, "\uE70D", Th.IF(7.5f),
                new Rectangle(Width - Th.P(26), 0, Th.P(18), Height),
                Th.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            base.OnPaint(e);
        }
    }

    internal static class AppIcon
    {
        public static Bitmap Draw(int size)
        {
            var bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                float pad = size * 0.03f;
                RectangleF r = new RectangleF(pad, pad, size - pad * 2, size - pad * 2);
                using (GraphicsPath path = Th.Round(r, size * 0.24f))
                {
                    using (var lg = new LinearGradientBrush(r, Color.FromArgb(74, 132, 250), Color.FromArgb(122, 94, 240), 50f))
                        g.FillPath(lg, path);
                }
                // paper
                float px = size * 0.26f, py = size * 0.22f;
                RectangleF paper = new RectangleF(px, py, size * 0.48f, size * 0.56f);
                using (GraphicsPath pp = Th.Round(paper, size * 0.07f))
                {
                    using (var b = new SolidBrush(Color.FromArgb(255, 255, 255))) g.FillPath(b, pp);
                }
                using (var pen = new Pen(Color.FromArgb(160, 74, 132, 250), Math.Max(1f, size * 0.055f)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    float x1 = size * 0.34f, x2 = size * 0.66f;
                    g.DrawLine(pen, x1, size * 0.38f, x2, size * 0.38f);
                    g.DrawLine(pen, x1, size * 0.50f, x2, size * 0.50f);
                    g.DrawLine(pen, x1, size * 0.62f, size * 0.55f, size * 0.62f);
                }
                // red dot
                using (var b = new SolidBrush(Color.FromArgb(232, 74, 74)))
                    g.FillEllipse(b, size * 0.63f, size * 0.12f, size * 0.26f, size * 0.26f);
            }
            return bmp;
        }

        public static Icon Create()
        {
            using (Bitmap bmp = Draw(64))
            {
                IntPtr h = bmp.GetHicon();
                return Icon.FromHandle(h);
            }
        }
    }
}
