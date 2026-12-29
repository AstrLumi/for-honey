using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace MiAmorApp
{
    public class NotionDb
    {
        public string Id;
        public string Title;
    }

    public static class NotionService
    {
        private static readonly HttpClient Http = MakeClient();
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 20 * 1024 * 1024 };
        private static readonly Dictionary<string, string> TitleProps = new Dictionary<string, string>();

        private static HttpClient MakeClient()
        {
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12; } catch { }
            HttpClient c = new HttpClient();
            c.Timeout = TimeSpan.FromSeconds(25);
            return c;
        }

        public static bool IsConfigured(AppSettings s)
        {
            return !string.IsNullOrWhiteSpace(s.NotionToken) && !string.IsNullOrWhiteSpace(s.NotionDatabaseId);
        }

        private static async Task<Dictionary<string, object>> CallAsync(string token, HttpMethod m, string path, object body)
        {
            using (HttpRequestMessage req = new HttpRequestMessage(m, "https://api.notion.com/v1/" + path))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
                req.Headers.Add("Notion-Version", "2022-06-28");
                if (body != null) req.Content = new StringContent(Json.Serialize(body), Encoding.UTF8, "application/json");
                HttpResponseMessage resp = await Http.SendAsync(req);
                string text = await resp.Content.ReadAsStringAsync();
                if (!resp.IsSuccessStatusCode) throw new Exception("Notion: " + J.Err(text));
                if (string.IsNullOrWhiteSpace(text)) return null;
                return J.D(Json.DeserializeObject(text));
            }
        }

        private static string PlainText(object richTextArray)
        {
            StringBuilder sb = new StringBuilder();
            foreach (object o in J.A(richTextArray))
            {
                sb.Append(J.S(J.D(o), "plain_text"));
            }
            return sb.ToString();
        }

        public static async Task<List<NotionDb>> ListDatabasesAsync(string token)
        {
            Dictionary<string, object> filter = new Dictionary<string, object>();
            filter["value"] = "database";
            filter["property"] = "object";
            Dictionary<string, object> body = new Dictionary<string, object>();
            body["filter"] = filter;
            body["page_size"] = 50;
            Dictionary<string, object> root = await CallAsync(token, HttpMethod.Post, "search", body);
            List<NotionDb> list = new List<NotionDb>();
            if (root == null) return list;
            foreach (object o in J.A(root.ContainsKey("results") ? root["results"] : null))
            {
                Dictionary<string, object> d = J.D(o);
                NotionDb db = new NotionDb();
                db.Id = J.S(d, "id");
                db.Title = PlainText(d != null && d.ContainsKey("title") ? d["title"] : null);
                if (db.Title.Length == 0) db.Title = "(Sin título)";
                list.Add(db);
            }
            return list;
        }

        private static async Task<string> GetTitlePropAsync(string token, string dbId)
        {
            if (TitleProps.ContainsKey(dbId)) return TitleProps[dbId];
            Dictionary<string, object> root = await CallAsync(token, HttpMethod.Get, "databases/" + Uri.EscapeDataString(dbId), null);
            string name = "Name";
            Dictionary<string, object> props = J.C(root, "properties");
            if (props != null)
            {
                foreach (KeyValuePair<string, object> kv in props)
                {
                    if (J.S(J.D(kv.Value), "type") == "title") { name = kv.Key; break; }
                }
            }
            TitleProps[dbId] = name;
            return name;
        }

        public static async Task<List<NoteItem>> QueryNotesAsync(string token, string dbId)
        {
            Dictionary<string, object> sort = new Dictionary<string, object>();
            sort["timestamp"] = "last_edited_time";
            sort["direction"] = "descending";
            Dictionary<string, object> body = new Dictionary<string, object>();
            body["page_size"] = 50;
            body["sorts"] = new object[] { sort };
            Dictionary<string, object> root = await CallAsync(token, HttpMethod.Post, "databases/" + Uri.EscapeDataString(dbId) + "/query", body);
            List<NoteItem> list = new List<NoteItem>();
            if (root == null) return list;
            foreach (object o in J.A(root.ContainsKey("results") ? root["results"] : null))
            {
                Dictionary<string, object> page = J.D(o);
                NoteItem n = new NoteItem();
                n.NotionId = J.S(page, "id");
                n.Title = "(Sin título)";
                n.Content = "";
                n.ColorHex = "#6D28D9";
                DateTime edited;
                if (DateTime.TryParse(J.S(page, "last_edited_time"), out edited)) n.UpdatedAt = edited.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
                Dictionary<string, object> props = J.C(page, "properties");
                if (props != null)
                {
                    foreach (KeyValuePair<string, object> kv in props)
                    {
                        Dictionary<string, object> p = J.D(kv.Value);
                        if (J.S(p, "type") == "title")
                        {
                            string t = PlainText(p.ContainsKey("title") ? p["title"] : null);
                            if (t.Length > 0) n.Title = t;
                            break;
                        }
                    }
                }
                list.Add(n);
            }
            return list;
        }

        public static async Task<string> GetPageTextAsync(string token, string pageId)
        {
            Dictionary<string, object> root = await CallAsync(token, HttpMethod.Get, "blocks/" + Uri.EscapeDataString(pageId) + "/children?page_size=100", null);
            StringBuilder sb = new StringBuilder();
            if (root == null) return "";
            foreach (object o in J.A(root.ContainsKey("results") ? root["results"] : null))
            {
                Dictionary<string, object> b = J.D(o);
                string type = J.S(b, "type");
                Dictionary<string, object> inner = J.C(b, type);
                string line = inner != null && inner.ContainsKey("rich_text") ? PlainText(inner["rich_text"]) : "";
                sb.Append(line).Append('\n');
            }
            return sb.ToString().TrimEnd('\n');
        }

        private static List<object> MakeBlocks(string content)
        {
            List<object> blocks = new List<object>();
            string text = (content ?? "").Replace("\r", "");
            foreach (string line in text.Split('\n'))
            {
                string rest = line;
                do
                {
                    string chunk = rest.Length > 1900 ? rest.Substring(0, 1900) : rest;
                    rest = rest.Length > 1900 ? rest.Substring(1900) : "";
                    Dictionary<string, object> para = new Dictionary<string, object>();
                    if (chunk.Length == 0) para["rich_text"] = new object[0];
                    else
                    {
                        Dictionary<string, object> txt = new Dictionary<string, object>();
                        txt["content"] = chunk;
                        Dictionary<string, object> rt = new Dictionary<string, object>();
                        rt["type"] = "text";
                        rt["text"] = txt;
                        para["rich_text"] = new object[] { rt };
                    }
                    Dictionary<string, object> block = new Dictionary<string, object>();
                    block["object"] = "block";
                    block["type"] = "paragraph";
                    block["paragraph"] = para;
                    blocks.Add(block);
                } while (rest.Length > 0);
                if (blocks.Count >= 100) break;
            }
            return blocks;
        }

        private static Dictionary<string, object> TitleProperty(string propName, string title)
        {
            Dictionary<string, object> txt = new Dictionary<string, object>();
            txt["content"] = title ?? "";
            Dictionary<string, object> rt = new Dictionary<string, object>();
            rt["text"] = txt;
            Dictionary<string, object> prop = new Dictionary<string, object>();
            prop["title"] = new object[] { rt };
            Dictionary<string, object> props = new Dictionary<string, object>();
            props[propName] = prop;
            return props;
        }

        public static async Task<string> CreatePageAsync(string token, string dbId, string title, string content)
        {
            string propName = await GetTitlePropAsync(token, dbId);
            Dictionary<string, object> parent = new Dictionary<string, object>();
            parent["database_id"] = dbId;
            Dictionary<string, object> body = new Dictionary<string, object>();
            body["parent"] = parent;
            body["properties"] = TitleProperty(propName, title);
            if (!string.IsNullOrEmpty(content)) body["children"] = MakeBlocks(content);
            Dictionary<string, object> res = await CallAsync(token, HttpMethod.Post, "pages", body);
            return J.S(res, "id");
        }

        public static async Task UpdatePageAsync(string token, string dbId, string pageId, string title, string content)
        {
            string propName = await GetTitlePropAsync(token, dbId);
            Dictionary<string, object> body = new Dictionary<string, object>();
            body["properties"] = TitleProperty(propName, title);
            string safePage = Uri.EscapeDataString(pageId);
            await CallAsync(token, new HttpMethod("PATCH"), "pages/" + safePage, body);

            Dictionary<string, object> existing = await CallAsync(token, HttpMethod.Get, "blocks/" + safePage + "/children?page_size=100", null);
            if (existing != null)
            {
                foreach (object o in J.A(existing.ContainsKey("results") ? existing["results"] : null))
                {
                    string id = J.S(J.D(o), "id");
                    if (id.Length > 0) await CallAsync(token, HttpMethod.Delete, "blocks/" + Uri.EscapeDataString(id), null);
                }
            }
            if (!string.IsNullOrEmpty(content))
            {
                Dictionary<string, object> ch = new Dictionary<string, object>();
                ch["children"] = MakeBlocks(content);
                await CallAsync(token, new HttpMethod("PATCH"), "blocks/" + safePage + "/children", ch);
            }
        }

        public static async Task ArchiveAsync(string token, string pageId)
        {
            Dictionary<string, object> body = new Dictionary<string, object>();
            body["archived"] = true;
            await CallAsync(token, new HttpMethod("PATCH"), "pages/" + Uri.EscapeDataString(pageId), body);
        }
    }
}
