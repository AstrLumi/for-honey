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
        public string ErrorMessage { get; set; }
    }

    public static class UpdateService
    {
        public const string CurrentVersion = "1.3.0";
        public const string DefaultRepo = "AstrLumi/for-honey";

        private static readonly HttpClient Http = CreateClient();
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 10 * 1024 * 1024 };

        private static HttpClient CreateClient()
        {
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12; } catch { }
            HttpClientHandler handler = new HttpClientHandler { AllowAutoRedirect = true };
            HttpClient c = new HttpClient(handler);
            c.Timeout = TimeSpan.FromSeconds(30);
            c.DefaultRequestHeaders.Add("User-Agent", "ForHoney/" + CurrentVersion);
            c.DefaultRequestHeaders.Add("Cache-Control", "no-cache");
            return c;
        }

        public static string NormalizeRepo(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return DefaultRepo;
            string s = raw.Trim().TrimEnd('/');
            if (s.EndsWith(".git", StringComparison.OrdinalIgnoreCase)) s = s.Substring(0, s.Length - 4);
            int idx = s.IndexOf("github.com/", StringComparison.OrdinalIgnoreCase);
            if (idx >= 0) s = s.Substring(idx + 11);
            string[] parts = s.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2) return parts[0] + "/" + parts[1];
            return DefaultRepo;
        }

        public static async Task<UpdateInfo> CheckForUpdateAsync(string repoInput)
        {
            UpdateInfo info = new UpdateInfo { Available = false, LatestVersion = CurrentVersion };
            string repo = NormalizeRepo(repoInput);
            string cacheBust = "?t=" + DateTime.UtcNow.Ticks;

            // 1) Primera fuente (sin límite de API y sin necesidad de crear Release manual): version.json en main
            try
            {
                string rawUrl = "https://raw.githubusercontent.com/" + repo + "/main/version.json" + cacheBust;
                HttpResponseMessage resp = await Http.GetAsync(rawUrl);
                if (resp.IsSuccessStatusCode)
                {
                    string text = await resp.Content.ReadAsStringAsync();
                    Dictionary<string, object> root = J.D(Json.DeserializeObject(text));
                    if (root != null)
                    {
                        string ver = J.S(root, "version").Trim().TrimStart('v', 'V');
                        string dl = J.S(root, "download_url").Trim();
                        string notes = J.S(root, "notes");
                        if (!string.IsNullOrWhiteSpace(ver))
                        {
                            info.LatestVersion = ver;
                            info.ReleaseNotes = notes;
                            info.DownloadUrl = string.IsNullOrWhiteSpace(dl)
                                ? "https://github.com/" + repo + "/raw/main/ForHoney.exe"
                                : dl;
                            info.Available = IsNewerVersion(ver, CurrentVersion);
                            return info;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                info.ErrorMessage = ex.Message;
            }

            // 2) Respaldo: GitHub Releases (/releases/latest)
            try
            {
                string apiUrl = "https://api.github.com/repos/" + repo + "/releases/latest";
                HttpResponseMessage resp = await Http.GetAsync(apiUrl);
                if (resp.IsSuccessStatusCode)
                {
                    string text = await resp.Content.ReadAsStringAsync();
                    Dictionary<string, object> root = J.D(Json.DeserializeObject(text));
                    if (root != null)
                    {
                        string tag = J.S(root, "tag_name").Trim().TrimStart('v', 'V');
                        info.LatestVersion = string.IsNullOrWhiteSpace(tag) ? CurrentVersion : tag;
                        info.ReleaseNotes = J.S(root, "name");

                        string exeUrl = "";
                        foreach (object o in J.A(root.ContainsKey("assets") ? root["assets"] : null))
                        {
                            Dictionary<string, object> a = J.D(o);
                            string name = J.S(a, "name");
                            string dl = J.S(a, "browser_download_url");
                            if (name.Equals("ForHoney.exe", StringComparison.OrdinalIgnoreCase)) { exeUrl = dl; break; }
                            if (string.IsNullOrEmpty(exeUrl) && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) exeUrl = dl;
                        }
                        info.DownloadUrl = exeUrl;
                        if (IsNewerVersion(info.LatestVersion, CurrentVersion) && !string.IsNullOrWhiteSpace(exeUrl))
                        {
                            info.Available = true;
                            info.ErrorMessage = null;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (string.IsNullOrEmpty(info.ErrorMessage)) info.ErrorMessage = ex.Message;
            }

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
            if (info == null || string.IsNullOrWhiteSpace(info.DownloadUrl))
            {
                return "No se encontró el archivo de actualización para descargar.";
            }

            try
            {
                string dlUrl = info.DownloadUrl + (info.DownloadUrl.Contains("?") ? "&" : "?") + "t=" + DateTime.UtcNow.Ticks;
                string tempExe = Path.Combine(Path.GetTempPath(), "ForHoney_update_" + Guid.NewGuid().ToString("N") + ".exe");
                byte[] bytes = await Http.GetByteArrayAsync(dlUrl);
                // Verify valid Windows PE executable ("MZ" header)
                if (bytes == null || bytes.Length < 20000 || bytes[0] != 0x4D || bytes[1] != 0x5A)
                {
                    return "El archivo descargado no es un ejecutable válido. Intenta de nuevo en un momento.";
                }
                File.WriteAllBytes(tempExe, bytes);
                await Task.Delay(600);
                LaunchRestartHelper(currentExe, tempExe, Process.GetCurrentProcess().Id);
                return null;
            }
            catch (Exception ex)
            {
                return "No se pudo descargar la actualización: " + ex.Message;
            }
        }

        private static void LaunchRestartHelper(string targetExe, string downloadedExe, int currentPid)
        {
            string batPath = Path.Combine(Path.GetTempPath(), "ForHoney_updater_" + Guid.NewGuid().ToString("N") + ".cmd");
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("set /a tries=0");
            sb.AppendLine(":waitloop");
            sb.AppendLine("timeout /t 1 /nobreak >nul");
            sb.AppendLine("copy /y \"" + downloadedExe + "\" \"" + targetExe + "\" >nul 2>&1");
            sb.AppendLine("if errorlevel 1 (");
            sb.AppendLine("  set /a tries+=1");
            sb.AppendLine("  if %tries% LSS 15 goto waitloop");
            sb.AppendLine(")");
            sb.AppendLine("del /f /q \"" + downloadedExe + "\" >nul 2>&1");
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
