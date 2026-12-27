using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace CheatMgr
{
    public class CopyOutcome
    {
        public int Copied, Skipped, Failed;
        public List<string> FailMsgs = new List<string>();
        public string TargetDir = "";
        public bool Cancelled;
    }

    public class CopyPromptResult
    {
        public int Choice;   // 0=覆盖 1=跳过 2=取消
        public bool Remember;
    }

    public static class Copier
    {
        public static string ContentsPath(string cardRoot)
        {
            if (string.IsNullOrEmpty(cardRoot)) return "";
            var root = cardRoot.TrimEnd('\\', '/');
            if (root.EndsWith("contents", StringComparison.OrdinalIgnoreCase))
                return root;
            if (root.EndsWith("atmosphere", StringComparison.OrdinalIgnoreCase))
                root = Path.GetDirectoryName(root);
            return Path.Combine(root, "atmosphere", "contents");
        }

        public static string GameTarget(string contents, string tid)
        {
            return Path.Combine(contents, tid);
        }

        // relPath：相对包目录的文件路径；去掉开头的 cheats 层
        public static string NormalizeRel(string rel)
        {
            var r = rel.Replace('/', '\\');
            if (r.StartsWith("cheats\\", StringComparison.OrdinalIgnoreCase)) r = r.Substring(7);
            if (r.StartsWith("Cheats\\", StringComparison.OrdinalIgnoreCase)) r = r.Substring(7);
            return r;
        }

        public static CopyOutcome CopyPack(Game g, Pack p, string contents, IWin32Window owner,
            Action<string> log, Func<int, List<string>, string, CopyPromptResult> askConflict)
        {
            var oc = new CopyOutcome();
            if (string.IsNullOrEmpty(contents))
            {
                oc.Failed = p.CheatFiles.Count;
                oc.FailMsgs.Add("没有选择 Switch TF 卡盘符");
                return oc;
            }
            var destRoot = Path.Combine(contents, g.Tid, "cheats");
            oc.TargetDir = Path.Combine(contents, g.Tid);
            try { Directory.CreateDirectory(destRoot); }
            catch (Exception ex)
            {
                oc.Failed = p.CheatFiles.Count;
                oc.FailMsgs.Add("创建目录失败：" + ex.Message);
                return oc;
            }

            var items = new List<Tuple<string, string>>();
            foreach (var rel in p.CheatFiles)
            {
                var src = Path.Combine(p.FullPath, rel);
                var dst = Path.Combine(destRoot, NormalizeRel(rel));
                items.Add(Tuple.Create(src, dst));
            }

            var conflicts = items.Where(t => File.Exists(t.Item2)).Select(t => t.Item2).ToList();
            int mode = 0;
            if (conflicts.Count > 0)
            {
                var res = askConflict != null ? askConflict(conflicts.Count, conflicts, oc.TargetDir) : new CopyPromptResult { Choice = 1 };
                if (res == null || res.Choice == 2) { oc.Cancelled = true; return oc; }
                mode = res.Choice;
                if (res.Remember) _remember = res.Choice;
            }
            else if (_remember >= 0) mode = _remember;

            foreach (var t in items)
            {
                var src = t.Item1; var dst = t.Item2;
                try
                {
                    if (File.Exists(dst))
                    {
                        if (mode == 1) { oc.Skipped++; continue; }
                    }
                    var dir = Path.GetDirectoryName(dst);
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    File.Copy(src, dst, true);
                    oc.Copied++;
                }
                catch (Exception ex)
                {
                    oc.Failed++;
                    oc.FailMsgs.Add(Path.GetFileName(dst) + "：" + ex.Message);
                }
            }
            log(string.Format("复制 {0} → {1}：成功 {2}，跳过 {3}，失败 {4}（{5}）",
                g.DisplayName, g.Tid, oc.Copied, oc.Skipped, oc.Failed, p.Src + "/" + p.DirName));
            return oc;
        }

        static int _remember = -1;
        public static void ResetRemember() { _remember = -1; }
    }

    // 冲突提示
    public class ConflictForm : Form
    {
        public int Choice = 2;
        public bool Remember;

        public ConflictForm(int count, List<string> files, string targetDir)
        {
            Text = "目标已存在同名文件";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            ClientSize = new Size(T.Px(560), T.Px(400));
            BackColor = T.Bg;
            Font = T.F(9f);

            var title = new Label
            {
                Text = string.Format("TF 卡里已有 {0} 个同名金手指文件", count),
                Font = T.F(13f, true),
                ForeColor = T.Text,
                Location = new Point(T.Px(20), T.Px(18)),
                AutoSize = true
            };
            Controls.Add(title);

            var sub = new Label
            {
                Text = "覆盖会用合集里的文件替换卡上的旧文件；跳过则保留卡上的原文件。",
                ForeColor = T.Sub,
                Location = new Point(T.Px(22), T.Px(48)),
                AutoSize = true
            };
            Controls.Add(sub);

            var list = new TextBox
            {
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                Location = new Point(T.Px(20), T.Px(76)), Size = new Size(T.Px(520), T.Px(240)),
                BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle,
                Font = T.F(8.5f)
            };
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("目标：" + targetDir);
            sb.AppendLine();
            foreach (var f in files.Take(40)) sb.AppendLine(f);
            if (files.Count > 40) sb.AppendLine("… 其余 " + (files.Count - 40) + " 个");
            list.Text = sb.ToString();
            Controls.Add(list);

            var chk = new CheckBox
            {
                Text = "本次运行都按这个选择，不再提示",
                Location = new Point(T.Px(20), T.Px(326)), AutoSize = true, ForeColor = T.Sub
            };
            Controls.Add(chk);

            var bOver = MakeBtn("覆盖", 300, 358, T.Primary, Color.White);
            bOver.Click += delegate { Choice = 0; Remember = chk.Checked; DialogResult = DialogResult.OK; };
            var bSkip = MakeBtn("跳过", 388, 358, Color.White, T.Text);
            bSkip.Click += delegate { Choice = 1; Remember = chk.Checked; DialogResult = DialogResult.OK; };
            var bCancel = MakeBtn("取消", 476, 358, Color.White, T.Text);
            bCancel.Click += delegate { Choice = 2; DialogResult = DialogResult.Cancel; };
            Controls.Add(bOver); Controls.Add(bSkip); Controls.Add(bCancel);
        }

        static Button MakeBtn(string text, int x, int y, Color bg, Color fg)
        {
            var b = new Button
            {
                Text = text, Location = new Point(T.Px(x), T.Px(y)), Size = new Size(T.Px(78), T.Px(32)),
                FlatStyle = FlatStyle.Flat, BackColor = bg, ForeColor = fg, Font = T.F(9f, true)
            };
            b.FlatAppearance.BorderColor = T.Border;
            return b;
        }
    }
}
