using System;
using System.Drawing;
using System.Windows.Forms;

namespace Peekguin.Helpers
{
    // NOTE (ID): Theme sederhana untuk tombol: warna utama, hover biru, disabled abu-abu.
    public static class UITheme
    {
        // NOTE (ID): Warna-warna utama
        public static readonly Color Primary = Color.FromArgb(37, 99, 235);  // biru
        public static readonly Color Hover = Color.FromArgb(29, 78, 216);  // biru lebih gelap
        public static readonly Color Disabled = Color.FromArgb(189, 189, 189); // abu-abu

        public static void ApplyTo(Control root)
        {
            if (root == null) return;
            StyleControlRecursive(root);
        }

        private static void StyleControlRecursive(Control c)
        {
            if (c is Button b) StyleButton(b);
            foreach (Control child in c.Controls) StyleControlRecursive(child);
        }

        public static void StyleButton(Button b)
        {
            // NOTE (ID): Flat tanpa border, font putih
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.ForeColor = Color.White;

            // NOTE (ID): Atur warna sesuai Enabled
            b.BackColor = b.Enabled ? Primary : Disabled;
            b.Cursor = b.Enabled ? Cursors.Hand : Cursors.No;

            // Detach handler lama agar tidak terduplikasi
            b.MouseEnter -= Button_MouseEnter;
            b.MouseLeave -= Button_MouseLeave;
            b.EnabledChanged -= Button_EnabledChanged;

            // Attach handler
            b.MouseEnter += Button_MouseEnter;
            b.MouseLeave += Button_MouseLeave;
            b.EnabledChanged += Button_EnabledChanged;
        }

        private static void Button_MouseEnter(object sender, EventArgs e)
        {
            var b = sender as Button;
            if (b != null && b.Enabled) b.BackColor = Hover; // NOTE (ID): Hover hanya saat enabled
        }

        private static void Button_MouseLeave(object sender, EventArgs e)
        {
            var b = sender as Button;
            if (b != null && b.Enabled) b.BackColor = Primary;
        }

        private static void Button_EnabledChanged(object sender, EventArgs e)
        {
            var b = sender as Button;
            if (b == null) return;
            b.BackColor = b.Enabled ? Primary : Disabled;
            b.Cursor = b.Enabled ? Cursors.Hand : Cursors.No;
        }

        // NOTE (ID): Panggil ini saat kamu mengubah Enabled programmatically supaya warna ikut update
        public static void RefreshButtonState(Button b) => Button_EnabledChanged(b, EventArgs.Empty);
    }
}
