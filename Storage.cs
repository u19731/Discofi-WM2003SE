using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Discofi
{
    public sealed class Storage
    {
        private Storage() { }

        private const string TokenFile = "token.txt";
        private const string ProxyFile = "proxy.txt";
        public static string DefaultProxy = "http://127.0.0.1:80";

        public static string LoadToken()
        {
            return Read(TokenFile);
        }

        public static void SaveToken(string token)
        {
            Write(TokenFile, token ?? "");
        }

        public static string LoadProxy()
        {
            string value = Read(ProxyFile);
            return value.Length == 0 ? DefaultProxy : value;
        }

        public static void SaveProxy(string proxy)
        {
            Write(ProxyFile, proxy);
        }

        private static string Read(string name)
        {
            try
            {
                string path = Path.Combine(Application.StartupPath, name);
                if (!File.Exists(path)) return "";
                using (StreamReader reader = new StreamReader(path, Encoding.UTF8))
                {
                    return reader.ReadToEnd();
                }
            }
            catch (Exception ex)
            {
                throw new IOException("Unable to read " + name + ".", ex);
            }
        }

        private static void Write(string name, string value)
        {
            string path = Path.Combine(Application.StartupPath, name);
            using (StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8))
            {
                writer.Write(value);
            }
        }
    }
}
