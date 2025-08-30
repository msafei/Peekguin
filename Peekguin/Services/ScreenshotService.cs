using System;
using System.Globalization;
using System.IO;
using System.Threading;
using Peekguin.Infrastructure;
using Peekguin.Models;
using Peekguin.Helpers;
using Peekguin.IO.Writers;

namespace Peekguin.Services
{
    // NOTE (ID): Copy langsung tanpa scanning; laporkan progres per-detik.
    public sealed class ScreenshotService
    {
        private readonly PeekguinConfig _cfg;
        private readonly OutputNaming _naming;

        public ScreenshotService(PeekguinConfig cfg)
        {
            _cfg = cfg;
            _naming = new OutputNaming(cfg);
            Directory.CreateDirectory(_cfg.ResolveOutputRootForNow());
        }

        private string BuildSourceFileName(DateTime ts, string ext)
        {
            // NOTE (ID): Bentuk nama file sumber sesuai pola input
            var head = string.IsNullOrWhiteSpace(_cfg.InputPrefix) ? "" : (_cfg.InputPrefix + " ");
            var tsStr = ts.ToString(_cfg.InputFileDatePattern, CultureInfo.InvariantCulture);
            var e = string.IsNullOrEmpty(ext) ? ".png" : (ext.StartsWith(".") ? ext : "." + ext);
            return head + tsStr + e;
        }

        public string CopyToSessionFolder(
            ClientInfo client,
            DateTime start,
            DateTime end,
            string sessionName,
            IProgress<ProgressInfo> progress,
            CancellationToken token)
        {
            // NOTE (ID): Validasi durasi (maks 30 menit)
            if (end < start) { var t = start; start = end; end = t; }
            var span = end - start;
            if (span.TotalMinutes > _cfg.MaxMinutesPerRun)
                throw new InvalidOperationException($"Time range exceeds the allowed {_cfg.MaxMinutesPerRun} minutes.");

            // NOTE (ID): Folder output sesi
            var outDir = _naming.BuildSessionDir(client, sessionName);
            Directory.CreateDirectory(outDir);

            if (!Directory.Exists(client.Folder))
                throw new InvalidOperationException($"Source not reachable: {client.Folder}");

            int copied = 0;
            int totalTicks = (int)span.TotalSeconds + 1;
            int tick = 0;

            for (var ts = start; ts <= end; ts = ts.AddSeconds(1))
            {
                token.ThrowIfCancellationRequested();

                // Coba semua ekstensi untuk timestamp ini
                for (int i = 0; i < _cfg.Extensions.Length; i++)
                {
                    token.ThrowIfCancellationRequested();

                    var ext = _cfg.Extensions[i];
                    var srcName = BuildSourceFileName(ts, ext);
                    var srcPath = Path.Combine(client.Folder, srcName);

                    bool exists = false;
                    try { exists = File.Exists(srcPath); } catch { exists = false; }
                    if (!exists) continue;

                    var dstName = _naming.FormatFileName(ts, Path.GetExtension(srcPath));
                    var dstPath = OutputNaming.ResolveCollision(Path.Combine(outDir, dstName));

                    progress?.Report(new ProgressInfo
                    {
                        Phase = ProgressPhase.Copying,
                        Message = $"Copying: {Path.GetFileName(srcPath)}",
                        CurrentSource = Path.GetFileName(srcPath),
                        CurrentDest = Path.GetFileName(dstPath),
                        Processed = copied,
                        CurrentTick = tick,
                        TotalTicks = totalTicks
                    });

                    StreamCopy.CopyStreamed(srcPath, dstPath);
                    copied++;
                }

                // NOTE (ID): Laporkan tick selesai (apapun hasilnya)
                tick++;
                progress?.Report(new ProgressInfo
                {
                    Phase = ProgressPhase.Progress,
                    CurrentTick = tick,
                    TotalTicks = totalTicks,
                    Message = $"Processing {ts:yyyy-MM-dd HH:mm:ss}"
                });
            }

            progress?.Report(new ProgressInfo { Phase = ProgressPhase.Done, Message = "Completed." });
            return outDir;
        }
    }
}
