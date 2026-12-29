# For honey

Aplicación de escritorio emergente para Windows hecha en C# / WPF (.NET Framework 4.8, sin dependencias externas) + web móvil para iPhone en `docs/index.html`.

## Funciones principales
- **Ventana flotante minimalista** con 3 temas (**Oscuro** negro grisáceo + moradito, **Claro** blanco crema + morado pastel, y **Morado** `#341539`), transparencia solo en mosaicos y tamaño de letra ajustable.
- **Saludo dinámico** según la hora (`buenos dias/tardes/noches cielito!!`), **mensajito diario** arriba a la derecha y **notificaciones cariñosas** emergentes cada 2 a 5 horas.
- **NoteIt ♥ (PC ↔ iPhone):** notitas escritas o dibujadas con lápiz, goma de borrar, colores, notificación emergente con vista previa y widget flotante de escritorio, protegidas con **cifrado de extremo a extremo (AES-256-CBC + HMAC-SHA256)**.
- **Mascota de escritorio 4-bit:** Foquita, Vaquita y Gatito (+ 2 espacios Próximamente) con menú en arco (caminar libre, sentarse, comer pescado/césped) y burbujas de avisos modificables.
- **Calendario:** Google Calendar (OAuth 2.0 + PKCE o enlace `.ics` HTTPS) y eventos locales.
- **Asistente IA con memoria y múltiples chats:** conocimiento integrado de League of Legends y Minecraft, soporte opcional para Gemini / OpenAI / Ollama y confirmación explícita del usuario antes de que la IA externa modifique el calendario.
- **League of Legends:** Top 5 campeones curados por línea (versión y enlace a notas oficiales consultados en vivo desde Riot Data Dragon).
- **Notas:** locales y conexión opcional con Notion.
- **Actualizador integrado:** flechita verde estilo Discord con verificación obligatoria de dominio HTTPS de GitHub, integridad **SHA-256** y reemplazo seguro vía PowerShell UTF-8.

## Transparencia, Seguridad y Conexiones de Red
- **Inicio automático y bandeja del sistema:** por defecto, al abrirse por primera vez registra el inicio automático del usuario (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run\ForHoney`) y al pulsar `X` se minimiza a la bandeja del sistema (para salir por completo: clic derecho en el ícono de la bandeja → *Salir completamente* o desde *Ajustes*). Puedes activar o desactivar el inicio automático en cualquier momento desde *Ajustes*.
- **Cifrado de credenciales en reposo:** todos los secretos en `%APPDATA%\MiAmorApp\settings.json` (tokens de Google/Notion, API key de IA, código NoteIt y URLs `.ics`) se cifran localmente con **Windows DPAPI** (`ProtectedData`, ámbito de usuario actual).
- **Conexiones salientes:**
  - `https://ntfy.sh/fh26e_<hash>`: sincronización cada 12s de sobres cifrados E2EE de NoteIt (solo los dispositivos con el código secreto pueden descifrar o autenticar mensajes).
  - `https://raw.githubusercontent.com/AstrLumi/for-honey/main/version.json` y `github.com`: comprobación de actualizaciones al iniciar y cada 10 min (descarga validada con SHA-256).
  - `https://es.minecraft.wiki/api.php`: consultas de respaldo de Minecraft en español desde el chatbot integrado.
  - `https://ddragon.leagueoflegends.com` y `https://www.leagueoflegends.com`: versión del parche, retratos y enlace a notas oficiales.
  - APIs de Google, Notion, Gemini, OpenAI u Ollama: únicamente si el usuario los configura explícitamente.

## Compilar desde el código fuente
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```
Compila `ForHoney.exe` e imprime su hash `SHA-256` exacto para colocar en `version.json`.

## Configuración de Google OAuth (`.env`)
Copia `.env.example` a `.env` y completa `GOOGLE_CLIENT_ID` y `GOOGLE_CLIENT_SECRET`.
- URL de redirección autorizada: `http://127.0.0.1:42813/oauth/callback`
- Scopes: `openid email https://www.googleapis.com/auth/calendar`
