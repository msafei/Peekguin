using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Peekguin.Helpers
{
    // NOTE (ID): Trik Win32 untuk mengubah warna ProgressBar (Normal=Hijau, Error=Merah, Paused=Kuning)
    internal static class ProgressBarExtensions
    {
        private const int PBM_SETSTATE = 0x0410; // WM_USER + 16
        private const int PBST_NORMAL = 1;
        private const int PBST_ERROR = 2;
        private const int PBST_PAUSED = 3;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        public static void SetNormal(this ProgressBar p) => SendMessage(p.Handle, PBM_SETSTATE, (IntPtr)PBST_NORMAL, IntPtr.Zero);
        public static void SetError(this ProgressBar p) => SendMessage(p.Handle, PBM_SETSTATE, (IntPtr)PBST_ERROR, IntPtr.Zero);
        public static void SetPaused(this ProgressBar p) => SendMessage(p.Handle, PBM_SETSTATE, (IntPtr)PBST_PAUSED, IntPtr.Zero);
    }
}
