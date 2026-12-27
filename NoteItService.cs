using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace MiAmorApp
{
    public class NoteItStroke
    {
        public string c { get; set; } // hex color e.g. "#F472B6"
        public double w { get; set; } // stroke thickness
        public List<int> p { get; set; } // flat [x0,y0,x1,y1,...] in 0..320 x 0..220 space

        public NoteItStroke()
        {
            c = "#F472B6";
            w = 3;
            p = new List<int>();
        }
    }

    public class NoteItItem
    {
        public string id { get; set; }
        public string from { get; set; }
        public string text { get; set; }
        public string bg { get; set; } // card background hex
        public string ts { get; set; } // timestamp string
        public List<NoteItStroke> s { get; set; } // drawing strokes

        public NoteItItem()
        {
            id = Guid.NewGuid().ToString("N").Substring(0, 12);
            from = "Amor";
            text = "";
            bg = "#22222A";
            ts = DateTime.Now.ToString("dd/MM HH:mm");
            s = new List<NoteItStroke>();
        }
    }

    public static class NoteItService
    {
        public const double CanvasWidth = 320.0;
        public const double CanvasHeight = 220.0;
        private const string TopicSalt = "forhoney-noteit-v1:";

        private static readonly HttpClient Http = CreateClient();
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 5 * 1024 * 1024 };

        private static HttpClient CreateClient()
        {
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12; } catch { }
            HttpClient c = new HttpClient();
            c.Timeout = TimeSpan.FromSeconds(18);
            c.DefaultRequestHeaders.Add("User-Agent", "ForHoney-NoteIt/1.1");
            return c;
        }

        public static string NormalizeCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return "";
            return code.Trim().ToUpperInvariant().Replace(" ", "");
        }

        public static string ComputeTopic(string code)
        {
            string norm = NormalizeCode(code).ToLowerInvariant();
            if (string.IsNullOrEmpty(norm)) return "";
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(TopicSalt + norm));
                StringBuilder sb = new StringBuilder("fh26_");
                for (int i = 0; i < 12; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        public static string GetMobileWebUrl(string repo, string code)
        {
            string normRepo = UpdateService.NormalizeRepo(repo);
            string owner = "AstrLumi";
            string name = "for-honey";
            if (!string.IsNullOrWhiteSpace(normRepo))
            {
                string[] parts = normRepo.Split('/');
                if (parts.Length == 2)
                {
                    owner = parts[0].ToLowerInvariant();
                    name = parts[1];
                }
            }
            string c = NormalizeCode(code);
            return "https://" + owner + ".github.io/" + name + "/?code=" + Uri.EscapeDataString(c);
        }

        public static List<NoteItItem> LoadHistory()
        {
            try
            {
                string path = Path.Combine(StorageService.DataDirectory, "noteit_history.json");
                if (!File.Exists(path)) return new List<NoteItItem>();
                string raw = File.ReadAllText(path, Encoding.UTF8);
                List<NoteItItem> list = Json.Deserialize<List<NoteItItem>>(raw);
                return list != null ? list : new List<NoteItItem>();
            }
            catch
            {
                return new List<NoteItItem>();
            }
        }

        public static void SaveHistory(List<NoteItItem> items)
        {
            try
            {
                string path = Path.Combine(StorageService.DataDirectory, "noteit_history.json");
                File.WriteAllText(path, Json.Serialize(items ?? new List<NoteItItem>()), Encoding.UTF8);
            }
            catch { }
        }

        private static NoteItItem CompactForRelay(NoteItItem src)
        {
            NoteItItem copy = new NoteItItem
            {
                id = src.id,
                from = src.from,
                text = src.text,
                bg = src.bg,
                ts = src.ts,
                s = new List<NoteItStroke>()
            };

            if (src.s != null)
            {
                foreach (NoteItStroke st in src.s)
                {
                    if (st == null || st.p == null || st.p.Count < 2) continue;
                    NoteItStroke cs = new NoteItStroke { c = st.c, w = st.w };
                    int lastX = -999, lastY = -999;
                    for (int i = 0; i + 1 < st.p.Count; i += 2)
                    {
                        int x = st.p[i];
                        int y = st.p[i + 1];
                        if (i == 0 || i + 2 >= st.p.Count || Math.Abs(x - lastX) + Math.Abs(y - lastY) >= 6)
                        {
                            cs.p.Add(x);
                            cs.p.Add(y);
                            lastX = x;
                            lastY = y;
                        }
                    }
                    if (cs.p.Count >= 2) copy.s.Add(cs);
                }
            }

            // Ensure payload fits cleanly inside ntfy 3800-byte message budget
            string serialized = Json.Serialize(copy);
            int step = 2;
            while (Encoding.UTF8.GetByteCount(serialized) > 3600 && step <= 6)
            {
                foreach (NoteItStroke st in copy.s)
                {
                    if (st.p.Count <= 8) continue;
                    List<int> reduced = new List<int>();
                    for (int i = 0; i + 1 < st.p.Count; i += 2 * step)
                    {
                        reduced.Add(st.p[i]);
                        reduced.Add(st.p[i + 1]);
                    }
                    if (reduced.Count >= 2 && (reduced[reduced.Count - 2] != st.p[st.p.Count - 2] || reduced[reduced.Count - 1] != st.p[st.p.Count - 1]))
                    {
                        reduced.Add(st.p[st.p.Count - 2]);
                        reduced.Add(st.p[st.p.Count - 1]);
                    }
                    st.p = reduced;
                }
                serialized = Json.Serialize(copy);
                step++;
            }

            return copy;
        }

        public static async Task<string> SendNoteItAsync(string code, NoteItItem item)
        {
            string topic = ComputeTopic(code);
            if (string.IsNullOrEmpty(topic)) return "Configura primero un código de vinculación.";

            try
            {
                NoteItItem compact = CompactForRelay(item);
                string payload = Json.Serialize(compact);
                using (StringContent content = new StringContent(payload, Encoding.UTF8, "text/plain"))
                {
                    HttpResponseMessage resp = await Http.PostAsync("https://ntfy.sh/" + topic, content);
                    if (!resp.IsSuccessStatusCode)
                    {
                        return "Error al enviar (HTTP " + (int)resp.StatusCode + ").";
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                return "No se pudo enviar: " + ex.Message;
            }
        }

        public static async Task<List<NoteItItem>> FetchRemoteNotesAsync(string code)
        {
            List<NoteItItem> results = new List<NoteItItem>();
            string topic = ComputeTopic(code);
            if (string.IsNullOrEmpty(topic)) return results;

            try
            {
                string url = "https://ntfy.sh/" + topic + "/json?poll=1&since=all";
                HttpResponseMessage resp = await Http.GetAsync(url);
                if (!resp.IsSuccessStatusCode) return results;

                string body = await resp.Content.ReadAsStringAsync();
                if (string.IsNullOrWhiteSpace(body)) return results;

                string[] lines = body.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string line in lines)
                {
                    try
                    {
                        Dictionary<string, object> env = J.D(Json.DeserializeObject(line));
                        if (env == null || J.S(env, "event") != "message") continue;
                        string msg = J.S(env, "message");
                        if (string.IsNullOrWhiteSpace(msg) || !msg.TrimStart().StartsWith("{")) continue;
                        NoteItItem item = Json.Deserialize<NoteItItem>(msg);
                        if (item != null && !string.IsNullOrWhiteSpace(item.id))
                        {
                            if (item.s == null) item.s = new List<NoteItStroke>();
                            results.Add(item);
                        }
                    }
                    catch { }
                }
            }
            catch { }

            return results;
        }
    }
}
