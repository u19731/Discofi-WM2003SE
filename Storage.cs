using System;
using System.IO;
using System.IO.IsolatedStorage;
using System.Text;

namespace Discofi
{
    public static class Storage
    {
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
                IsolatedStorageFile store = IsolatedStorageFile.GetUserStoreForAssembly();
                if (!store.FileExists(name)) return "";
                using (IsolatedStorageFileStream stream = store.OpenFile(name, FileMode.Open))
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    return reader.ReadToEnd();
                }
            }
            catch { return ""; }
        }

        private static void Write(string name, string value)
        {
            IsolatedStorageFile store = IsolatedStorageFile.GetUserStoreForAssembly();
            using (IsolatedStorageFileStream stream = store.OpenFile(name, FileMode.Create))
            using (StreamWriter writer = new StreamWriter(stream, Encoding.UTF8))
            {
                writer.Write(value);
            }
        }
    }
}
