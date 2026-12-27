using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;

namespace CheatMgr
{
    public static class CoverStore
    {
        static readonly Assembly Asm = Assembly.GetExecutingAssembly();
        const string Prefix = "CheatMgr.cover_img.";
        static readonly Dictionary<string, string> ResourceMap = BuildResourceMap();

        static Dictionary<string, string> BuildResourceMap()
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var name in Asm.GetManifestResourceNames())
            {
                if (!name.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) continue;
                if (!name.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)) continue;
                var tid = name.Substring(Prefix.Length, name.Length - Prefix.Length - 4);
                map[tid] = name;
            }
            return map;
        }

        static string ResourceName(string tid)
        {
            string name;
            return ResourceMap.TryGetValue(tid, out name) ? name : null;
        }

        public static bool Exists(string tid, string coverPath)
        {
            if (!string.IsNullOrEmpty(coverPath) && File.Exists(coverPath)) return true;
            if (string.IsNullOrEmpty(tid)) return false;
            return ResourceName(tid) != null;
        }

        public static Image Load(string tid, string coverPath)
        {
            try
            {
                if (!string.IsNullOrEmpty(coverPath) && File.Exists(coverPath))
                {
                    using (var fs = new FileStream(coverPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                    using (var tmp = Image.FromStream(fs))
                        return new Bitmap(tmp);
                }
                if (string.IsNullOrEmpty(tid)) return null;
                var name = ResourceName(tid);
                if (name == null) return null;
                using (var s = Asm.GetManifestResourceStream(name))
                {
                    if (s == null) return null;
                    using (var tmp = Image.FromStream(s))
                        return new Bitmap(tmp);
                }
            }
            catch { return null; }
        }
    }
}
