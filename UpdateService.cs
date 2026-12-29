using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace MiAmorApp
{
    public class UpdateInfo
    {
        public bool Available { get; set; }
        public string LatestVersion { get; set; }
        public string DownloadUrl { get; set; }
        public string ExpectedSha256 { get; set; }
        public string ReleaseNotes { get; set; }
        public string ErrorMessage { get; set; }
    }

    public static class UpdateService
    {
        public const string CurrentVersion = "1.7.3";
        public const string DefaultRepo = "AstrLumi/for-honey";

        private static readonly Regex Sha256Rx = new Regex(@"^[0-9A-Fa-f]{64}$", RegexOptions.Compiled);
        private static readonly HashSet<string> AllowedHosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "github.com",
            "raw.githubusercontent.com",
            "objects.githubusercontent.com",
            "release-assets.githubusercontent.com"
        };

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

        public static bool IsAllowedDownloadUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            Uri uri;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out uri)) return false;
            if (!uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) return false;
            return AllowedHosts.Contains(uri.Host);
        }

        public static string NormalizeRepo(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return DefaultRepo;
            string s = raw.Trim().TrimEnd('/');
            if (s.EndsWith(".git", StringComparison.OrdinalIgnoreCase)) s = s.Substring(0, s.Length - 4);
            int idx = s.IndexOf("github.com/", StringComparison.OrdinalIgnoreCase);
            if (idx >= 0) s = s.Substring(idx + 11);
            string[] parts = s.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                string owner = Regex.Replace(parts[0], @"[^A-Za-z0-9._-]", "");
                string name = Regex.Replace(parts[1], @"[^A-Za-z0-9._-]", "");
                if (owner.Length > 0 && name.Length > 0) return owner + "/" + name;
            }
            return DefaultRepo;
        }

        public static string ComputeSha256Hex(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(data);
                StringBuilder sb = new StringBuilder(64);
                for (int i = 0; i < h.Length; i++) sb.Append(h[i].ToString("x2"));
                return sb.ToString();
            }
        }

        public static async Task<UpdateInfo> CheckForUpdateAsync(string repoInput)
        {
            UpdateInfo info = new UpdateInfo { Available = false, LatestVersion = CurrentVersion };
            string repo = NormalizeRepo(repoInput);
            string cacheBust = "?t=" + DateTime.UtcNow.Ticks;

            // Consulta version.json en main (requiere HTTPS en github y hash SHA-256 válido)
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
                        string sha = J.S(root, "sha256").Trim();
                        string notes = J.S(root, "notes");
                        if (!string.IsNullOrWhiteSpace(ver))
                        {
                            info.LatestVersion = ver;
                            info.ReleaseNotes = notes;
                            info.ExpectedSha256 = Sha256Rx.IsMatch(sha) ? sha.ToLowerInvariant() : "";
                            string candidateDl = string.IsNullOrWhiteSpace(dl)
                                ? "https://github.com/" + repo + "/raw/main/ForHoney_v" + ver + ".exe"
                                : dl;

                            if (IsAllowedDownloadUrl(candidateDl))
                            {
                                info.DownloadUrl = candidateDl;
                                info.Available = IsNewerVersion(ver, CurrentVersion) && !string.IsNullOrEmpty(info.ExpectedSha256);
                            }
                            else
                            {
                                info.ErrorMessage = "La URL de actualización fue bloqueada por seguridad (solo se permiten descargas HTTPS desde GitHub).";
                            }
                            return info;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                info.ErrorMessage = ex.Message;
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
                return "No se encontró una actualización válida para descargar.";
            }
            if (!IsAllowedDownloadUrl(info.DownloadUrl))
            {
                return "Descarga bloqueada: la URL no pertenece a un dominio HTTPS permitido de GitHub.";
            }
            if (string.IsNullOrWhiteSpace(info.ExpectedSha256) || !Sha256Rx.IsMatch(info.ExpectedSha256))
            {
                return "Actualización bloqueada por seguridad: falta la firma de integridad SHA-256 en version.json.";
            }

            try
            {
                string dlUrl = info.DownloadUrl + (info.DownloadUrl.Contains("?") ? "&" : "?") + "t=" + DateTime.UtcNow.Ticks;
                HttpResponseMessage resp = await Http.GetAsync(dlUrl);
                if (!resp.IsSuccessStatusCode)
                {
                    return "No se pudo descargar la actualización (HTTP " + (int)resp.StatusCode + ").";
                }

                // Verify final redirected URL is still HTTPS on an allowed GitHub host
                if (resp.RequestMessage != null && resp.RequestMessage.RequestUri != null &&
                    !IsAllowedDownloadUrl(resp.RequestMessage.RequestUri.AbsoluteUri))
                {
                    return "Descarga bloqueada: redirección a un dominio no autorizado.";
                }

                byte[] bytes = await resp.Content.ReadAsByteArrayAsync();
                if (bytes == null || bytes.Length < 20000 || bytes[0] != 0x4D || bytes[1] != 0x5A)
                {
                    return "El archivo descargado no es un ejecutable válido de Windows.";
                }

                string actualSha = ComputeSha256Hex(bytes);
                if (!actualSha.Equals(info.ExpectedSha256, StringComparison.OrdinalIgnoreCase))
                {
                    return "Actualización cancelada: el hash SHA-256 no coincide (archivo alterado o incompleto).";
                }

                string tempExe = Path.Combine(Path.GetTempPath(), "ForHoney_update_" + Guid.NewGuid().ToString("N") + ".exe");
                File.WriteAllBytes(tempExe, bytes);
                await Task.Delay(500);
                LaunchSafePowerShellUpdater(currentExe, tempExe, Process.GetCurrentProcess().Id);
                return null;
            }
            catch (Exception ex)
            {
                return "No se pudo descargar la actualización: " + ex.Message;
            }
        }

        // Safe UTF-8 PowerShell updater passing paths strictly via EnvironmentVariables (zero shell interpolation / command injection, full Unicode/tildes support!)
        private static void LaunchSafePowerShellUpdater(string targetExe, string downloadedExe, int currentPid)
        {
            string psPath = Path.Combine(Path.GetTempPath(), "ForHoney_updater_" + Guid.NewGuid().ToString("N") + ".ps1");
            string script =
                "$ErrorActionPreference = 'SilentlyContinue'\r\n" +
                "$src = $env:FH_UPD_SRC\r\n" +
                "$dst = $env:FH_UPD_DST\r\n" +
                "$pidOld = 0; [int]::TryParse($env:FH_UPD_PID, [ref]$pidOld) | Out-Null\r\n" +
                "for ($i = 0; $i -lt 20; $i++) {\r\n" +
                "  if ($pidOld -gt 0 -and -not (Get-Process -Id $pidOld -ErrorAction SilentlyContinue)) { break }\r\n" +
                "  Start-Sleep -Milliseconds 500\r\n" +
                "}\r\n" +
                "for ($t = 0; $t -lt 15; $t++) {\r\n" +
                "  try { [System.IO.File]::Copy($src, $dst, $true); break } catch { Start-Sleep -Milliseconds 600 }\r\n" +
                "}\r\n" +
                "if (Test-Path -LiteralPath $src) { Remove-Item -LiteralPath $src -Force }\r\n" +
                "if (Test-Path -LiteralPath $dst) { Start-Process -FilePath $dst }\r\n" +
                "Remove-Item -LiteralPath $MyInvocation.MyCommand.Path -Force\r\n";

            File.WriteAllText(psPath, script, new UTF8Encoding(true));

            ProcessStartInfo psi = new ProcessStartInfo("powershell.exe");
            psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + psPath + "\"";
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            psi.EnvironmentVariables["FH_UPD_SRC"] = downloadedExe;
            psi.EnvironmentVariables["FH_UPD_DST"] = targetExe;
            psi.EnvironmentVariables["FH_UPD_PID"] = currentPid.ToString();
            Process.Start(psi);
        }
    }
}
