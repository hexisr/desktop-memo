using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace DeskNote
{
    internal class WidgetForm : Form
    {
        private const int MaxItems = 8;

        private readonly Store store;
        private List<Memo> view = new List<Memo>();
        private int hotIndex = -1;
        private bool dragging;
        private bool moved;
        private Point dragScreen;
        private Point dragWindow;

        private Timer tick;
        private Timer flashTimer;
        private NotifyIcon tray;
        private ContextMenuStrip trayMenu;
        private ToolStripMenuItem miTop;
        private ToolStripMenuItem miAuto;
        private ToolStripMenuItem miShow;
        private ToolStripMenuItem miHide;

        private readonly EventWaitHandle showEvent;
        private bool fallback;

        // 当前布局（Measure 里算好，Draw / 命中测试共用）
        private int padX, padY, headH, itemH, itemCount, overflowCount;
        private int overdueCount, openCount;

        public WidgetForm(EventWaitHandle showEvent)
        {
            this.showEvent = showEvent;
            store = Store.Load();

            Text = AppInfo.Title;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.FromArgb(18, 22, 32);
            Font = Th.F(9f, false);
            SetStyle(ControlStyles.Opaque | ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.EnableNotifyMessage, true);

            Width = Th.P(320);
            Height = Th.P(80);

            BuildTray();
            Measure();
            PlaceWindow();
            Rebuild();

            tick = new Timer();
            tick.Interval = 20000;
            tick.Tick += delegate
            {
                Rebuild();
                CheckDue();
            };
            tick.Start();

            flashTimer = new Timer();
            flashTimer.Interval = 2200;
            flashTimer.Tick += delegate
            {
                flashTimer.Stop();
                PlaceZOrder();
            };

            StartShowListener();
        }

        /// <summary>再次双击程序时，把已经在后台运行的实例唤到眼前。</summary>
        private void StartShowListener()
        {
            if (showEvent == null) return;
            Thread t = new Thread(delegate()
            {
                while (true)
                {
                    try
                    {
                        if (!showEvent.WaitOne()) break;
                    }
                    catch { break; }
                    try
                    {
                        if (!IsHandleCreated) continue;
                        BeginInvoke((MethodInvoker)delegate
                        {
                            ShowWidget();
                            FlashToFront();
                        });
                    }
                    catch (InvalidOperationException) { break; }
                    catch { }
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void FlashToFront()
        {
            if (!IsHandleCreated) return;
            Native.SetWindowPos(Handle, Native.HWND_TOP, 0, 0, 0, 0,
                Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            if (flashTimer != null)
            {
                flashTimer.Stop();
                flashTimer.Start();
            }
        }

        // ------------------------------------------------------------- 生命周期

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW  不占任务栏 / 不进 Alt+Tab
                cp.ExStyle |= 0x00080000; // WS_EX_LAYERED     逐像素透明
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            PlaceZOrder();
            Render();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Render();
            FlashToFront(); // 先浮现一下，2 秒后归位到桌面层，避免"看不见"
            Diag(string.Format("shown bounds={0} layered={1} memos={2}", Bounds, !fallback, store.Memos.Count));
        }

        private void Diag(string message)
        {
            try
            {
                File.AppendAllText(Path.Combine(store.DataDir, "widget.log"),
                    DateTime.Now.ToString("MM-dd HH:mm:ss") + "  " + message + "\r\n");
            }
            catch { }
        }

        // ------------------------------------------------------------- 预览渲染

        internal void PreparePreview(bool empty)
        {
            DateTime now = DateTime.Now;
            store.Memos.Clear();
            if (!empty)
            {
                store.Memos.Add(Make("把桌面挂件调成半透明，别再挡着壁纸", "工作", 0, now.Date.AddHours(18).AddMinutes(30), false, now.AddMinutes(-95)));
                store.Memos.Add(Make("给导师发周报，附上实验数据截图", "学习", 1, now.Date.AddDays(1).AddHours(20), false, now.AddMinutes(-40)));
                store.Memos.Add(Make("缴水电费，记得留发票", "生活", 0, now.Date.AddDays(-1).AddHours(-2), false, now.AddHours(-3)));
                store.Memos.Add(Make("买咖啡豆", "生活", 2, null, false, now.AddHours(-8)));
                store.Memos.Add(Make("整理挂件的使用说明", "工作", 2, now.Date.AddDays(2).AddHours(9), true, now.AddHours(-12)));
            }
            Rebuild();
        }

        private static Memo Make(string content, string kind, int importance, DateTime? due, bool done, DateTime updated)
        {
            Memo m = new Memo();
            m.Id = Guid.NewGuid().ToString("N");
            m.Content = content;
            m.Kind = kind;
            m.Importance = importance;
            m.Due = due;
            m.Done = done;
            m.Created = updated;
            m.Updated = updated;
            return m;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Render();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (!fallback) return; // 分层窗口由 UpdateLayeredWindow 负责
            using (var b = new SolidBrush(BackColor)) e.Graphics.FillRectangle(b, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (!fallback) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            e.Graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            Draw(e.Graphics, new Size(Width, Height));
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_MOUSEACTIVATE)
            {
                m.Result = (IntPtr)Native.MA_NOACTIVATE; // 点击不抢焦点
                return;
            }
            base.WndProc(ref m);
        }

        private void PlaceZOrder()
        {
            if (!IsHandleCreated) return;
            if (store.Settings.TopMost)
            {
                Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0,
                    Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            }
            else
            {
                Native.SetWindowPos(Handle, Native.HWND_BOTTOM, 0, 0, 0, 0,
                    Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            }
        }

        private void PlaceWindow()
        {
            AppSettings s = store.Settings;
            int w = Th.P(320);
            int h = ComputeHeight();
            int x, y;

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            if (s.X != int.MinValue && s.Y != int.MinValue)
            {
                x = s.X;
                y = s.Y;
                Rectangle probe = new Rectangle(x, y, w, h);
                if (Rectangle.Intersect(probe, SystemInformation.VirtualScreen).Width < Th.P(80))
                {
                    x = wa.Right - w - Th.P(48);
                    y = wa.Top + Th.P(72);
                }
            }
            else
            {
                x = wa.Right - w - Th.P(48);
                y = wa.Top + Th.P(72);
            }

            SetBounds(x, y, w, h);
            TopMost = s.TopMost;
            EnsureOnScreen();
        }

        /// <summary>把卡片夹到最近的显示器工作区内，避免换分辨率后跑到屏幕外。</summary>
        private void EnsureOnScreen()
        {
            Rectangle r = Bounds;
            Rectangle wa = Screen.FromRectangle(r).WorkingArea;
            int gap = Th.P(8);
            int x = Left;
            int y = Top;
            if (r.Right > wa.Right) x = wa.Right - Width - gap;
            if (x < wa.Left + gap) x = wa.Left + gap;
            if (r.Bottom > wa.Bottom) y = wa.Bottom - Height - gap;
            if (y < wa.Top + gap) y = wa.Top + gap;
            if (x != Left || y != Top) SetBounds(x, y, Width, Height);
        }

        // ------------------------------------------------------------ 数据 / 渲染

        private static int CompareMemos(Memo a, Memo b)
        {
            if (a.Done != b.Done) return a.Done ? 1 : -1;
            if (a.Due.HasValue != b.Due.HasValue) return a.Due.HasValue ? -1 : 1;
            if (a.Due.HasValue)
            {
                int c = a.Due.Value.CompareTo(b.Due.Value);
                if (c != 0) return c;
            }
            if (a.Importance != b.Importance) return a.Importance.CompareTo(b.Importance);
            return b.Updated.CompareTo(a.Updated);
        }

        private void Rebuild()
        {
            view = new List<Memo>();
            overdueCount = 0;
            openCount = 0;
            foreach (Memo m in store.Memos)
            {
                if (!m.Done) openCount++;
                if (m.IsOverdue) overdueCount++;
                if (m.Done && !store.Settings.ShowDone) continue;
                view.Add(m);
            }
            view.Sort(CompareMemos);

            int h = ComputeHeight();
            if (Height != h)
            {
                Height = h;
                Render();
            }
            else
            {
                Render();
            }
            UpdateTrayState();
        }

        private void Measure()
        {
            float pt = store.Settings.FontPt;
            if (pt < 8f) pt = 8f;
            if (pt > 18f) pt = 18f;
            Font body = Th.F(pt, false);

            padX = Th.P(16);
            padY = Th.P(14);
            headH = Th.P(20);
            itemH = Math.Max(Th.P(24), body.Height + Th.P(12));

            itemCount = Math.Min(view.Count, MaxItems);
            overflowCount = view.Count - itemCount;
        }

        private int ComputeHeight()
        {
            Measure();
            int h = padY * 2 + headH + Th.P(10) + itemCount * itemH;
            if (overflowCount > 0) h += Th.P(20);
            if (itemCount == 0) h += Th.P(40);
            return Math.Max(h, Th.P(58));
        }

        private void Render()
        {
            if (!IsHandleCreated || Width <= 0 || Height <= 0) return;
            if (fallback)
            {
                Invalidate();
                return;
            }
            using (Bitmap bmp = BuildBitmap())
            {
                using (Bitmap pre = Native.Premultiplied(bmp))
                {
                    if (!Native.PushLayered(Handle, pre, Left, Top)) EnableFallback();
                }
            }
        }

        /// <summary>UpdateLayeredWindow 失败时的兜底：改成整窗半透明 + 普通绘制。</summary>
        private void EnableFallback()
        {
            fallback = true;
            Diag("layered failed, switching to GDI fallback");
            try
            {
                BackColor = Color.FromArgb(22, 26, 36);
                float o = store.Settings.Opacity;
                if (o < 0.35f) o = 0.78f;
                Opacity = o;
            }
            catch { }
            Invalidate();
        }

        public void SavePreview(string path)
        {
            using (Bitmap bmp = BuildBitmap())
            {
                int margin = Th.P(56);
                using (Bitmap canvas = new Bitmap(bmp.Width + margin * 2, bmp.Height + margin * 2,
                           PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(canvas))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (LinearGradientBrush lg = new LinearGradientBrush(
                        new Rectangle(0, 0, canvas.Width, canvas.Height),
                        Color.FromArgb(120, 150, 196), Color.FromArgb(38, 44, 66), 65f))
                    {
                        g.FillRectangle(lg, new Rectangle(0, 0, canvas.Width, canvas.Height));
                    }
                    g.DrawImage(bmp, margin, margin);
                    canvas.Save(path, ImageFormat.Png);
                }
            }
        }

        private Bitmap BuildBitmap()
        {
            Bitmap bmp = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Transparent);
                Draw(g, new Size(Width, Height));
            }
            return bmp;
        }

        private void Draw(Graphics g, Size size)
        {
            Measure();
            int w = size.Width;
            int h = size.Height;
            float alpha = store.Settings.Opacity;
            if (alpha < 0.3f) alpha = 0.3f;
            if (alpha > 0.98f) alpha = 0.98f;
            int a = (int)Math.Round(255 * alpha);

            // 卡片背景
            RectangleF rect = new RectangleF(0.5f, 0.5f, w - 1f, h - 1f);
            using (GraphicsPath path = Th.Round(rect, Th.P(13)))
            {
                using (LinearGradientBrush lg = new LinearGradientBrush(
                    new Rectangle(0, 0, w, h),
                    Color.FromArgb(a, 30, 36, 50),
                    Color.FromArgb(a, 17, 21, 30), 90f))
                {
                    g.FillPath(lg, path);
                }
                using (Pen p = new Pen(Color.FromArgb((int)(a * 0.20f), 255, 255, 255), 1f))
                {
                    g.DrawPath(p, path);
                }
            }

            Font headFont = Th.F(8.2f, false);
            float bodyPt = store.Settings.FontPt;
            if (bodyPt < 8f) bodyPt = 10f;
            if (bodyPt > 18f) bodyPt = 10f;
            Font bodyFont = Th.F(bodyPt, false);
            Font dueFont = Th.F(Math.Max(7.5f, bodyPt - 1.4f), false);

            // 顶部：日期 + 统计
            DateTime now = DateTime.Now;
            string left = now.ToString("M月d日") + "  " + WeekName(now.DayOfWeek);
            string right = overdueCount > 0
                ? string.Format("{0} 项逾期", overdueCount)
                : string.Format("{0} 项待办", openCount);

            Rectangle headRect = new Rectangle(padX, padY, w - padX * 2, headH);
            DrawText(g, left, headFont, headRect, Color.FromArgb(150, 255, 255, 255), false);
            Color rightColor = overdueCount > 0 ? Color.FromArgb(255, 255, 122, 112) : Color.FromArgb(130, 255, 255, 255);
            DrawText(g, right, headFont, headRect, rightColor, true);

            if (itemCount == 0)
            {
                Rectangle emptyRect = new Rectangle(padX, padY + headH + Th.P(8), w - padX * 2, Th.P(24));
                DrawText(g, "还没有待办", bodyFont, emptyRect, Color.FromArgb(200, 235, 240, 250), false);
                Rectangle hintRect = new Rectangle(padX, emptyRect.Bottom + Th.P(2), w - padX * 2, Th.P(20));
                DrawText(g, "右键这里 → 新建备忘", headFont, hintRect, Color.FromArgb(130, 235, 240, 250), false);
                return;
            }

            int top = padY + headH + Th.P(10);
            for (int i = 0; i < itemCount; i++)
            {
                Memo m = view[i];
                int y = top + i * itemH;

                if (i == hotIndex)
                {
                    Rectangle hot = new Rectangle(padX - Th.P(8), y + Th.P(1),
                        w - (padX - Th.P(8)) * 2, itemH - Th.P(2));
                    using (GraphicsPath hp = Th.Round(hot, Th.P(8)))
                    using (SolidBrush hb = new SolidBrush(Color.FromArgb(26, 255, 255, 255)))
                    {
                        g.FillPath(hb, hp);
                    }
                }

                int cy = y + itemH / 2;
                int d = Th.P(7);
                Color dotColor = m.Done ? Color.FromArgb(110, 170, 178, 195) : Th.ImportanceColor(m.Importance);
                using (SolidBrush db = new SolidBrush(dotColor))
                {
                    g.FillEllipse(db, padX + Th.P(1), cy - d / 2f, d, d);
                }

                string due = m.Due.HasValue ? Fmt.Due(m.Due.Value) : "无截止";
                SizeF dueSize = g.MeasureString(due, dueFont);
                float dueW = dueSize.Width;
                RectangleF dueRect = new RectangleF(w - padX - dueW, y + (itemH - dueSize.Height) / 2f, dueW + 2, dueSize.Height + 2);
                Color dueColor;
                if (m.Done) dueColor = Color.FromArgb(90, 235, 240, 250);
                else if (m.IsOverdue) dueColor = Color.FromArgb(250, 255, 118, 108);
                else if (m.Due.HasValue && m.Due.Value.Date == DateTime.Today) dueColor = Color.FromArgb(240, 246, 176, 88);
                else dueColor = Color.FromArgb(140, 235, 240, 250);
                using (SolidBrush b = new SolidBrush(dueColor))
                {
                    g.DrawString(due, dueFont, b, dueRect);
                }

                float tx = padX + Th.P(15);
                float tw = w - padX - Math.Max(Th.P(40), dueW + Th.P(12)) - tx;
                if (tw < Th.P(20)) tw = Th.P(20);
                string title = Fmt.FirstLine(m.Content);
                if (title.Length == 0) title = "（空备忘）";

                RectangleF titleRect = new RectangleF(tx, y + (itemH - bodyFont.Height) / 2f - Th.P(1), tw, bodyFont.Height + Th.P(2));
                Color titleColor = m.Done
                    ? Color.FromArgb(105, 235, 240, 250)
                    : Color.FromArgb(240, 244, 247, 252);
                using (SolidBrush b = new SolidBrush(titleColor))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    g.DrawString(title, bodyFont, b, titleRect, sf);
                }

                if (m.Done)
                {
                    using (Pen strike = new Pen(Color.FromArgb(120, 235, 240, 250), 1.2f))
                    {
                        float sy = titleRect.Y + bodyFont.Height * 0.62f;
                        g.DrawLine(strike, tx, sy, tx + tw - Th.P(2), sy);
                    }
                }
            }

            if (overflowCount > 0)
            {
                Rectangle of = new Rectangle(padX + Th.P(15), top + itemCount * itemH + Th.P(2),
                    w - padX * 2 - Th.P(15), Th.P(18));
                DrawText(g, string.Format("还有 {0} 项…", overflowCount), headFont, of,
                    Color.FromArgb(120, 235, 240, 250), false);
            }
        }

        private static string WeekName(DayOfWeek d)
        {
            switch (d)
            {
                case DayOfWeek.Monday: return "星期一";
                case DayOfWeek.Tuesday: return "星期二";
                case DayOfWeek.Wednesday: return "星期三";
                case DayOfWeek.Thursday: return "星期四";
                case DayOfWeek.Friday: return "星期五";
                case DayOfWeek.Saturday: return "星期六";
                default: return "星期日";
            }
        }

        private static void DrawText(Graphics g, string text, Font font, Rectangle bounds, Color color, bool rightAlign)
        {
            using (SolidBrush b = new SolidBrush(color))
            using (StringFormat sf = new StringFormat())
            {
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.Alignment = rightAlign ? StringAlignment.Far : StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(text, font, b, bounds, sf);
            }
        }

        // ------------------------------------------------------------- 鼠标交互

        private int HitTest(int clientY)
        {
            int top = padY + headH + Th.P(10);
            int idx = (clientY - top) / Math.Max(1, itemH);
            if (clientY < top || idx < 0 || idx >= itemCount) return -1;
            return idx;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right)
            {
                ShowMenu(e.Location);
                return;
            }
            if (e.Button == MouseButtons.Left)
            {
                dragging = true;
                moved = false;
                dragScreen = Cursor.Position;
                dragWindow = new Point(Left, Top);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging)
            {
                Point now = Cursor.Position;
                int dx = now.X - dragScreen.X;
                int dy = now.Y - dragScreen.Y;
                if (!moved && Math.Abs(dx) + Math.Abs(dy) > Th.P(3)) moved = true;
                if (moved)
                {
                    Native.SetWindowPos(Handle, IntPtr.Zero, dragWindow.X + dx, dragWindow.Y + dy, 0, 0,
                        Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
                }
                return;
            }

            int idx = HitTest(e.Y);
            if (idx != hotIndex)
            {
                hotIndex = idx;
                Render();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (dragging)
            {
                dragging = false;
                if (moved)
                {
                    store.Settings.X = Left;
                    store.Settings.Y = Top;
                    store.Save();
                    PlaceZOrder();
                }
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hotIndex != -1 && !dragging)
            {
                hotIndex = -1;
                Render();
            }
        }

        // ---------------------------------------------------------------- 菜单

        private void ShowMenu(Point at)
        {
            int idx = HitTest(at.Y);
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = Th.F(9f, false);
            menu.ShowImageMargin = false;

            if (idx >= 0)
            {
                Memo m = view[idx];
                string title = Fmt.FirstLine(m.Content);
                if (title.Length > 16) title = title.Substring(0, 16) + "…";
                if (title.Length == 0) title = "空备忘";

                ToolStripMenuItem miEdit = new ToolStripMenuItem("编辑「" + title + "」");
                miEdit.Font = Th.F(9f, true);
                Memo target = m;
                miEdit.Click += delegate { EditMemo(target); };
                menu.Items.Add(miEdit);

                ToolStripMenuItem miDone = new ToolStripMenuItem(m.Done ? "标记为未完成" : "标记为已完成");
                miDone.Click += delegate
                {
                    m.Done = !m.Done;
                    m.Updated = DateTime.Now;
                    store.Save();
                    Rebuild();
                };
                menu.Items.Add(miDone);

                ToolStripMenuItem miDel = new ToolStripMenuItem("删除这条");
                miDel.Click += delegate { DeleteMemo(m); };
                menu.Items.Add(miDel);
                menu.Items.Add(new ToolStripSeparator());
            }

            ToolStripMenuItem miNew = new ToolStripMenuItem("新建备忘…");
            miNew.Click += delegate { NewMemo(); };
            menu.Items.Add(miNew);

            ToolStripMenuItem miShowDone = new ToolStripMenuItem("显示已完成");
            miShowDone.Checked = store.Settings.ShowDone;
            miShowDone.Click += delegate
            {
                store.Settings.ShowDone = !store.Settings.ShowDone;
                store.Save();
                Rebuild();
            };
            menu.Items.Add(miShowDone);

            ToolStripMenuItem miLook = new ToolStripMenuItem("外观");
            ToolStripMenuItem miOpacity = new ToolStripMenuItem("透明度");
            AddOpacityItem(miOpacity, "半透明  60%", 0.60f);
            AddOpacityItem(miOpacity, "微透明  78%", 0.78f);
            AddOpacityItem(miOpacity, "较实    90%", 0.90f);
            miLook.DropDownItems.Add(miOpacity);

            ToolStripMenuItem miFont = new ToolStripMenuItem("字号");
            AddFontItem(miFont, "小", 9f);
            AddFontItem(miFont, "中", 10f);
            AddFontItem(miFont, "大", 11.5f);
            miLook.DropDownItems.Add(miFont);
            menu.Items.Add(miLook);

            ToolStripMenuItem miTopItem = new ToolStripMenuItem("始终置顶显示");
            miTopItem.Checked = store.Settings.TopMost;
            miTopItem.Click += delegate
            {
                store.Settings.TopMost = !store.Settings.TopMost;
                store.Save();
                TopMost = store.Settings.TopMost;
                PlaceZOrder();
                if (trayMenu != null) miTop.Checked = store.Settings.TopMost;
            };
            menu.Items.Add(miTopItem);

            ToolStripMenuItem miAutoItem = new ToolStripMenuItem("开机自动启动");
            miAutoItem.Checked = Autostart.IsEnabled();
            miAutoItem.Click += delegate { ToggleAutostart(); };
            menu.Items.Add(miAutoItem);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem miHide = new ToolStripMenuItem("隐藏到托盘");
            miHide.Click += delegate { HideWidget(); };
            menu.Items.Add(miHide);

            ToolStripMenuItem miExit = new ToolStripMenuItem("退出");
            miExit.Click += delegate { ExitApp(); };
            menu.Items.Add(miExit);

            menu.Closed += delegate { hotIndex = -1; Render(); };
            menu.Show(this, at);
        }

        private void AddOpacityItem(ToolStripMenuItem parent, string text, float value)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.Checked = Math.Abs(store.Settings.Opacity - value) < 0.01f;
            item.Click += delegate
            {
                store.Settings.Opacity = value;
                store.Save();
                Render();
            };
            parent.DropDownItems.Add(item);
        }

        private void AddFontItem(ToolStripMenuItem parent, string text, float value)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.Checked = Math.Abs(store.Settings.FontPt - value) < 0.01f;
            item.Click += delegate
            {
                store.Settings.FontPt = value;
                store.Save();
                Rebuild();
            };
            parent.DropDownItems.Add(item);
        }

        // ------------------------------------------------------------- 增删改

        private void NewMemo()
        {
            Memo m = new Memo();
            m.Id = Guid.NewGuid().ToString("N");
            m.Content = "";
            m.Kind = string.IsNullOrEmpty(store.Settings.LastKind) ? "工作" : store.Settings.LastKind;
            m.Importance = 1;
            m.Created = DateTime.Now;
            m.Updated = DateTime.Now;
            DateTime now = DateTime.Now;
            m.Due = now.Hour < 22 ? now.Date.AddHours(22) : now.Date.AddDays(1).AddHours(22);

            using (EditorForm f = new EditorForm(store, m, true))
            {
                if (f.ShowDialog(this) == DialogResult.OK && !f.Deleted)
                {
                    store.Memos.Add(m);
                    store.Save();
                    Rebuild();
                }
                else if (f.Deleted)
                {
                    // 新建时点删除 = 放弃
                }
            }
        }

        private void EditMemo(Memo m)
        {
            using (EditorForm f = new EditorForm(store, m, false))
            {
                DialogResult r = f.ShowDialog(this);
                if (r == DialogResult.OK)
                {
                    if (f.Deleted) store.Memos.Remove(m);
                    store.Save();
                    Rebuild();
                }
            }
        }

        private void DeleteMemo(Memo m)
        {
            string title = Fmt.FirstLine(m.Content);
            if (title.Length > 40) title = title.Substring(0, 40) + "…";
            if (title.Length == 0) title = "（空备忘）";
            DialogResult r = MessageBox.Show("确定删除这条备忘吗？\r\n\r\n" + title, AppInfo.Title,
                MessageBoxButtons.OKCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (r != DialogResult.OK) return;
            store.Memos.Remove(m);
            store.Save();
            Rebuild();
        }

        // ---------------------------------------------------------------- 托盘

        private void BuildTray()
        {
            Icon ico = AppIcon.Create();
            Icon = ico;

            tray = new NotifyIcon();
            tray.Icon = ico;
            tray.Text = AppInfo.Title;
            tray.Visible = true;
            tray.DoubleClick += delegate { ToggleVisible(); };

            trayMenu = new ContextMenuStrip();
            trayMenu.Font = Th.F(9f, false);
            trayMenu.ShowImageMargin = false;

            miShow = new ToolStripMenuItem("显示桌面备忘");
            miShow.Click += delegate { ShowWidget(); };
            trayMenu.Items.Add(miShow);

            miHide = new ToolStripMenuItem("隐藏桌面备忘");
            miHide.Click += delegate { HideWidget(); };
            trayMenu.Items.Add(miHide);

            trayMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem miNew = new ToolStripMenuItem("新建备忘…");
            miNew.Font = Th.F(9f, true);
            miNew.Click += delegate { ShowWidget(); NewMemo(); };
            trayMenu.Items.Add(miNew);

            miTop = new ToolStripMenuItem("始终置顶显示");
            miTop.Click += delegate
            {
                store.Settings.TopMost = !store.Settings.TopMost;
                store.Save();
                TopMost = store.Settings.TopMost;
                PlaceZOrder();
                miTop.Checked = store.Settings.TopMost;
            };
            trayMenu.Items.Add(miTop);

            miAuto = new ToolStripMenuItem("开机自动启动");
            miAuto.Click += delegate { ToggleAutostart(); };
            trayMenu.Items.Add(miAuto);

            trayMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem miQuit = new ToolStripMenuItem("退出");
            miQuit.Click += delegate { ExitApp(); };
            trayMenu.Items.Add(miQuit);

            trayMenu.Opening += delegate { UpdateTrayState(); };
            tray.ContextMenuStrip = trayMenu;
        }

        private void UpdateTrayState()
        {
            if (miTop != null) miTop.Checked = store.Settings.TopMost;
            if (miAuto != null) miAuto.Checked = Autostart.IsEnabled();
            if (miShow != null) miShow.Enabled = !Visible;
            if (miHide != null) miHide.Enabled = Visible;

            string text = string.Format("桌面备忘录 · {0} 项待办", openCount);
            if (overdueCount > 0) text = string.Format("桌面备忘录 · {0} 项待办，{1} 项逾期", openCount, overdueCount);
            if (text.Length > 63) text = text.Substring(0, 63);
            if (tray != null) tray.Text = text;
        }

        private void ToggleAutostart()
        {
            bool want = !Autostart.IsEnabled();
            Autostart.Set(want);
            bool now = Autostart.IsEnabled();
            if (miAuto != null) miAuto.Checked = now;

            if (now != want)
            {
                string detail = string.IsNullOrEmpty(Autostart.LastError)
                    ? ""
                    : "\r\n\r\n系统返回：" + Autostart.LastError;
                string advice = Native.IsLowIntegrity()
                    ? "\r\n\r\n原因：程序当前以「受限权限」运行（例如从聊天窗口里直接点开程序）。\r\n" +
                      "这种进程不允许写开机启动项。请先退出，然后在「文件资源管理器」里双击运行一次，\r\n" +
                      "或双击项目里的「一键安装并启动.cmd」。"
                    : "\r\n\r\n手动设置：按 Win+R，输入 shell:startup 回车，把「桌面备忘录」的快捷方式拖进那个文件夹。";
                MessageBox.Show(
                    "没能" + (want ? "开启" : "关闭") + "开机自动启动。\r\n" +
                    "已尝试：① 注册表启动项　② 启动文件夹快捷方式。" + detail + advice,
                    AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ToggleVisible()
        {
            if (Visible) HideWidget();
            else ShowWidget();
        }

        private void ShowWidget()
        {
            if (!Visible) Show();
            store.Settings.Visible = true;
            store.Save();
            PlaceZOrder();
            Render();
        }

        private void HideWidget()
        {
            store.Settings.Visible = false;
            store.Save();
            Hide();
            try
            {
                tray.ShowBalloonTip(4000, AppInfo.Title,
                    "已隐藏到后台。图标在屏幕右下角的「^」里，双击它或再启动一次程序即可重新显示。",
                    ToolTipIcon.Info);
            }
            catch { }
        }

        private void ExitApp()
        {
            store.Save();
            if (tray != null) tray.Visible = false;
            Close();
        }

        // ---------------------------------------------------------------- 提醒

        private void CheckDue()
        {
            bool changed = false;
            int shown = 0;
            foreach (Memo m in store.Memos)
            {
                if (m.Done || !m.Due.HasValue || m.Notified) continue;
                if (m.Due.Value > DateTime.Now) continue;
                m.Notified = true;
                changed = true;
                if (shown >= 2) continue;
                if (DateTime.Now - m.Due.Value > TimeSpan.FromDays(1)) continue;
                shown++;
                string text = Fmt.FirstLine(m.Content);
                if (text.Length == 0) text = "备忘到期";
                if (text.Length > 60) text = text.Substring(0, 60) + "…";
                tray.ShowBalloonTip(6000, "备忘到期提醒", text, ToolTipIcon.Warning);
            }
            if (changed) store.Save();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            store.Save();
            if (tick != null) tick.Stop();
            if (flashTimer != null) flashTimer.Stop();
            if (tray != null)
            {
                tray.Visible = false;
                tray.Dispose();
            }
            if (showEvent != null)
            {
                try { showEvent.Close(); } catch { }
            }
            base.OnFormClosing(e);
        }
    }
}
