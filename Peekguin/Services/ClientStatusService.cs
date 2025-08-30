using System;
using System.IO;
using System.Net.NetworkInformation;
using System.Threading.Tasks;      // NOTE (ID): untuk timeout lokal saat cek share
using Peekguin.Models;
using Peekguin.Helpers;

namespace Peekguin.Services
{
    // NOTE (ID): Probe status klien.
    // - Kredensial dicek dulu (cepat) dan NILAI-NYA dipertahankan meskipun ada timeout di langkah lain.
    // - Ping cepat (700 ms).
    // - Cek share dengan timeout lokal (hingga 30 detik), supaya tidak ngegantung.
    // - Jika credential terpasang tapi masih gagal konek → pesan saran di kolom Message.
    public sealed class ClientStatusService
    {
        private const int ShareProbeTimeoutMs = 30_000; // batas cek akses share

        public ClientStatus Probe(ClientInfo client)
        {
            var s = new ClientStatus
            {
                Key = client.Key,
                Name = client.Name,
                Ip = client.Ip,
                Folder = client.Folder
            };

            // 1) Deteksi credential lebih dulu (paling cepat)
            try
            {
                s.CredentialInstalled = WinCred.IsInstalledForHost(client.Ip, out var _);
            }
            catch
            {
                s.CredentialInstalled = false;
            }

            // 2) Ping (opsional & cepat)
            try
            {
                using (var ping = new Ping())
                {
                    var r = ping.Send(client.Ip, 700);
                    s.PingOk = (r != null && r.Status == IPStatus.Success);
                    if (!s.PingOk && string.IsNullOrEmpty(s.Message))
                        s.Message = "Timeout (30s)";
                }
            }
            catch { s.PingOk = false; }

            // 3) Cek akses share (Directory.Exists + enumerasi TopDirectoryOnly) dengan timeout lokal
            try
            {
                if (!Directory.Exists(client.Folder))
                {
                    s.ShareOk = false;
                    s.Message = string.IsNullOrEmpty(s.Message) ? "Share not reachable." : s.Message;
                }
                else
                {
                    var task = Task.Run(() =>
                    {
                        using (var it = Directory.EnumerateFiles(client.Folder, "*.*", SearchOption.TopDirectoryOnly).GetEnumerator())
                            return it.MoveNext();
                    });

                    if (task.Wait(ShareProbeTimeoutMs))
                    {
                        s.ShareOk = true; // enumerasi berhasil dalam batas waktu
                    }
                    else
                    {
                        s.ShareOk = false;
                        s.Message = "Timeout (30s)";
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
                s.ShareOk = false;
                s.Message = "Access denied (credential missing/insufficient).";
            }
            catch (Exception ex)
            {
                s.ShareOk = false;
                s.Message = "I/O error: " + ex.Message;
            }

            // 4) Tambahkan saran bila credential TERPASANG namun masih tidak connect
            if (s.CredentialInstalled && (!s.PingOk || !s.ShareOk))
            {
                if (!s.PingOk)
                {
                    s.Message = AppendNote(s.Message,
                        "Credential installed; client may be offline. Please update credentials or power on the client.");
                }
                else if (!s.ShareOk)
                {
                    s.Message = AppendNote(s.Message,
                        "Credential installed but access failed. Please update credentials or verify permissions.");
                }
            }

            return s;
        }

        private static string AppendNote(string current, string note)
        {
            // NOTE (ID): Gabungkan pesan tanpa duplikasi
            if (string.IsNullOrWhiteSpace(current)) return note;
            if (current.IndexOf(note, StringComparison.OrdinalIgnoreCase) >= 0) return current;
            return current + " " + note;
        }
    }
}
