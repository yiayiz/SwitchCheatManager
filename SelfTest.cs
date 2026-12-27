using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace CheatMgr
{
    // 命令行自检：验证扫描 + 复制链路（不弹窗）
    static class SelfTest
    {
        public static void RunFill(string[] a)
        {
            // a: --fill <baseDir> <outFile> [coverLimit]
            var sb = new StringBuilder();
            try
            {
                var repo = new Repository { BaseDir = a[1] };
                repo.Log = delegate (string s) { sb.AppendLine("LOG  " + s); };
                repo.Load();
                var cache = Path.Combine(repo.BaseDir, "titledb.json");
                sb.AppendLine("cache exists=" + File.Exists(cache) + " size=" + (File.Exists(cache) ? new FileInfo(cache).Length : 0));
                sb.AppendLine("未知名称的游戏：" + repo.Games.Count(g => string.IsNullOrEmpty(g.Zh) && string.IsNullOrEmpty(g.En)));
                int limit = a.Length > 3 ? int.Parse(a[3]) : 0;
                var res = TdbSyncForm.Apply(repo, cache, delegate (string s) { sb.AppendLine("  " + s); }, delegate (int p) { }, limit);
                sb.AppendLine(string.Format("结果：补名称 {0}，下载封面 {1}，失败 {2}", res[0], res[1], res[2]));
                repo.SaveMetaIfDirty();
            }
            catch (Exception ex) { sb.AppendLine("EXCEPTION " + ex); }
            File.WriteAllText(a[2], sb.ToString(), T.Utf8NoBom);
        }
        public static void Run(string[] a)
        {
            // a: --selftest <baseDir> <cardRoot> <tid> <outFile>
            var sb = new StringBuilder();
            try
            {
                var repo = new Repository { BaseDir = a[1] };
                repo.Log = delegate (string s) { sb.AppendLine("LOG  " + s); };
                repo.Load();
                sb.AppendLine("games=" + repo.Games.Count + " packs=" + repo.Games.Sum(g => g.PackCount));

                var g = repo.Games.FirstOrDefault(x => x.Tid == a[3]);
                if (g == null) { sb.AppendLine("找不到 TID " + a[3]); }
                else
                {
                    sb.AppendLine(string.Format("game: {0} / {1} / {2} / 包 {3} / 条 {4}", g.Zh, g.En, g.Cat, g.PackCount, g.TotalCheats));
                    var contents = Copier.ContentsPath(a[2]);
                    sb.AppendLine("contents=" + contents);
                    foreach (var p in g.Packs)
                    {
                        sb.AppendLine(string.Format("pack: src={0} dir={1} files={2} cheats={3} ver={4}", p.Src, p.DirName, p.FileCount, p.CheatCount, p.Ver));
                        var oc = Copier.CopyPack(g, p, contents, null, delegate (string s) { sb.AppendLine("  " + s); },
                            delegate (int n, List<string> fs, string td) { sb.AppendLine("  冲突 " + n + " 个 → 选择覆盖"); return new CopyPromptResult { Choice = 0 }; });
                        sb.AppendLine(string.Format("  result: copied={0} skipped={1} failed={2} target={3}", oc.Copied, oc.Skipped, oc.Failed, oc.TargetDir));
                        foreach (var f in oc.FailMsgs.Take(5)) sb.AppendLine("  FAIL " + f);
                    }
                    var dest = Path.Combine(contents, g.Tid, "cheats");
                    sb.AppendLine("dest exists=" + Directory.Exists(dest));
                    if (Directory.Exists(dest))
                        foreach (var f in Directory.GetFiles(dest, "*", SearchOption.AllDirectories).Take(12))
                            sb.AppendLine("  dest file: " + f.Substring(contents.Length).TrimStart('\\'));
                }
            }
            catch (Exception ex) { sb.AppendLine("EXCEPTION " + ex); }
            File.WriteAllText(a[4], sb.ToString(), T.Utf8NoBom);
        }
    }
}
