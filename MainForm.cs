using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace CheatMgr
{
    public class ChipButton : Control
    {
        public bool Active;
        public Color ActiveBg = T.Primary;
        public Color ActiveFg = Color.White;
        public string Label { get { return Text; } set { Text = value; } }

        public ChipButton(string text)
        {
            Text = text;
            AutoSize = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Margin = new Padding(0, 0, 8, 8);
        }

        public void SetActive(bool v) { Active = v; Invalidate(); }

        public override Size GetPreferredSize(Size proposedSize)
        {
            var sz = TextRenderer.MeasureText(Text, T.F(8.5f));
            return new Size(sz.Width + T.Px(26), T.Px(30));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : T.Bg);
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            T.FillRound(g, r, Height / 2, Active ? ActiveBg : Color.White);
            if (!Active) T.StrokeRound(g, r, Height / 2, T.Border);
            using (var b = new SolidBrush(Active ? ActiveFg : T.Text))
                g.DrawString(Text, T.F(8.5f, Active), b, new RectangleF(T.Px(13), (Height - T.F(8.5f).Height) / 2f, Width - T.Px(14), T.F(8.5f).Height + 4));
        }
    }

    public class MainForm : Form
    {
        readonly Repository repo = new Repository();
        GameListView listView;
        TextBox search;
        ComboBox sortBox, driveBox;
        Label lblTarget;
        TextBox logBox;
        Panel header, tool, filterPanel, logPanel;
        FlowLayoutPanel genreFlow, srcFlow;
        Button btnLogToggle, bBrowse, bRefresh, bSync, bHelp, bClear;
        Label lvLabel, lblLogRow, lblInline;
        int filterH = 112;

        string genre = "all";
        string srcFilter = "all";
        string special = "all";
        List<Game> filtered = new List<Game>();
        List<string> genres = new List<string>();

        public string CardRoot = "";
        public string AutoOpenTid = null;
        string[] driveRoots = new string[0];

        public MainForm()
        {
            Text = "Switch 金手指管理器";
            StartPosition = FormStartPosition.CenterScreen;
            var wa = Screen.PrimaryScreen.WorkingArea;
            int cw0 = Math.Min(T.Px(1460), wa.Width - T.Px(24));
            int ch0 = Math.Min(T.Px(930), wa.Height - T.Px(24));
            ClientSize = new Size(Math.Max(ClientSize.Width, cw0), Math.Max(ClientSize.Height, ch0));
            MinimumSize = new Size(T.Px(1000), T.Px(620));
            BackColor = T.Bg;
            Font = T.F(9f);
            KeyPreview = true;

            repo.BaseDir = Repository.FindBaseDir(null);
            repo.Log = Log;

            BuildHeader();
            BuildTool();
            BuildFilters();
            BuildLog();
            BuildList();
            LayoutChildren();
            if (ClientSize.Height < T.Px(860)) { logPanel.Height = T.Px(34); btnLogToggle.Text = "展开"; lblInline.Visible = true; LayoutChildren(); }

            Load += delegate
            {
                InitDrives();
                Log("数据目录：" + repo.BaseDir);
                repo.Load();
                AutoFillUnknown();
                BuildChips();
                Apply();
                UpdateHeader();
                Log("界面缩放 " + (int)(T.S * 100) + "% · 每行 " + listView.ColCount + " 列 · 卡片 " + listView.CardWidth + "×" + listView.CardHeight);
                if (AutoOpenTid != null)
                {
                    var g = repo.Games.FirstOrDefault(x => x.Tid == AutoOpenTid);
                    if (g != null) BeginInvoke((Action)delegate { using (var dlg = new GameDialog(g, this)) dlg.ShowDialog(this); });
                }
            };
        }

        // ---------------- 布局 ----------------
        void BuildHeader()
        {
            header = new Panel { Dock = DockStyle.None, Height = T.Px(54), BackColor = T.Bg };
            header.Paint += delegate (object s, PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(T.Bg);
                var ft = T.F(19f, true);
                var fs = T.F(9f);
                var title = "Switch 金手指管理器";
                var stats = string.Format("共 {0} 个游戏 · {1} 个金手指包 · {2} 张封面 · 新发现 {3} 个   |   {4}",
                    repo.Games.Count, repo.Games.Sum(x => x.PackCount), repo.Games.Count(x => File.Exists(x.CoverPath)), repo.NewCount,
                    repo.BaseDir);
                using (var b = new SolidBrush(T.Text))
                    g.DrawString(title, ft, b, T.Px(22), T.Px(8));
                float tw = g.MeasureString(title, ft).Width;
                using (var b = new SolidBrush(T.Sub))
                    g.DrawString(stats, fs, b, T.Px(22) + tw + T.Px(18), T.Px(19));
                using (var pen = new Pen(T.Border))
                    g.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
            };
            Controls.Add(header);
        }

        void BuildTool()
        {
            tool = new Panel { Dock = DockStyle.None, Height = T.Px(50), BackColor = T.Bg, Padding = new Padding(0) };

            search = new TextBox
            {
                Font = T.F(10.5f), BorderStyle = BorderStyle.FixedSingle,
                PlaceholderText = "搜中文名 / 英文名 / Title ID / 版本号…"
            };
            search.TextChanged += delegate { Apply(); };

            sortBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = T.F(9.5f), FlatStyle = FlatStyle.Flat
            };
            sortBox.Items.AddRange(new object[] { "游戏名 A→Z", "包数多→少", "金手指条数多→少", "最新添加在前" });
            sortBox.SelectedIndex = 0;
            sortBox.SelectedIndexChanged += delegate { Apply(); };

            lvLabel = new Label { Text = "TF 卡：", AutoSize = true, ForeColor = T.Sub, Font = T.F(9.5f) };
            driveBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = T.F(9.5f), FlatStyle = FlatStyle.Flat
            };
            driveBox.SelectedIndexChanged += delegate
            {
                int i = driveBox.SelectedIndex;
                if (i >= 0 && i < driveRoots.Length) { CardRoot = driveRoots[i]; UpdateTargetLabel(); }
            };

            bBrowse = MakeBtn("浏览…", 0, 0, 70);
            bBrowse.Click += delegate { BrowseCard(); };
            bRefresh = MakeBtn("刷新", 0, 0, 76);
            bRefresh.Click += delegate { DoRefresh(); };
            bSync = MakeBtn("补全新游戏资料", 0, 0, 132);
            bSync.Click += delegate { SyncTdb(); };
            bHelp = MakeBtn("使用说明", 0, 0, 92);
            bHelp.Click += delegate
            {
                var helpFile = Path.Combine(repo.BaseDir, "使用说明.txt");
                if (File.Exists(helpFile))
                {
                    try
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(helpFile) { UseShellExecute = true });
                        return;
                    }
                    catch { }
                }
                MessageBox.Show(this,
                    "1. 先在顶部选 Switch TF 卡的盘符（插入卡后会自动识别带 atmosphere\\contents 的盘）\r\n" +
                    "2. 搜索或点类型标签找到游戏，点卡片\r\n" +
                    "3. 在弹窗里选某个版本的金手指包 → 点「复制」\r\n" +
                    "4. 会自动复制到  <卡>\\atmosphere\\contents\\<TitleID>\\cheats\\\r\n" +
                    "5. 同名文件会弹框让你选择覆盖或跳过\r\n\r\n" +
                    "新加游戏：把金手指文件夹放进 titles\\<TitleID>\\ 后点「刷新」，会自动出现在「最新添加」。",
                    "使用说明", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            lblTarget = new Label
            {
                ForeColor = T.Sub, Font = T.Mono(8.5f), AutoEllipsis = true,
                Text = "目标：请先选择 Switch TF 卡的盘符"
            };

            tool.Controls.Add(search); tool.Controls.Add(sortBox); tool.Controls.Add(lvLabel);
            tool.Controls.Add(driveBox); tool.Controls.Add(bBrowse); tool.Controls.Add(bRefresh);
            tool.Controls.Add(bSync); tool.Controls.Add(bHelp); tool.Controls.Add(lblTarget);
            Controls.Add(tool);
            LayoutTool();
        }

        void LayoutTool()
        {
            if (tool == null || search == null) return;
            int pad = T.Px(22), y1 = T.Px(9), bh = T.Px(32);
            int w = tool.Width;
            search.SetBounds(pad, y1, T.Px(320), T.Px(32));
            sortBox.SetBounds(search.Right + T.Px(12), y1 + 1, T.Px(150), T.Px(30));
            lvLabel.Location = new Point(sortBox.Right + T.Px(14), y1 + T.Px(9));
            driveBox.SetBounds(lvLabel.Right + T.Px(6), y1 + 1, T.Px(240), T.Px(30));
            bBrowse.SetBounds(driveBox.Right + T.Px(8), y1, T.Px(72), bh);

            int x = bBrowse.Right + T.Px(10);
            bRefresh.SetBounds(x, y1, T.Px(76), bh); x = bRefresh.Right + T.Px(8);
            bSync.SetBounds(x, y1, T.Px(136), bh); x = bSync.Right + T.Px(8);
            bHelp.SetBounds(x, y1, T.Px(92), bh);

            int rest = w - (bHelp.Right + T.Px(16)) - T.Px(14);
            if (rest < T.Px(130))
            {
                // 窗口太窄：三个按钮折到第二行
                int y2 = y1 + T.Px(40);
                bRefresh.SetBounds(pad, y2, T.Px(76), bh);
                bSync.SetBounds(bRefresh.Right + T.Px(8), y2, T.Px(136), bh);
                bHelp.SetBounds(bSync.Right + T.Px(8), y2, T.Px(92), bh);
                int nx = bHelp.Right + T.Px(16);
                lblTarget.SetBounds(nx, y2 + T.Px(7), Math.Max(T.Px(80), w - nx - T.Px(14)), T.Px(26));
                if (tool.Height != T.Px(86)) tool.Height = T.Px(86);
            }
            else
            {
                int nx = bHelp.Right + T.Px(16);
                lblTarget.SetBounds(nx, y1 + T.Px(8), Math.Max(T.Px(80), w - nx - T.Px(14)), T.Px(26));
                if (tool.Height != T.Px(50)) tool.Height = T.Px(50);
            }
        }

        void BuildFilters()
        {
            filterPanel = new Panel { Dock = DockStyle.None, Height = filterH, BackColor = T.Bg };
            genreFlow = new FlowLayoutPanel
            {
                Location = new Point(T.Px(16), T.Px(2)), Size = new Size(T.Px(1400), T.Px(70)),
                FlowDirection = FlowDirection.LeftToRight, WrapContents = true,
                AutoScroll = false, BackColor = T.Bg, Margin = new Padding(0)
            };
            srcFlow = new FlowLayoutPanel
            {
                Location = new Point(T.Px(16), T.Px(78)), Size = new Size(T.Px(1400), T.Px(38)),
                FlowDirection = FlowDirection.LeftToRight, WrapContents = true,
                AutoScroll = false, BackColor = T.Bg, Margin = new Padding(0)
            };
            filterPanel.Controls.Add(genreFlow); filterPanel.Controls.Add(srcFlow);
            Controls.Add(filterPanel);
        }

        void BuildLog()
        {
            logPanel = new Panel { Dock = DockStyle.None, Height = T.Px(150), BackColor = Color.White };
            logPanel.Paint += delegate (object s, PaintEventArgs e)
            {
                using (var pen = new Pen(T.Border)) e.Graphics.DrawLine(pen, 0, 0, logPanel.Width, 0);
            };
            lblLogRow = new Label { Text = "运行日志", Location = new Point(T.Px(20), T.Px(7)), AutoSize = true, Font = T.F(8.5f, true), ForeColor = T.Sub };
            btnLogToggle = MakeBtn("收起", T.Px(150), T.Px(5), 60);
            btnLogToggle.Height = T.Px(26);
            btnLogToggle.Click += delegate { ToggleLog(); };
            bClear = MakeBtn("清空", T.Px(216), T.Px(5), 60);
            bClear.Height = T.Px(26);
            bClear.Click += delegate { logBox.Clear(); if (lblInline != null) lblInline.Text = ""; };

            lblInline = new Label
            {
                AutoSize = false, ForeColor = T.Sub, Font = T.Mono(8.5f), AutoEllipsis = true,
                Visible = false, Text = "", BackColor = Color.White
            };
            logPanel.Controls.Add(lblInline);

            logBox = new TextBox
            {
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                Location = new Point(T.Px(20), T.Px(40)), Size = new Size(logPanel.Width - T.Px(40), logPanel.Height - T.Px(50)),
                BackColor = Color.FromArgb(250, 251, 254), BorderStyle = BorderStyle.FixedSingle,
                Font = T.Mono(8.5f), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
            };
            logPanel.Controls.Add(lblLogRow); logPanel.Controls.Add(btnLogToggle); logPanel.Controls.Add(bClear); logPanel.Controls.Add(logBox);
            Controls.Add(logPanel);
        }

        void ToggleLog()
        {
            bool collapsed = logPanel.Height <= T.Px(45);
            logPanel.Height = collapsed ? T.Px(150) : T.Px(34);
            btnLogToggle.Text = collapsed ? "收起" : "展开";
            if (lblInline != null) lblInline.Visible = !collapsed;
            LayoutChildren();
        }

        void BuildList()
        {
            listView = new GameListView { Dock = DockStyle.None };
            listView.GameOpen += delegate (Game g)
            {
                using (var dlg = new GameDialog(g, this)) dlg.ShowDialog(this);
                listView.Invalidate();
                UpdateHeader();
            };
            Controls.Add(listView);
        }

        void LayoutChildren()
        {
            if (header == null || listView == null) return;
            int w = ClientSize.Width;
            int h = ClientSize.Height;

            header.Bounds = new Rectangle(0, 0, w, header.Height);
            tool.Bounds = new Rectangle(0, header.Height, w, Math.Max(tool.Height, T.Px(50)));
            LayoutTool();                                  // 窄窗口时按钮折行，高度会变
            tool.Bounds = new Rectangle(0, header.Height, w, tool.Height);

            // 筛选区：两行 chip 会随窗口宽度换行，高度自动算
            int avail = Math.Max(T.Px(220), w - T.Px(32));
            genreFlow.Width = avail;
            srcFlow.Width = avail;
            int gh = genreFlow.GetPreferredSize(new Size(avail, 0)).Height;
            if (gh < T.Px(30)) gh = T.Px(30);
            genreFlow.Height = gh;
            srcFlow.Top = genreFlow.Bottom + T.Px(4);
            int sh = srcFlow.GetPreferredSize(new Size(avail, 0)).Height;
            if (sh < T.Px(30)) sh = T.Px(30);
            srcFlow.Height = sh;
            filterH = T.Px(2) + gh + T.Px(4) + sh + T.Px(8);
            filterPanel.Height = filterH;
            filterPanel.Bounds = new Rectangle(0, tool.Bottom, w, filterH);

            int logH = logPanel.Height;
            logPanel.Bounds = new Rectangle(0, h - logH, w, logH);
            int listTop = filterPanel.Bottom;
            listView.Bounds = new Rectangle(0, listTop, w, Math.Max(T.Px(60), h - listTop - logH));
            listView.RefreshLayout();

            if (logBox != null && logH > T.Px(45))
                logBox.SetBounds(T.Px(20), T.Px(40), Math.Max(T.Px(100), w - T.Px(40)), Math.Max(T.Px(40), logH - T.Px(50)));
            if (lblInline != null && lblInline.Visible && bClear != null)
                lblInline.SetBounds(bClear.Right + T.Px(12), T.Px(6),
                    Math.Max(T.Px(80), w - (bClear.Right + T.Px(24))), T.Px(24));
            if (lblTarget != null) LayoutTool();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutChildren();
        }

        Button MakeBtn(string text, int x, int y, int w)
        {
            var b = new Button
            {
                Text = text, Location = new Point(x, y), Size = new Size(T.Px(w), T.Px(32)),
                FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = T.Text,
                Font = T.F(9f), Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = T.Border;
            return b;
        }

        // ---------------- 数据 ----------------
        void InitDrives()
        {
            var labels = new List<string>();
            var roots = new List<string>();
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (!d.IsReady) continue;
                    if (d.DriveType != DriveType.Fixed && d.DriveType != DriveType.Removable) continue;
                    string lab = d.Name + "  [" + (d.DriveType == DriveType.Removable ? "可移动" : "本地") + "]  " +
                                 (d.TotalSize / 1073741824.0).ToString("N0") + " GB";
                    if (Directory.Exists(Path.Combine(d.Name, "atmosphere", "contents"))) lab += "   ✔ Switch 卡";
                    labels.Add(lab); roots.Add(d.Name);
                }
                catch { }
            }
            driveRoots = roots.ToArray();
            driveBox.Items.Clear();
            foreach (var s in labels) driveBox.Items.Add(s);
            int idx = labels.FindIndex(s => s.Contains("Switch"));
            if (idx < 0)
            {
                driveBox.SelectedIndex = -1;
                CardRoot = "";
                UpdateTargetLabel();
                return;
            }
            driveBox.SelectedIndex = idx;
            CardRoot = driveRoots[idx];
            UpdateTargetLabel();
        }

        void BrowseCard()
        {
            using (var f = new FolderBrowserDialog())
            {
                f.Description = "选择 Switch TF 卡的盘符（例如 F:\\，程序会自动找 atmosphere\\contents）";
                if (Directory.Exists(CardRoot)) f.SelectedPath = CardRoot;
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    CardRoot = f.SelectedPath;
                    if (CardRoot.EndsWith("atmosphere", StringComparison.OrdinalIgnoreCase) || CardRoot.EndsWith("contents", StringComparison.OrdinalIgnoreCase))
                    {
                        var c = Copier.ContentsPath(CardRoot);
                        CardRoot = Path.GetPathRoot(c);
                    }
                    UpdateTargetLabel();
                    Log("已选择 TF 卡：" + CardRoot + "  → " + Copier.ContentsPath(CardRoot));
                }
            }
        }

        void UpdateTargetLabel()
        {
            if (string.IsNullOrEmpty(CardRoot))
            {
                lblTarget.Text = "→ 未选择 TF 卡，插卡后选盘符或点「浏览…」";
                lblTarget.ForeColor = Color.FromArgb(180, 83, 9);
                return;
            }
            var contents = Copier.ContentsPath(CardRoot);
            bool ok = Directory.Exists(contents);
            lblTarget.Text = "→ " + contents + (ok ? "  ✔ 已就绪" : "  （复制时自动创建）");
            lblTarget.ForeColor = ok ? T.Sub : Color.FromArgb(180, 83, 9);
        }

        public string TargetPath(string tid)
        {
            var c = Copier.ContentsPath(CardRoot);
            return string.IsNullOrEmpty(c) ? "（未选择 TF 卡）" : Path.Combine(c, tid, "cheats");
        }

        public void DoRefresh()
        {
            try
            {
                Log("开始重新扫描 titles …");
                repo.Load();
                AutoFillUnknown();
                BuildChips();
                Apply();
                UpdateHeader();
                listView.RefreshCovers();
                Log("刷新完成：" + repo.LastScanInfo);
            }
            catch (Exception ex) { Log("刷新失败：" + ex.Message); }
        }

        // 新加的游戏：用本地资料库自动补英文名/类型 + 下载封面（无需联网数据库下载）
        public void AutoFillUnknown()
        {
            var cache = Path.Combine(repo.BaseDir, "titledb.json");
            if (!File.Exists(cache)) return;
            var unknown = repo.Games.Where(g => string.IsNullOrEmpty(g.Zh) && string.IsNullOrEmpty(g.En)).ToList();
            if (unknown.Count == 0) return;
            Log("发现 " + unknown.Count + " 个新游戏没有资料，正在从本地资料库补全…");
            try
            {
                var ids = unknown.Select(g => g.Tid).ToList();
                var res = TdbSyncForm.Apply(repo, cache, Log, delegate (int p) { }, -1, ids);
                repo.SaveMetaIfDirty();
                repo.Load();
                Log(string.Format("自动补全完成：名称 {0} 个，封面 {1} 张（失败 {2}）", res[0], res[1], res[2]));
            }
            catch (Exception ex) { Log("自动补全失败：" + ex.Message); }
        }

        void BuildChips()
        {
            genreFlow.SuspendLayout();
            while (genreFlow.Controls.Count > 0) genreFlow.Controls[0].Dispose();
            genreFlow.Controls.Clear();

            var counts = repo.Games.GroupBy(g => g.Cat).Select(x => new { k = x.Key, n = x.Count() }).OrderByDescending(x => x.n).ToList();
            genres = counts.Select(x => x.k).ToList();
            AddChip(genreFlow, "全部类型 (" + repo.Games.Count + ")", genre == "all", delegate { genre = "all"; BuildChips(); Apply(); });
            foreach (var c in counts)
            {
                var key = c.k;
                AddChip(genreFlow, key + " " + c.n, genre == key, delegate { genre = key; BuildChips(); Apply(); });
            }
            genreFlow.ResumeLayout();

            srcFlow.SuspendLayout();
            while (srcFlow.Controls.Count > 0) srcFlow.Controls[0].Dispose();
            srcFlow.Controls.Clear();
            AddChip(srcFlow, "全部合集", srcFilter == "all", delegate { srcFilter = "all"; special = "all"; BuildChips(); Apply(); });
            var known = new[] { "26.11", "22.6", "21.10", "21.5", "零散" };
            var allSrc = repo.Games.SelectMany(g => g.SrcList).Distinct().ToList();
            var srcs = known.Where(s => s == "零散"
                ? allSrc.Any(x => x.StartsWith("零散"))
                : allSrc.Contains(s)).ToList();
            srcs.AddRange(allSrc.Where(x => !known.Contains(x) && !x.StartsWith("零散")).OrderBy(x => x, StringComparer.OrdinalIgnoreCase));
            foreach (var s in srcs)
            {
                var n = repo.Games.Count(g => g.SrcList.Any(x => s == "零散" ? x.StartsWith("零散") : x == s));
                var key = s;
                var text = (s == "零散" ? "零散补充" : key) + " " + n;
                AddChip(srcFlow, text, srcFilter == key, delegate { srcFilter = key; special = "all"; BuildChips(); Apply(); });
            }
            var newN = repo.Games.Count(g => g.IsNew);
            AddChip(srcFlow, "最新添加 " + newN, special == "new", delegate { special = special == "new" ? "all" : "new"; srcFilter = "all"; BuildChips(); Apply(); }, T.NewBg, T.NewFg);
            AddChip(srcFlow, "多包游戏 " + repo.Games.Count(g => g.HasMultiPack), special == "multi",
                delegate { special = special == "multi" ? "all" : "multi"; srcFilter = "all"; BuildChips(); Apply(); });
            srcFlow.ResumeLayout();
            LayoutChildren();
        }

        void AddChip(FlowLayoutPanel host, string text, bool active, EventHandler onClick)
        {
            AddChip(host, text, active, onClick, Color.Empty, Color.Empty);
        }

        void AddChip(FlowLayoutPanel host, string text, bool active, EventHandler onClick, Color idleBg, Color idleFg)
        {
            var chip = new ChipButton(text) { Active = active };
            if (idleBg != Color.Empty) { chip.ActiveBg = idleBg; chip.ActiveFg = idleFg; }
            chip.Click += onClick;
            host.Controls.Add(chip);
        }

        public void Apply()
        {
            string qq = search.Text.Trim().ToLowerInvariant();
            var terms = qq.Length == 0 ? new string[0] : System.Text.RegularExpressions.Regex.Split(qq, "\\s+").Where(t => t.Length > 0).ToArray();

            IEnumerable<Game> seq = repo.Games;
            if (genre != "all") seq = seq.Where(g => g.Cat == genre);
            if (srcFilter != "all")
                seq = seq.Where(g => g.SrcList.Any(s => srcFilter == "零散" ? s.StartsWith("零散") : s == srcFilter));
            if (special == "new") seq = seq.Where(g => g.IsNew);
            if (special == "multi") seq = seq.Where(g => g.HasMultiPack);

            if (terms.Length > 0)
            {
                seq = seq.Where(g =>
                {
                    string hay = (g.Zh + " " + g.En + " " + g.Tid + " " + g.Cat + " " + g.VerText + " " +
                                  string.Join(" ", g.SrcList) + " " + string.Join(" ", g.Packs.Select(p => p.DirName))).ToLowerInvariant();
                    foreach (var t in terms) if (hay.IndexOf(t) < 0) return false;
                    return true;
                });
            }

            var list = seq.ToList();
            switch (sortBox.SelectedIndex)
            {
                case 1: list = list.OrderByDescending(g => g.PackCount).ThenBy(g => g.DisplayName).ToList(); break;
                case 2: list = list.OrderByDescending(g => g.TotalCheats).ThenBy(g => g.DisplayName).ToList(); break;
                case 3: list = list.OrderByDescending(g => g.FirstSeen).ToList(); break;
                default: list = list.OrderBy(g => g.DisplayName, StringComparer.CurrentCulture).ToList(); break;
            }
            filtered = list;
            listView.SetItems(list);
            UpdateHeader();
        }

        void UpdateHeader()
        {
            if (header != null) header.Invalidate();
            if (Text != null)
                Text = string.Format("Switch 金手指管理器  —  显示 {0} / {1} 个游戏", filtered.Count, repo.Games.Count);
        }

        // ---------------- 复制 ----------------
        public CopyPromptResult AskConflict(int count, List<string> files, string targetDir)
        {
            using (var f = new ConflictForm(count, files, targetDir))
            {
                f.ShowDialog(this);
                return new CopyPromptResult { Choice = f.Choice, Remember = f.Remember };
            }
        }

        public void CopyOnePack(Game g, Pack p, IWin32Window owner)
        {
            if (string.IsNullOrEmpty(CardRoot))
            {
                MessageBox.Show(this, "请先在顶部选择 Switch TF 卡的盘符。", "还没选卡", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Log(string.Format("准备复制：{0}（{1} / {2}，{3} 条）", g.DisplayName, p.Src, p.DirName, p.CheatCount));
            var oc = Copier.CopyPack(g, p, Copier.ContentsPath(CardRoot), owner, Log, AskConflict);
            if (oc.Cancelled) { Log("已取消本次复制。"); return; }
            if (oc.Failed > 0)
                MessageBox.Show(this, "有 " + oc.Failed + " 个文件复制失败：\r\n" + string.Join("\r\n", oc.FailMsgs.Take(8)), "部分失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            else
                Log(string.Format("✔ 完成：{0} → {1}（成功 {2} 个文件）", g.DisplayName, oc.TargetDir, oc.Copied));
        }

        public void CopyAllPacks(Game g, IWin32Window owner)
        {
            if (string.IsNullOrEmpty(CardRoot))
            {
                MessageBox.Show(this, "请先在顶部选择 Switch TF 卡的盘符。", "还没选卡", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int ok = 0, fail = 0, skip = 0, cancelled = 0;
            foreach (var p in g.Packs)
            {
                var oc = Copier.CopyPack(g, p, Copier.ContentsPath(CardRoot), owner, Log, AskConflict);
                if (oc.Cancelled) { cancelled++; continue; }
                ok += oc.Copied; fail += oc.Failed; skip += oc.Skipped;
            }
            Log(string.Format("全部复制结束：{0} 共 {1} 个包 → 成功 {2}，跳过 {3}，失败 {4}，取消 {5}",
                g.DisplayName, g.PackCount, ok, skip, fail, cancelled));
            if (fail == 0)
                MessageBox.Show(this, string.Format("已复制到：\r\n{0}\r\n\r\n成功 {1} 个文件，跳过 {2} 个。", Copier.ContentsPath(CardRoot), ok, skip),
                    "复制完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public void OpenTargetDir(Game g)
        {
            if (string.IsNullOrEmpty(CardRoot))
            {
                MessageBox.Show(this, "请先在顶部选择 Switch TF 卡的盘符。", "还没选卡", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                var dir = Path.Combine(Copier.ContentsPath(CardRoot), g.Tid);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(Path.Combine(dir, "cheats"));
                System.Diagnostics.Process.Start("explorer.exe", "\"" + dir + "\"");
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message); }
        }

        public void EditGame(Game g, IWin32Window owner)
        {
            using (var f = new EditGameForm(g, genres.ToArray()))
            {
                if (f.ShowDialog(owner) == DialogResult.OK)
                {
                    repo.SetMeta(g.Tid, f.Zh, f.En, f.Cat);
                    repo.SaveMetaIfDirty();
                    Log("已更新资料：" + g.Tid + " → " + f.Zh + " / " + f.En + " / " + f.Cat);
                    BuildChips();
                    Apply();
                    listView.Invalidate();
                    UpdateHeader();
                }
            }
        }

        public Image GetCover(Game g)
        {
            return CoverStore.Load(g.Tid, g.CoverPath);
        }

        void SyncTdb()
        {
            try
            {
                using (var f = new TdbSyncForm(repo))
                {
                    f.ShowDialog(this);
                }
                BuildChips();
                Apply();
                listView.RefreshCovers();
                UpdateHeader();
            }
            catch (Exception ex) { Log("同步失败：" + ex.Message); MessageBox.Show(this, ex.Message); }
        }

        // ---------------- 日志 ----------------
        public void Log(string msg)
        {
            if (logBox == null) return;
            var line = DateTime.Now.ToString("HH:mm:ss") + "  " + msg + Environment.NewLine;
            logBox.AppendText(line);
            if (logBox.TextLength > 400000) logBox.Text = logBox.Text.Substring(logBox.TextLength - 200000);
            if (lblInline != null) lblInline.Text = DateTime.Now.ToString("HH:mm:ss") + "  " + msg;
        }
    }
}
