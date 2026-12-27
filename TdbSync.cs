using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CheatMgr
{
    // 补全新游戏资料：下载 titledb（游戏名/分类/封面地址）→ 缓存 → 给未知 TID 补名字和封面
    public class TdbSyncForm : Form
    {
        readonly Repository _repo;
        Label _status;
        ProgressBar _bar;
        TextBox _log;
        Button _start, _close;
        bool _running;

        public TdbSyncForm(Repository repo)
        {
            _repo = repo;
            Text = "补全新游戏资料";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(T.Px(720), T.Px(460));
            BackColor = T.Bg;
            Font = T.F(9f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;

            var title = new Label { Text = "同步游戏资料库（新游戏自动补中文/分类/封面）", Font = T.F(13f, true), ForeColor = T.Text, Location = new Point(T.Px(20), T.Px(16)), AutoSize = true };
            var desc = new Label
            {
                Text = "第一次使用需要下载 Nintendo Switch 游戏资料库（约 90MB，只需一次）；之后新加到 titles 的游戏会自动补全英文名、类型并下载封面。",
                ForeColor = T.Sub, Location = new Point(T.Px(22), T.Px(46)), Size = new Size(T.Px(670), T.Px(40))
            };
            _status = new Label { Text = "就绪", ForeColor = T.Sub, Location = new Point(T.Px(22), T.Px(92)), AutoSize = true };
            _bar = new ProgressBar { Location = new Point(T.Px(22), T.Px(114)), Size = new Size(T.Px(670), T.Px(18)), Style = ProgressBarStyle.Continuous };
            _log = new TextBox
            {
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                Location = new Point(T.Px(22), T.Px(144)), Size = new Size(T.Px(670), T.Px(250)),
                BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Font = T.Mono(8.5f)
            };
            _start = new Button { Text = "开始同步", Location = new Point(T.Px(520), T.Px(405)), Size = new Size(T.Px(100), T.Px(34)), FlatStyle = FlatStyle.Flat, BackColor = T.Primary, ForeColor = Color.White, Font = T.F(9f, true) };
            _start.FlatAppearance.BorderSize = 0;
            _start.Click += async delegate { await Run(); };
            _close = new Button { Text = "关闭", Location = new Point(T.Px(628), T.Px(405)), Size = new Size(T.Px(64), T.Px(34)), FlatStyle = FlatStyle.Flat, BackColor = Color.White, Font = T.F(9f) };
            _close.FlatAppearance.BorderColor = T.Border;
            _close.Click += delegate { if (!_running) Close(); };

            Controls.Add(title); Controls.Add(desc); Controls.Add(_status); Controls.Add(_bar);
            Controls.Add(_log); Controls.Add(_start); Controls.Add(_close);
        }

        void W(string s)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke((Action)delegate { W(s); }); } catch { }
                return;
            }
            _log.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + s + Environment.NewLine);
        }

        async Task Run()
        {
            if (_running) return;
            _running = true;
            _start.Enabled = false; _close.Enabled = false;
            try
            {
                var cachePath = Path.Combine(_repo.BaseDir, "titledb.json");
                if (!File.Exists(cachePath))
                {
                    var tmp = Path.Combine(Path.GetTempPath(), "titledb_US_en.json");
                    if (!File.Exists(tmp) || new FileInfo(tmp).Length < 1024 * 1024)
                    {
                        _status.Text = "正在下载游戏资料库（约 90MB）…";
                        bool ok = await Download("https://raw.githubusercontent.com/blawar/titledb/master/US.en.json", tmp);
                        if (!ok)
                        {
                            _status.Text = "主地址失败，尝试备用地址…";
                            ok = await Download("https://ghproxy.net/https://raw.githubusercontent.com/blawar/titledb/master/US.en.json", tmp);
                        }
                        if (!ok) { _status.Text = "下载失败，请检查网络"; W("下载失败：两个地址都不可用"); return; }
                    }
                    W("下载完成，开始建立缓存 …");
                    _status.Text = "正在解析资料库…";
                    var built = await Task.Run(() => BuildCache(tmp, cachePath));
                    W("缓存建立完成：" + built + " 条 → titledb.json");
                }
                else W("已存在本地缓存 titledb.json，跳过下载");

                _status.Text = "正在补全新游戏资料…";
                var res = await Task.Run(() => Apply(_repo, cachePath, W, p =>
                {
                    if (!IsDisposed && IsHandleCreated)
                        BeginInvoke((Action)delegate
                        {
                            if (!IsDisposed) _bar.Value = Math.Min(100, p);
                        });
                }));
                _status.Text = "完成";
                W(string.Format("补全结束：补名称 {0} 个，下载封面 {1} 张，失败封面 {2} 张", res[0], res[1], res[2]));
                _bar.Value = 100;
                _repo.SaveMetaIfDirty();
                _repo.Log(string.Format("资料补全：名称 {0}，封面 {1}", res[0], res[1]));
            }
            catch (Exception ex)
            {
                _status.Text = "出错：" + ex.Message;
                W("异常：" + ex.Message);
            }
            finally
            {
                _running = false;
                _start.Enabled = true; _close.Enabled = true;
            }
        }

        static async Task<bool> Download(string url, string dest)
        {
            try
            {
                using (var hc = new HttpClient())
                {
                    hc.Timeout = TimeSpan.FromMinutes(10);
                    using (var resp = await hc.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
                    {
                        if (!resp.IsSuccessStatusCode) return false;
                        using (var fs = File.Create(dest))
                        using (var s = await resp.Content.ReadAsStreamAsync())
                            await s.CopyToAsync(fs);
                    }
                }
                return new FileInfo(dest).Length > 1024 * 1024;
            }
            catch { return false; }
        }

        static int BuildCache(string jsonPath, string cachePath)
        {
            var dict = new Dictionary<string, string[]>();
            using (var fs = File.OpenRead(jsonPath))
            using (var doc = JsonDocument.Parse(fs))
            {
                foreach (var p in doc.RootElement.EnumerateObject())
                {
                    var el = p.Value;
                    if (el.ValueKind != JsonValueKind.Object) continue;
                    string name = GetStr(el, "name");
                    string icon = GetStr(el, "iconUrl");
                    string cat = GetStrAny(el, "category");
                    string id = GetStr(el, "id");
                    if (string.IsNullOrEmpty(id)) id = p.Name;
                    if (string.IsNullOrEmpty(name)) continue;
                    dict[id] = new[] { name, icon ?? "", cat ?? "" };
                }
            }
            File.WriteAllText(cachePath, JsonSerializer.Serialize(dict, new JsonSerializerOptions
            {
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            }), T.Utf8NoBom);
            return dict.Count;
        }

        static string GetStr(JsonElement el, string prop)
        {
            JsonElement v;
            if (el.TryGetProperty(prop, out v) && v.ValueKind == JsonValueKind.String) return v.GetString();
            return null;
        }

        // category 可能是数组，取第一个已知类型
        static string GetStrAny(JsonElement el, string prop)
        {
            JsonElement v;
            if (!el.TryGetProperty(prop, out v)) return null;
            if (v.ValueKind == JsonValueKind.String) return v.GetString();
            if (v.ValueKind == JsonValueKind.Array)
            {
                foreach (var it in v.EnumerateArray())
                    if (it.ValueKind == JsonValueKind.String) return it.GetString();
            }
            return null;
        }

        static Dictionary<string, string> _catMap;
        static Dictionary<string, string> CatMap
        {
            get
            {
                if (_catMap == null)
                {
                    var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    var pairs = new[]
                    {
                        new[] {"Action","动作"}, new[] {"Adventure","冒险"}, new[] {"RPG","角色扮演"},
                        new[] {"Role-Playing","角色扮演"}, new[] {"Strategy","策略"}, new[] {"Simulation","模拟经营"},
                        new[] {"Sports","体育"}, new[] {"Racing","竞速"}, new[] {"Puzzle","益智解谜"},
                        new[] {"Platformer","平台动作"}, new[] {"Fighting","格斗"}, new[] {"Shooter","射击"},
                        new[] {"Party","派对"}, new[] {"Music","音乐"}, new[] {"Board Game","桌面棋牌"},
                        new[] {"Education","教育"}, new[] {"Arcade","街机"}, new[] {"Horror","恐怖"},
                        new[] {"Other","未分类"}, new[] {"Action RPG","动作角色扮演"}, new[] {"Action-Adventure","动作冒险"},
                        new[] {"Card","卡牌"}, new[] {"Fighting Game","格斗"}, new[] {"Rhythm","音乐"},
                        new[] {"Trivia","益智解谜"}, new[] {"Study","教育"}, new[] {"Utility","工具"}
                    };
                    foreach (var p in pairs) d[p[0]] = p[1];
                    _catMap = d;
                }
                return _catMap;
            }
        }

        public static string MapCat(string en)
        {
            if (string.IsNullOrEmpty(en)) return "未分类";
            foreach (var k in CatMap.Keys) if (en.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) return CatMap[k];
            return "未分类";
        }

        public static int[] Apply(Repository repo, string cachePath, Action<string> log, Action<int> progress)
        {
            return Apply(repo, cachePath, log, progress, -1);
        }

        public static int[] Apply(Repository repo, string cachePath, Action<string> log, Action<int> progress, int coverLimit, List<string> onlyTids = null)
        {
            Dictionary<string, string[]> db;
            using (var fs = File.OpenRead(cachePath))
                db = JsonSerializer.Deserialize<Dictionary<string, string[]>>(fs);
            if (db == null) return new[] { 0, 0, 0 };

            int named = 0, got = 0, fail = 0;
            var all = onlyTids == null ? repo.Games : repo.Games.Where(g => onlyTids.Contains(g.Tid)).ToList();
            int done = 0;

            using (var hc = new HttpClient())
            {
                hc.Timeout = TimeSpan.FromSeconds(40);
                foreach (var g in all)
                {
                    done++;
                    progress(done * 100 / Math.Max(1, all.Count));
                    string[] rec;
                    if (!db.TryGetValue(g.Tid, out rec)) continue;
                    var en = rec.Length > 0 ? rec[0] : null;
                    var icon = rec.Length > 1 ? rec[1] : null;
                    var cat = rec.Length > 2 ? rec[2] : null;

                    bool needName = string.IsNullOrEmpty(g.Zh) && string.IsNullOrEmpty(g.En);
                    if (needName && !string.IsNullOrEmpty(en))
                    {
                        repo.SetMeta(g.Tid, "", en, MapCat(cat));
                        named++;
                        log("补名称：" + g.Tid + " → " + en + "（" + MapCat(cat) + "）");
                    }

                    var cover = Path.Combine(repo.CoverDir, g.Tid + ".jpg");
                    bool mayDownload = coverLimit != 0 && (coverLimit < 0 || got < coverLimit);
                    if (mayDownload && !CoverStore.Exists(g.Tid, cover) && !string.IsNullOrEmpty(icon))
                    {
                        try
                        {
                            var bytes = hc.GetByteArrayAsync(icon).GetAwaiter().GetResult();
                            if (bytes != null && bytes.Length > 1000)
                            {
                                Directory.CreateDirectory(repo.CoverDir);
                                File.WriteAllBytes(cover, bytes);
                                got++;
                                g.CoverPath = cover;
                            }
                        }
                        catch { fail++; }
                    }
                }
            }
            return new[] { named, got, fail };
        }
    }
}
