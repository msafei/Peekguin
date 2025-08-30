using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Peekguin.Helpers;        // <-- NOTE (ID): untuk WinCred quick-check saat timeout
using Peekguin.Infrastructure;
using Peekguin.Models;
using Peekguin.Services;

namespace Peekguin.Forms
{
    public partial class ClientStatusForm : Form
    {
        private const int ProbeTimeoutMs = 30 * 1000; // batas global UI per-klien
        private bool _isRefreshing = false;

        private PeekguinConfig _cfg;
        private ClientStatusService _svc;

        private readonly Dictionary<string, int> _rowByKey = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private int _completedCount = 0;

        public ClientStatusForm() { InitializeComponent(); }

        private void ClientStatusForm_Load(object sender, EventArgs e)
        {
            _cfg = new PeekguinConfig();
            _svc = new ClientStatusService();

            BuildColumns();
            Helpers.UITheme.ApplyTo(this);

            autoRefreshTimer.Interval = (int)TimeSpan.FromMinutes(30).TotalMilliseconds;
            autoRefreshTimer.Enabled = true;

            _ = RefreshStatusesAsync();
        }

        private void ClientStatusForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            autoRefreshTimer.Enabled = false;
        }

        private void BuildColumns()
        {
            grid.Columns.Clear();
            grid.Columns.Add("Key", "Key");
            grid.Columns.Add("Name", "Client");
            grid.Columns.Add("Ip", "IP");
            grid.Columns.Add("Folder", "Source Folder");
            grid.Columns.Add("PingOk", "Ping");
            grid.Columns.Add("ShareOk", "Share");
            grid.Columns.Add("Cred", "Credential");
            grid.Columns.Add("Msg", "Message");

            grid.Columns["Key"].Visible = false;
            grid.Columns["PingOk"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns["ShareOk"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns["Cred"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            grid.Columns["Name"].Width = 140;
            grid.Columns["Ip"].Width = 130;
            grid.Columns["Folder"].Width = 300;
        }

        private async Task<ClientStatus> ProbeWithTimeoutAsync(ClientInfo c)
        {
            // NOTE (ID): Jalankan probe; kalau melebihi 30s, tetap kembalikan status dengan
            // CredentialInstalled berdasar WinCred (supaya kolom Credential = Installed, bukan Missing).
            var work = Task.Run(() => _svc.Probe(c));
            var completed = await Task.WhenAny(work, Task.Delay(ProbeTimeoutMs));
            if (completed == work) return await work;

            bool installed = false;
            try { installed = WinCred.IsInstalledForHost(c.Ip, out var _); } catch { }

            return new ClientStatus
            {
                Key = c.Key,
                Name = c.Name,
                Ip = c.Ip,
                Folder = c.Folder,
                PingOk = false,
                ShareOk = false,
                CredentialInstalled = installed,   // <-- pertahankan Installed jika ada
                Message = "Timeout (30s) " + (installed
                    ? "Credential installed; client may be offline. Please update credentials or power on the client."
                    : "Share not reachable or credential missing.")
            };
        }

        private static void PaintCell(DataGridViewCell cell, bool ok)
        {
            cell.Style.ForeColor = ok ? Color.FromArgb(39, 174, 96) : Color.FromArgb(192, 57, 43);
            cell.Style.Font = new Font(cell.InheritedStyle.Font, FontStyle.Bold);
        }

        private void UpdateRowFromStatus(ClientStatus s)
        {
            if (!_rowByKey.TryGetValue(s.Key, out var row) || row < 0 || row >= grid.Rows.Count) return;

            var r = grid.Rows[row];
            r.Cells["PingOk"].Value = s.PingOk ? "OK" : "Fail";
            r.Cells["ShareOk"].Value = s.ShareOk ? "OK" : "Fail";
            r.Cells["Cred"].Value = s.CredentialInstalled ? "Installed" : "Missing"; // <-- tidak akan jadi Missing jika terpasang
            r.Cells["Msg"].Value = s.Message ?? "";

            PaintCell(r.Cells["PingOk"], s.PingOk);
            PaintCell(r.Cells["ShareOk"], s.ShareOk);
            PaintCell(r.Cells["Cred"], s.CredentialInstalled);
        }

        private async Task RefreshStatusesAsync()
        {
            if (_isRefreshing) return;
            _isRefreshing = true;

            btnRefresh.Enabled = false;
            btnInstall.Enabled = false;
            this.Cursor = Cursors.AppStarting;

            try
            {
                grid.Rows.Clear();
                _rowByKey.Clear();
                _completedCount = 0;

                int n = _cfg.Clients.Count;
                lblStatus.Text = $"Checking {n} client(s) in parallel ...";

                for (int i = 0; i < n; i++)
                {
                    var c = _cfg.Clients[i];
                    int row = grid.Rows.Add(c.Key, c.Name, c.Ip, c.Folder, "-", "-", "-", "Processing...");
                    _rowByKey[c.Key] = row;
                }

                var tasks = new List<Task>(n);
                for (int i = 0; i < n; i++)
                {
                    var c = _cfg.Clients[i];
                    tasks.Add(Task.Run(async () =>
                    {
                        var s = await ProbeWithTimeoutAsync(c);
                        if (!IsDisposed && IsHandleCreated)
                        {
                            try
                            {
                                BeginInvoke((Action)(() =>
                                {
                                    UpdateRowFromStatus(s);
                                    _completedCount++;
                                    lblStatus.Text = $"Checking progress: {_completedCount}/{n}";
                                }));
                            }
                            catch { }
                        }
                    }));
                }

                await Task.WhenAll(tasks);

                lblStatus.Text = $"Finished. Last refresh: {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
                btnInstall.Enabled = !AllCredentialsInstalled();
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Refresh failed.";
                MessageBox.Show("Refresh failed: " + ex.Message, "Peekguin",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _isRefreshing = false;
                btnRefresh.Enabled = true;
                this.Cursor = Cursors.Default;
            }
        }

        private bool AllCredentialsInstalled()
        {
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow) continue;
                var v = (row.Cells["Cred"].Value ?? "").ToString();
                if (!v.Equals("Installed", StringComparison.OrdinalIgnoreCase)) return false;
            }
            return grid.Rows.Count > 0;
        }

        private async void btnInstall_Click(object sender, EventArgs e)
        {
            // (tetap sama seperti versi sebelumnya—paralel & cepat)
            btnInstall.Enabled = false;
            btnRefresh.Enabled = false;
            this.Cursor = Cursors.AppStarting;

            int installed = 0, skipped = 0, failed = 0;

            try
            {
                var credSvc = new Services.CredentialService(_cfg.CredentialInstallMethod);
                int maxPar = Math.Max(1, _cfg.CredentialInstallParallelism);
                using (var sem = new SemaphoreSlim(maxPar))
                {
                    var tasks = new List<Task>();
                    foreach (var client in _cfg.Clients)
                    {
                        var cred = _cfg.FindCredential(client.Key);
                        if (cred == null || string.IsNullOrWhiteSpace(cred.Username)) { skipped++; continue; }
                        if (credSvc.IsInstalled(client.Ip)) { skipped++; continue; }

                        await sem.WaitAsync();
                        tasks.Add(Task.Run(() =>
                        {
                            try
                            {
                                lblStatus.Invoke((Action)(() =>
                                    lblStatus.Text = $"Installing credential: {client.Name} ({client.Ip}) ..."
                                ));

                                if (credSvc.Install(client.Ip, cred.Username, cred.Password, out var _))
                                    Interlocked.Increment(ref installed);
                                else
                                    Interlocked.Increment(ref failed);
                            }
                            finally { sem.Release(); }
                        }));
                    }
                    await Task.WhenAll(tasks);
                }

                lblStatus.Text = "Credential installation finished.";
                MessageBox.Show($"Finished installing credentials.\nInstalled: {installed}\nSkipped (already/none): {skipped}\nFailed: {failed}",
                    "Peekguin", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Credential installation failed.";
                MessageBox.Show("Credential installation failed: " + ex.Message, "Peekguin",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnRefresh.Enabled = true;
                this.Cursor = Cursors.Default;
                await RefreshStatusesAsync(); // refresh agar tombol Install bisa auto-disable jika semua Installed
            }
        }

        private async void btnRefresh_Click(object sender, EventArgs e) => await RefreshStatusesAsync();

        private async void autoRefreshTimer_Tick(object sender, EventArgs e)
        {
            if (IsHandleCreated && !IsDisposed && Visible)
            {
                lblStatus.Text = "Auto refreshing client statuses ...";
                await RefreshStatusesAsync();
            }
        }

        private void btnClose_Click(object sender, EventArgs e) => Close();
    }
}
