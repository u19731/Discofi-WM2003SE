using System;
using System.Windows.Forms;

namespace Discofi
{
    internal sealed class Program
    {
        private Program() { }

        [MTAThread]
        static void Main()
        {
            Application.Run(new MainForm());
        }
    }
}
