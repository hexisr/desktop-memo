using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DeskNote
{
    internal class EditorForm : Form
    {
        private readonly Store store;
        private readonly Memo memo;
        private readonly bool isNew;

        public bool Deleted;

        private Label lblTitle;
        private IconButton btnClose;
        private Label lblContent;
        private Label lblKind;
        private Label lblImp;
        private Label lblDue;
        private FieldBox contentBox;
        private TextBox txtContent;
        private KindField kindField;
        private DropSelect impSelect;
        private DateTimePicker dtpDate;
        private DateTimePicker dtpTime;
        private CheckBox chkNoDue;
        private CheckBox chkDone;
        private Panel divider;
        private RoundButton btnSave;
        private RoundButton btnCancel;
        private RoundButton btnDelete;

        public EditorForm(Store store, Memo memo, bool isNew)
        {
            this.store = store;
            this.memo = memo;
            this.isNew = isNew;

            Text = isNew ? "新建备忘" : "编辑备忘";
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Color.White;
            Font = Th.F(9f, false);
            ClientSize = new Size(Th.P(560), Th.P(560));
            KeyPreview = true;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            Build();
            LoadValues();
            LayoutAll();
        }

        private void Build()
        {
            lblTitle = new Label();
            lblTitle.Text = isNew ? "新建备忘" : "编辑备忘";
            lblTitle.AutoSize = true;
            lblTitle.ForeColor = Th.Text;
            lblTitle.Font = Th.F(12f, true);
            lblTitle.MouseDown += DragWindow;
            Controls.Add(lblTitle);

            btnClose = new IconButton();
            btnClose.Glyph = "\uE8BB";
            btnClose.GlyphColor = Th.Dim;
            btnClose.HoverGlyph = Th.Text;
            btnClose.HoverBack = Th.Hover;
            btnClose.DangerOnHover = true;
            btnClose.Click += delegate { Cancel(); };
            Controls.Add(btnClose);

            lblContent = MkLabel("内容");
            Controls.Add(lblContent);

            contentBox = new FieldBox();
            contentBox.Radius = Th.P(10);
            contentBox.ActiveBorderColor = Th.Accent;
            Controls.Add(contentBox);

            txtContent = new TextBox();
            txtContent.Multiline = true;
            txtContent.BorderStyle = BorderStyle.None;
            txtContent.BackColor = Color.White;
            txtContent.ForeColor = Th.Text;
            txtContent.Font = Th.F(10.5f, false);
            txtContent.ScrollBars = ScrollBars.Vertical;
            txtContent.WordWrap = true;
            txtContent.Enter += delegate { contentBox.SetActive(true); };
            txtContent.Leave += delegate { contentBox.SetActive(false); };
            contentBox.Controls.Add(txtContent);

            lblKind = MkLabel("类型");
            lblImp = MkLabel("重要性");
            Controls.Add(lblKind);
            Controls.Add(lblImp);

            kindField = new KindField(Th.Kinds);
            Controls.Add(kindField);

            impSelect = new DropSelect();
            impSelect.Options = new string[] { "高", "中", "低" };
            impSelect.Dots = true;
            Controls.Add(impSelect);

            lblDue = MkLabel("截止时间");
            Controls.Add(lblDue);

            dtpDate = new DateTimePicker();
            dtpDate.Format = DateTimePickerFormat.Custom;
            dtpDate.CustomFormat = "yyyy 年 M 月 d 日";
            dtpDate.Font = Th.F(9.5f, false);
            Controls.Add(dtpDate);

            dtpTime = new DateTimePicker();
            dtpTime.Format = DateTimePickerFormat.Custom;
            dtpTime.CustomFormat = "HH:mm";
            dtpTime.ShowUpDown = true;
            dtpTime.Font = Th.F(9.5f, false);
            Controls.Add(dtpTime);

            chkNoDue = new CheckBox();
            chkNoDue.Text = "无截止时间";
            chkNoDue.AutoSize = true;
            chkNoDue.ForeColor = Th.Dim;
            chkNoDue.Font = Th.F(9f, false);
            chkNoDue.CheckedChanged += delegate
            {
                bool on = !chkNoDue.Checked;
                dtpDate.Enabled = on;
                dtpTime.Enabled = on;
                dtpDate.ForeColor = on ? Th.Text : Th.Faint;
                dtpTime.ForeColor = on ? Th.Text : Th.Faint;
            };
            Controls.Add(chkNoDue);

            divider = new Panel();
            divider.BackColor = Th.Border;
            Controls.Add(divider);

            chkDone = new CheckBox();
            chkDone.Text = "已完成";
            chkDone.AutoSize = true;
            chkDone.ForeColor = Th.Text;
            chkDone.Font = Th.F(9.5f, true);
            Controls.Add(chkDone);

            btnDelete = new RoundButton();
            btnDelete.Text = isNew ? "放弃" : "删除";
            btnDelete.Ghost = true;
            btnDelete.TextColor = Th.Danger;
            btnDelete.GhostBorder = Color.FromArgb(245, 214, 214);
            btnDelete.GhostHoverFill = Color.FromArgb(253, 240, 240);
            btnDelete.Radius = Th.P(9);
            btnDelete.Click += delegate { Delete(); };
            Controls.Add(btnDelete);

            btnCancel = new RoundButton();
            btnCancel.Text = "取消";
            btnCancel.Ghost = true;
            btnCancel.TextColor = Th.Text;
            btnCancel.Radius = Th.P(9);
            btnCancel.Click += delegate { Cancel(); };
            Controls.Add(btnCancel);

            btnSave = new RoundButton();
            btnSave.Text = "保存";
            btnSave.Radius = Th.P(9);
            btnSave.Click += delegate { Save(); };
            Controls.Add(btnSave);
        }

        private Label MkLabel(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = false;
            l.ForeColor = Th.Dim;
            l.Font = Th.F(8.5f, true);
            l.TextAlign = ContentAlignment.MiddleLeft;
            return l;
        }

        private void LoadValues()
        {
            txtContent.Text = memo.Content ?? "";
            kindField.Value = string.IsNullOrEmpty(memo.Kind) ? "其他" : memo.Kind;
            int imp = Math.Max(0, Math.Min(2, memo.Importance));
            impSelect.SelectedIndex = imp;
            chkDone.Checked = memo.Done;
            chkNoDue.Checked = !memo.Due.HasValue;
            if (memo.Due.HasValue)
            {
                dtpDate.Value = memo.Due.Value.Date;
                dtpTime.Value = DateTime.Today.Add(memo.Due.Value.TimeOfDay);
            }
            else
            {
                DateTime now = DateTime.Now;
                dtpDate.Value = DateTime.Today;
                dtpTime.Value = DateTime.Today.AddHours(now.Hour < 22 ? 22 : 9);
            }
            bool on = !chkNoDue.Checked;
            dtpDate.Enabled = on;
            dtpTime.Enabled = on;
            dtpDate.ForeColor = on ? Th.Text : Th.Faint;
            dtpTime.ForeColor = on ? Th.Text : Th.Faint;

            txtContent.Select(txtContent.Text.Length, 0);
        }

        private void LayoutAll()
        {
            int W = ClientSize.Width;
            int H = ClientSize.Height;
            int m = Th.P(26);
            int w = W - m * 2;
            int lblH = Th.P(15);
            int gap = Th.P(6);
            int ctlH = Th.P(36);
            int rowGap = Th.P(16);

            lblTitle.Location = new Point(m, Th.P(20));
            btnClose.SetBounds(W - m - Th.P(28), Th.P(16), Th.P(28), Th.P(28));

            int footerTop = H - Th.P(24) - Th.P(40);
            int y = Th.P(74);

            lblContent.SetBounds(m, y, w, lblH);
            y += lblH + gap;

            int lower = (lblH + gap + ctlH) + rowGap + (lblH + gap + ctlH) + Th.P(20);
            int boxH = Math.Max(Th.P(110), footerTop - Th.P(18) - lower - y);
            contentBox.SetBounds(m, y, w, boxH);
            txtContent.SetBounds(Th.P(14), Th.P(12), Math.Max(10, w - Th.P(28)), Math.Max(10, boxH - Th.P(24)));
            y += boxH + Th.P(18);

            int colW = (w - Th.P(16)) / 2;
            lblKind.SetBounds(m, y, colW, lblH);
            lblImp.SetBounds(m + colW + Th.P(16), y, colW, lblH);
            y += lblH + gap;
            kindField.SetBounds(m, y, colW, ctlH);
            impSelect.SetBounds(m + colW + Th.P(16), y, colW, ctlH);
            y += ctlH + rowGap;

            lblDue.SetBounds(m, y, w, lblH);
            y += lblH + gap;
            int dh = dtpDate.Height;
            if (dh < Th.P(24)) dh = Th.P(26);
            int dw = Th.P(170);
            int tw = Th.P(94);
            dtpDate.SetBounds(m, y + (ctlH - dh) / 2, dw, dh);
            dtpTime.SetBounds(m + dw + Th.P(10), y + (ctlH - dh) / 2, tw, dh);
            chkNoDue.Location = new Point(m + dw + Th.P(10) + tw + Th.P(16), y + (ctlH - chkNoDue.Height) / 2);

            divider.SetBounds(m, footerTop - Th.P(14), w, 1);
            btnDelete.SetBounds(m, footerTop + Th.P(2), Th.P(88), Th.P(36));
            btnSave.SetBounds(W - m - Th.P(92), footerTop + Th.P(2), Th.P(92), Th.P(36));
            btnCancel.SetBounds(W - m - Th.P(92) - Th.P(10) - Th.P(84), footerTop + Th.P(2), Th.P(84), Th.P(36));
            chkDone.Location = new Point(m + Th.P(104), footerTop + Th.P(11));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (lblTitle != null) LayoutAll();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(Th.Border, 1f))
            {
                g.DrawRectangle(p, 0.5f, 0.5f, ClientSize.Width - 1f, ClientSize.Height - 1f);
            }
        }

        private void DragWindow(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            Native.ReleaseCapture();
            Native.SendMessage(Handle, Native.WM_NCLBUTTONDOWN, (IntPtr)Native.HTCAPTION, IntPtr.Zero);
        }

        private void Save()
        {
            memo.Content = txtContent.Text;
            string kind = (kindField.Value ?? "").Trim();
            memo.Kind = kind.Length == 0 ? "其他" : kind;
            memo.Importance = impSelect.SelectedIndex < 0 ? 1 : impSelect.SelectedIndex;
            if (chkNoDue.Checked) memo.Due = null;
            else memo.Due = dtpDate.Value.Date + dtpTime.Value.TimeOfDay;
            memo.Done = chkDone.Checked;
            memo.Updated = DateTime.Now;
            if (memo.Due.HasValue && memo.Due.Value > DateTime.Now) memo.Notified = false;
            store.Settings.LastKind = memo.Kind;

            DialogResult = DialogResult.OK;
            Close();
        }

        private void Cancel()
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void Delete()
        {
            if (isNew)
            {
                Deleted = true;
                DialogResult = DialogResult.OK;
                Close();
                return;
            }

            string title = Fmt.FirstLine(memo.Content);
            if (title.Length > 40) title = title.Substring(0, 40) + "…";
            if (title.Length == 0) title = "（空备忘）";
            DialogResult r = MessageBox.Show(this, "确定删除这条备忘吗？\r\n\r\n" + title, "删除备忘",
                MessageBoxButtons.OKCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (r != DialogResult.OK) return;

            Deleted = true;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Cancel(); return true; }
            if (keyData == (Keys.Control | Keys.Enter)) { Save(); return true; }
            if (keyData == (Keys.Control | Keys.S)) { Save(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
