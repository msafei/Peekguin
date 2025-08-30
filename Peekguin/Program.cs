using System;
using System.Windows.Forms;
using Peekguin.Forms;

namespace Peekguin
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            // NOTE (ID): Entry WinForms — hanya buka MainForm (ClientStatusForm via tombol)
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var main = new MainForm();
            Application.Run(main);
        }
    }
}
