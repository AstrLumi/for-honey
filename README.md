# For honey

Aplicación de escritorio emergente para Windows hecha en C# / WPF (.NET Framework 4.8, sin dependencias externas).

## Funciones principales
- **Ventana flotante minimalista** con tema morado `#341539` o fondo con transparencias solo en los mosaicos y tamaño de letra ajustable.
- **Saludo dinámico** según la hora (`buenos dias/tardes/noches cielito!!`), **mensajito diario** en la esquina superior derecha y **notificaciones emergentes** cariñosas cada 2 a 5 horas.
- **Calendario** con conexión a Google Calendar (OAuth 2.0 + PKCE o enlace `.ics`) y eventos locales.
- **Asistente IA con memoria y múltiples chats**: conocimiento integrado de League of Legends (parches, meta y counters), Minecraft (crafteos y chunks), edición del calendario desde el chat y soporte para Gemini / OpenAI / Ollama.
- **League of Legends**: Top 5 campeones por línea y últimas notas del parche.
- **Notas** locales y conexión opcional con Notion.
- **Inicio automático** con Windows (`InstalarInicioAutomatico.ps1`).

## Compilar
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```
Esto genera `ForHoney.ico` y `ForHoney.exe`.

## Configuración de Google OAuth (`.env`)
Copia `.env.example` a `.env` y completa `GOOGLE_CLIENT_ID` y `GOOGLE_CLIENT_SECRET`.
- URL de redirección autorizada: `http://127.0.0.1:42813/oauth/callback`
- Scopes: `openid email https://www.googleapis.com/auth/calendar`
