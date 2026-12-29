using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace MiAmorApp
{
    public static class LolService
    {
        private static readonly HttpClient Http = CreateHttpClient();
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        private static HttpClient CreateHttpClient()
        {
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
            }
            catch { }
            HttpClient c = new HttpClient();
            c.Timeout = TimeSpan.FromSeconds(15);
            c.DefaultRequestHeaders.Add("User-Agent", "MiAmorApp/1.0");
            return c;
        }

        public static LolPatchData GetDefaultPatchData()
        {
            LolPatchData data = new LolPatchData
            {
                PatchVersion = "26.24",
                DDragonVersion = "16.24.1",
                ReleaseDate = "9 Dic 2026",
                Title = "Notas de la versión 26.24 (Cierre de temporada 2026)",
                OfficialNotesUrl = "https://www.leagueoflegends.com/es-mx/news/tags/patch-notes/",
                LastChecked = DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
                PatchHighlights = new List<string>
                {
                    "BUFF Akshan: Mejoras en su sinergia de impactos al golpear (E - Balanceo Heroico) y su R ahora aplica efectos al impacto al 30%.",
                    "NERF Briar: Ajustes a la baja en su daño (Q - Salto Mortal) para equilibrar su dominio en la jungla.",
                    "BUFF Vayne: Mejoras dirigidas para devolverla a un estado más competitivo en la Grieta del Invocador.",
                    "Mapa Winter Rift: Regresa la Grieta Invernal navideña junto a skins festivas (Santa Yorick, Volibear Día Nevado, Nami Maravilla Invernal y Riven Victoriosa).",
                    "Ajustes de sistema: Actualizaciones en las insignias clasificatorias en pantalla de carga y preparación para el Parche 27.1 (6 de enero de 2027)."
                },
                Champions = BuildCurrentMetaChampions()
            };
            return data;
        }

        private static List<LolChampionTier> BuildCurrentMetaChampions()
        {
            List<LolChampionTier> list = new List<LolChampionTier>();

            // TOP (Top 5)
            list.Add(new LolChampionTier { Rank = 1, Role = "Top", Name = "Camille", DDragonId = "Camille", Tier = "S+", WinRate = "52.4%", PickRate = "7.8%", Tip = "Escalado brutal, gran movilidad y presión en línea lateral." });
            list.Add(new LolChampionTier { Rank = 2, Role = "Top", Name = "Jax", DDragonId = "Jax", Tier = "S+", WinRate = "51.9%", PickRate = "8.5%", Tip = "Rey de los duelos 1v1 y excelente contra composiciones de ataques básicos." });
            list.Add(new LolChampionTier { Rank = 3, Role = "Top", Name = "Garen", DDragonId = "Garen", Tier = "S", WinRate = "52.1%", PickRate = "7.2%", Tip = "Consistencia altísima, gran velocidad y aguante en intercambios cortos." });
            list.Add(new LolChampionTier { Rank = 4, Role = "Top", Name = "Aatrox", DDragonId = "Aatrox", Tier = "S", WinRate = "51.2%", PickRate = "10.4%", Tip = "Pick seguro a ciegas con curación masiva en peleas de equipo." });
            list.Add(new LolChampionTier { Rank = 5, Role = "Top", Name = "Malphite", DDragonId = "Malphite", Tier = "S", WinRate = "51.8%", PickRate = "6.1%", Tip = "Iniciación imparable con R y counter definitivo contra equipos AD." });

            // JUNGLA (Top 5)
            list.Add(new LolChampionTier { Rank = 1, Role = "Jungla", Name = "Elise", DDragonId = "Elise", Tier = "S+", WinRate = "52.6%", PickRate = "6.4%", Tip = "Presión temprana letal y diveos bajo torre en los primeros minutos." });
            list.Add(new LolChampionTier { Rank = 2, Role = "Jungla", Name = "Nocturne", DDragonId = "Nocturne", Tier = "S+", WinRate = "52.3%", PickRate = "8.9%", Tip = "Limpieza rápida y presión semi-global constante con Paranoia (R)." });
            list.Add(new LolChampionTier { Rank = 3, Role = "Jungla", Name = "Lillia", DDragonId = "Lillia", Tier = "S", WinRate = "51.8%", PickRate = "6.7%", Tip = "Control de tempo excelente y definitivas que deciden peleas de equipo." });
            list.Add(new LolChampionTier { Rank = 4, Role = "Jungla", Name = "Wukong", DDragonId = "MonkeyKing", Tier = "S", WinRate = "51.6%", PickRate = "7.1%", Tip = "Doble derribo aéreo en teamfights y muy fuerte en escaramuzas." });
            list.Add(new LolChampionTier { Rank = 5, Role = "Jungla", Name = "Rek'Sai", DDragonId = "RekSai", Tier = "S", WinRate = "51.5%", PickRate = "4.8%", Tip = "Gran control de objetivos tempranos y rutas de gankeo impredecibles." });

            // MID (Top 5)
            list.Add(new LolChampionTier { Rank = 1, Role = "Mid", Name = "Ahri", DDragonId = "Ahri", Tier = "S+", WinRate = "52.2%", PickRate = "11.3%", Tip = "El blind-pick más seguro del parche: movilidad, waveclear y picks con Encanto." });
            list.Add(new LolChampionTier { Rank = 2, Role = "Mid", Name = "Viktor", DDragonId = "Viktor", Tier = "S+", WinRate = "52.0%", PickRate = "9.4%", Tip = "Mago de control con escalado imparable y daño explosivo en área." });
            list.Add(new LolChampionTier { Rank = 3, Role = "Mid", Name = "Vex", DDragonId = "Vex", Tier = "S", WinRate = "52.5%", PickRate = "5.6%", Tip = "Counter directo contra asesinos y campeones con muchos desplazamientos." });
            list.Add(new LolChampionTier { Rank = 4, Role = "Mid", Name = "LeBlanc", DDragonId = "Leblanc", Tier = "S", WinRate = "51.1%", PickRate = "7.9%", Tip = "Dominio de escaramuzas en juego medio y altísima capacidad de asesinato." });
            list.Add(new LolChampionTier { Rank = 5, Role = "Mid", Name = "Yone", DDragonId = "Yone", Tier = "S", WinRate = "50.8%", PickRate = "10.8%", Tip = "Escalado temible y gran iniciación para remontar peleas de equipo." });

            // ADC (Top 5)
            list.Add(new LolChampionTier { Rank = 1, Role = "ADC", Name = "Jinx", DDragonId = "Jinx", Tier = "S+", WinRate = "52.8%", PickRate = "15.2%", Tip = "Hipercarry estrella en SoloQ: una sola baja activa su pasiva y limpia la pelea." });
            list.Add(new LolChampionTier { Rank = 2, Role = "ADC", Name = "Kai'Sa", DDragonId = "Kaisa", Tier = "S+", WinRate = "51.5%", PickRate = "18.4%", Tip = "Gran flexibilidad de builds, auto-peel con E y reposicionamiento con R." });
            list.Add(new LolChampionTier { Rank = 3, Role = "ADC", Name = "Miss Fortune", DDragonId = "MissFortune", Tier = "S", WinRate = "52.1%", PickRate = "12.0%", Tip = "Fase de líneas dominante y definitiva capaz de borrar equipos enteros." });
            list.Add(new LolChampionTier { Rank = 4, Role = "ADC", Name = "Jhin", DDragonId = "Jhin", Tier = "S", WinRate = "51.4%", PickRate = "14.1%", Tip = "Utilidad a larga distancia con W/R y excelente control de ritmo en línea." });
            list.Add(new LolChampionTier { Rank = 5, Role = "ADC", Name = "Tristana", DDragonId = "Tristana", Tier = "S", WinRate = "51.3%", PickRate = "7.4%", Tip = "Presión rápida de placas/torres, burst alto y gran escape con salto." });

            // SUPPORT (Top 5)
            list.Add(new LolChampionTier { Rank = 1, Role = "Support", Name = "Rakan", DDragonId = "Rakan", Tier = "S+", WinRate = "52.3%", PickRate = "8.6%", Tip = "Iniciación rapidísima, gran movilidad y disrupción total en peleas." });
            list.Add(new LolChampionTier { Rank = 2, Role = "Support", Name = "Thresh", DDragonId = "Thresh", Tier = "S+", WinRate = "51.7%", PickRate = "11.2%", Tip = "Playmaker eterno: la linterna salva jugadas y crea picks decisivos." });
            list.Add(new LolChampionTier { Rank = 3, Role = "Support", Name = "Lulu", DDragonId = "Lulu", Tier = "S", WinRate = "52.0%", PickRate = "9.8%", Tip = "La mejor protectora para potenciar hipercarries como Jinx o Kai'Sa." });
            list.Add(new LolChampionTier { Rank = 4, Role = "Support", Name = "Milio", DDragonId = "Milio", Tier = "S", WinRate = "52.2%", PickRate = "7.5%", Tip = "Rango extra, curaciones y limpieza de CC en área con su definitiva." });
            list.Add(new LolChampionTier { Rank = 5, Role = "Support", Name = "Nautilus", DDragonId = "Nautilus", Tier = "S", WinRate = "51.4%", PickRate = "10.1%", Tip = "Control de masas asegurado con R y presión constante desde nivel 2." });

            return list;
        }

        public static async Task<LolPatchData> RefreshLiveDataAsync(LolPatchData current)
        {
            LolPatchData data = current != null ? current : GetDefaultPatchData();
            if (data.Champions == null || data.Champions.Count == 0)
            {
                data.Champions = BuildCurrentMetaChampions();
            }

            try
            {
                // 1. Live latest version from Riot Data Dragon
                string versionsJson = await Http.GetStringAsync("https://ddragon.leagueoflegends.com/api/versions.json");
                string[] versions = Json.Deserialize<string[]>(versionsJson);
                if (versions != null && versions.Length > 0 && !string.IsNullOrWhiteSpace(versions[0]))
                {
                    data.DDragonVersion = versions[0];
                    string[] parts = versions[0].Split('.');
                    if (parts.Length >= 2)
                    {
                        int major;
                        if (int.TryParse(parts[0], out major))
                        {
                            // Riot switched public patch numbering from 15.x -> 25.x, 16.x -> 26.x, 17.x -> 27.x
                            int displayMajor = major < 25 ? major + 10 : major;
                            string livePatch = displayMajor + "." + parts[1];
                            if (livePatch != data.PatchVersion)
                            {
                                data.PatchVersion = livePatch;
                                data.Title = "Notas de la versión " + livePatch + " (Actualizado desde Riot)";
                            }
                        }
                    }
                }
            }
            catch
            {
                // Keep cached/default version offline
            }

            try
            {
                // 2. Discover newest official Spanish patch note article link from Riot
                string html = await Http.GetStringAsync("https://www.leagueoflegends.com/es-mx/news/tags/patch-notes/");
                Match m = Regex.Match(html, @"href=""(/es-mx/news/game-updates/patch-[a-zA-Z0-9_-]*notes[a-zA-Z0-9_-]*/?)""", RegexOptions.IgnoreCase);
                if (m.Success)
                {
                    data.OfficialNotesUrl = "https://www.leagueoflegends.com" + m.Groups[1].Value;
                }
            }
            catch
            {
                // Keep official patch notes index URL
            }

            data.LastChecked = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            StorageService.SaveLolCache(data);
            return data;
        }

        private static readonly Regex SafeIdRx = new Regex(@"^[A-Za-z0-9_]{1,40}$", RegexOptions.Compiled);
        private static readonly Regex SafeVerRx = new Regex(@"^[0-9.]{1,20}$", RegexOptions.Compiled);

        public static bool IsSafeOfficialNotesUrl(string url)
        {
            Uri u;
            return Uri.TryCreate(url, UriKind.Absolute, out u) &&
                   u.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
                   u.Host.Equals("www.leagueoflegends.com", StringComparison.OrdinalIgnoreCase);
        }

        public static async Task<string> GetChampionArtPathAsync(string ddragonId)
        {
            if (string.IsNullOrWhiteSpace(ddragonId) || !SafeIdRx.IsMatch(ddragonId)) return null;
            string cachePath = Path.Combine(StorageService.CacheDirectory, "loading_" + ddragonId + ".jpg");
            if (File.Exists(cachePath) && new FileInfo(cachePath).Length > 2000) return cachePath;
            try
            {
                byte[] bytes = await Http.GetByteArrayAsync("https://ddragon.leagueoflegends.com/cdn/img/champion/loading/" + Uri.EscapeDataString(ddragonId) + "_0.jpg");
                if (bytes != null && bytes.Length > 2000)
                {
                    File.WriteAllBytes(cachePath, bytes);
                    return cachePath;
                }
            }
            catch { }
            return null;
        }

        public static async Task<string> GetChampionIconPathAsync(string ddragonVersion, string ddragonId)
        {
            if (string.IsNullOrWhiteSpace(ddragonId) || !SafeIdRx.IsMatch(ddragonId)) return null;
            string safeVer = (!string.IsNullOrWhiteSpace(ddragonVersion) && SafeVerRx.IsMatch(ddragonVersion)) ? ddragonVersion : "16.24.1";
            string cachePath = Path.Combine(StorageService.CacheDirectory, ddragonId + ".png");

            if (File.Exists(cachePath) && new FileInfo(cachePath).Length > 500)
            {
                return cachePath;
            }

            try
            {
                string url = "https://ddragon.leagueoflegends.com/cdn/" + safeVer + "/img/champion/" + Uri.EscapeDataString(ddragonId) + ".png";
                byte[] bytes = await Http.GetByteArrayAsync(url);
                if (bytes != null && bytes.Length > 500)
                {
                    File.WriteAllBytes(cachePath, bytes);
                    return cachePath;
                }
            }
            catch
            {
                // Fallback to offline avatar badge in UI
            }
            return null;
        }
    }
}
