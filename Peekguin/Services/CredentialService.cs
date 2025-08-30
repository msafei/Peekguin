using Peekguin.Helpers;

namespace Peekguin.Services
{
    // NOTE (ID): Service instalasi credential berkecepatan tinggi (WinCred default; fallback cmdkey)
    public sealed class CredentialService
    {
        private readonly string _method; // "wincred" atau "cmdkey"

        public CredentialService(string method)
        {
            _method = string.IsNullOrWhiteSpace(method) ? "wincred" : method.ToLowerInvariant();
        }

        public bool IsInstalled(string host)
        {
            // NOTE (ID): Cek terpasang via WinCred (paling cepat)
            try { return WinCred.IsInstalledForHost(host, out var _); }
            catch { return false; }
        }

        public bool Install(string host, string username, string password, out string error)
        {
            // NOTE (ID): Prioritas WinCred (tanpa network)
            if (_method == "wincred")
            {
                if (WinCred.WriteForHost(host, username, password, out error))
                    return true;

                // Fallback ke cmdkey jika WinCred gagal
                var r = Helpers.ProcessRunner.Run("cmdkey.exe", $"/add:{host} /user:\"{username}\" /pass:\"{password}\"");
                if (r.ExitCode == 0) { error = null; return true; }
                error = string.IsNullOrWhiteSpace(r.StdErr) ? r.StdOut : r.StdErr;
                return false;
            }
            else
            {
                var r = Helpers.ProcessRunner.Run("cmdkey.exe", $"/add:{host} /user:\"{username}\" /pass:\"{password}\"");
                if (r.ExitCode == 0) { error = null; return true; }
                error = string.IsNullOrWhiteSpace(r.StdErr) ? r.StdOut : r.StdErr;
                return false;
            }
        }
    }
}
