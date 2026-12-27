using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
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
            if (!Directory.Exists(AppFolder))
            {
                Directory.CreateDirectory(AppFolder);
            }
            if (!Directory.Exists(ImageCacheFolder))
            {
                Directory.CreateDirectory(ImageCacheFolder);
            }
        }

        private static T LoadJson<T>(string fileName, T fallback)
        {
            try
            {
                EnsureFolders();
                string path = Path.Combine(AppFolder, fileName);
                if (!File.Exists(path))
                {
                    return fallback;
                }
                string json = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return fallback;
                }
                T result = Serializer.Deserialize<T>(json);
                return result != null ? result : fallback;
            }
            catch
            {
                return fallback;
            }
        }

        private static void SaveJson<T>(string fileName, T data)
        {
            try
            {
                EnsureFolders();
                string path = Path.Combine(AppFolder, fileName);
                string json = Serializer.Serialize(data);
                File.WriteAllText(path, json, Encoding.UTF8);
            }
            catch
            {
                // Ignore transient IO failures cleanly
            }
        }

        public static AppSettings LoadSettings()
        {
            AppSettings settings = LoadJson<AppSettings>("settings.json", new AppSettings());
            if (settings.CalendarSources == null)
            {
                settings.CalendarSources = new List<CalendarSource>();
            }
            if (settings.TransparencyOpacity < 0.10 || settings.TransparencyOpacity > 0.98)
            {
                settings.TransparencyOpacity = 0.55;
            }
            if (settings.FontScale < 0.7 || settings.FontScale > 1.6)
            {
                settings.FontScale = 1.0;
            }
            if (string.IsNullOrWhiteSpace(settings.AiProvider))
            {
                settings.AiProvider = "local";
            }
            if (string.IsNullOrWhiteSpace(settings.AiModel) || settings.AiModel == "gemini-flash-latest")
            {
                settings.AiModel = "gemini-2.5-flash";
            }
            if (string.IsNullOrWhiteSpace(settings.OllamaEndpoint))
            {
                settings.OllamaEndpoint = "http://localhost:11434/api/chat";
            }
            if (string.IsNullOrWhiteSpace(settings.ThemeMode) ||
                (settings.ThemeMode != "dark" && settings.ThemeMode != "light" && settings.ThemeMode != "purple"))
            {
                settings.ThemeMode = "dark";
            }
            if (string.IsNullOrWhiteSpace(settings.UpdateRepo))
            {
                settings.UpdateRepo = "AstrLumi/for-honey";
            }
            if (string.IsNullOrWhiteSpace(settings.NoteItCode))
            {
                Random r = new Random();
                settings.NoteItCode = "HONEY-" + r.Next(1000, 9999);
                SaveSettings(settings);
            }
            if (string.IsNullOrWhiteSpace(settings.NoteItSenderName))
            {
                settings.NoteItSenderName = "Amor";
            }
            if (string.IsNullOrWhiteSpace(settings.PetType) ||
                (settings.PetType != "seal" && settings.PetType != "cow" && settings.PetType != "cat" && settings.PetType != "horse"))
            {
                settings.PetType = "cat";
            }
            if (settings.PetSize < 64 || settings.PetSize > 200) settings.PetSize = 112;
            if (string.IsNullOrWhiteSpace(settings.PetMode)) settings.PetMode = "walk";
            if (string.IsNullOrWhiteSpace(settings.PetBubbleNoteIt)) settings.PetBubbleNoteIt = "¡Tienes una nueva nota!! <3";
            if (string.IsNullOrWhiteSpace(settings.PetBubbleCalendar)) settings.PetBubbleCalendar = "hoy tienes un evento -3-";
            if (string.IsNullOrWhiteSpace(settings.PetBubbleAiReply)) settings.PetBubbleAiReply = "¡La IA te respondió! ✨";
            if (string.IsNullOrWhiteSpace(settings.PetBubbleLolPatch)) settings.PetBubbleLolPatch = "¡Salió nuevo parche del LoL! ⚔️";
            EnvLoader.ApplyToSettings(settings);
            return settings;
        }

        public static void SaveSettings(AppSettings settings)
        {
            SaveJson("settings.json", settings);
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

            // Migrate previous single chat_history.json if it exists
            List<ChatMessage> legacy = LoadJson<List<ChatMessage>>("chat_history.json", null);
            sessions = new List<ChatSession>();
            if (legacy != null && legacy.Count > 0)
            {
                ChatSession migrated = new ChatSession
                {
                    Title = "Chat principal",
                    Messages = legacy
                };
                sessions.Add(migrated);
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

        public static List<ChatMessage> LoadChatHistory()
        {
            List<ChatMessage> history = LoadJson<List<ChatMessage>>("chat_history.json", null);
            if (history == null || history.Count == 0)
            {
                history = new List<ChatMessage>();
                history.Add(new ChatMessage
                {
                    Role = "assistant",
                    Content = "Hola! Soy tu asistente personal con memoria. Cuéntame cosas importantes (fechas, gustos, pendientes, tu main de LoL o lo que quieras recordar) y las guardaré automáticamente.\n\nTambién puedes conectar Google Gemini (gratis), OpenAI u Ollama desde Ajustes > Asistente IA para tener respuestas de IA completas."
                });
                SaveChatHistory(history);
            }
            return history;
        }

        public static void SaveChatHistory(List<ChatMessage> history)
        {
            SaveJson("chat_history.json", history);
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
                        if (key.GetValue(AppRegistryName) != null)
                        {
                            key.DeleteValue(AppRegistryName, false);
                        }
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
