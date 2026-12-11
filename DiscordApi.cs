using System;
using System.Collections;
using System.IO;
using System.Net;
using System.Text;

namespace Discofi
{
    public sealed class DiscordException : Exception
    {
        public DiscordException(string message) : base(message) { }
    }

    public sealed class DiscordApi
    {
        private string proxyUrl;
        private string token;

        public DiscordApi(string proxyUrl)
        {
            if (proxyUrl == null || proxyUrl.Trim().Length == 0)
                proxyUrl = Storage.DefaultProxy;
            if (proxyUrl.EndsWith("/")) proxyUrl = proxyUrl.Substring(0, proxyUrl.Length - 1);
            this.proxyUrl = proxyUrl;
        }

        public string Token
        {
            get { return token; }
            set { token = value; }
        }

        public object Get(string path)
        {
            return Request("GET", path, null);
        }

        public object Post(string path, Hashtable body)
        {
            return Request("POST", path, body);
        }

        public object Patch(string path, Hashtable body)
        {
            return Request("PATCH", path, body);
        }

        public object Delete(string path)
        {
            return Request("DELETE", path, null);
        }

        public string Login(string email, string password)
        {
            Hashtable body = new Hashtable();
            body["login"] = email;
            body["password"] = password;
            body["undelete"] = false;
            body["login_source"] = null;
            body["gift_code_sku_id"] = null;

            JsonObject response = (JsonObject)Post("/auth/login", body);
            if (response.Has("ticket")) throw new DiscordException("Two-factor login is not supported by this MVP.");
            if (!response.Has("token")) throw new DiscordException("Discord did not return a token.");
            return response.GetString("token");
        }

        private object Request(string method, string path, Hashtable body)
        {
            if (path.IndexOf("/api/v") < 0) path = "/api/v9" + path;

            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(proxyUrl + path);
            request.Method = method;
            request.Headers["Host"] = "discord.com";
            request.Headers["Accept"] = "application/json";
            request.Headers["User-Agent"] = "Discofi-WM2003SE/1.0";
            if (token != null && token.Length != 0)
                request.Headers["Authorization"] = token;

            if (body != null)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(Json.Serialize(body));
                request.ContentType = "application/json";
                request.ContentLength = bytes.Length;
                using (Stream stream = request.GetRequestStream())
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Close();
                }
            }

            try
            {
                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                using (Stream stream = response.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string text = reader.ReadToEnd();
                    response.Close();
                    return ParseResponse(text);
                }
            }
            catch (WebException ex)
            {
                if (ex.Response == null) throw new DiscordException("Network error: " + ex.Message);
                using (Stream stream = ex.Response.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string text = reader.ReadToEnd();
                    throw new DiscordException(ReadApiError(text));
                }
            }
        }

        private static object ParseResponse(string text)
        {
            if (text == null || text.Trim().Length == 0) return null;
            return Json.Parse(text);
        }

        private static string ReadApiError(string text)
        {
            try
            {
                JsonObject obj = Json.Parse(text) as JsonObject;
                if (obj != null)
                {
                    string message = obj.GetString("message");
                    if (message != null && message.Length != 0) return "Discord: " + message;
                }
            }
            catch { }
            return "Discord returned an HTTP error.";
        }
    }

    public sealed class Guild
    {
        public string Id;
        public string Name;
        public override string ToString() { return Name; }
    }

    public sealed class Channel
    {
        public string Id;
        public string Name;
        public string Type;
        public override string ToString() { return Name; }
    }

    public sealed class Message
    {
        public string Id;
        public string Author;
        public string Content;
        public override string ToString()
        {
            if (Author == null) return Content;
            return Author + ": " + Content;
        }
    }
}
