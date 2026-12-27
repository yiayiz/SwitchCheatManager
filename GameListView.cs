using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace CheatMgr
{
    public class GameListView : Control
    {
        public List<Game> Items = new List<Game>();
        public event Action<Game> GameOpen;

        readonly VScrollBar _sb = new VScrollBar();
        readonly Dictionary<string, Image> _covers = new Dictionary<string, Image>();
        int _scroll;
        int _hover = -1;
        public Game Selected;

        // ---- 所有尺寸都按 DPI 缩放（逻辑值写在 96dpi 上）----
        int P(int v) { return T.Px(v); }
        int CardH { get { return P(170); } }
        int GapX { get { return P(12); } }
        int GapY { get { return P(12); } }
        int Pad { get { return P(14); } }
        int SbW { get { return P(15); } }

        public GameListView()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = T.Bg;
            _sb.Scroll += delegate { _scroll = _sb.Value; Invalidate(); };
            _sb.TabStop = false;
            Controls.Add(_sb);
        }

        int AvailW { get { return Width - SbW - Pad * 2; } }

        int Cols
        {
            get
            {
                int avail = AvailW;
                if (avail < 1) return 1;
                int target = P(260) + GapX;
                int c = (int)Math.Round((double)avail / target);
                if (c < 2) c = 2;
                if (c > 4) c = 4;                 // 一行最多 4 个：卡片够宽，封面够大，名字不被截断
                return c;
            }
        }

        int CardW
        {
            get
            {
                int avail = AvailW;
                int cols = Cols;
                int cw = (avail - GapX * (cols - 1)) / cols;
                int min = P(230);
                return cw < min ? min : cw;
            }
        }

        public void SetItems(List<Game> items)
        {
            Items = items ?? new List<Game>();
            Selected = null;
            _hover = -1;
            _scroll = 0;
            _sb.Value = 0;
            UpdateScroll();
            Invalidate();
        }

        public void RefreshCovers()
        {
            foreach (var im in _covers.Values) im.Dispose();
            _covers.Clear();
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                foreach (var im in _covers.Values) im.Dispose();
                _covers.Clear();
            }
            base.Dispose(disposing);
        }

        public void RefreshLayout() { UpdateScroll(); Invalidate(); }

        public int ColCount { get { return Cols; } }
        public int CardWidth { get { return CardW; } }
        public int CardHeight { get { return CardH; } }

        public int ScrollY { get { return _scroll; } }
        public string DebugInfo()
        {
            return string.Format("bounds={0} scroll={1} sb={2}/{3}/{4} cols={5} cardw={6} cardh={7} S={8}",
                Bounds, _scroll, _sb.Value, _sb.Minimum, _sb.Maximum, Cols, CardW, CardH, T.S);
        }

        Image GetCover(Game g)
        {
            if (!CoverStore.Exists(g.Tid, g.CoverPath)) return null;
            var key = g.Tid + "|" + g.CoverPath;
            Image im;
            if (_covers.TryGetValue(key, out im)) return im;
            im = CoverStore.Load(g.Tid, g.CoverPath);
            if (im != null) _covers[key] = im;
            return im;
        }

        void UpdateScroll()
        {
            int cols = Cols;
            int rows = Items.Count == 0 ? 0 : (Items.Count + cols - 1) / cols;
            int contentH = Pad * 2 + rows * CardH + Math.Max(0, rows - 1) * GapY;
            _sb.Bounds = new Rectangle(Width - SbW, 0, SbW, Height);
            _sb.LargeChange = Math.Max(1, Height);
            _sb.SmallChange = Math.Max(40, P(60));
            _sb.Maximum = Math.Max(0, contentH - 1);
            bool need = contentH > Height;
            _sb.Visible = need;
            if (!need) { _sb.Value = 0; _scroll = 0; }
            else if (_sb.Value > _sb.Maximum - _sb.LargeChange + 1)
                _sb.Value = Math.Max(0, _sb.Maximum - _sb.LargeChange + 1);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateScroll();
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (_sb.Visible)
            {
                int v = _sb.Value - (e.Delta / 120) * P(90);
                if (v < 0) v = 0;
                int max = _sb.Maximum - _sb.LargeChange + 1;
                if (v > max) v = max;
                _sb.Value = v;
                _scroll = v;
                Invalidate();
            }
            base.OnMouseWheel(e);
        }

        Rectangle CardRect(int idx)
        {
            int cols = Cols, cw = CardW;
            int r = idx / cols, c = idx % cols;
            return new Rectangle(Pad + c * (cw + GapX), Pad + r * (CardH + GapY) - _scroll, cw, CardH);
        }

        int HitTest(Point pt)
        {
            int cols = Cols;
            int row = (pt.Y - Pad + _scroll) / (CardH + GapY);
            int col = (pt.X - Pad) / (CardW + GapX);
            if (row < 0 || col < 0 || col >= cols) return -1;
            int idx = row * cols + col;
            if (idx < 0 || idx >= Items.Count) return -1;
            return CardRect(idx).Contains(pt) ? idx : -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = HitTest(e.Location);
            if (h != _hover) { _hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hover != -1) { _hover = -1; Cursor = Cursors.Default; Invalidate(); }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            int h = HitTest(e.Location);
            if (h >= 0)
            {
                Selected = Items[h];
                Invalidate();
                if (GameOpen != null) GameOpen(Selected);
            }
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(T.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

            if (Items.Count == 0)
            {
                var f = T.F(11);
                var s = "没有匹配的游戏，换个关键词或筛选看看";
                var sz = g.MeasureString(s, f);
                using (var b = new SolidBrush(T.Sub))
                    g.DrawString(s, f, b, (Width - sz.Width) / 2, Height / 3);
                return;
            }

            int cols = Cols;
            int firstRow = _scroll / (CardH + GapY);
            int rows = Height / (CardH + GapY) + 2;
            for (int r = firstRow; r <= firstRow + rows; r++)
            {
                if (r < 0) continue;
                for (int c = 0; c < cols; c++)
                {
                    int idx = r * cols + c;
                    if (idx >= Items.Count) continue;
                    var rect = CardRect(idx);
                    if (rect.Bottom < 0 || rect.Top > Height) continue;
                    DrawCard(g, rect, Items[idx], idx == _hover, Items[idx] == Selected);
                }
            }
        }

        void DrawCard(Graphics g, Rectangle r, Game gm, bool hover, bool sel)
        {
            int pad = Pad;
            var bg = sel ? Color.FromArgb(245, 247, 255) : (hover ? T.HoverBg : T.CardBg);
            T.FillRound(g, r, P(12), bg);
            T.StrokeRound(g, r, P(12), sel ? T.Primary : T.Border, sel ? 2f : 1f);

            // ---- 封面（左侧，尽量大）----
            int innerH = CardH - pad * 2;
            int cov = Math.Min(innerH, Math.Max(P(80), (int)Math.Round(CardW * 0.48)));
            var cr = new Rectangle(r.X + pad, r.Y + pad + (innerH - cov) / 2, cov, cov);

            var cover = GetCover(gm);
            var path = T.Round(cr, P(10));
            if (cover != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                var st = g.Save();
                g.SetClip(path);
                g.DrawImage(cover, cr);
                g.Restore(st);
                using (var pen = new Pen(Color.FromArgb(228, 233, 242)))
                    g.DrawPath(pen, path);
            }
            else
            {
                T.FillRound(g, cr, P(10), Color.FromArgb(240, 243, 248));
                using (var b = new SolidBrush(Color.FromArgb(160, 172, 190)))
                {
                    var f = T.F(8f);
                    var s = "无封面";
                    var sz = g.MeasureString(s, f);
                    g.DrawString(s, f, b, cr.X + (cr.Width - sz.Width) / 2, cr.Y + (cr.Height - sz.Height) / 2);
                }
            }
            path.Dispose();

            // ---- 右侧文字 ----
            int tx = cr.Right + P(14);
            int tw = r.Right - pad - tx;
            if (tw < P(70)) tw = P(70);
            int ty = r.Y + pad;

            // 中文名（最多两行）
            var fn = T.F(12f, true);
            var sfW = new StringFormat { Trimming = StringTrimming.EllipsisCharacter };
            sfW.Alignment = StringAlignment.Near;
            var nameRect = new RectangleF(tx, ty, tw, fn.Height * 2 + 2);
            float nh = g.MeasureString(gm.DisplayName, fn, new SizeF(tw, fn.Height * 2 + 2), sfW).Height;
            if (nh < fn.Height) nh = fn.Height;
            using (var b = new SolidBrush(T.Text))
                g.DrawString(gm.DisplayName, fn, b, nameRect, sfW);
            ty += (int)nh + P(2);

            // 英文名
            if (!string.IsNullOrEmpty(gm.En) && gm.En != gm.Zh)
                using (var b = new SolidBrush(T.Sub))
                    g.DrawString(gm.En, T.F(8.5f), b, new RectangleF(tx, ty, tw, P(20)), Ellipsis());
            ty += P(20);

            // 标签行
            ty += P(4);
            int cx = tx;
            cx = Chip(g, cx, ty, gm.Cat, T.F(8f), T.ChipBg, T.ChipFg);
            if (gm.HasMultiPack && cx + P(60) < r.Right - pad)
                cx = Chip(g, cx, ty, gm.PackCount + " 包", T.F(8f), Color.FromArgb(224, 242, 254), Color.FromArgb(3, 105, 161));
            if (gm.IsNew && cx + P(60) < r.Right - pad)
                Chip(g, cx, ty, "NEW", T.F(8f), T.NewBg, T.NewFg);
            ty += P(28);

            // 编号
            ty += P(6);
            using (var b = new SolidBrush(Color.FromArgb(148, 163, 184)))
                g.DrawString(gm.Tid, T.Mono(8f), b, tx, ty);
            ty += P(24);

            // 包数 · 条数
            using (var b = new SolidBrush(T.Text))
                g.DrawString(gm.PackCount + " 个包 · " + gm.TotalCheats + " 条", T.F(9.5f, true), b, tx, ty);
            ty += P(25);

            // 版本 + 来源
            var tail = string.IsNullOrEmpty(gm.VerText) ? string.Join(" · ", gm.SrcList)
                   : gm.VerText + "  ·  " + string.Join(" · ", gm.SrcList);
            using (var b = new SolidBrush(Color.FromArgb(160, 172, 190)))
                g.DrawString(tail, T.F(7.5f), b, new RectangleF(tx, ty, tw, P(16)), Ellipsis());
        }

        static StringFormat Ellipsis()
        {
            var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
            sf.Alignment = StringAlignment.Near;
            sf.LineAlignment = StringAlignment.Near;
            return sf;
        }

        int Chip(Graphics g, int x, int y, string text, Font f, Color bg, Color fg)
        {
            int h = P(22);
            var sz = g.MeasureString(text, f);
            int w = (int)Math.Round(sz.Width) + P(16);
            var rr = new Rectangle(x, y, w, h);
            T.FillRound(g, rr, h / 2, bg);
            using (var b = new SolidBrush(fg))
                g.DrawString(text, f, b, new RectangleF(x + P(8), y + (h - f.Height) / 2f, w, h));
            return x + w + P(6);
        }
    }
}
