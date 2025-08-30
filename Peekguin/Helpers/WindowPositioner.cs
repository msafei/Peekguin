using System.Drawing;
using System.Windows.Forms;

namespace Peekguin.Helpers
{
    // NOTE (ID): Util sederhana untuk memposisikan 2 form agar center & tidak menumpuk
    public static class WindowPositioner
    {
        public static void StackVerticallyCentered(Form topForm, Form bottomForm, int gap = 8)
        {
            if (topForm == null || bottomForm == null) return;

            // NOTE (ID): Pakai primary screen; jika ingin monitor tertentu bisa diubah ke Screen.FromPoint(...)
            Rectangle work = Screen.PrimaryScreen.WorkingArea;

            // Pastikan pakai ukuran final dari designer (sudah tersedia setelah konstruktor)
            Size topSize = topForm.Size;
            Size bottomSize = bottomForm.Size;

            // Hitung posisi Y agar "group" dua form berada di tengah vertikal
            int groupHeight = topSize.Height + gap + bottomSize.Height;
            int startY = work.Top + (work.Height - groupHeight) / 2;
            if (startY < work.Top) startY = work.Top; // jangan keluar layar

            // Hitung posisi X agar center horizontal masing-masing form
            int topX = work.Left + (work.Width - topSize.Width) / 2;
            int bottomX = work.Left + (work.Width - bottomSize.Width) / 2;

            // Terapkan posisi (manual)
            topForm.StartPosition = FormStartPosition.Manual;
            bottomForm.StartPosition = FormStartPosition.Manual;

            topForm.Location = new Point(topX, startY);
            bottomForm.Location = new Point(bottomX, startY + topSize.Height + gap);
        }
    }
}
