using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace MiAmorApp
{
    public static class StorageService
    {
        private static readonly string AppFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MiAmorApp");

        private static readonly string ImageCacheFolder = Path.Combine(AppFolder, "img_cache");
        private const string RunRegistryKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppRegistryName = "ForHoney";
        private const string DpapiPrefix = "dpapi:";
        private static readonly byte[] DpapiEntropy = Encoding.UTF8.GetBytes("ForHoney-DPAPI-v1");
        private static readonly object IoLock = new object();

        private static readonly JavaScriptSerializer Serializer = new JavaScriptSerializer
        {
            MaxJsonLength = 10 * 1024 * 1024
        };

        public static string DataDirectory
        {
            get
            {
                EnsureFolders();
                return AppFolder;
            }
        }

        public static string CacheDirectory
        {
            get
            {
                EnsureFolders();
                return ImageCacheFolder;
            }
        }

        private static void EnsureFolders()
        {
            if (!Directory.Exists(AppFolder)) Directory.CreateDirectory(AppFolder);
            if (!Directory.Exists(ImageCacheFolder)) Directory.CreateDirectory(ImageCacheFolder);
        }

        public static string ProtectSecret(string plain)
        {
            if (string.IsNullOrEmpty(plain)) return "";
            if (plain.StartsWith(DpapiPrefix, StringComparison.Ordinal)) return plain;
            try
            {
                byte[] raw = Encoding.UTF8.GetBytes(plain);
                byte[] enc = ProtectedData.Protect(raw, DpapiEntropy, DataProtectionScope.CurrentUser);
                return DpapiPrefix + Convert.ToBase64String(enc);
            }
            catch
            {
                return plain;
            }
        }

        public static string UnprotectSecret(string stored)
        {
            if (string.IsNullOrEmpty(stored)) return "";
            if (!stored.StartsWith(DpapiPrefix, StringComparison.Ordinal)) return stored;
            try
            {
                byte[] enc = Convert.FromBase64String(stored.Substring(DpapiPrefix.Length));
                byte[] raw = ProtectedData.Unprotect(enc, DpapiEntropy, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(raw);
            }
            catch
            {
                return "";
            }
        }

        private static T LoadJson<T>(string fileName, T fallback)
        {
            lock (IoLock)
            {
                try
                {
                    EnsureFolders();
                    string path = Path.Combine(AppFolder, fileName);
                    if (!File.Exists(path)) return fallback;
                    string json = File.ReadAllText(path, Encoding.UTF8);
                    if (string.IsNullOrWhiteSpace(json)) return fallback;
                    T result = Serializer.Deserialize<T>(json);
                    return result != null ? result : fallback;
                }
                catch
                {
                    return fallback;
                }
            }
        }

        private static void SaveJson<T>(string fileName, T data)
        {
            lock (IoLock)
            {
                try
                {
                    EnsureFolders();
                    string path = Path.Combine(AppFolder, fileName);
                    string tmp = path + ".tmp";
                    string json = Serializer.Serialize(data);
                    File.WriteAllText(tmp, json, Encoding.UTF8);
                    if (File.Exists(path)) File.Delete(path);
                    File.Move(tmp, path);
                }
                catch { }
            }
        }

        private static bool NeedsMigrationToDpapi(string val)
        {
            return !string.IsNullOrEmpty(val) && !val.StartsWith(DpapiPrefix, StringComparison.Ordinal);
        }

        public static AppSettings LoadSettings()
        {
            AppSettings settings = LoadJson<AppSettings>("settings.json", new AppSettings());
            if (settings.CalendarSources == null) settings.CalendarSources = new List<CalendarSource>();

            bool migrateSecrets =
                NeedsMigrationToDpapi(settings.GoogleRefreshToken) ||
                NeedsMigrationToDpapi(settings.GoogleClientSecret) ||
                NeedsMigrationToDpapi(settings.NotionToken) ||
                NeedsMigrationToDpapi(settings.AiApiKey) ||
                NeedsMigrationToDpapi(settings.NoteItCode);

            // Decrypt DPAPI secrets into memory
            settings.GoogleRefreshToken = UnprotectSecret(settings.GoogleRefreshToken);
            settings.GoogleClientSecret = UnprotectSecret(settings.GoogleClientSecret);
            settings.NotionToken = UnprotectSecret(settings.NotionToken);
            settings.AiApiKey = UnprotectSecret(settings.AiApiKey);
            settings.NoteItCode = UnprotectSecret(settings.NoteItCode);
            foreach (CalendarSource src in settings.CalendarSources)
            {
                if (src != null)
                {
                    if (NeedsMigrationToDpapi(src.IcsUrl)) migrateSecrets = true;
                    src.IcsUrl = UnprotectSecret(src.IcsUrl);
                }
            }

            if (settings.TransparencyOpacity < 0.10 || settings.TransparencyOpacity > 0.98) settings.TransparencyOpacity = 0.55;
            if (settings.FontScale < 0.7 || settings.FontScale > 1.6) settings.FontScale = 1.0;
            if (string.IsNullOrWhiteSpace(settings.AiProvider)) settings.AiProvider = "local";
            if (string.IsNullOrWhiteSpace(settings.AiModel) || settings.AiModel == "gemini-flash-latest") settings.AiModel = "gemini-2.5-flash";
            if (string.IsNullOrWhiteSpace(settings.OllamaEndpoint)) settings.OllamaEndpoint = "http://localhost:11434/api/chat";
            if (string.IsNullOrWhiteSpace(settings.ThemeMode) ||
                (settings.ThemeMode != "dark" && settings.ThemeMode != "light" && settings.ThemeMode != "purple"))
            {
                settings.ThemeMode = "dark";
            }
            if (string.IsNullOrWhiteSpace(settings.UpdateRepo)) settings.UpdateRepo = UpdateService.DefaultRepo;

            // Upgrade weak legacy HONEY-XXXX (4-digit) codes or empty codes to cryptographically strong 128-bit equivalent codes
            if (string.IsNullOrWhiteSpace(settings.NoteItCode) || NoteItService.IsWeakLegacyCode(settings.NoteItCode))
            {
                settings.NoteItCode = NoteItService.GenerateSecureCode();
                migrateSecrets = true;
            }
            if (string.IsNullOrWhiteSpace(settings.NoteItSenderName)) settings.NoteItSenderName = "Amor";

            if (string.IsNullOrWhiteSpace(settings.PetType) ||
                (settings.PetType != "seal" && settings.PetType != "cow" && settings.PetType != "cat"))
            {
                settings.PetType = "cat";
            }
            if (settings.PetSize < 64 || settings.PetSize > 200) settings.PetSize = 112;
            if (string.IsNullOrWhiteSpace(settings.PetMode)) settings.PetMode = "walk";
            if (string.IsNullOrWhiteSpace(settings.PetBubbleNoteIt)) settings.PetBubbleNoteIt = "¡Tienes una nueva nota!! <3";
            if (string.IsNullOrWhiteSpace(settings.PetBubbleCalendar)) settings.PetBubbleCalendar = "hoy tienes un evento -3-";
            if (string.IsNullOrWhiteSpace(settings.PetBubbleAiReply)) settings.PetBubbleAiReply = "¡La IA te respondió! ✨";
            if (string.IsNullOrWhiteSpace(settings.PetBubbleLolPatch)) settings.PetBubbleLolPatch = "¡Salió nuevo parche del LoL! ⚔️";

            if (settings.CareMessages == null || settings.CareMessages.Count == 0)
            {
                settings.CareMessages = new List<string>(CareNotifications.Messages);
                if (!settings.CareMsgCleanedV173)
                {
                    settings.CareMsgCleanedV173 = true;
                    migrateSecrets = true;
                }
            }
            else
            {
                List<string> cleaned = new List<string>();
                foreach (string cm in settings.CareMessages)
                {
                    if (string.IsNullOrWhiteSpace(cm)) continue;
                    string trimmed = cm.Trim();
                    if (!settings.CareMsgCleanedV173 &&
                        (trimmed.Equals("lo siento corazon", StringComparison.OrdinalIgnoreCase) ||
                         trimmed.Equals("lo siento corazón", StringComparison.OrdinalIgnoreCase)))
                    {
                        migrateSecrets = true;
                        continue;
                    }
                    cleaned.Add(trimmed);
                }
                if (!settings.CareMsgCleanedV173)
                {
                    settings.CareMsgCleanedV173 = true;
                    migrateSecrets = true;
                }
                if (cleaned.Count == 0) cleaned.AddRange(CareNotifications.Messages);
                settings.CareMessages = cleaned;
            }

            EnvLoader.ApplyToSettings(settings);
            if (migrateSecrets) SaveSettings(settings);
            return settings;
        }

        public static void SaveSettings(AppSettings settings)
        {
            if (settings == null) return;
            // Clone with DPAPI-protected secrets so disk never holds plaintext tokens/keys!
            AppSettings disk = new AppSettings
            {
                ThemeMode = settings.ThemeMode,
                UseTransparentMode = settings.UseTransparentMode,
                TransparencyOpacity = settings.TransparencyOpacity,
                UseWindowsBlur = settings.UseWindowsBlur,
                AlwaysOnTop = settings.AlwaysOnTop,
                AutoStartEnabled = settings.AutoStartEnabled,
                AiProvider = settings.AiProvider,
                AiApiKey = ProtectSecret(settings.AiApiKey),
                AiModel = settings.AiModel,
                OllamaEndpoint = settings.OllamaEndpoint,
                FontScale = settings.FontScale,
                SidebarHidden = settings.SidebarHidden,
                GoogleClientId = settings.GoogleClientId,
                GoogleClientSecret = ProtectSecret(settings.GoogleClientSecret),
                GoogleRedirectUri = settings.GoogleRedirectUri,
                GoogleScopes = settings.GoogleScopes,
                GoogleRefreshToken = ProtectSecret(settings.GoogleRefreshToken),
                GoogleEmail = settings.GoogleEmail,
                NotionToken = ProtectSecret(settings.NotionToken),
                NotionDatabaseId = settings.NotionDatabaseId,
                NotionDatabaseName = settings.NotionDatabaseName,
                NotificationsEnabled = settings.NotificationsEnabled,
                CareMessages = settings.CareMessages != null && settings.CareMessages.Count > 0
                    ? new List<string>(settings.CareMessages)
                    : new List<string>(CareNotifications.Messages),
                CareMsgCleanedV173 = settings.CareMsgCleanedV173,
                UpdateRepo = settings.UpdateRepo,
                NoteItCode = ProtectSecret(settings.NoteItCode),
                NoteItSenderName = settings.NoteItSenderName,
                NoteItWidgetPinned = settings.NoteItWidgetPinned,
                PetEnabled = settings.PetEnabled,
                PetType = settings.PetType,
                PetSize = settings.PetSize,
                PetMode = settings.PetMode,
                PetBubbleEnabled = settings.PetBubbleEnabled,
                PetBubbleNoteIt = settings.PetBubbleNoteIt,
                PetBubbleCalendar = settings.PetBubbleCalendar,
                PetBubbleAiReply = settings.PetBubbleAiReply,
                PetBubbleLolPatch = settings.PetBubbleLolPatch,
                CalendarSources = new List<CalendarSource>()
            };

            if (settings.CalendarSources != null)
            {
                foreach (CalendarSource src in settings.CalendarSources)
                {
                    if (src == null) continue;
                    disk.CalendarSources.Add(new CalendarSource
                    {
                        Id = src.Id,
                        Name = src.Name,
                        Provider = src.Provider,
                        IcsUrl = ProtectSecret(src.IcsUrl),
                        ColorHex = src.ColorHex,
                        Enabled = src.Enabled,
                        LastSynced = src.LastSynced
                    });
                }
            }

            SaveJson("settings.json", disk);
        }

        public static List<NoteItem> LoadNotes()
        {
            List<NoteItem> notes = LoadJson<List<NoteItem>>("notes.json", null);
            if (notes == null)
            {
                notes = new List<NoteItem>();
                notes.Add(new NoteItem
                {
                    Title = "Bienvenido a tus notas <3",
                    Content = "Aqui puedes escribir todas las notas que quieras: ideas, recordatorios, builds de LoL, listas o mensajes bonitos.\n\nUsa el boton '+ Nueva' para crear tantas como necesites.",
                    ColorHex = "#5B2366",
                    Pinned = true
                });
                SaveNotes(notes);
            }
            else
            {
                bool changed = false;
                foreach (NoteItem n in notes)
                {
                    if (n.Title != null && n.Title.Contains("Bienvenida"))
                    {
                        n.Title = n.Title.Replace("Bienvenida", "Bienvenido");
                        changed = true;
                    }
                }
                if (changed) SaveNotes(notes);
            }
            return notes;
        }

        public static void SaveNotes(List<NoteItem> notes)
        {
            SaveJson("notes.json", notes);
        }

        public static List<CalendarEvent> LoadLocalEvents()
        {
            List<CalendarEvent> events = LoadJson<List<CalendarEvent>>("local_events.json", null);
            if (events == null)
            {
                events = new List<CalendarEvent>();
                events.Add(new CalendarEvent
                {
                    Title = "Cita bonita / Revisar pendientes",
                    StartIso = DateTime.Today.AddHours(19).ToString("o"),
                    EndIso = DateTime.Today.AddHours(20).ToString("o"),
                    Description = "Puedes editarlo o borrarlo cuando quieras.",
                    SourceName = "Personal",
                    ColorHex = "#F472B6",
                    IsLocal = true
                });
                SaveLocalEvents(events);
            }
            return events;
        }

        public static void SaveLocalEvents(List<CalendarEvent> events)
        {
            SaveJson("local_events.json", events);
        }

        public static List<CalendarEvent> LoadSyncedEventsCache()
        {
            return LoadJson<List<CalendarEvent>>("synced_events.json", new List<CalendarEvent>());
        }

        public static void SaveSyncedEventsCache(List<CalendarEvent> events)
        {
            SaveJson("synced_events.json", events);
        }

        public static ChatSession CreateDefaultChatSession(string title)
        {
            ChatSession s = new ChatSession();
            s.Title = string.IsNullOrWhiteSpace(title) ? "Chat principal" : title.Trim();
            s.Messages.Add(new ChatMessage
            {
                Role = "assistant",
                Content = "¡Hola! Soy tu asistente de For honey. Pregúntame de LoL (parche y counters), Minecraft (crafteos y chunks), pídeme agregar/mover eventos de tu calendario o cuéntame datos importantes para recordar."
            });
            return s;
        }

        public static List<ChatSession> LoadChatSessions()
        {
            List<ChatSession> sessions = LoadJson<List<ChatSession>>("chat_sessions.json", null);
            if (sessions != null && sessions.Count > 0)
            {
                foreach (ChatSession s in sessions)
                {
                    if (s.Messages == null) s.Messages = new List<ChatMessage>();
                }
                return sessions;
            }

            List<ChatMessage> legacy = LoadJson<List<ChatMessage>>("chat_history.json", null);
            sessions = new List<ChatSession>();
            if (legacy != null && legacy.Count > 0)
            {
                sessions.Add(new ChatSession { Title = "Chat principal", Messages = legacy });
            }
            else
            {
                sessions.Add(CreateDefaultChatSession("Chat principal"));
            }
            SaveChatSessions(sessions);
            return sessions;
        }

        public static void SaveChatSessions(List<ChatSession> sessions)
        {
            SaveJson("chat_sessions.json", sessions);
        }

        public static List<MemoryFact> LoadMemories()
        {
            return LoadJson<List<MemoryFact>>("memories.json", new List<MemoryFact>());
        }

        public static void SaveMemories(List<MemoryFact> memories)
        {
            SaveJson("memories.json", memories);
        }

        public static LolPatchData LoadLolCache()
        {
            return LoadJson<LolPatchData>("lol_cache.json", null);
        }

        public static void SaveLolCache(LolPatchData data)
        {
            SaveJson("lol_cache.json", data);
        }

        public static string GetExecutablePath()
        {
            return Assembly.GetExecutingAssembly().Location;
        }

        public static bool IsAutoStartRegistered()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryKey, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(AppRegistryName);
                    return val != null && !string.IsNullOrWhiteSpace(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetAutoStart(bool enable, out string message)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryKey, true))
                {
                    if (key == null)
                    {
                        message = "No se pudo abrir la clave de inicio de Windows.";
                        return false;
                    }
                    if (enable)
                    {
                        string exePath = GetExecutablePath();
                        key.SetValue(AppRegistryName, "\"" + exePath + "\"");
                        message = "Inicio automático con Windows activado.";
                    }
                    else
                    {
                        if (key.GetValue(AppRegistryName) != null) key.DeleteValue(AppRegistryName, false);
                        message = "Inicio automático con Windows desactivado.";
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                message = "Error al configurar inicio automático: " + ex.Message;
                return false;
            }
        }
    }
}
