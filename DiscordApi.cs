using System;
using System.Collections;
using System.IO;
using System.Net.Sockets;
using System.Text;

namespace Discofi
{
    public sealed class DiscordException : Exception
    {
        public DiscordException(string message) : base(message) { }
    }

    public sealed class DiscordApi
    {
        private Uri proxyUri;
        private string token;

        public DiscordApi(string proxyUrl)
        {
            if (proxyUrl == null || proxyUrl.Trim().Length == 0)
                proxyUrl = Storage.DefaultProxy;
            proxyUri = new Uri(proxyUrl);
            if (proxyUri.Scheme != "http")
                throw new ArgumentException("The local tlsp proxy must use HTTP.");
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

            byte[] bodyBytes = null;
            if (body != null) bodyBytes = Encoding.UTF8.GetBytes(Json.Serialize(body));

            StringBuilder headers = new StringBuilder();
            headers.Append(method).Append(' ').Append(path).Append(" HTTP/1.1\r\n");
            headers.Append("Host: discord.com\r\n");
            headers.Append("Accept: application/json\r\n");
            headers.Append("User-Agent: Discofi-WM2003SE/1.0\r\n");
            headers.Append("Connection: close\r\n");
            if (token != null && token.Length != 0)
                headers.Append("Authorization: ").Append(token).Append("\r\n");
            if (bodyBytes != null)
            {
                headers.Append("Content-Type: application/json; charset=utf-8\r\n");
                headers.Append("Content-Length: ").Append(bodyBytes.Length).Append("\r\n");
            }
            headers.Append("\r\n");

            TcpClient client = new TcpClient();
            try
            {
                client.ReceiveTimeout = 30000;
                client.SendTimeout = 30000;
                client.Connect(proxyUri.Host, proxyUri.Port);
                NetworkStream stream = client.GetStream();
                byte[] headerBytes = Encoding.ASCII.GetBytes(headers.ToString());
                stream.Write(headerBytes, 0, headerBytes.Length);
                if (bodyBytes != null) stream.Write(bodyBytes, 0, bodyBytes.Length);
                stream.Flush();

                MemoryStream response = new MemoryStream();
                byte[] buffer = new byte[2048];
                int count;
                while ((count = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    response.Write(buffer, 0, count);
                }

                byte[] responseBytes = response.ToArray();
                int bodyOffset = FindHeaderEnd(responseBytes);
                if (bodyOffset < 0) throw new DiscordException("Invalid HTTP response from tlsp.");
                string responseHeaders = Encoding.ASCII.GetString(responseBytes, 0, bodyOffset);
                byte[] responseBodyBytes = new byte[responseBytes.Length - bodyOffset - 4];
                Array.Copy(responseBytes, bodyOffset + 4, responseBodyBytes, 0, responseBodyBytes.Length);
                responseBodyBytes = DecodeChunked(responseHeaders, responseBodyBytes);
                string responseBody = Encoding.UTF8.GetString(responseBodyBytes, 0, responseBodyBytes.Length);

                int status = ReadStatusCode(responseHeaders);
                if (status < 200 || status >= 300)
                    throw new DiscordException(ReadApiError(responseBody));
                return ParseResponse(responseBody);
            }
            catch (IOException ex)
            {
                throw new DiscordException("Proxy/network error: " + ex.Message);
            }
            finally
            {
                client.Close();
            }
        }

        private static int FindHeaderEnd(byte[] bytes)
        {
            for (int i = 0; i + 3 < bytes.Length; i++)
                if (bytes[i] == 13 && bytes[i + 1] == 10 && bytes[i + 2] == 13 && bytes[i + 3] == 10)
                    return i;
            return -1;
        }

        private static int ReadStatusCode(string headers)
        {
            int end = headers.IndexOf("\r\n");
            string statusLine = end < 0 ? headers : headers.Substring(0, end);
            string[] parts = statusLine.Split(' ');
            if (parts.Length < 2) throw new DiscordException("Invalid HTTP status from tlsp.");
            try { return Convert.ToInt32(parts[1]); }
            catch { throw new DiscordException("Invalid HTTP status from tlsp."); }
        }

        private static byte[] DecodeChunked(string headers, byte[] body)
        {
            if (headers.ToLower().IndexOf("transfer-encoding: chunked") < 0) return body;
            MemoryStream output = new MemoryStream();
            int offset = 0;
            while (offset < body.Length)
            {
                int lineEnd = FindCrlf(body, offset);
                if (lineEnd < 0) throw new DiscordException("Invalid chunked HTTP response.");
                string sizeText = Encoding.ASCII.GetString(body, offset, lineEnd - offset);
                int extension = sizeText.IndexOf(';');
                if (extension >= 0) sizeText = sizeText.Substring(0, extension);
                int size;
                try { size = Convert.ToInt32(sizeText, 16); }
                catch { throw new DiscordException("Invalid chunked HTTP response."); }
                offset = lineEnd + 2;
                if (size == 0) return output.ToArray();
                if (offset + size > body.Length) throw new DiscordException("Truncated HTTP response.");
                output.Write(body, offset, size);
                offset += size;
                if (offset + 2 > body.Length || body[offset] != 13 || body[offset + 1] != 10)
                    throw new DiscordException("Invalid chunked HTTP response.");
                offset += 2;
            }
            throw new DiscordException("Incomplete chunked HTTP response.");
        }

        private static int FindCrlf(byte[] bytes, int offset)
        {
            for (int i = offset; i + 1 < bytes.Length; i++)
                if (bytes[i] == 13 && bytes[i + 1] == 10) return i;
            return -1;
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
