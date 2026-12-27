using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CheatMgr
{
    public class Repository
    {
        public string BaseDir;
        public string TitlesDir { get { return Path.Combine(BaseDir, "titles"); } }
        public string CoverDir { get { return Path.Combine(BaseDir, "cover-img"); } }
        public string MetaFile { get { return Path.Combine(BaseDir, "meta.json"); } }
        public string StateFile { get { return Path.Combine(BaseDir, "state.json"); } }

        public List<Game> Games = new List<Game>();
        public int NewCount;
        public string LastScanInfo = "";

        public Action<string> Log = delegate { };

        // 本次运行期间新出现的 TID（重复扫描时也要保持"最新添加"标记）
        public HashSet<string> SessionNew = new HashSet<string>();

        class MetaRec { public string zh { get; set; } public string en { get; set; } public string c { get; set; } public string i { get; set; } }
        class MetaFileRec { public Dictionary<string, MetaRec> games { get; set; } public string build { get; set; } }
        class StateRec { public Dictionary<string, string> seen { get; set; } }

        Dictionary<string, MetaRec> _meta = new Dictionary<string, MetaRec>();
        Dictionary<string, DateTime> _seen = new Dictionary<string, DateTime>();
        bool _metaDirty;
        bool _stateExisted = true;

        static readonly JsonSerializerOptions JsonOpt = new JsonSerializerOptions { WriteIndented = false, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        public static string FindBaseDir(string hint)
        {
            var cands = new List<string>();
            if (!string.IsNullOrEmpty(hint)) cands.Add(hint);
            var exeDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            cands.Add(exeDir);
            cands.Add(Path.Combine(exeDir, "金手指合集"));
            foreach (var c in cands)
            {
                if (c == null) continue;
                if (Directory.Exists(Path.Combine(c, "titles"))) return c;
            }
            return exeDir;
        }

        public void Load()
        {
            var sw = Stopwatch.StartNew();
            LoadMeta();
            LoadState();
            Scan();
            sw.Stop();
            LastScanInfo = string.Format("加载完成：{0} 个游戏 · {1} 个金手指包 · {2} 张封面 · 新发现 {3} 个 · 用时 {4:N1}s",
                Games.Count, Games.Sum(g => g.PackCount), Games.Count(g => CoverStore.Exists(g.Tid, g.CoverPath)), NewCount, sw.Elapsed.TotalSeconds);
            Log(LastScanInfo);
        }

        void LoadMeta()
        {
            _meta.Clear();
            try
            {
                if (File.Exists(MetaFile))
                {
                    var txt = File.ReadAllText(MetaFile, T.Utf8NoBom);
                    var rec = JsonSerializer.Deserialize<MetaFileRec>(txt, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (rec != null && rec.games != null) _meta = rec.games;
                }
            }
            catch (Exception ex) { Log("读 meta.json 失败：" + ex.Message); }
        }

        void LoadState()
        {
            _seen.Clear();
            _stateExisted = File.Exists(StateFile);
            try
            {
                if (File.Exists(StateFile))
                {
                    var rec = JsonSerializer.Deserialize<StateRec>(File.ReadAllText(StateFile, T.Utf8NoBom), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (rec != null && rec.seen != null)
                        foreach (var kv in rec.seen)
                        {
                            DateTime d;
                            if (DateTime.TryParse(kv.Value, out d)) _seen[kv.Key] = d;
                        }
                }
            }
            catch (Exception ex) { Log("读 state.json 失败：" + ex.Message); }
        }

        public void SaveState()
        {
            try
            {
                var rec = new StateRec { seen = _seen.ToDictionary(k => k.Key, v => v.Value.ToString("s")) };
                File.WriteAllText(StateFile, JsonSerializer.Serialize(rec, JsonOpt), T.Utf8NoBom);
            }
            catch (Exception ex) { Log("写 state.json 失败：" + ex.Message); }
        }

        public void SaveMeta()
        {
            try
            {
                var rec = new MetaFileRec { games = _meta, build = DateTime.Now.ToString("yyyy-MM-dd HH:mm") };
                File.WriteAllText(MetaFile, JsonSerializer.Serialize(rec, JsonOpt), T.Utf8NoBom);
                Log("meta.json 已保存（" + _meta.Count + " 条）");
            }
            catch (Exception ex) { Log("写 meta.json 失败：" + ex.Message); }
        }

        public void SetMeta(string tid, string zh, string en, string cat)
        {
            var r = new MetaRec { zh = zh, en = en, c = cat, i = (_meta.ContainsKey(tid) ? _meta[tid].i : null) };
            _meta[tid] = r;
            _metaDirty = true;
            foreach (var g in Games.Where(x => x.Tid == tid))
            {
                g.Zh = zh; g.En = en; g.Cat = string.IsNullOrEmpty(cat) ? "未分类" : cat;
            }
        }

        public void SaveMetaIfDirty() { if (_metaDirty) { SaveMeta(); _metaDirty = false; } }

        void Scan()
        {
            Games.Clear();
            NewCount = 0;
            if (!Directory.Exists(TitlesDir))
            {
                Log("找不到 titles 目录：" + TitlesDir);
                return;
            }
            var tidDirs = Directory.GetDirectories(TitlesDir).OrderBy(x => x).ToList();
            var list = new List<Game>();
            foreach (var td in tidDirs)
            {
                var tid = Path.GetFileName(td);
                var g = new Game { Tid = tid };
                var m = _meta.ContainsKey(tid) ? _meta[tid] : null;
                if (m != null)
                {
                    g.Zh = m.zh ?? ""; g.En = m.en ?? ""; g.Cat = string.IsNullOrEmpty(m.c) ? "未分类" : m.c;
                    if (!string.IsNullOrEmpty(m.i)) g.CoverPath = Path.Combine(CoverDir, m.i);
                }
                if (!File.Exists(g.CoverPath)) g.CoverPath = Path.Combine(CoverDir, tid + ".jpg");

                foreach (var srcDir in Directory.GetDirectories(td))
                {
                    var src = Path.GetFileName(srcDir);
                    var subs = Directory.GetDirectories(srcDir);
                    if (subs.Length == 0) AddPack(g, src, Path.GetFileName(srcDir), srcDir);
                    else foreach (var sub in subs) AddPack(g, src, Path.GetFileName(sub), sub);
                }
                // titles\<TID>\ 下直接放 txt 的兜底
                if (g.Packs.Count == 0) AddPack(g, "直接", tid, td);

                g.FirstSeen = _seen.ContainsKey(tid) ? _seen[tid] : DateTime.Now;
                if (!_seen.ContainsKey(tid))
                {
                    // 首次运行（还没有 state.json）视为基线，全部不算"新加"
                    if (_stateExisted) SessionNew.Add(tid);
                    _seen[tid] = DateTime.Now;
                }
                g.IsNew = SessionNew.Contains(tid);
                list.Add(g);
            }

            // 并行统计条数
            var allPacks = list.SelectMany(g => g.Packs).ToList();
            Parallel.ForEach(allPacks, p => FillPack(p));

            Games = list;
            NewCount = Games.Count(g => g.IsNew);
            SaveState();
            SaveCoverMap();
        }

        /// <summary>生成「封面图片对照表.csv」（图片文件名 ↔ 游戏），方便在 Excel 里查询。</summary>
        public void SaveCoverMap()
        {
            try
            {
                var path = Path.Combine(BaseDir, "封面图片对照表.csv");
                var sb = new StringBuilder();
                sb.AppendLine("图片文件,TitleID,中文名,英文名,分类,金手指包数,版本,来源,有封面");
                foreach (var g in Games.OrderBy(x => x.Tid, StringComparer.OrdinalIgnoreCase))
                {
                    var fileName = Path.GetFileName(g.CoverPath);
                    bool has = CoverStore.Exists(g.Tid, g.CoverPath);
                    if (!has) fileName = "";
                    var vers = string.Join(" / ", g.Packs.Select(p => p.Ver).Where(v => v.Length > 0).Distinct().Take(3));
                    var srcs = string.Join(" / ", g.Packs.Select(p => p.Src).Distinct());
                    sb.AppendLine(string.Join(",", new[] {
                        Csv(fileName), g.Tid, Csv(g.Zh), Csv(g.En), Csv(g.Cat),
                        g.Packs.Count.ToString(), Csv(vers), Csv(srcs), has ? "是" : "否"
                    }));
                }
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
                Log("封面对照表已更新：" + Games.Count + " 行");
            }
            catch (Exception ex) { Log("写封面对照表失败：" + ex.Message); }
        }

        static string Csv(string s)
        {
            if (s == null) return "";
            if (s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0)
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        void AddPack(Game g, string src, string dirName, string full)
        {
            var p = new Pack { Src = src, DirName = dirName, FullPath = full };
            g.Packs.Add(p);
        }

        static readonly Regex VerRe = new Regex(@"v?(\d+\.\d+(?:\.\d+){0,2})", RegexOptions.IgnoreCase);

        void FillPack(Pack p)
        {
            try
            {
                var files = Directory.GetFiles(p.FullPath, "*", SearchOption.AllDirectories);
                foreach (var f in files)
                {
                    var name = Path.GetFileName(f);
                    var rel = f.Substring(p.FullPath.Length).TrimStart('\\', '/');
                    if (name.StartsWith("._") || rel.Contains("__MACOSX")) continue;
                    p.Files.Add(rel);
                    var ext = Path.GetExtension(name).ToLowerInvariant();
                    if (ext == ".txt" || ext == ".lua")
                    {
                        p.CheatFiles.Add(rel);
                        p.CheatCount += CountCheats(f);
                    }
                }
                // 版本号
                var vs = new Dictionary<string, int>();
                foreach (var cf in p.CheatFiles)
                {
                    var mm = VerRe.Match(Path.GetFileName(cf));
                    if (mm.Success)
                    {
                        var v = "v" + mm.Groups[1].Value;
                        vs[v] = (vs.ContainsKey(v) ? vs[v] : 0) + 1;
                    }
                }
                if (vs.Count > 0)
                {
                    var top = vs.OrderByDescending(x => x.Value).Select(x => x.Key).Take(2).ToList();
                    p.Ver = string.Join(" / ", top);
                }
                else
                {
                    var mm2 = VerRe.Match(p.DirName);
                    if (mm2.Success) p.Ver = "v" + mm2.Groups[1].Value;
                }
            }
            catch { p.CheatCount = 0; }
        }

        static int CountCheats(string path)
        {
            int n = 0;
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var sr = new StreamReader(fs, T.Utf8NoBom, false))
                {
                    string line;
                    int guard = 0;
                    while ((line = sr.ReadLine()) != null && guard < 400000)
                    {
                        guard++;
                        var s = line.TrimStart('\uFEFF', ' ', '\t');
                        if (s.Length == 0) continue;
                        if (s[0] == '[' || s[0] == '{')
                        {
                            var up = s.ToUpperInvariant();
                            if (up.Contains("BID") || up.Contains("BREEZE") || up.Contains("TITLEID") || up.Contains("BUILDID")) continue;
                            n++;
                        }
                        else continue;
                    }
                }
            }
            catch { }
            return n;
        }
    }
}
