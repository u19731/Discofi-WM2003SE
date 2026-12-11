using System;
using System.Windows.Forms;

namespace Discofi
{
    internal static class Program
    {
        [MTAThread]
        static void Main()
        {
            Application.Run(new MainForm());
        }
    }
}
