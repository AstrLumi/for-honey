using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace MiAmorApp
{
    public class NoteItStroke
    {
        public string c { get; set; } // hex color "#RRGGBB" or "ERASE"
        public double w { get; set; } // stroke thickness (1..20)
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
        public string bg { get; set; }
        public string ts { get; set; }
        public List<NoteItStroke> s { get; set; }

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
        public const int MaxStrokes = 60;
        public const int MaxPointsPerStroke = 300;

        private const string TopicSaltV2 = "forhoney-topic-v2:";
        private const string EncSaltV2   = "forhoney-enc-v2:";
        private const string MacSaltV2   = "forhoney-mac-v2:";
        private static readonly Regex HexColorRx = new Regex(@"^#[0-9A-Fa-f]{6}$", RegexOptions.Compiled);
        private static readonly Regex WeakCodeRx = new Regex(@"^HONEY-\d{4}$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly HttpClient Http = CreateClient();
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 2 * 1024 * 1024 };

        private static HttpClient CreateClient()
        {
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12; } catch { }
            HttpClient c = new HttpClient();
            c.Timeout = TimeSpan.FromSeconds(18);
            c.DefaultRequestHeaders.Add("User-Agent", "ForHoney-NoteIt/1.6");
            return c;
        }

        public static string GenerateSecureCode()
        {
            // 16 random chars from 32-char unambiguous alphabet = 80+ bits of cryptographic entropy
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            byte[] bytes = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }
            StringBuilder sb = new StringBuilder("FH-");
            for (int i = 0; i < bytes.Length; i++)
            {
                if (i > 0 && i % 4 == 0) sb.Append('-');
                sb.Append(alphabet[bytes[i] % alphabet.Length]);
            }
            return sb.ToString();
        }

        public static bool IsWeakLegacyCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return true;
            string n = NormalizeCode(code);
            return n.Length < 10 || WeakCodeRx.IsMatch(n);
        }

        public static string NormalizeCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return "";
            return code.Trim().ToUpperInvariant().Replace(" ", "");
        }

        private static byte[] Sha256Bytes(string input)
        {
            using (SHA256 sha = SHA256.Create())
            {
                return sha.ComputeHash(Encoding.UTF8.GetBytes(input));
            }
        }

        public static string ComputeTopic(string code)
        {
            string norm = NormalizeCode(code).ToLowerInvariant();
            if (string.IsNullOrEmpty(norm)) return "";
            byte[] hash = Sha256Bytes(TopicSaltV2 + norm);
            StringBuilder sb = new StringBuilder("fh26e_");
            for (int i = 0; i < 16; i++) sb.Append(hash[i].ToString("x2"));
            return sb.ToString();
        }

        private static byte[] DeriveEncKey(string code)
        {
            return Sha256Bytes(EncSaltV2 + NormalizeCode(code).ToLowerInvariant());
        }

        private static byte[] DeriveMacKey(string code)
        {
            return Sha256Bytes(MacSaltV2 + NormalizeCode(code).ToLowerInvariant());
        }

        public static string EncryptEnvelope(string code, string plainJson)
        {
            byte[] encKey = DeriveEncKey(code);
            byte[] macKey = DeriveMacKey(code);
            byte[] iv = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(iv);
            }

            byte[] plainBytes = Encoding.UTF8.GetBytes(plainJson);
            byte[] ctBytes;
            using (AesManaged aes = new AesManaged())
            {
                aes.KeySize = 256;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = encKey;
                aes.IV = iv;
                using (ICryptoTransform enc = aes.CreateEncryptor())
                {
                    ctBytes = enc.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
                }
            }

            byte[] macInput = new byte[iv.Length + ctBytes.Length];
            Buffer.BlockCopy(iv, 0, macInput, 0, iv.Length);
            Buffer.BlockCopy(ctBytes, 0, macInput, iv.Length, ctBytes.Length);

            byte[] macBytes;
            using (HMACSHA256 hmac = new HMACSHA256(macKey))
            {
                macBytes = hmac.ComputeHash(macInput);
            }

            Dictionary<string, object> env = new Dictionary<string, object>
            {
                { "v", 2 },
                { "iv", Convert.ToBase64String(iv) },
                { "ct", Convert.ToBase64String(ctBytes) },
                { "mac", Convert.ToBase64String(macBytes) }
            };
            return Json.Serialize(env);
        }

        public static string DecryptEnvelope(string code, string envelopeJson)
        {
            if (string.IsNullOrWhiteSpace(envelopeJson)) return null;
            try
            {
                Dictionary<string, object> env = J.D(Json.DeserializeObject(envelopeJson));
                if (env == null || J.S(env, "v") != "2") return null;

                byte[] iv = Convert.FromBase64String(J.S(env, "iv"));
                byte[] ct = Convert.FromBase64String(J.S(env, "ct"));
                byte[] givenMac = Convert.FromBase64String(J.S(env, "mac"));
                if (iv.Length != 16 || ct.Length == 0 || ct.Length > 65536 || givenMac.Length != 32) return null;

                byte[] macKey = DeriveMacKey(code);
                byte[] macInput = new byte[iv.Length + ct.Length];
                Buffer.BlockCopy(iv, 0, macInput, 0, iv.Length);
                Buffer.BlockCopy(ct, 0, macInput, iv.Length, ct.Length);

                byte[] expectedMac;
                using (HMACSHA256 hmac = new HMACSHA256(macKey))
                {
                    expectedMac = hmac.ComputeHash(macInput);
                }

                // Constant-time MAC comparison to prevent timing attacks & reject any spoofed message
                int diff = 0;
                for (int i = 0; i < 32; i++) diff |= (expectedMac[i] ^ givenMac[i]);
                if (diff != 0) return null;

                byte[] encKey = DeriveEncKey(code);
                using (AesManaged aes = new AesManaged())
                {
                    aes.KeySize = 256;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;
                    aes.Key = encKey;
                    aes.IV = iv;
                    using (ICryptoTransform dec = aes.CreateDecryptor())
                    {
                        byte[] plain = dec.TransformFinalBlock(ct, 0, ct.Length);
                        return Encoding.UTF8.GetString(plain);
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        public static bool IsSafeHexColor(string hex)
        {
            return !string.IsNullOrWhiteSpace(hex) && HexColorRx.IsMatch(hex.Trim());
        }

        public static NoteItItem SanitizeIncoming(NoteItItem item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.id)) return null;
            NoteItItem clean = new NoteItItem
            {
                id = item.id.Length > 32 ? item.id.Substring(0, 32) : item.id,
                from = string.IsNullOrWhiteSpace(item.from) ? "Amor" : (item.from.Length > 40 ? item.from.Substring(0, 40) : item.from),
                text = string.IsNullOrEmpty(item.text) ? "" : (item.text.Length > 600 ? item.text.Substring(0, 600) : item.text),
                bg = IsSafeHexColor(item.bg) ? item.bg.Trim() : "#22222A",
                ts = string.IsNullOrEmpty(item.ts) ? "" : (item.ts.Length > 24 ? item.ts.Substring(0, 24) : item.ts),
                s = new List<NoteItStroke>()
            };

            if (item.s != null)
            {
                int maxS = Math.Min(MaxStrokes, item.s.Count);
                for (int i = 0; i < maxS; i++)
                {
                    NoteItStroke st = item.s[i];
                    if (st == null || st.p == null || st.p.Count < 2) continue;
                    string col = (st.c == "ERASE") ? "ERASE" : (IsSafeHexColor(st.c) ? st.c.Trim() : "#F472B6");
                    double w = Math.Max(1.0, Math.Min(20.0, st.w > 0 ? st.w : 3.0));
                    NoteItStroke cs = new NoteItStroke { c = col, w = w };
                    int maxPts = Math.Min(MaxPointsPerStroke * 2, st.p.Count);
                    for (int k = 0; k + 1 < maxPts; k += 2)
                    {
                        int x = Math.Max(0, Math.Min((int)CanvasWidth, st.p[k]));
                        int y = Math.Max(0, Math.Min((int)CanvasHeight, st.p[k + 1]));
                        cs.p.Add(x);
                        cs.p.Add(y);
                    }
                    if (cs.p.Count >= 2) clean.s.Add(cs);
                }
            }
            return clean;
        }

        public static string GetMobileWebUrl(string repo, string code)
        {
            string normRepo = UpdateService.NormalizeRepo(repo);
            string owner = "astrlumi";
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
            // Pass pairing secret in URL fragment (#code=...) so it is never sent to HTTP servers/proxies!
            return "https://" + owner + ".github.io/" + name + "/#code=" + Uri.EscapeDataString(c);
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
            NoteItItem copy = SanitizeIncoming(src);
            if (copy == null) copy = new NoteItItem();

            // Leave headroom for AES-256 + Base64 + HMAC envelope (~1.4x expansion inside 4096-byte ntfy limit)
            string serialized = Json.Serialize(copy);
            int step = 2;
            while (Encoding.UTF8.GetByteCount(serialized) > 2500 && step <= 8)
            {
                foreach (NoteItStroke st in copy.s)
                {
                    if (st.p.Count <= 6) continue;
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
                string plainJson = Json.Serialize(compact);
                string encryptedEnvelope = EncryptEnvelope(code, plainJson);
                using (StringContent content = new StringContent(encryptedEnvelope, Encoding.UTF8, "text/plain"))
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
                        if (string.IsNullOrWhiteSpace(msg)) continue;

                        // Strictly require authenticated E2EE v2 envelope — reject plaintext or forged messages!
                        string decrypted = DecryptEnvelope(code, msg);
                        if (string.IsNullOrWhiteSpace(decrypted)) continue;

                        NoteItItem item = SanitizeIncoming(Json.Deserialize<NoteItItem>(decrypted));
                        if (item != null) results.Add(item);
                    }
                    catch { }
                }
            }
            catch { }

            return results;
        }
    }
}
