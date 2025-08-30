using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Peekguin.Helpers;          // NOTE (ID): UITheme & ProgressBarExtensions
using Peekguin.Infrastructure;
using Peekguin.Models;
using Peekguin.Services;

namespace Peekguin.Forms
{
    public partial class MainForm : Form
    {
        private PeekguinConfig _cfg;
        private ScreenshotService _svc;

        private volatile bool _isRunning = false;
        private CancellationTokenSource _cts;

        private string _lastSessionOutputDir = null;

        private ClientStatusForm _clientStatusForm;

        public MainForm()
        {
            InitializeComponent();
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            // NOTE (ID): Inisialisasi konfigurasi & service
            _cfg = new PeekguinConfig();
            _svc = new ScreenshotService(_cfg);

            // NOTE (ID): Bind client list
            cboClient.DisplayMember = "Name";
            cboClient.ValueMember = "Key";
            cboClient.DataSource = _cfg.Clients;

            // NOTE (ID): Default folder name dari config (boleh kosong)
            txtSessionName.Text = _cfg.OutputSubfolderDefault;

            // NOTE (ID): Theme tombol + progress bar state
            UITheme.ApplyTo(this);
            progressBar.SetNormal();

            // NOTE (ID): Status awal & aturan tombol
            lblStatus.Text = "Ready. Buttons will be enabled when Folder Name is filled.";
            UpdateButtonsEnabled();
            UpdateClientStatusButton();
        }

        // === Validasi tombol tergantung Folder Name ===
        private void txtSessionName_TextChanged(object sender, EventArgs e) => UpdateButtonsEnabled();

        private void UpdateButtonsEnabled()
        {
            // NOTE (ID): Tombol Download & Open aktif hanya jika Folder Name terisi dan tidak sedang running
            bool hasName = !string.IsNullOrWhiteSpace(txtSessionName.Text);
            if (_isRunning)
            {
                btnAction.Enabled = true;   // harus bisa Cancel
                btnOpen.Enabled = false;
            }
            else
            {
                btnAction.Enabled = hasName;
                btnOpen.Enabled = hasName;
            }
            UITheme.RefreshButtonState(btnAction);
            UITheme.RefreshButtonState(btnOpen);
        }

        // === Client Status button state ===
        private void UpdateClientStatusButton()
        {
            bool open = (_clientStatusForm != null && !_clientStatusForm.IsDisposed);
            btnClientStatus.Enabled = !open;         // disable jika jendela status sudah terbuka (termasuk minimized)
            UITheme.RefreshButtonState(btnClientStatus);
        }

        private static DateTime ComposeDateTime(DateTime datePart, DateTime timePart) => datePart.Date + timePart.TimeOfDay;

