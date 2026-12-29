using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace MiAmorApp
{
    public static class J
    {
        public static Dictionary<string, object> D(object o) { return o as Dictionary<string, object>; }

        public static List<object> A(object o)
        {
            List<object> r = new List<object>();
            if (o == null || o is string) return r;
            IEnumerable e = o as IEnumerable;
            if (e == null) return r;
            foreach (object x in e) r.Add(x);
            return r;
        }

        public static string S(Dictionary<string, object> d, string k)
        {
            if (d == null || !d.ContainsKey(k) || d[k] == null) return "";
            return Convert.ToString(d[k]);
        }

        public static Dictionary<string, object> C(Dictionary<string, object> d, string k)
        {
            if (d == null || !d.ContainsKey(k)) return null;
            return d[k] as Dictionary<string, object>;
        }

        public static string Err(string respText)
        {
            try
            {
                Dictionary<string, object> root = new JavaScriptSerializer().DeserializeObject(respText) as Dictionary<string, object>;
                if (root != null && root.ContainsKey("error"))
                {
                    Dictionary<string, object> e = root["error"] as Dictionary<string, object>;
                    if (e != null && e.ContainsKey("message")) return Convert.ToString(e["message"]);
                    string desc = S(root, "error_description");
                    return desc.Length > 0 ? desc : Convert.ToString(root["error"]);
                }
                if (root != null && root.ContainsKey("message")) return S(root, "message");
            }
            catch { }
            if (respText != null && respText.Length > 160) return respText.Substring(0, 160);
            return respText ?? "";
        }
    }

    public static class GoogleService
    {
        private static readonly HttpClient Http = MakeClient();
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 20 * 1024 * 1024 };
        private static string _accessToken;
        private static DateTime _accessExpiry = DateTime.MinValue;
        private const string Scope = "openid email https://www.googleapis.com/auth/calendar";

        private static HttpClient MakeClient()
        {
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12; } catch { }
            HttpClient c = new HttpClient();
            c.Timeout = TimeSpan.FromSeconds(25);
            return c;
        }

        public static bool IsSignedIn(AppSettings s) { return !string.IsNullOrWhiteSpace(s.GoogleRefreshToken); }

        public static bool HasCredentials(AppSettings s)
        {
            return s != null && !EnvLoader.IsPlaceholder(s.GoogleClientId) && !EnvLoader.IsPlaceholder(s.GoogleClientSecret);
        }

        public static void SignOut(AppSettings s)
        {
            s.GoogleRefreshToken = "";
            s.GoogleEmail = "";
            _accessToken = null;
            _accessExpiry = DateTime.MinValue;
        }

        private static string B64Url(byte[] data)
        {
            return Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        private static string RandomToken(int bytes)
        {
            byte[] b = new byte[bytes];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider()) { rng.GetBytes(b); }
            return B64Url(b);
        }

        private static string Esc(string s) { return Uri.EscapeDataString(s); }

        // Devuelve null si todo salió bien, o un mensaje de error.
        public static async Task<string> SignInAsync(AppSettings s)
        {
            EnvLoader.ApplyToSettings(s);
            if (!HasCredentials(s)) return "Falta configurar GOOGLE_CLIENT_ID y GOOGLE_CLIENT_SECRET en el archivo .env (o en Ajustes > Cuenta de Google).";

            string verifier = RandomToken(48);
            string challenge;
            using (SHA256 sha = SHA256.Create()) { challenge = B64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier))); }
            string state = RandomToken(16);

            string redirect = string.IsNullOrWhiteSpace(s.GoogleRedirectUri) ? EnvLoader.DefaultRedirectUri : s.GoogleRedirectUri.Trim();
            string scopes = string.IsNullOrWhiteSpace(s.GoogleScopes) ? Scope : s.GoogleScopes.Trim();

            int port = 42813;
            try
            {
                Uri parsed = new Uri(redirect);
                if (parsed.Port > 0) port = parsed.Port;
            }
            catch { }

            TcpListener listener;
            try
            {
                listener = new TcpListener(IPAddress.Loopback, port);
                listener.Start();
            }
            catch
            {
                listener = new TcpListener(IPAddress.Loopback, 0);
                listener.Start();
                int fallbackPort = ((IPEndPoint)listener.LocalEndpoint).Port;
                redirect = "http://127.0.0.1:" + fallbackPort + "/oauth/callback";
            }

            string url = "https://accounts.google.com/o/oauth2/v2/auth?client_id=" + Esc(s.GoogleClientId.Trim())
                + "&redirect_uri=" + Esc(redirect) + "&response_type=code&scope=" + Esc(scopes)
                + "&code_challenge=" + challenge + "&code_challenge_method=S256&access_type=offline&prompt=consent&state=" + state;
            UiHelpers.OpenUrl(url);

            string code = null;
            string error = null;
            DateTime deadline = DateTime.UtcNow.AddMinutes(3);
            try
            {
                while (code == null && error == null)
                {
                    TimeSpan left = deadline - DateTime.UtcNow;
                    if (left <= TimeSpan.Zero) return "Se agotó el tiempo esperando el inicio de sesión. Inténtalo de nuevo.";
                    Task<TcpClient> acc = listener.AcceptTcpClientAsync();
                    Task done = await Task.WhenAny(acc, Task.Delay(left));
                    if (done != acc) return "Se agotó el tiempo esperando el inicio de sesión. Inténtalo de nuevo.";

                    using (TcpClient client = acc.Result)
                    {
                        NetworkStream ns = client.GetStream();
                        byte[] buf = new byte[8192];
                        Task<int> rd = ns.ReadAsync(buf, 0, buf.Length);
                        Task rdone = await Task.WhenAny(rd, Task.Delay(3000));
                        if (rdone != rd) continue;
                        int n = rd.Result;
                        if (n <= 0) continue;

                        string req = Encoding.UTF8.GetString(buf, 0, n);
                        int eol = req.IndexOf("\r\n", StringComparison.Ordinal);
                        string first = eol > 0 ? req.Substring(0, eol) : req;
                        string[] parts = first.Split(' ');
                        string method = parts.Length > 0 ? parts[0] : "";
                        string path = parts.Length > 1 ? parts[1] : "";
                        int q = path.IndexOf('?');
                        string routePath = q >= 0 ? path.Substring(0, q) : path;
                        string query = q >= 0 ? path.Substring(q + 1) : "";

                        string expectedPath = "/";
                        try { expectedPath = new Uri(redirect).AbsolutePath; } catch { }
                        bool validRoute = method.Equals("GET", StringComparison.Ordinal) &&
                                          routePath.Equals(expectedPath, StringComparison.Ordinal);

                        string gotCode = null, gotErr = null, gotState = null;
                        if (validRoute)
                        {
                            foreach (string kv in query.Split('&'))
                            {
                                int eq = kv.IndexOf('=');
                                if (eq <= 0) continue;
                                string k = kv.Substring(0, eq);
                                string v = Uri.UnescapeDataString(kv.Substring(eq + 1).Replace('+', ' '));
                                if (k == "code") gotCode = v;
                                else if (k == "error") gotErr = v;
                                else if (k == "state") gotState = v;
                            }
                        }

                        bool relevant = validRoute && (gotCode != null || gotErr != null);
                        string html = relevant
                            ? "<html><head><meta charset='utf-8'><title>For honey</title></head><body style='font-family:Segoe UI,sans-serif;background:#341539;color:#f6ecf8;display:flex;align-items:center;justify-content:center;height:100vh;margin:0'><div style='text-align:center'><h2>Listo &#9825;</h2><p>Sesión iniciada. Ya puedes cerrar esta pestaña y volver a For honey.</p></div></body></html>"
                            : "";
                        byte[] body = Encoding.UTF8.GetBytes(html);
                        string head = (relevant ? "HTTP/1.1 200 OK" : "HTTP/1.1 404 Not Found")
                            + "\r\nContent-Type: text/html; charset=utf-8"
                            + "\r\nX-Content-Type-Options: nosniff"
                            + "\r\nCache-Control: no-store"
                            + "\r\nContent-Security-Policy: default-src 'none'; style-src 'unsafe-inline'"
                            + "\r\nContent-Length: " + body.Length
                            + "\r\nConnection: close\r\n\r\n";
                        byte[] headBytes = Encoding.ASCII.GetBytes(head);
                        await ns.WriteAsync(headBytes, 0, headBytes.Length);
                        if (body.Length > 0) await ns.WriteAsync(body, 0, body.Length);
                        await ns.FlushAsync();

                        if (gotErr != null) error = "Google canceló el acceso (" + gotErr + ").";
                        else if (gotCode != null)
                        {
                            if (gotState != state) error = "Respuesta de inicio de sesión no válida (state).";
                            else code = gotCode;
                        }
                    }
                }
            }
            finally
            {
                listener.Stop();
            }

            if (error != null) return error;

            try
            {
                Dictionary<string, string> form = new Dictionary<string, string>();
                form["code"] = code;
                form["client_id"] = s.GoogleClientId.Trim();
                form["client_secret"] = s.GoogleClientSecret.Trim();
                form["redirect_uri"] = redirect;
                form["grant_type"] = "authorization_code";
                form["code_verifier"] = verifier;
                HttpResponseMessage resp = await Http.PostAsync("https://oauth2.googleapis.com/token", new FormUrlEncodedContent(form));
                string text = await resp.Content.ReadAsStringAsync();
                if (!resp.IsSuccessStatusCode) return "Google rechazó el inicio de sesión: " + J.Err(text);

                Dictionary<string, object> root = J.D(Json.DeserializeObject(text));
                string refresh = J.S(root, "refresh_token");
                if (refresh.Length == 0) return "Google no entregó permiso persistente. Revoca el acceso en myaccount.google.com/permissions e inténtalo otra vez.";

                s.GoogleRefreshToken = refresh;
                _accessToken = J.S(root, "access_token");
                int expires;
                if (!int.TryParse(J.S(root, "expires_in"), out expires)) expires = 3000;
                _accessExpiry = DateTime.UtcNow.AddSeconds(expires - 60);
                s.GoogleEmail = EmailFromIdToken(J.S(root, "id_token"), s.GoogleClientId.Trim());
                return null;
            }
            catch (Exception ex)
            {
                return "No se pudo completar el inicio de sesión: " + ex.Message;
            }
        }

        private static string EmailFromIdToken(string idToken, string expectedClientId)
        {
            try
            {
                string[] p = idToken.Split('.');
                if (p.Length < 2) return "";
                string b = p[1].Replace('-', '+').Replace('_', '/');
                while (b.Length % 4 != 0) b += "=";
                string json = Encoding.UTF8.GetString(Convert.FromBase64String(b));
                Dictionary<string, object> claims = J.D(Json.DeserializeObject(json));
                string iss = J.S(claims, "iss");
                string aud = J.S(claims, "aud");
                if (iss != "https://accounts.google.com" && iss != "accounts.google.com") return "";
                if (!string.IsNullOrEmpty(expectedClientId) && aud != expectedClientId) return "";
                return J.S(claims, "email");
            }
            catch { return ""; }
        }

        private static async Task<string> GetAccessTokenAsync(AppSettings s)
        {
            if (_accessToken != null && DateTime.UtcNow < _accessExpiry) return _accessToken;
            if (!IsSignedIn(s)) throw new Exception("No has iniciado sesión con Google.");

            Dictionary<string, string> form = new Dictionary<string, string>();
            form["client_id"] = s.GoogleClientId.Trim();
            form["client_secret"] = s.GoogleClientSecret.Trim();
            form["refresh_token"] = s.GoogleRefreshToken;
            form["grant_type"] = "refresh_token";
            HttpResponseMessage resp = await Http.PostAsync("https://oauth2.googleapis.com/token", new FormUrlEncodedContent(form));
            string text = await resp.Content.ReadAsStringAsync();
            if (!resp.IsSuccessStatusCode)
            {
                if (text.Contains("invalid_grant"))
                {
                    SignOut(s);
                    StorageService.SaveSettings(s);
                    throw new Exception("La sesión de Google caducó. Inicia sesión de nuevo.");
                }
                throw new Exception(J.Err(text));
            }
            Dictionary<string, object> root = J.D(Json.DeserializeObject(text));
            _accessToken = J.S(root, "access_token");
            int expires;
            if (!int.TryParse(J.S(root, "expires_in"), out expires)) expires = 3000;
            _accessExpiry = DateTime.UtcNow.AddSeconds(expires - 60);
            return _accessToken;
        }

        private static async Task<Dictionary<string, object>> CallAsync(AppSettings s, HttpMethod method, string url, object body)
        {
            string token = await GetAccessTokenAsync(s);
            using (HttpRequestMessage req = new HttpRequestMessage(method, url))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                if (body != null) req.Content = new StringContent(Json.Serialize(body), Encoding.UTF8, "application/json");
                HttpResponseMessage resp = await Http.SendAsync(req);
                string text = await resp.Content.ReadAsStringAsync();
                if (!resp.IsSuccessStatusCode) throw new Exception(J.Err(text));
                if (string.IsNullOrWhiteSpace(text)) return null;
                return J.D(Json.DeserializeObject(text));
            }
        }

        private const string EventsUrl = "https://www.googleapis.com/calendar/v3/calendars/primary/events";

        public static async Task<List<CalendarEvent>> ListEventsAsync(AppSettings s, DateTime from, DateTime to)
        {
            string url = EventsUrl + "?singleEvents=true&orderBy=startTime&maxResults=250"
                + "&timeMin=" + Esc(from.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"))
                + "&timeMax=" + Esc(to.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"));
            Dictionary<string, object> root = await CallAsync(s, HttpMethod.Get, url, null);
            List<CalendarEvent> list = new List<CalendarEvent>();
            if (root == null) return list;
            foreach (object o in J.A(root.ContainsKey("items") ? root["items"] : null))
            {
                CalendarEvent ev = Parse(J.D(o));
                if (ev != null) list.Add(ev);
            }
            return list;
        }

        public static async Task<CalendarEvent> InsertEventAsync(AppSettings s, CalendarEvent ev)
        {
            Dictionary<string, object> res = await CallAsync(s, HttpMethod.Post, EventsUrl, ToBody(ev));
            return Parse(res);
        }

        public static async Task<CalendarEvent> UpdateEventAsync(AppSettings s, CalendarEvent ev)
        {
            Dictionary<string, object> res = await CallAsync(s, new HttpMethod("PATCH"), EventsUrl + "/" + Esc(ev.GoogleId), ToBody(ev));
            return Parse(res);
        }

        public static async Task DeleteEventAsync(AppSettings s, CalendarEvent ev)
        {
            await CallAsync(s, HttpMethod.Delete, EventsUrl + "/" + Esc(ev.GoogleId), null);
        }

        private static Dictionary<string, object> ToBody(CalendarEvent ev)
        {
            Dictionary<string, object> b = new Dictionary<string, object>();
            b["summary"] = ev.Title ?? "";
            b["description"] = ev.Description ?? "";
            b["location"] = ev.Location ?? "";
            DateTime st = ev.GetStartDateTime();
            DateTime en;
            if (!DateTime.TryParse(ev.EndIso, out en)) en = st.AddHours(1);
            if (ev.AllDay)
            {
                Dictionary<string, object> a = new Dictionary<string, object>();
                a["date"] = st.ToString("yyyy-MM-dd");
                Dictionary<string, object> z = new Dictionary<string, object>();
                z["date"] = st.Date.AddDays(1).ToString("yyyy-MM-dd");
                b["start"] = a;
                b["end"] = z;
            }
            else
            {
                Dictionary<string, object> a = new Dictionary<string, object>();
                a["dateTime"] = new DateTimeOffset(st).ToString("o");
                Dictionary<string, object> z = new Dictionary<string, object>();
                z["dateTime"] = new DateTimeOffset(en).ToString("o");
                b["start"] = a;
                b["end"] = z;
            }
            return b;
        }

        private static CalendarEvent Parse(Dictionary<string, object> d)
        {
            if (d == null || J.S(d, "status") == "cancelled") return null;
            CalendarEvent ev = new CalendarEvent();
            ev.GoogleId = J.S(d, "id");
            ev.Id = "g_" + ev.GoogleId;
            ev.Title = J.S(d, "summary");
            if (ev.Title.Length == 0) ev.Title = "(Sin título)";
            ev.Description = J.S(d, "description");
            ev.Location = J.S(d, "location");
            ev.SourceName = "Google";
            ev.ColorHex = "#60A5FA";
            ev.IsLocal = false;

            Dictionary<string, object> st = J.C(d, "start");
            Dictionary<string, object> en = J.C(d, "end");
            DateTime a, b;
            bool allDay;
            if (!ParseTime(st, out a, out allDay)) return null;
            bool dummy;
            if (!ParseTime(en, out b, out dummy)) b = a.AddHours(1);
            ev.AllDay = allDay;
            ev.StartIso = a.ToString("o");
            ev.EndIso = b.ToString("o");
            return ev;
        }

        private static bool ParseTime(Dictionary<string, object> t, out DateTime result, out bool allDay)
        {
            result = DateTime.MinValue;
            allDay = false;
            if (t == null) return false;
            string dt = J.S(t, "dateTime");
            if (dt.Length > 0)
            {
                DateTimeOffset o;
                if (DateTimeOffset.TryParse(dt, CultureInfo.InvariantCulture, DateTimeStyles.None, out o))
                {
                    result = o.LocalDateTime;
                    return true;
                }
                return false;
            }
            string d = J.S(t, "date");
            if (d.Length > 0)
            {
                DateTime x;
                if (DateTime.TryParseExact(d, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out x))
                {
                    result = x;
                    allDay = true;
                    return true;
                }
            }
            return false;
        }
    }
}
