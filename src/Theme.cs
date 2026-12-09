using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace DeskNote
{
    internal static class Th
    {
        public static float Scale = 1f;

        public static readonly Color Bg = Color.FromArgb(245, 246, 249);
        public static readonly Color HeaderBg = Color.FromArgb(30, 35, 48);
        public static readonly Color HeaderBg2 = Color.FromArgb(42, 49, 67);
        public static readonly Color HeaderText = Color.FromArgb(243, 245, 250);
        public static readonly Color HeaderSub = Color.FromArgb(146, 154, 174);
        public static readonly Color Card = Color.White;
        public static readonly Color Border = Color.FromArgb(227, 231, 239);
        public static readonly Color BorderStrong = Color.FromArgb(205, 212, 225);
        public static readonly Color Text = Color.FromArgb(28, 33, 44);
        public static readonly Color Dim = Color.FromArgb(120, 128, 145);
        public static readonly Color Faint = Color.FromArgb(158, 165, 180);
        public static readonly Color Accent = Color.FromArgb(58, 120, 246);
        public static readonly Color Accent2 = Color.FromArgb(122, 94, 240);
        public static readonly Color AccentSoft = Color.FromArgb(236, 243, 255);
        public static readonly Color High = Color.FromArgb(231, 76, 76);
        public static readonly Color Mid = Color.FromArgb(240, 156, 42);
        public static readonly Color Low = Color.FromArgb(34, 173, 122);
        public static readonly Color Hover = Color.FromArgb(246, 248, 252);
        public static readonly Color Divider = Color.FromArgb(237, 240, 246);
        public static readonly Color Danger = Color.FromArgb(223, 70, 70);

        public static string Family = "Microsoft YaHei UI";
        public static string IconFont = "Segoe Fluent Icons";

        private static readonly Dictionary<string, Font> Cache = new Dictionary<string, Font>();

        public static void Init()
        {
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    Scale = g.DpiX / 96f;
                }
            }
            catch { Scale = 1f; }
            if (Scale < 1f) Scale = 1f;

            Family = PickFont("Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI", "Tahoma");
            IconFont = PickFont("Segoe Fluent Icons", "Segoe MDL2 Assets", "Segoe UI Symbol", Family);
        }

        private static string PickFont(params string[] candidates)
        {
            try
            {
                using (var col = new InstalledFontCollection())
                {
                    var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var f in col.Families) set.Add(f.Name);
                    foreach (var c in candidates) if (set.Contains(c)) return c;
                }
            }
            catch { }
            return candidates[candidates.Length - 1];
        }

        public static int P(float v)
        {
            return (int)Math.Round(v * Scale);
        }

        public static Font F(float size, bool bold)
        {
            if (size < 5f) size = 5f;
            if (size > 40f) size = 40f;
            string key = "t" + size.ToString("0.##") + (bold ? "b" : "");
            Font f;
            if (Cache.TryGetValue(key, out f)) return f;
            f = new Font(Family, size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
            Cache[key] = f;
            return f;
        }

        public static Font IF(float size)
        {
            string key = "i" + size.ToString("0.##");
            Font f;
            if (Cache.TryGetValue(key, out f)) return f;
            f = new Font(IconFont, size, FontStyle.Regular, GraphicsUnit.Point);
            Cache[key] = f;
            return f;
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 1f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180f, 90f);
            p.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f);
            p.AddArc(r.X, r.Bottom - d, d, d, 90f, 90f);
            p.CloseFigure();
            return p;
        }

        public static Color Shade(Color c, int delta)
        {
            return Color.FromArgb(
                Math.Max(0, Math.Min(255, c.R + delta)),
                Math.Max(0, Math.Min(255, c.G + delta)),
                Math.Max(0, Math.Min(255, c.B + delta)));
        }

        public static Color Mix(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        public static Color ImportanceColor(int importance)
        {
            if (importance <= 0) return High;
            if (importance == 1) return Mid;
            return Low;
        }

        public static string ImportanceText(int importance)
        {
            if (importance <= 0) return "高";
            if (importance == 1) return "中";
            return "低";
        }

        public static string[] Kinds = new string[] { "工作", "学习", "生活", "其他" };
    }

    internal static class Fmt
    {
        public static string FirstLine(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            int i = s.IndexOfAny(new char[] { '\r', '\n' });
            string line = i < 0 ? s : s.Substring(0, i);
            return line.Trim();
        }

        private const string WeekCn = "日一二三四五六";

        public static string Due(DateTime d)
        {
            DateTime now = DateTime.Now;
            DateTime today = now.Date;
            DateTime day = d.Date;
            string t = d.ToString("HH:mm");
            if (day == today) return "今天 " + t;
            if (day == today.AddDays(1)) return "明天 " + t;
            if (day == today.AddDays(2)) return "后天 " + t;
            if (day == today.AddDays(-1)) return "昨天 " + t;
            if (day > today && day <= today.AddDays(6)) return "周" + WeekCn[(int)day.DayOfWeek] + " " + t;
            if (day.Year == today.Year) return day.ToString("M月d日") + " " + t;
            return d.ToString("yyyy-MM-dd HH:mm");
        }

        public static string OverdueDays(DateTime d)
        {
            TimeSpan span = DateTime.Now - d;
            if (span.TotalMinutes < 60) return "刚刚到期";
            if (span.TotalDays < 1)
            {
                int h = (int)Math.Floor(span.TotalHours);
                if (h < 1) return "已逾期 " + Math.Max(1, (int)span.TotalMinutes) + " 分钟";
                return "已逾期 " + h + " 小时";
            }
            return "已逾期 " + (int)Math.Floor(span.TotalDays) + " 天";
        }
    }
}
