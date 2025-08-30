using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Peekguin.Helpers
{
    // NOTE (ID): Pembungkus Win32 Credential Manager (CredRead/CredEnumerate) untuk deteksi cepat & longgar.
    internal static class WinCred
    {
        private const int CRED_TYPE_GENERIC = 1;
        private const int CRED_TYPE_DOMAIN_PASSWORD = 2;

        private const int CRED_PERSIST_ENTERPRISE = 3;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct CREDENTIAL
        {
            public uint Flags;
            public uint Type;
            public string TargetName;
            public string Comment;
            public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
            public uint CredentialBlobSize;
            public IntPtr CredentialBlob;
            public uint Persist;
            public uint AttributeCount;
            public IntPtr Attributes;
            public string TargetAlias;
            public string UserName;
        }

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CredWrite([In] ref CREDENTIAL userCredential, [In] uint flags);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CredRead(string target, uint type, uint flags, out IntPtr pCredential);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern void CredFree([In] IntPtr cred);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CredEnumerate(string filter, uint flags, out uint count, out IntPtr pCredentials);

        private static bool TargetMatches(string target, string host)
        {
            if (string.IsNullOrWhiteSpace(target) || string.IsNullOrWhiteSpace(host)) return false;

            var t = target.Trim();
            if (t.StartsWith("cifs/", StringComparison.OrdinalIgnoreCase)) t = t.Substring(5);
            else if (t.StartsWith("TERMSRV/", StringComparison.OrdinalIgnoreCase)) t = t.Substring(8);
            if (t.StartsWith(@"\\", StringComparison.Ordinal)) t = t.Substring(2);

            return t.IndexOf(host, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool IsInstalledForHost(string host, out string detail)
        {
            detail = null;
            try
            {
                IntPtr p;
                if (CredRead(host, CRED_TYPE_DOMAIN_PASSWORD, 0, out p)) { CredFree(p); detail = "CredRead DP"; return true; }
                if (CredRead(host, CRED_TYPE_GENERIC, 0, out p)) { CredFree(p); detail = "CredRead GEN"; return true; }
            }
            catch { /* abaikan */ }

            try
            {
                uint count; IntPtr pcreds;
                if (CredEnumerate(null, 0, out count, out pcreds) && count > 0 && pcreds != IntPtr.Zero)
                {
                    try
                    {
                        for (int i = 0; i < count; i++)
                        {
                            var credPtr = Marshal.ReadIntPtr(pcreds, i * IntPtr.Size);
                            var cred = (CREDENTIAL)Marshal.PtrToStructure(credPtr, typeof(CREDENTIAL));
                            if (TargetMatches(cred.TargetName, host))
                            {
                                detail = "Enumerate: " + cred.TargetName;
                                return true;
                            }
                        }
                    }
                    finally { CredFree(pcreds); }
                }
            }
            catch { /* abaikan */ }

            // fallback lambat: cmdkey /list
            try
            {
                var r = ProcessRunner.Run("cmdkey.exe", "/list");
                if (!string.IsNullOrEmpty(r.StdOut) &&
                    r.StdOut.IndexOf(host, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    detail = "cmdkey /list";
                    return true;
                }
            }
            catch { /* abaikan */ }

            detail = "not found";
            return false;
        }

        public static bool WriteForHost(string host, string username, string password, out string error)
        {
            error = null;
            var pwBytes = Encoding.Unicode.GetBytes(password ?? "");
            IntPtr blob = IntPtr.Zero;

            try
            {
                blob = Marshal.AllocCoTaskMem(pwBytes.Length);
                Marshal.Copy(pwBytes, 0, blob, pwBytes.Length);

                var cred = new CREDENTIAL
                {
                    Flags = 0,
                    Type = CRED_TYPE_DOMAIN_PASSWORD,
                    TargetName = host,
                    Comment = null,
                    CredentialBlobSize = (uint)pwBytes.Length,
                    CredentialBlob = blob,
                    Persist = CRED_PERSIST_ENTERPRISE,
                    AttributeCount = 0,
                    Attributes = IntPtr.Zero,
                    TargetAlias = null,
                    UserName = username ?? ""
                };

                if (!CredWrite(ref cred, 0))
                {
                    var code = Marshal.GetLastWin32Error();
                    error = "CredWrite error: " + code;
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            finally
            {
                if (blob != IntPtr.Zero) Marshal.FreeCoTaskMem(blob);
            }
        }
    }
}
