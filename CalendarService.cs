using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace MiAmorApp
{
    public static class CalendarService
    {
        private static readonly HttpClient Http = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
            }
            catch { }
            HttpClient client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(15);
            client.DefaultRequestHeaders.Add("User-Agent", "MiAmorApp/1.0");
            return client;
        }

        public static string GetProviderHelpText(string provider)
        {
            if (provider == "Google Calendar")
            {
                return "En Google Calendar (web) > Ajustes (engranaje) > tu calendario en la izquierda > 'Integrar calendario' > copia 'Dirección secreta en formato iCal' (.ics) y pégala aquí.";
            }
            if (provider == "Outlook")
            {
                return "En Outlook Web > Configuración > Calendario > Calendarios compartidos > Publicar un calendario > selecciona tu calendario y copia el enlace ICS.";
            }
            if (provider == "Apple iCloud")
            {
                return "En iCloud.com/calendar o la app Calendario > comparte el calendario como 'Calendario público' > copia el enlace (webcal://...) y pégala aquí.";
            }
            return "Pega cualquier enlace .ics o webcal:// de tu calendario favorito, o usa el botón 'Importar archivo .ics'.";
        }

        public static async Task<List<CalendarEvent>> SyncAllSourcesAsync(List<CalendarSource> sources)
        {
            List<CalendarEvent> allSynced = new List<CalendarEvent>();
            if (sources == null) return allSynced;

            foreach (CalendarSource src in sources)
            {
                if (!src.Enabled || string.IsNullOrWhiteSpace(src.IcsUrl)) continue;
                try
                {
                    string icsContent = null;
                    string url = src.IcsUrl.Trim();
                    if (url.StartsWith("webcal://", StringComparison.OrdinalIgnoreCase))
                    {
                        url = "https://" + url.Substring(9);
                    }

                    if (url.StartsWith("\\\\", StringComparison.Ordinal))
                    {
                        // Block UNC paths to prevent SMB/Net-NTLMv2 credential leaks
                        continue;
                    }

                    if (url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    {
                        icsContent = await Http.GetStringAsync(url);
                    }
                    else if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                             url.EndsWith(".ics", StringComparison.OrdinalIgnoreCase) &&
                             File.Exists(url))
                    {
                        icsContent = File.ReadAllText(url, Encoding.UTF8);
                    }

                    if (!string.IsNullOrWhiteSpace(icsContent))
                    {
                        List<CalendarEvent> parsed = ParseIcs(icsContent, src.Name, src.ColorHex);
                        allSynced.AddRange(parsed);
                        src.LastSynced = DateTime.Now.ToString("dd/MM HH:mm");
                    }
                }
                catch
                {
                    // Skip unreachable source while keeping others working
                }
            }

            if (allSynced.Count > 0)
            {
                StorageService.SaveSyncedEventsCache(allSynced);
            }
            return allSynced;
        }

        public static List<CalendarEvent> ParseIcs(string icsText, string sourceName, string colorHex)
        {
            List<CalendarEvent> events = new List<CalendarEvent>();
            if (string.IsNullOrWhiteSpace(icsText)) return events;

            // Unfold RFC 5545 folded lines
            string normalized = icsText.Replace("\r\n", "\n").Replace("\r", "\n");
            string[] rawLines = normalized.Split('\n');
            List<string> lines = new List<string>();
            foreach (string raw in rawLines)
            {
                if (raw.Length > 0 && (raw[0] == ' ' || raw[0] == '\t') && lines.Count > 0)
                {
                    lines[lines.Count - 1] += raw.Substring(1);
                }
                else
                {
                    lines.Add(raw);
                }
            }

            CalendarEvent current = null;
            foreach (string line in lines)
            {
                if (line.Equals("BEGIN:VEVENT", StringComparison.OrdinalIgnoreCase))
                {
                    current = new CalendarEvent
                    {
                        SourceName = string.IsNullOrWhiteSpace(sourceName) ? "Calendario" : sourceName,
                        ColorHex = string.IsNullOrWhiteSpace(colorHex) ? "#C084FC" : colorHex,
                        IsLocal = false
                    };
                    continue;
                }

                if (line.Equals("END:VEVENT", StringComparison.OrdinalIgnoreCase))
                {
                    if (current != null && !string.IsNullOrWhiteSpace(current.Title) && !string.IsNullOrWhiteSpace(current.StartIso))
                    {
                        events.Add(current);
                    }
                    current = null;
                    continue;
                }

                if (current == null) continue;

                int colonIdx = line.IndexOf(':');
                if (colonIdx <= 0) continue;

                string propPart = line.Substring(0, colonIdx).ToUpperInvariant();
                string valPart = line.Substring(colonIdx + 1).Trim();

                string propName = propPart;
                int semiIdx = propPart.IndexOf(';');
                if (semiIdx > 0)
                {
                    propName = propPart.Substring(0, semiIdx);
                }

                if (propName == "SUMMARY")
                {
                    current.Title = UnescapeIcs(valPart);
                }
                else if (propName == "LOCATION")
                {
                    current.Location = UnescapeIcs(valPart);
                }
                else if (propName == "DESCRIPTION")
                {
                    current.Description = UnescapeIcs(valPart);
                }
                else if (propName == "UID")
                {
                    current.Id = "ics_" + valPart;
                }
                else if (propName == "DTSTART")
                {
                    bool allDay;
                    DateTime dt;
                    if (TryParseIcsDate(valPart, propPart, out dt, out allDay))
                    {
                        current.StartIso = dt.ToString("o");
                        current.AllDay = allDay;
                    }
                }
                else if (propName == "DTEND")
                {
                    bool allDay;
                    DateTime dt;
                    if (TryParseIcsDate(valPart, propPart, out dt, out allDay))
                    {
                        current.EndIso = dt.ToString("o");
                    }
                }
            }

            return events;
        }

        private static string UnescapeIcs(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return text
                .Replace("\\n", "\n")
                .Replace("\\N", "\n")
                .Replace("\\,", ",")
                .Replace("\\;", ";")
                .Replace("\\\\", "\\");
        }

        private static bool TryParseIcsDate(string value, string propHeader, out DateTime result, out bool isAllDay)
        {
            isAllDay = false;
            result = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(value)) return false;

            string v = value.Trim();
            if (v.Length == 8 || propHeader.IndexOf("VALUE=DATE", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                DateTime dateOnly;
                if (DateTime.TryParseExact(v.Substring(0, Math.Min(8, v.Length)), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dateOnly))
                {
                    result = dateOnly;
                    isAllDay = true;
                    return true;
                }
            }

            if (v.EndsWith("Z", StringComparison.OrdinalIgnoreCase))
            {
                DateTime utcDt;
                if (DateTime.TryParseExact(v, "yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out utcDt))
                {
                    result = utcDt.ToLocalTime();
                    return true;
                }
            }

            DateTime localDt;
            if (DateTime.TryParseExact(v, "yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out localDt))
            {
                result = localDt;
                return true;
            }

            if (DateTime.TryParse(v, out localDt))
            {
                result = localDt;
                return true;
            }

            return false;
        }
    }
}
