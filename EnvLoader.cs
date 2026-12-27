using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

namespace MiAmorApp
{
    public static class EnvLoader
    {
        public const string DefaultRedirectUri = "http://127.0.0.1:42813/oauth/callback";
        public const string DefaultScopes = "openid email https://www.googleapis.com/auth/calendar";

        public static string GetEnvFilePath()
        {
            string exeDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            return Path.Combine(exeDir ?? ".", ".env");
        }

        public static Dictionary<string, string> Load()
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string path = GetEnvFilePath();
            if (!File.Exists(path)) return map;

            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();
                    if ((val.StartsWith("\"") && val.EndsWith("\"")) || (val.StartsWith("'") && val.EndsWith("'")))
                    {
                        if (val.Length >= 2) val = val.Substring(1, val.Length - 2);
                    }
                    map[key] = val;
                }
            }
            catch { }

            return map;
        }

        public static bool IsPlaceholder(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return true;
            string u = value.Trim().ToUpperInvariant();
            return u.StartsWith("PEGA_AQUI") || u.StartsWith("TU_") || u.Contains("YOUR_");
        }

        public static void ApplyToSettings(AppSettings settings)
        {
            if (settings == null) return;
            Dictionary<string, string> env = Load();

            string cid;
            if (env.TryGetValue("GOOGLE_CLIENT_ID", out cid) && !IsPlaceholder(cid))
            {
                settings.GoogleClientId = cid;
            }

            string csec;
            if (env.TryGetValue("GOOGLE_CLIENT_SECRET", out csec) && !IsPlaceholder(csec))
            {
                settings.GoogleClientSecret = csec;
            }

            string redir;
            if (env.TryGetValue("GOOGLE_REDIRECT_URI", out redir) && !string.IsNullOrWhiteSpace(redir))
            {
                settings.GoogleRedirectUri = redir.Trim();
            }
            else if (string.IsNullOrWhiteSpace(settings.GoogleRedirectUri))
            {
                settings.GoogleRedirectUri = DefaultRedirectUri;
            }

            string scopes;
            if (env.TryGetValue("GOOGLE_SCOPES", out scopes) && !string.IsNullOrWhiteSpace(scopes))
            {
                settings.GoogleScopes = scopes.Trim();
            }
            else if (string.IsNullOrWhiteSpace(settings.GoogleScopes))
            {
                settings.GoogleScopes = DefaultScopes;
            }
            string repo;
            if (env.TryGetValue("GITHUB_UPDATE_REPO", out repo) && !IsPlaceholder(repo))
            {
                settings.UpdateRepo = repo.Trim();
            }
        }
    }
}
