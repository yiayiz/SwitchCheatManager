using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace CheatMgr
{
    public class PackRow : Control
    {
        public Pack Pack;
        public event Action<Pack> CopyClicked;
        public event Action<Pack> OpenClicked;

        readonly Button _bCopy = new Button();
        readonly Button _bOpen = new Button();

        public PackRow(Pack p)
        {
            Pack = p;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = T.Bg;
            Height = T.Px(64);

            _bCopy.Text = "复制";
            _bCopy.Size = new Size(T.Px(78), T.Px(32));
            _bCopy.FlatStyle = FlatStyle.Flat;
            _bCopy.BackColor = T.Primary;
            _bCopy.ForeColor = Color.White;
            _bCopy.Font = T.F(9f, true);
            _bCopy.FlatAppearance.BorderSize = 0;
            _bCopy.Cursor = Cursors.Hand;
            _bCopy.Click += delegate { if (CopyClicked != null) CopyClicked(Pack); };

            _bOpen.Text = "打开";
            _bOpen.Size = new Size(T.Px(62), T.Px(32));
            _bOpen.FlatStyle = FlatStyle.Flat;
            _bOpen.BackColor = Color.White;
            _bOpen.ForeColor = T.Text;
            _bOpen.Font = T.F(9f);
            _bOpen.FlatAppearance.BorderColor = T.Border;
            _bOpen.Cursor = Cursors.Hand;
            _bOpen.Click += delegate { if (OpenClicked != null) OpenClicked(Pack); };

            Controls.Add(_bCopy);
            Controls.Add(_bOpen);
            PlaceButtons();
        }

        void PlaceButtons()
        {
            int pad = T.Px(14);
            _bOpen.Location = new Point(Width - _bOpen.Width - pad, (Height - _bOpen.Height) / 2);
            _bCopy.Location = new Point(_bOpen.Left - _bCopy.Width - T.Px(8), (Height - _bCopy.Height) / 2);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PlaceButtons();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(T.Bg);
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            T.FillRound(g, r, T.Px(10), Color.White);
            T.StrokeRound(g, r, T.Px(10), T.Border);

            int x = T.Px(16);
            int yTop = T.Px(11);

            bool scatter = Pack.Src.StartsWith("零散");
            var bg = scatter ? T.ScatterBg : T.ChipBg;
            var fg = scatter ? T.ScatterFg : T.ChipFg;
            x = Chip(g, x, yTop, Pack.Src, T.F(8f, true), bg, fg);

            if (!string.IsNullOrEmpty(Pack.Ver))
                using (var b = new SolidBrush(T.Text))
                    g.DrawString(Pack.Ver, T.F(9.5f, true), b, x, yTop - T.Px(1));

            var fmt = new StringFormat { Alignment = StringAlignment.Far, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
            var rightLimit = Width - T.Px(190);
            using (var b = new SolidBrush(T.Sub))
                g.DrawString(Pack.CheatFiles.Count + " 文件 · " + Pack.CheatCount + " 条", T.F(8.5f), b,
                    new RectangleF(T.Px(16), yTop - T.Px(1), Math.Max(40, rightLimit - T.Px(16)), T.Px(20)), fmt);

            using (var b = new SolidBrush(Color.FromArgb(148, 163, 184)))
                g.DrawString(Pack.DirName, T.Mono(8f), b, T.Px(16), T.Px(36));
        }

        int Chip(Graphics g, int x, int y, string text, Font f, Color bg, Color fg)
        {
            int h = T.Px(22);
            var sz = g.MeasureString(text, f);
            int w = (int)Math.Round(sz.Width) + T.Px(16);
            var rr = new Rectangle(x, y, w, h);
            T.FillRound(g, rr, h / 2, bg);
            using (var b = new SolidBrush(fg))
                g.DrawString(text, f, b, new RectangleF(x + T.Px(8), y + (h - f.Height) / 2f, w, h));
            return x + w + T.Px(10);
        }
    }

    public class GameDialog : Form
    {
        readonly Game _g;
        readonly MainForm _owner;
        Panel _head, _body, _foot, _cover;
        FlowLayoutPanel _list;
        Button _bClose, _bAll, _bOpenTarget, _bEdit;
        Label _lblTarget, _lblCopied;
        Rectangle _tidRect = Rectangle.Empty;
        int _headH, _footH, _coverW;
        readonly System.Windows.Forms.Timer _copiedTimer = new System.Windows.Forms.Timer();

        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData == Keys.Escape) { Close(); return true; }
            return base.ProcessDialogKey(keyData);
        }

        public GameDialog(Game g, MainForm owner)
        {
            _g = g; _owner = owner;
            Text = g.DisplayName + " · 金手指包";
            StartPosition = FormStartPosition.CenterParent;
            BackColor = T.Bg;
            Font = T.F(9f);
            Padding = new Padding(0);
            KeyPreview = true;

            _headH = T.Px(112);
            _footH = T.Px(88);
            _coverW = T.Px(276);

            var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            ClientSize = new Size(Math.Min(T.Px(900), wa.Width - T.Px(40)), Math.Min(T.Px(640), wa.Height - T.Px(40)));
            MinimumSize = new Size(Math.Min(T.Px(720), wa.Width / 2), Math.Min(T.Px(480), wa.Height / 2));

            // ---- 顶部：文字信息（整行）----
            _head = new Panel { Dock = DockStyle.None, BackColor = T.Bg };
            _head.Paint += HeadPaint;
            _head.MouseMove += delegate (object s, MouseEventArgs e)
            {
                _head.Cursor = _tidRect.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
            };
            _head.MouseUp += delegate (object s, MouseEventArgs e)
            {
                if (_tidRect.Contains(e.Location)) CopyTid();
            };
            Controls.Add(_head);

            _lblCopied = new Label
            {
                Text = "已复制编号 √", ForeColor = T.OkFg, Visible = false,
                AutoSize = true, Font = T.F(8.5f, true), BackColor = Color.FromArgb(220, 252, 231)
            };
            _head.Controls.Add(_lblCopied);
            _copiedTimer.Interval = 1600;
            _copiedTimer.Tick += delegate { _copiedTimer.Stop(); _lblCopied.Visible = false; };

            // ---- 中部：左封面 + 右条目 ----
            _body = new Panel { Dock = DockStyle.None, BackColor = T.Bg };
            _cover = new Panel { Dock = DockStyle.None, BackColor = T.Bg };
            _cover.Paint += CoverPaint;
            _body.Controls.Add(_cover);

            _list = new FlowLayoutPanel
            {
                Dock = DockStyle.None, AutoScroll = true, BackColor = T.Bg,
                Padding = new Padding(T.Px(0), T.Px(2), T.Px(16), T.Px(10)),
                FlowDirection = FlowDirection.TopDown, WrapContents = false
            };
            _list.Resize += delegate
            {
                foreach (Control c in _list.Controls) c.Width = Math.Max(T.Px(200), _list.ClientSize.Width - T.Px(10));
            };
            foreach (var p in g.Packs)
            {
                var row = new PackRow(p) { Width = T.Px(560), Margin = new Padding(0, 0, 0, T.Px(8)) };
                row.CopyClicked += pg => _owner.CopyOnePack(_g, pg, this);
                row.OpenClicked += pg => { try { System.Diagnostics.Process.Start("explorer.exe", pg.FullPath); } catch { } };
                _list.Controls.Add(row);
            }
            _body.Controls.Add(_list);
            Controls.Add(_body);

            if (g.Packs.Count == 0)
            {
                var empty = new Label { Text = "这个游戏目录下没有可用的金手指包", ForeColor = T.Sub, AutoSize = true, Location = new Point(0, T.Px(10)) };
                _list.Controls.Add(empty);
            }

            // ---- 底部 ----
            _foot = new Panel { Dock = DockStyle.None, BackColor = T.Bg };
            _foot.Paint += FootPaint;
            Controls.Add(_foot);

            _lblTarget = new Label
            {
                Text = "目标：" + _owner.TargetPath(g.Tid),
                ForeColor = T.Sub, AutoSize = false, Font = T.Mono(8.5f), AutoEllipsis = true
            };
            _foot.Controls.Add(_lblTarget);

            _bAll = Btn("全部复制到 TF 卡", 178, T.Primary, Color.White, true);
            _bAll.Click += delegate { _owner.CopyAllPacks(_g, this); };
            _bOpenTarget = Btn("打开卡上目录", 128, Color.White, T.Text, false);
            _bOpenTarget.Click += delegate { _owner.OpenTargetDir(_g); };
            _bEdit = Btn("编辑资料", 100, Color.White, T.Text, false);
            _bEdit.Click += delegate { _owner.EditGame(_g, this); };
            _bClose = Btn("关闭 (Esc)", 92, Color.White, T.Text, false);
            _bClose.Click += delegate { Close(); };
            _foot.Controls.Add(_bAll); _foot.Controls.Add(_bOpenTarget); _foot.Controls.Add(_bEdit); _foot.Controls.Add(_bClose);

            LayoutParts();
        }

        void CopyTid()
        {
            try
            {
                Clipboard.SetText(_g.Tid);
                _lblCopied.Location = new Point(_tidRect.Right + T.Px(10), _tidRect.Top - T.Px(2));
                _lblCopied.Visible = true;
                _lblCopied.BringToFront();
                _copiedTimer.Stop();
                _copiedTimer.Start();
            }
            catch { }
        }

        void LayoutParts()
        {
            if (_head == null || _list == null) return;
            int w = ClientSize.Width, h = ClientSize.Height;
            _head.Bounds = new Rectangle(0, 0, w, _headH);
            _foot.Bounds = new Rectangle(0, h - _footH, w, _footH);
            _body.Bounds = new Rectangle(0, _headH, w, Math.Max(T.Px(80), h - _headH - _footH));
            _cover.Bounds = new Rectangle(0, 0, _coverW, _body.Height);
            _list.Bounds = new Rectangle(_coverW, 0, Math.Max(T.Px(200), w - _coverW), _body.Height);

            if (_lblTarget != null) _lblTarget.SetBounds(T.Px(20), T.Px(13), Math.Max(T.Px(120), w - T.Px(40)), T.Px(22));

            int by = T.Px(44), bh = T.Px(34), bx = T.Px(20);
            if (_bAll != null)
            {
                _bAll.SetBounds(bx, by, T.Px(178), bh);
                bx = _bAll.Right + T.Px(10);
                _bOpenTarget.SetBounds(bx, by, T.Px(128), bh); bx = _bOpenTarget.Right + T.Px(10);
                _bEdit.SetBounds(bx, by, T.Px(100), bh);
                _bClose.SetBounds(w - T.Px(20) - T.Px(92), by, T.Px(92), bh);
            }
            foreach (Control c in _list.Controls) c.Width = Math.Max(T.Px(200), _list.ClientSize.Width - T.Px(10));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutParts();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            LayoutParts();
        }

        Button Btn(string text, int w, Color bg, Color fg, bool bold)
        {
            var b = new Button
            {
                Text = text, Size = new Size(T.Px(w), T.Px(34)),
                FlatStyle = FlatStyle.Flat, BackColor = bg, ForeColor = fg, Font = T.F(9.5f, bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = T.Border;
            return b;
        }

        void CoverPaint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(T.Bg);

            int pad = T.Px(24);
            int side = Math.Min(_cover.Width - pad * 2, _cover.Height - pad);
            if (side < T.Px(60)) side = T.Px(60);
            var cr = new Rectangle((_cover.Width - side) / 2, pad, side, side);

            var cover = _owner.GetCover(_g);
            var path = T.Round(cr, T.Px(12));
            try
            {
                if (cover != null)
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    var st = g.Save();
                    g.SetClip(path);
                    g.DrawImage(cover, cr);
                    g.Restore(st);
                    using (var pen = new Pen(Color.FromArgb(226, 232, 242)))
                        g.DrawPath(pen, path);
                }
                else
                {
                    T.FillRound(g, cr, T.Px(12), Color.FromArgb(238, 242, 247));
                    using (var b = new SolidBrush(T.Sub))
                    {
                        var s = "无封面";
                        var f = T.F(10f);
                        var sz = g.MeasureString(s, f);
                        g.DrawString(s, f, b, cr.X + (cr.Width - sz.Width) / 2, cr.Y + (cr.Height - sz.Height) / 2);
                    }
                }
            }
            finally
            {
                if (cover != null) cover.Dispose();
                path.Dispose();
            }
        }

        void HeadPaint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(T.Bg);

            int pad = T.Px(24);
            int x = pad, w = Width - pad * 2;

            var fn = T.F(16f, true);
            using (var b = new SolidBrush(T.Text))
                g.DrawString(_g.DisplayName, fn, b, new RectangleF(x, T.Px(12), w, fn.Height + T.Px(6)),
                    new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap });

            using (var b = new SolidBrush(T.Sub))
                g.DrawString(_g.En ?? "", T.F(9.5f), b, new RectangleF(x, T.Px(44), w, T.Px(22)),
                    new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap });

            // 编号（可点击复制）
            var ftid = T.Mono(10f);
            int ty = T.Px(72);
            var szT = g.MeasureString(_g.Tid, ftid);
            _tidRect = new Rectangle(x, ty, (int)szT.Width + T.Px(120), T.Px(24));
            using (var b = new SolidBrush(Color.FromArgb(120, 134, 155)))
                g.DrawString(_g.Tid, ftid, b, x, ty);
            using (var b = new SolidBrush(Color.FromArgb(160, 172, 190)))
                g.DrawString("点击复制", T.F(8f), b, x + (int)szT.Width + T.Px(10), ty + T.Px(3));

            using (var b = new SolidBrush(T.Sub))
                g.DrawString(string.Format("类型：{0}   |   {1} 个金手指包   |   合计 {2} 条", _g.Cat, _g.PackCount, _g.TotalCheats),
                    T.F(9.5f), b, x, T.Px(98));

            using (var pen = new Pen(T.Border))
                g.DrawLine(pen, T.Px(20), _headH - 1, Width - T.Px(20), _headH - 1);
        }

        void FootPaint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            using (var pen = new Pen(T.Border))
                g.DrawLine(pen, T.Px(20), 0, Width - T.Px(20), 0);
        }
    }

    public class EditGameForm : Form
    {
        public string Zh, En, Cat;
        public EditGameForm(Game g, string[] cats)
        {
            Text = "编辑游戏资料（" + g.Tid + "）";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            ClientSize = new Size(T.Px(540), T.Px(320));
            BackColor = T.Bg;
            Font = T.F(9f);

            var l1 = Lbl("中文名", 20, 18);
            var t1 = new TextBox { Text = g.Zh, Location = new Point(T.Px(20), T.Px(42)), Size = new Size(T.Px(500), T.Px(28)), Font = T.F(10f) };
            var l2 = Lbl("英文名", 20, 80);
            var t2 = new TextBox { Text = g.En, Location = new Point(T.Px(20), T.Px(104)), Size = new Size(T.Px(500), T.Px(28)), Font = T.F(10f) };
            var l3 = Lbl("游戏类型", 20, 142);
            var c3 = new ComboBox { Location = new Point(T.Px(20), T.Px(166)), Size = new Size(T.Px(260), T.Px(28)), DropDownStyle = ComboBoxStyle.DropDown, Font = T.F(10f) };
            c3.Items.AddRange(cats);
            c3.Text = g.Cat;
            Controls.Add(l1); Controls.Add(t1); Controls.Add(l2); Controls.Add(t2); Controls.Add(l3); Controls.Add(c3);

            var tip = new Label
            {
                Text = "资料保存在 金手指合集\\meta.json，下次打开直接生效。", ForeColor = T.Sub,
                Location = new Point(T.Px(20), T.Px(206)), AutoSize = true, Font = T.F(8f)
            };
            Controls.Add(tip);

            var ok = new Button
            {
                Text = "保存", Location = new Point(T.Px(310), T.Px(250)), Size = new Size(T.Px(96), T.Px(34)),
                FlatStyle = FlatStyle.Flat, BackColor = T.Primary, ForeColor = Color.White, Font = T.F(9.5f, true)
            };
            ok.FlatAppearance.BorderSize = 0;
            ok.Click += delegate { Zh = t1.Text.Trim(); En = t2.Text.Trim(); Cat = c3.Text.Trim(); DialogResult = DialogResult.OK; };
            var no = new Button
            {
                Text = "取消", Location = new Point(T.Px(414), T.Px(250)), Size = new Size(T.Px(96), T.Px(34)),
                FlatStyle = FlatStyle.Flat, BackColor = Color.White, Font = T.F(9.5f)
            };
            no.FlatAppearance.BorderColor = T.Border;
            no.Click += delegate { DialogResult = DialogResult.Cancel; };
            Controls.Add(ok); Controls.Add(no);
        }

        Label Lbl(string t, int x, int y)
        {
            return new Label { Text = t, Location = new Point(T.Px(x), T.Px(y)), AutoSize = true, ForeColor = T.Sub, Font = T.F(8.5f) };
        }
    }
}
