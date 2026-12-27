using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;

namespace CheatMgr
{
    static class T
    {
        public static readonly Encoding Utf8NoBom = new UTF8Encoding(false);
        public static readonly Color Bg = Color.FromArgb(244, 246, 251);
        public static readonly Color CardBg = Color.White;
        public static readonly Color HoverBg = Color.FromArgb(248, 250, 255);
        public static readonly Color Border = Color.FromArgb(226, 232, 242);
        public static readonly Color Primary = Color.FromArgb(79, 70, 229);
        public static readonly Color PrimarySoft = Color.FromArgb(238, 242, 255);
        public static readonly Color Text = Color.FromArgb(30, 41, 59);
        public static readonly Color Sub = Color.FromArgb(100, 116, 139);
        public static readonly Color ChipBg = Color.FromArgb(238, 242, 255);
        public static readonly Color ChipFg = Color.FromArgb(67, 56, 202);
        public static readonly Color NewBg = Color.FromArgb(255, 237, 213);
        public static readonly Color NewFg = Color.FromArgb(194, 65, 12);
        public static readonly Color OkBg = Color.FromArgb(220, 252, 231);
        public static readonly Color OkFg = Color.FromArgb(22, 101, 52);
        public static readonly Color WarnBg = Color.FromArgb(254, 226, 226);
        public static readonly Color WarnFg = Color.FromArgb(153, 27, 27);
        public static readonly Color ScatterBg = Color.FromArgb(255, 237, 213);
        public static readonly Color ScatterFg = Color.FromArgb(180, 83, 9);

        /// <summary>界面缩放系数（= 屏幕DPI / 96）。125% → 1.25，150% → 1.5。
        /// 字号用"磅"本来就会随 DPI 放大，所以像素级的间距/尺寸也必须按同一系数放大，
        /// 否则高 DPI 下就会出现"字很大、格子很小"的拥挤感。</summary>
        public static float S = 1f;

        public static int Px(int v) { return (int)Math.Round(v * S); }
        public static float Pf(float v) { return v * S; }

        public static void InitScale()
        {
            try
            {
                var env = Environment.GetEnvironmentVariable("CHEATMGR_SCALE");   // 调试用：手动指定缩放
                if (!string.IsNullOrEmpty(env)) { S = Math.Max(1f, float.Parse(env)); return; }
            }
            catch { }
            try
            {
                using (var g = Graphics.FromHwnd(IntPtr.Zero))
                    S = Math.Max(1f, g.DpiX / 96f);
            }
            catch { S = 1f; }
        }

        static readonly Dictionary<float, Font> _fonts = new Dictionary<float, Font>();
        public static Font F(float pt, bool bold = false)
        {
            var key = pt * 10 + (bold ? 1 : 0);
            Font f;
            if (!_fonts.TryGetValue(key, out f))
            {
                f = new Font("Microsoft YaHei UI", pt, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
                _fonts[key] = f;
            }
            return f;
        }

        public static Font Mono(float pt)
        {
            var key = 9000 + pt;
            Font f;
            if (!_fonts.TryGetValue(key, out f))
            {
                f = new Font("Consolas", pt, FontStyle.Regular, GraphicsUnit.Point);
                _fonts[key] = f;
            }
            return f;
        }

        public static GraphicsPath Round(Rectangle r, int rad)
        {
            var p = new GraphicsPath();
            if (r.Width <= 0 || r.Height <= 0) return p;
            int d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, Rectangle r, int rad, Color c)
        {
            using (var path = Round(r, rad))
            using (var b = new SolidBrush(c))
                g.FillPath(b, path);
        }

        public static void StrokeRound(Graphics g, Rectangle r, int rad, Color c, float w = 1f)
        {
            using (var path = Round(r, rad))
            using (var pen = new Pen(c, w))
                g.DrawPath(pen, path);
        }
    }
}
