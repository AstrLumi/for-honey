using System;
using System.Collections.Generic;

namespace MiAmorApp
{
    public class AppSettings
    {
        public string ThemeMode { get; set; } // "dark", "light", "purple"
        public bool UseTransparentMode { get; set; }
        public double TransparencyOpacity { get; set; }
        public bool UseWindowsBlur { get; set; }
        public bool AlwaysOnTop { get; set; }
        public bool AutoStartEnabled { get; set; }
        public string AiProvider { get; set; } // "local", "gemini", "openai", "ollama"
        public string AiApiKey { get; set; }
        public string AiModel { get; set; }
        public string OllamaEndpoint { get; set; }
        public double FontScale { get; set; }
        public bool SidebarHidden { get; set; }
        public string GoogleClientId { get; set; }
        public string GoogleClientSecret { get; set; }
        public string GoogleRedirectUri { get; set; }
        public string GoogleScopes { get; set; }
        public string GoogleRefreshToken { get; set; }
        public string GoogleEmail { get; set; }
        public string NotionToken { get; set; }
        public string NotionDatabaseId { get; set; }
        public string NotionDatabaseName { get; set; }
        public List<CalendarSource> CalendarSources { get; set; }

        public bool NotificationsEnabled { get; set; }
        public List<string> CareMessages { get; set; }
        public bool CareMsgCleanedV173 { get; set; }
        public string UpdateRepo { get; set; }
        public string NoteItCode { get; set; }
        public string NoteItSenderName { get; set; }
        public bool NoteItWidgetPinned { get; set; }
        public bool PetEnabled { get; set; }
        public string PetType { get; set; } // "seal", "cow", "cat", "horse"
        public int PetSize { get; set; } // 64..192
        public string PetMode { get; set; } // "walk", "sit", "eat"
        public bool PetBubbleEnabled { get; set; }
        public string PetBubbleNoteIt { get; set; }
        public string PetBubbleCalendar { get; set; }
        public string PetBubbleAiReply { get; set; }
        public string PetBubbleLolPatch { get; set; }

        public AppSettings()
        {
            ThemeMode = "dark";
            UseTransparentMode = false; FontScale = 1.0; SidebarHidden = false; GoogleClientId = ""; GoogleClientSecret = ""; GoogleRedirectUri = EnvLoader.DefaultRedirectUri; GoogleScopes = EnvLoader.DefaultScopes; GoogleRefreshToken = ""; GoogleEmail = ""; NotionToken = ""; NotionDatabaseId = ""; NotionDatabaseName = "";
            NotificationsEnabled = true;
            CareMessages = new List<string>(CareNotifications.Messages);
            UpdateRepo = "AstrLumi/for-honey";
            NoteItCode = "";
            NoteItSenderName = "Amor";
            NoteItWidgetPinned = false;
            PetEnabled = true;
            PetType = "cat";
            PetSize = 112;
            PetMode = "walk";
            PetBubbleEnabled = true;
            PetBubbleNoteIt = "¡Tienes una nueva nota!! <3";
            PetBubbleCalendar = "hoy tienes un evento -3-";
            PetBubbleAiReply = "¡La IA te respondió! ✨";
            PetBubbleLolPatch = "¡Salió nuevo parche del LoL! ⚔️";
            TransparencyOpacity = 0.55;
            UseWindowsBlur = true;
            AlwaysOnTop = false;
            AutoStartEnabled = true;
            AiProvider = "local";
            AiApiKey = "";
            AiModel = "gemini-flash-latest";
            OllamaEndpoint = "http://localhost:11434/api/chat";
            CalendarSources = new List<CalendarSource>();
        }
    }

    public class CalendarSource
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Provider { get; set; } // "Google Calendar", "Outlook", "Apple iCloud", "Archivo ICS", "Otro"
        public string IcsUrl { get; set; }
        public string ColorHex { get; set; }
        public bool Enabled { get; set; }
        public string LastSynced { get; set; }

