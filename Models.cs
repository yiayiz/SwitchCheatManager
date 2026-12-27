using System;
using System.Collections.Generic;
using System.Linq;

namespace CheatMgr
{
    public class Pack
    {
        public string Src;          // 26.11 / 22.6 / 零散2 ...
        public string DirName;      // 包目录名（绝不改名）
        public string FullPath;
        public List<string> Files = new List<string>();       // 相对路径
        public List<string> CheatFiles = new List<string>();  // txt / lua 相对路径
        public int CheatCount;
        public string Ver = "";

        public int FileCount { get { return Files.Count; } }
        public string Summary
        {
            get
            {
                var s = CheatFiles.Count + " 文件 · " + CheatCount + " 条";
                if (!string.IsNullOrEmpty(Ver)) s = Ver + " · " + s;
                return s;
            }
        }
    }

    public class Game
    {
        public string Tid;
        public string Zh = "";
        public string En = "";
        public string Cat = "未分类";
        public string CoverPath = "";
        public List<Pack> Packs = new List<Pack>();
        public DateTime FirstSeen = DateTime.MinValue;
        public bool IsNew;

        public string DisplayName
        {
            get
            {
                if (!string.IsNullOrEmpty(Zh)) return Zh;
                if (!string.IsNullOrEmpty(En)) return En;
                return "未知游戏";
            }
        }

        public int TotalCheats { get { return Packs.Sum(p => p.CheatCount); } }
        public int PackCount { get { return Packs.Count; } }
        public bool HasMultiPack { get { return Packs.Count > 1; } }

        public List<string> SrcList
        {
            get { return Packs.Select(p => p.Src).Distinct().ToList(); }
        }

        public string VerText
        {
            get
            {
                var vs = Packs.Where(p => !string.IsNullOrEmpty(p.Ver)).Select(p => p.Ver).Distinct().ToList();
                if (vs.Count == 0) return "";
                if (vs.Count <= 2) return string.Join(" / ", vs);
                return vs[0] + " 等 " + vs.Count + " 个版本";
            }
        }
    }

    public class TrueFalse { }
}
