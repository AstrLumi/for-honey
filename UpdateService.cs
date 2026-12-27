using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace MiAmorApp
{
    public class UpdateInfo
    {
        public bool Available { get; set; }
        public string LatestVersion { get; set; }
        public string DownloadUrl { get; set; }
        public string ReleaseNotes { get; set; }
        public bool IsSimulated { get; set; }
    }

    public static class UpdateService
    {
        public const string CurrentVersion = "1.1.0";

        private static readonly HttpClient Http = CreateClient();
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 10 * 1024 * 1024 };

        private static HttpClient CreateClient()
        {
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12; } catch { }
            HttpClient c = new HttpClient();
            c.Timeout = TimeSpan.FromSeconds(25);
            c.DefaultRequestHeaders.Add("User-Agent", "ForHoney/" + CurrentVersion);
            return c;
        }

        public static string NormalizeRepo(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string s = raw.Trim().TrimEnd('/');
            if (s.EndsWith(".git", StringComparison.OrdinalIgnoreCase)) s = s.Substring(0, s.Length - 4);
            int idx = s.IndexOf("github.com/", StringComparison.OrdinalIgnoreCase);
            if (idx >= 0) s = s.Substring(idx + 11);
            string[] parts = s.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2) return parts[0] + "/" + parts[1];
            return "";
        }

        public static async Task<UpdateInfo> CheckForUpdateAsync(string repoInput)
        {
            UpdateInfo info = new UpdateInfo { Available = false, LatestVersion = CurrentVersion };
            string repo = NormalizeRepo(repoInput);
            if (string.IsNullOrWhiteSpace(repo)) return info;

            try
            {
                string url = "https://api.github.com/repos/" + repo + "/releases/latest";
                HttpResponseMessage resp = await Http.GetAsync(url);
                if (!resp.IsSuccessStatusCode) return info;

                string text = await resp.Content.ReadAsStringAsync();
                Dictionary<string, object> root = J.D(Json.DeserializeObject(text));
                if (root == null) return info;

                string tag = J.S(root, "tag_name").Trim();
                string cleanTag = tag.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? tag.Substring(1) : tag;
                info.LatestVersion = string.IsNullOrWhiteSpace(cleanTag) ? CurrentVersion : cleanTag;
                info.ReleaseNotes = J.S(root, "name");

                string exeUrl = "";
                foreach (object o in J.A(root.ContainsKey("assets") ? root["assets"] : null))
                {
                    Dictionary<string, object> a = J.D(o);
                    string name = J.S(a, "name");
                    string dl = J.S(a, "browser_download_url");
                    if (name.Equals("ForHoney.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        exeUrl = dl;
                        break;
                    }
                    if (string.IsNullOrEmpty(exeUrl) && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        exeUrl = dl;
                    }
                }
                info.DownloadUrl = exeUrl;

                if (IsNewerVersion(info.LatestVersion, CurrentVersion) && !string.IsNullOrWhiteSpace(exeUrl))
                {
                    info.Available = true;
                }
            }
            catch { }

            return info;
        }

        public static bool IsNewerVersion(string remote, string current)
        {
            try
            {
                Version r, c;
                if (Version.TryParse(NormalizeVer(remote), out r) && Version.TryParse(NormalizeVer(current), out c))
                {
                    return r > c;
                }
            }
            catch { }
            return !string.IsNullOrWhiteSpace(remote) && !remote.Equals(current, StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizeVer(string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return "0.0.0";
            string s = v.Trim().TrimStart('v', 'V');
            int dash = s.IndexOf('-');
            if (dash > 0) s = s.Substring(0, dash);
            string[] p = s.Split('.');
            if (p.Length == 1) return p[0] + ".0.0";
            if (p.Length == 2) return p[0] + "." + p[1] + ".0";
            return p[0] + "." + p[1] + "." + p[2];
        }

        public static async Task<string> DownloadAndPrepareRestartAsync(UpdateInfo info)
        {
            string currentExe = Assembly.GetExecutingAssembly().Location;

            // Modo prueba / reinicio limpio si fue simulado o sin URL directa
            if (info == null || info.IsSimulated || string.IsNullOrWhiteSpace(info.DownloadUrl))
            {
                await Task.Delay(2200);
                LaunchRestartHelper(currentExe, null);
                return null;
            }

            try
            {
                string tempExe = Path.Combine(Path.GetTempPath(), "ForHoney_update_" + Guid.NewGuid().ToString("N") + ".exe");
                byte[] bytes = await Http.GetByteArrayAsync(info.DownloadUrl);
                if (bytes == null || bytes.Length < 10000)
                {
                    return "El archivo descargado no parece válido.";
                }
                File.WriteAllBytes(tempExe, bytes);
                await Task.Delay(800);
                LaunchRestartHelper(currentExe, tempExe);
                return null;
            }
            catch (Exception ex)
            {
                return "No se pudo descargar la actualización: " + ex.Message;
            }
        }

        private static void LaunchRestartHelper(string targetExe, string downloadedExe)
        {
            string batPath = Path.Combine(Path.GetTempPath(), "ForHoney_updater_" + Guid.NewGuid().ToString("N") + ".cmd");
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("timeout /t 2 /nobreak >nul");
            if (!string.IsNullOrWhiteSpace(downloadedExe))
            {
                sb.AppendLine("copy /y \"" + downloadedExe + "\" \"" + targetExe + "\" >nul");
                sb.AppendLine("del /f /q \"" + downloadedExe + "\" >nul 2>&1");
            }
            sb.AppendLine("start \"\" \"" + targetExe + "\"");
            sb.AppendLine("del /f /q \"%~f0\" >nul 2>&1");
            File.WriteAllText(batPath, sb.ToString(), Encoding.ASCII);

            ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + batPath + "\"");
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            Process.Start(psi);
        }
    }
}