        public CalendarSource()
        {
            Id = Guid.NewGuid().ToString("N");
            Enabled = true;
            ColorHex = "#C084FC";
            Provider = "Google Calendar";
        }
    }

    public class CalendarEvent
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string StartIso { get; set; }
        public string EndIso { get; set; }
        public bool AllDay { get; set; }
        public string Location { get; set; }
        public string Description { get; set; }
        public string SourceName { get; set; }
        public string ColorHex { get; set; }
        public bool IsLocal { get; set; }
        public string GoogleId { get; set; }

        public CalendarEvent()
        {
            Id = Guid.NewGuid().ToString("N");
            ColorHex = "#E879F9";
            SourceName = "Personal";
        }

        public DateTime GetStartDateTime()
        {
            DateTime dt;
            if (DateTime.TryParse(StartIso, out dt))
            {
                return dt;
            }
            return DateTime.Today;
        }
    }

    public class NoteItem
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
        public string ColorHex { get; set; }
        public bool Pinned { get; set; }
        public string NotionId { get; set; }
        public string CreatedAt { get; set; }
        public string UpdatedAt { get; set; }

        public NoteItem()
        {
            Id = Guid.NewGuid().ToString("N");
            Title = "Nueva nota";
            Content = "";
            ColorHex = "#4C1D57";
            Pinned = false;
            CreatedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            UpdatedAt = CreatedAt;
        }
    }

    public class ChatMessage
    {
        public string Id { get; set; }
        public string Role { get; set; } // "user" or "assistant"
        public string Content { get; set; }
        public string Timestamp { get; set; }
        public string SavedMemoryNotice { get; set; }

        public ChatMessage()
        {
            Id = Guid.NewGuid().ToString("N");
            Timestamp = DateTime.Now.ToString("HH:mm");
        }
    }

    public class ChatSession
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string CreatedAt { get; set; }
        public string UpdatedAt { get; set; }
        public List<ChatMessage> Messages { get; set; }

        public ChatSession()
        {
            Id = Guid.NewGuid().ToString("N");
            Title = "Nuevo chat";
            CreatedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            UpdatedAt = CreatedAt;
            Messages = new List<ChatMessage>();
        }
    }

    public class MemoryFact
    {
        public string Id { get; set; }
        public string Category { get; set; }
        public string Content { get; set; }
        public string SavedAt { get; set; }

        public MemoryFact()
        {
            Id = Guid.NewGuid().ToString("N");
            Category = "Dato";
            SavedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
        }
    }

    public class LolChampionTier
    {
        public int Rank { get; set; }
        public string Name { get; set; }
        public string DDragonId { get; set; }
        public string Role { get; set; } // "Top", "Jungla", "Mid", "ADC", "Support"
        public string Tier { get; set; } // "S+", "S"
        public string WinRate { get; set; }
        public string PickRate { get; set; }
        public string Tip { get; set; }
    }

    public class LolPatchData
    {
        public string PatchVersion { get; set; }
        public string DDragonVersion { get; set; }
        public string ReleaseDate { get; set; }
        public string Title { get; set; }
        public string OfficialNotesUrl { get; set; }
        public string LastChecked { get; set; }
        public List<string> PatchHighlights { get; set; }
        public List<LolChampionTier> Champions { get; set; }

        public LolPatchData()
        {
            PatchHighlights = new List<string>();
            Champions = new List<LolChampionTier>();
        }
    }

    public static class DailyMessages
    {
        public static readonly string[] Messages = new string[]
        {
            "te amo miamor",
            "que tengas un lindo diaa! <3",
            "eres lo mas bonito de mi mundo"
        };

        public static string GetTodayMessage(int offset)
        {
            int index = (DateTime.Today.DayOfYear + offset) % Messages.Length;
            if (index < 0) index += Messages.Length;
            return Messages[index];
        }

        public static string GetTimeGreeting()
        {
            int h = DateTime.Now.Hour;
            if (h >= 5 && h < 12) return "buenos dias cielito!!";
            if (h >= 12 && h < 20) return "buenas tardes cielito!!";
            return "buenas noches cielito!!";
        }
    }

    public static class CareNotifications
    {
        public static readonly string[] Messages = new string[]
        {
            "te amoo!! <3",
            "ya comiste??",
            "toma awitaaa (o hazte un tecito amor)",
            "espero que estes teniendo un lindo dia T T <3",
            "siempre estas en mi mente!!<3"
        };
    }
}
