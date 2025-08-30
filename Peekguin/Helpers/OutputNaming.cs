using System;
using System.IO;
using Peekguin.Infrastructure;
using Peekguin.Models;

namespace Peekguin.Helpers
{
    // NOTE (ID): Utility path output & penamaan file
    public sealed class OutputNaming
    {
        private readonly PeekguinConfig _cfg;
        public OutputNaming(PeekguinConfig cfg) => _cfg = cfg;

        public string BuildSessionDir(ClientInfo client, string sessionName)
        {
            // NOTE (ID): D:\Screenshot YYYY\<Custom Name>\<ClientName>\
            var root = _cfg.ResolveOutputRootForNow();
            var safeSess = PeekguinConfig.MakeSafeName(string.IsNullOrWhiteSpace(sessionName) ? _cfg.OutputSubfolderDefault : sessionName);
            var safeClient = PeekguinConfig.MakeSafeName(client?.Name ?? "Unknown");
            return Path.Combine(root, safeSess, safeClient);
        }

        public string FormatFileName(DateTime ts, string ext)
        {
            string e = string.IsNullOrEmpty(ext) ? "" : (ext.StartsWith(".") ? ext : "." + ext);
            string name = (_cfg.OutputFilenameFormat ?? string.Empty)
                .Replace("{prefix}", _cfg.OutputPrefix ?? "")
                .Replace("{yyyy}", ts.ToString("yyyy"))
                .Replace("{MM}", ts.ToString("MM"))
                .Replace("{dd}", ts.ToString("dd"))
                .Replace("{HH}", ts.ToString("HH"))
                .Replace("{mm}", ts.ToString("mm"))
                .Replace("{ss}", ts.ToString("ss"))
                .Replace("{ext}", e);

            return string.IsNullOrWhiteSpace(name)
                ? $"{_cfg.OutputPrefix} {ts:yyyy-MM-dd HH-mm-ss}{e}"
                : name;
        }

        public static string ResolveCollision(string fullPath)
        {
            // NOTE (ID): Jika bentrok nama file, tambahkan _1, _2, ...
            if (!File.Exists(fullPath)) return fullPath;
            var dir = Path.GetDirectoryName(fullPath);
            var file = Path.GetFileNameWithoutExtension(fullPath);
            var ext = Path.GetExtension(fullPath);
            int i = 1;
            string cand;
            do { cand = Path.Combine(dir, $"{file}_{i}{ext}"); i++; }
            while (File.Exists(cand));
            return cand;
        }
    }
}
