using System.Diagnostics;

namespace Peekguin.Helpers
{
    // NOTE (ID): Helper menjalankan proses eksternal (cmdkey/net use)
    public static class ProcessRunner
    {
        public static (int ExitCode, string StdOut, string StdErr) Run(string fileName, string arguments)
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using (var p = new Process { StartInfo = psi })
            {
                p.Start();
                string o = p.StandardOutput.ReadToEnd();
                string e = p.StandardError.ReadToEnd();
                p.WaitForExit();
                return (p.ExitCode, o, e);
            }
        }
    }
}