        private async void btnAction_Click(object sender, EventArgs e)
        {
            if (_isRunning)
            {
                // NOTE (ID): Cancel proses
                btnAction.Enabled = false; // cegah double klik
                _cts?.Cancel();
                return;
            }

            var client = cboClient.SelectedItem as ClientInfo;
            if (client == null)
            {
                MessageBox.Show("Please select a client first.", "Peekguin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var start = ComposeDateTime(dtStartDate.Value, dtStartTime.Value);
            var end = ComposeDateTime(dtEndDate.Value, dtEndTime.Value);

            // === NEW: Start harus < End (tidak boleh sama / lebih besar) ===
            if (start >= end)
            {
                MessageBox.Show("Start Date/Time must be earlier than End Date/Time.", "Peekguin",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var span = (end - start).TotalMinutes;   // NOTE (ID): sudah dipastikan end > start
            if (span > _cfg.MaxMinutesPerRun)
            {
                MessageBox.Show($"Selected range is longer than {_cfg.MaxMinutesPerRun} minutes. Please narrow the time window.",
                                "Peekguin", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var sessionName = txtSessionName.Text?.Trim();
            if (string.IsNullOrWhiteSpace(sessionName))
            {
                MessageBox.Show("Please provide a Folder Name first.", "Peekguin",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // NOTE (ID): Setup UI untuk run
            _isRunning = true;
            _lastSessionOutputDir = null;
            lblStatus.Text = "Starting...";
            progressBar.Value = 0;
            progressBar.SetNormal();
            ToggleUiForRun(true);
            UpdateButtonsEnabled();

            _cts = new CancellationTokenSource();

            try
            {
                await Task.Run(() =>
                {
                    var progress = new Progress<ProgressInfo>(info =>
                    {
                        if (info.Phase == ProgressPhase.Copying)
                        {
                            lblStatus.Invoke((Action)(() =>
                            {
                                // NOTE (ID): tampilkan nama file yang sedang disalin
                                lblStatus.Text = info.Message ?? $"Copying: {info.CurrentSource}";
                            }));
                        }
                        else if (info.Phase == ProgressPhase.Progress)
                        {
                            int total = info.TotalTicks <= 0 ? 1 : info.TotalTicks;
                            int tick = Math.Max(0, Math.Min(info.CurrentTick, total));
                            int pct = (int)Math.Round(100.0 * tick / total);

                            progressBar.Invoke((Action)(() =>
                            {
                                progressBar.Value = Math.Min(100, Math.Max(0, pct));
                            }));
                        }
                        else if (info.Phase == ProgressPhase.Done)
                        {
                            lblStatus.Invoke((Action)(() => lblStatus.Text = "Completed."));
                            progressBar.Invoke((Action)(() => progressBar.Value = 100));
                        }
                    });

                    var outDir = _svc.CopyToSessionFolder(client, start, end, sessionName, progress, _cts.Token);
                    _lastSessionOutputDir = outDir;
                }, _cts.Token);

                // NOTE (ID): Buka folder output sesi (yang sudah dibuat oleh proses download)
                if (!string.IsNullOrWhiteSpace(_lastSessionOutputDir) && Directory.Exists(_lastSessionOutputDir))
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = _lastSessionOutputDir,
                            UseShellExecute = true
                        });
                    }
                    catch { /* abaikan */ }
                }

                MessageBox.Show("Download completed successfully.", "Peekguin", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (OperationCanceledException)
            {
                lblStatus.Text = "Canceled.";
                progressBar.Value = 0;     // reset progress
                progressBar.SetNormal();   // pastikan kembali ke hijau
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Failed.";
                progressBar.Value = 100;
                progressBar.SetError();    // merah saat error
                MessageBox.Show("Download failed: " + ex.Message, "Peekguin", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _isRunning = false;
                ToggleUiForRun(false);
                btnAction.Text = "Download";
                UpdateButtonsEnabled();
            }
        }

        private void btnOpen_Click(object sender, EventArgs e)
        {
            try
            {
                // NOTE (ID): Jangan membuat folder. Jika belum ada → popup info.
                var root = _cfg.ResolveOutputRootForNow();
                var sess = PeekguinConfig.MakeSafeName(txtSessionName.Text?.Trim());
                if (string.IsNullOrWhiteSpace(sess))
                {
                    MessageBox.Show("Please input a Folder Name first.", "Peekguin",
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var path = Path.Combine(root, sess);
                if (!Directory.Exists(path))
                {
                    MessageBox.Show("Folder does not exist yet. It will be created when you click Download.",
                                    "Peekguin", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to open folder: " + ex.Message, "Peekguin",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnClientStatus_Click(object sender, EventArgs e)
        {
            // NOTE (ID): Buka ClientStatusForm hanya saat diminta
            if (_clientStatusForm != null && !_clientStatusForm.IsDisposed) return;

            _clientStatusForm = new ClientStatusForm();
            // Hook agar tombol auto-enable saat form ditutup / berubah state
            _clientStatusForm.FormClosed += (s, args) =>
            {
                _clientStatusForm = null;
                UpdateClientStatusButton();
            };
            _clientStatusForm.Resize += (s, args) => UpdateClientStatusButton();

            // Posisikan di bawah MainForm (center horizontal)
            var screen = Screen.FromControl(this).WorkingArea;
            int gap = 8;
            var clientSize = _clientStatusForm.Size;
            int clientX = screen.Left + (screen.Width - clientSize.Width) / 2;
            int clientY = this.Location.Y + this.Size.Height + gap;

            _clientStatusForm.StartPosition = FormStartPosition.Manual;
            _clientStatusForm.Location = new Point(clientX, clientY);
            _clientStatusForm.Show(this);

            UpdateClientStatusButton();
        }

        private void ToggleUiForRun(bool running)
        {
            // NOTE (ID): Saat running, disable input kecuali tombol Cancel
            cboClient.Enabled = !running;
            dtStartDate.Enabled = !running;
            dtStartTime.Enabled = !running;
            dtEndDate.Enabled = !running;
            dtEndTime.Enabled = !running;
            txtSessionName.Enabled = !running;

            btnAction.Text = running ? "Cancel" : "Download";
            btnOpen.Enabled = !running && !string.IsNullOrWhiteSpace(txtSessionName.Text);
            UITheme.RefreshButtonState(btnOpen);
        }
    }
}
