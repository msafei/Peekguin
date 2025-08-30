using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Peekguin.Models;

namespace Peekguin.Infrastructure
{
    // NOTE (ID): Loader konfigurasi + builder UNC + sanitasi nama
    public sealed class PeekguinConfig
    {
        // Input parsing
        public string InputPrefix { get; }
        public string InputFileDatePattern { get; }
        public string[] Extensions { get; }

        // Output
        public string OutputRootTemplate { get; }
        public string OutputSubfolderDefault { get; }
        public string OutputPrefix { get; }
        public string OutputFilenameFormat { get; }
        public int MaxMinutesPerRun { get; }

        // UNC template default (fallback)
        public string AdminShareTemplate { get; }

        // Credential install settings
        public string CredentialInstallMethod { get; }   // "wincred" atau "cmdkey"
        public int CredentialInstallParallelism { get; } // jumlah paralel worker

        public IReadOnlyList<ClientInfo> Clients { get; }
        public IReadOnlyList<CredentialInfo> Credentials { get; }

        public PeekguinConfig()
        {
            InputPrefix = ConfigurationManager.AppSettings["InputPrefix"] ?? "Cap";
            InputFileDatePattern = ConfigurationManager.AppSettings["InputFileDatePattern"] ?? "yyyy-MM-dd HH-mm-ss";
            Extensions = (ConfigurationManager.AppSettings["Extensions"] ?? ".png")
                                   .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                                   .Select(s => s.Trim().ToLowerInvariant()).ToArray();

            OutputRootTemplate = ConfigurationManager.AppSettings["OutputRootTemplate"] ?? @"D:\Screenshot {yyyy}";
            OutputSubfolderDefault = ConfigurationManager.AppSettings["OutputSubfolderDefault"] ?? "";
            OutputPrefix = ConfigurationManager.AppSettings["OutputPrefix"] ?? "Cap";
            OutputFilenameFormat = ConfigurationManager.AppSettings["OutputFilenameFormat"] ?? "{prefix} {yyyy}-{MM}-{dd} {HH}-{mm}-{ss}{ext}";
            MaxMinutesPerRun = Math.Max(1, TryInt(ConfigurationManager.AppSettings["MaxMinutesPerRun"], 30));

            AdminShareTemplate = ConfigurationManager.AppSettings["AdminShareTemplate"] ?? @"\\{host}\d$\PICT";

            // NOTE (ID): Setting baru untuk instalasi credential cepat
            CredentialInstallMethod = (ConfigurationManager.AppSettings["CredentialInstallMethod"] ?? "wincred").Trim().ToLowerInvariant();
            CredentialInstallParallelism = Math.Max(1, TryInt(ConfigurationManager.AppSettings["CredentialInstallParallelism"], 6));

            Clients = LoadClients();
            Credentials = LoadCredentials();
        }

        private IReadOnlyList<ClientInfo> LoadClients()
        {
            var nv = (System.Collections.Specialized.NameValueCollection)ConfigurationManager.GetSection("peekguinClients");
            var list = new List<ClientInfo>();
            if (nv != null)
            {
                foreach (var key in nv.AllKeys)
                {
                    var parts = (nv[key] ?? "").Split('|');
                    if (parts.Length >= 2)
                    {
                        var name = parts[0].Trim();
                        var ip = parts[1].Trim();
                        var tpl = parts.Length >= 3 ? (parts[2] ?? "").Trim() : null;
                        var folder = ResolveFolder(ip, tpl);
                        list.Add(new ClientInfo
                        {
                            Key = key,
                            Name = name,
                            Ip = ip,
                            Folder = folder,
                            TemplateOverride = tpl
                        });
                    }
                }
            }
            return list;
        }

        private IReadOnlyList<CredentialInfo> LoadCredentials()
        {
            var nv = (System.Collections.Specialized.NameValueCollection)ConfigurationManager.GetSection("peekguinCredentials");
            var list = new List<CredentialInfo>();
            if (nv != null)
            {
                foreach (var key in nv.AllKeys)
                {
                    var parts = (nv[key] ?? "").Split('|');
                    if (parts.Length >= 2)
                    {
                        list.Add(new CredentialInfo
                        {
                            ClientKey = key,
                            Username = parts[0].Trim(),  // NOTE (ID): dipakai apa adanya (boleh user / host\user / domain\user)
                            Password = parts[1].Trim()
                        });
                    }
                }
            }
            return list;
        }

        public CredentialInfo FindCredential(string clientKey)
        {
            // NOTE (ID): Ambil credential berdasarkan key klien
            if (string.IsNullOrEmpty(clientKey) || Credentials == null) return null;
            for (int i = 0; i < Credentials.Count; i++)
                if (string.Equals(Credentials[i].ClientKey, clientKey, StringComparison.OrdinalIgnoreCase))
                    return Credentials[i];
            return null;
        }

        private string ResolveFolder(string host, string perClientTemplate)
        {
            // NOTE (ID): Pilih template override jika ada; jika tidak pakai default
            var tpl = string.IsNullOrWhiteSpace(perClientTemplate) ? AdminShareTemplate : perClientTemplate;

            if (tpl.Contains("{host}")) return tpl.Replace("{host}", host);
            if (tpl.StartsWith(@"\\"))
                return tpl; // sudah UNC absolut
            return @"\\{host}\".Replace("{host}", host) + tpl.TrimStart('\\');
        }

        public string ResolveOutputRootForNow()
        {
            // NOTE (ID): Insert tahun berjalan ke template root
            var year = DateTime.Now.ToString("yyyy");
            return OutputRootTemplate.Replace("{yyyy}", year);
        }

        public static string MakeSafeName(string name)
        {
            // NOTE (ID): Sanitasi karakter terlarang pada nama file/folder
            if (string.IsNullOrWhiteSpace(name)) return "Session";
            var invalid = new string(Path.GetInvalidFileNameChars()) + new string(Path.GetInvalidPathChars());
            var rx = new Regex($"[{Regex.Escape(invalid)}]");
            var cleaned = rx.Replace(name.Trim(), "_");
            return cleaned.Length == 0 ? "Session" : cleaned;
        }

        private static int TryInt(string s, int def) => int.TryParse(s, out var v) ? v : def;
    }
}
