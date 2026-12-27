using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace MiAmorApp
{
    public static class KnowledgeBase
    {
        private class MatchupEntry
        {
            public string Champ;
            public string Role;
            public string[] Counters;
            public string Tip;
        }

        private static readonly List<MatchupEntry> LolCounters = new List<MatchupEntry>
        {
            new MatchupEntry { Champ = "elise", Role = "Jungla", Counters = new string[] { "Diana", "Nocturne", "Rek'Sai", "Karthus", "Fiddlesticks" }, Tip = "Elise brilla en niveles 3-6 con diveos; si la frenas temprano y escalas o le limpias la jungla más rápido (como Diana o Nocturne), cae muchísimo en juego tardío. Usa wards profundos y esquiva su Capullo (E)." },
            new MatchupEntry { Champ = "diana", Role = "Jungla / Mid", Counters = new string[] { "Mordekaiser", "Warwick", "Volibear", "Udyr", "Galio" }, Tip = "Diana depende de entrar con Q+E y burstearte o hacer combo de R. Luchadores con aguante y CC que aguantan su burst (Warwick, Volibear, Mordekaiser) o Galio en Mid la frenan fácil. Esquiva su Q curva moviéndote hacia la izquierda." },
            new MatchupEntry { Champ = "nocturne", Role = "Jungla", Counters = new string[] { "Rammus", "Jax", "Udyr", "Bel'Veth", "Shaco" }, Tip = "Guarda movilidad o Zhonyas para su miedo (E) y mantente agrupado cuando tenga Paranoia (R) para que no cace objetivos aislados." },
            new MatchupEntry { Champ = "briar", Role = "Jungla", Counters = new string[] { "Rammus", "Jax", "Poppy", "Shen", "Taliyah" }, Tip = "Corta curaciones temprano (Cota de Espinas / Orbe del Olvido) y castiga su frenesí predecible con CC o inmunidad a básicos (Jax E, Shen W)." },
            new MatchupEntry { Champ = "lee sin", Role = "Jungla", Counters = new string[] { "Poppy", "Rek'Sai", "Udyr", "Warwick", "Elise" }, Tip = "Poppy bloquea su segundo Q y su salto con W (Presencia Inalterable). Juega detrás de súbditos para bloquear su Q." },
            new MatchupEntry { Champ = "viego", Role = "Jungla", Counters = new string[] { "Rammus", "Jax", "Poppy", "Wukong", "Fiddlesticks" }, Tip = "Evita darle resets gratis en teamfights; céntrale el CC cuando esté poseyendo o entrando." },
            new MatchupEntry { Champ = "kayn", Role = "Jungla", Counters = new string[] { "Poppy", "Graves", "Kindred", "Warwick", "Rek'Sai" }, Tip = "Invádelo antes de que consiga transformación; Kayn base es muy débil en duelos tempranos." },
            new MatchupEntry { Champ = "camille", Role = "Top", Counters = new string[] { "Jax", "Poppy", "Renekton", "Darius", "Fiora" }, Tip = "Jax esquiva su Q2 verdadero con E; Poppy le cancela la E (Tiro de Gancho) y la deja sin escape." },
            new MatchupEntry { Champ = "jax", Role = "Top", Counters = new string[] { "Malphite", "Gragas", "Garen", "Poppy", "Kennen" }, Tip = "Malphite le roba velocidad de ataque con E y acumula armadura; Gragas cancela su salto con E." },
            new MatchupEntry { Champ = "aatrox", Role = "Top", Counters = new string[] { "Irelia", "Fiora", "Camille", "Kled", "Riven" }, Tip = "Compra cortacuras (Malla de Espinas / Verdugo) y métete dentro de su rango en Q1/Q2 o sal en Q3. Movilidad rápida lo destruye." },
            new MatchupEntry { Champ = "garen", Role = "Top", Counters = new string[] { "Camille", "Kayle", "Vayne", "Mordekaiser", "Quinn" }, Tip = "Quítale la pasiva con poke constante y guarda escudos o curación para evitar que te remate con su R." },
            new MatchupEntry { Champ = "darius", Role = "Top", Counters = new string[] { "Vayne", "Quinn", "Yorick", "Wukong", "Kayle" }, Tip = "Evita trades largos (5 cargas de Hemorragia) y pégate a su cuerpo cuando tire Q para que no te golpee con el filo ni se cure." },
            new MatchupEntry { Champ = "mordekaiser", Role = "Top", Counters = new string[] { "Fiora", "Olaf", "Vayne", "Gangplank", "Warwick" }, Tip = "Olaf y Gangplank anulan su Reino de la Muerte (R); Fiora le devuelve la E/Q con su W y lo gana en 1v1." },
            new MatchupEntry { Champ = "malphite", Role = "Top", Counters = new string[] { "Sylas", "Mordekaiser", "Rumble", "Cho'Gath", "Sion" }, Tip = "Sylas le roba su definitiva (mejor con AP) y daño mágico sostenido ignora toda su armadura." },
            new MatchupEntry { Champ = "ahri", Role = "Mid", Counters = new string[] { "Yasuo", "Annie", "Malzahar", "Vex", "Kassadin" }, Tip = "Yasuo bloquea su Encanto (E) y Q con el Muro de Viento; Malzahar y Annie la castigan con CC point-and-click." },
            new MatchupEntry { Champ = "yasuo", Role = "Mid / Top", Counters = new string[] { "Vex", "Pantheon", "Annie", "Renekton", "Malzahar" }, Tip = "Vex lo castiga por cada dash con su pasiva; Pantheon le gana todos los intercambios tempranos con W+Q." },
            new MatchupEntry { Champ = "yone", Role = "Mid / Top", Counters = new string[] { "Vex", "Pantheon", "Renekton", "Akali", "Lissandra" }, Tip = "Castiga su nivel 1-2 y guarda CC cuando vuelva de su E o intente entrar con Q3." },
            new MatchupEntry { Champ = "zed", Role = "Mid", Counters = new string[] { "Lissandra", "Malphite", "Kayle", "Vladimir", "Galio" }, Tip = "Lissandra se tira R a sí misma o a Zed apenas aparece detrás tras su definitiva; Reloj de Arena de Zhonya lo anula por completo." },
            new MatchupEntry { Champ = "viktor", Role = "Mid", Counters = new string[] { "Fizz", "Kassadin", "Ekko", "Xerath", "Irelia" }, Tip = "Asesinos con movilidad que cruzan su campo gravitatorio (W) o magos con más rango como Xerath le complican la línea." },
            new MatchupEntry { Champ = "vex", Role = "Mid", Counters = new string[] { "Viktor", "Orianna", "Syndra", "Lux", "Xerath" }, Tip = "Juega magos de control con más rango y sin dashes para que nunca active su marca de pesimismo." },
            new MatchupEntry { Champ = "lux", Role = "Mid / Support", Counters = new string[] { "Fizz", "Yasuo", "Zed", "Blitzcrank", "Nautilus" }, Tip = "Esquiva su Q (atadura) y entra apenas la falle; no tiene movilidad para escapar." },
            new MatchupEntry { Champ = "katarina", Role = "Mid", Counters = new string[] { "Galio", "Diana", "Kassadin", "Pantheon", "Lissandra" }, Tip = "Guarda un CC instantáneo exclusivamente para cortar su definitiva (R) y no pises sus dagas en el suelo." },
            new MatchupEntry { Champ = "jinx", Role = "ADC", Counters = new string[] { "Draven", "Lucian", "Tristana", "Twitch", "Caitlyn" }, Tip = "Presiónala en fase de líneas antes de que tenga 2 ítems y no le regales una baja gratis que active su pasiva." },
            new MatchupEntry { Champ = "kaisa", Role = "ADC", Counters = new string[] { "Caitlyn", "Draven", "Miss Fortune", "Ashe", "Kog'Maw" }, Tip = "Su rango básico es corto (525); abusa de campeones con mayor rango y evita quedarte aislado para no comerte toda su Q." },
            new MatchupEntry { Champ = "miss fortune", Role = "ADC", Counters = new string[] { "Yasuo", "Braum", "Tristana", "Samira", "Draven" }, Tip = "Nunca te pares justo detrás de un súbdito con poca vida (rebote crítico de Q) y guarda un CC o muro para cortar su R." },
            new MatchupEntry { Champ = "vayne", Role = "ADC / Top", Counters = new string[] { "Caitlyn", "Draven", "Miss Fortune", "Ashe", "Teemo" }, Tip = "Castígala en niveles 1-5 por su corto rango y lleva Lente del Oráculo para ver su silueta en R+Q." },
            new MatchupEntry { Champ = "thresh", Role = "Support", Counters = new string[] { "Morgana", "Zyra", "Heimerdinger", "Sivir", "Taric" }, Tip = "Morgana anula su gancho con Escudo Negro (E) y las plantas de Zyra bloquean la trayectoria del gancho." },
            new MatchupEntry { Champ = "lulu", Role = "Support", Counters = new string[] { "Zyra", "Xerath", "Blitzcrank", "Nautilus", "Brand" }, Tip = "Soportes de poke largo la desgastan antes de la pelea, o un buen gancho de Blitzcrank la elimina antes de poder proteger." },
            new MatchupEntry { Champ = "rakan", Role = "Support", Counters = new string[] { "Morgana", "Poppy", "Janna", "Thresh", "Milio" }, Tip = "Poppy y Janna cortan su entrada (W) en el aire dejándolo vendido frente a tu equipo." },
            new MatchupEntry { Champ = "nautilus", Role = "Support", Counters = new string[] { "Morgana", "Braum", "Taric", "Alistar", "Sivir" }, Tip = "Morgana bloquea su Q y su R; Braum y Alistar ganan el contra-engage cuando Nautilus se lanza." }
        };

        private class CraftEntry
        {
            public string[] Keys;
            public string Name;
            public string Recipe;
        }

        private static readonly List<CraftEntry> MinecraftCrafts = new List<CraftEntry>
        {
            new CraftEntry { Keys = new string[] { "mesa de encantamientos", "encantamiento", "enchanting" }, Name = "Mesa de encantamientos", Recipe = "1 Libro (arriba centro) + 2 Diamantes (lados del medio) + 4 de Obsidiana (centro + toda la fila inferior). Rodéala con 15 librerías a 1 bloque de distancia para llegar a nivel 30." },
            new CraftEntry { Keys = new string[] { "yunque", "anvil" }, Name = "Yunque", Recipe = "3 Bloques de hierro (toda la fila superior) + 4 Lingotes de hierro (1 en el centro + 3 en la fila inferior). Total: 31 lingotes de hierro." },
            new CraftEntry { Keys = new string[] { "alambique", "soporte de pociones", "pocion", "brewing" }, Name = "Soporte para pociones", Recipe = "1 Vara de Blaze (centro) + 3 de Piedra labrada / Cobblestone o Pizarra profunda (fila inferior). Necesita Polvo de Blaze como combustible." },
            new CraftEntry { Keys = new string[] { "tolva", "hopper" }, Name = "Tolva (Hopper)", Recipe = "5 Lingotes de hierro en forma de V (arriba izq/der, medio izq/der, abajo centro) + 1 Cofre en el centro." },
            new CraftEntry { Keys = new string[] { "piston pegajoso", "pistón pegajoso", "sticky piston" }, Name = "Pistón pegajoso", Recipe = "1 Bola de Slime arriba + 1 Pistón normal debajo." },
            new CraftEntry { Keys = new string[] { "piston", "pistón" }, Name = "Pistón", Recipe = "3 Tablones de madera (fila superior) + 4 Piedras labradas (lados medio e inferior) + 1 Lingote de hierro (centro) + 1 Polvo de Redstone (abajo centro)." },
            new CraftEntry { Keys = new string[] { "observador", "observer" }, Name = "Observador", Recipe = "6 Piedras labradas (fila superior e inferior) + 2 Polvos de Redstone (medio izq y centro) + 1 Cuarzo del Nether (medio der)." },
            new CraftEntry { Keys = new string[] { "repetidor", "repeater" }, Name = "Repetidor de Redstone", Recipe = "2 Antorchas de Redstone (medio izq y der) + 1 Polvo de Redstone (centro) + 3 de Piedra lisa/Stone (fila inferior)." },
            new CraftEntry { Keys = new string[] { "comparador", "comparator" }, Name = "Comparador de Redstone", Recipe = "3 Antorchas de Redstone (triángulo: arriba centro, medio izq y der) + 1 Cuarzo del Nether (centro) + 3 de Piedra/Stone (fila inferior)." },
            new CraftEntry { Keys = new string[] { "faro", "beacon" }, Name = "Faro (Beacon)", Recipe = "5 Cristales (fila superior y lados del medio) + 1 Estrella del Nether (centro) + 3 de Obsidiana (fila inferior). Para activarlo, colócalo sobre una pirámide de bloques de hierro/oro/diamante/esmeralda/netherite (3x3 mínimo, 9x9 nivel máximo)." },
            new CraftEntry { Keys = new string[] { "cofre de ender", "ender chest" }, Name = "Cofre de Ender", Recipe = "8 de Obsidiana alrededor + 1 Ojo de Ender en el centro. Usa Toque de Seda para recogerlo sin que se rompa en obsidiana." },
            new CraftEntry { Keys = new string[] { "shulker", "caja shulker" }, Name = "Caja de Shulker", Recipe = "1 Caparazón de Shulker arriba + 1 Cofre en el centro + 1 Caparazón de Shulker abajo." },
            new CraftEntry { Keys = new string[] { "netherite", "netherita", "herreria", "herrería" }, Name = "Lingote y mejora a Netherite", Recipe = "Lingote: 4 Fragmentos de Netherite (horneando Escombros Ancestrales de Y=15) + 4 Lingotes de Oro.\nPara mejorar diamante a Netherite (1.20+): en la Mesa de Herrería pon [Plantilla de mejora de Netherite (de Bastiones)] + [Pieza de diamante] + [1 Lingote de Netherite]." },
            new CraftEntry { Keys = new string[] { "escudo", "shield" }, Name = "Escudo", Recipe = "6 Tablones de madera (en Y: 2 arriba lados, 3 medio, 1 abajo centro) + 1 Lingote de hierro (arriba centro)." },
            new CraftEntry { Keys = new string[] { "tnt", "dinamita" }, Name = "TNT", Recipe = "5 de Pólvora (en forma de X: esquinas y centro) + 4 de Arena o Arena roja (en los 4 espacios restantes)." },
            new CraftEntry { Keys = new string[] { "atril", "lectern" }, Name = "Atril (para aldeano bibliotecario)", Recipe = "4 Losas de madera (3 arriba + 1 abajo centro) + 1 Librería en el centro." },
            new CraftEntry { Keys = new string[] { "cortapiedras", "stonecutter" }, Name = "Cortapiedras", Recipe = "1 Lingote de hierro (centro) + 3 de Piedra/Stone (fila inferior)." },
            new CraftEntry { Keys = new string[] { "alto horno", "blast furnace" }, Name = "Alto horno", Recipe = "5 Lingotes de hierro (fila superior + lados medio) + 1 Horno (centro) + 3 de Piedra lisa (fila inferior)." },
            new CraftEntry { Keys = new string[] { "ahumador", "smoker" }, Name = "Ahumador", Recipe = "4 Troncos de madera (en cruz) + 1 Horno en el centro." },
            new CraftEntry { Keys = new string[] { "brujula", "brújula", "compass" }, Name = "Brújula", Recipe = "4 Lingotes de hierro (en cruz) + 1 Polvo de Redstone en el centro." },
            new CraftEntry { Keys = new string[] { "ojo de ender", "eye of ender" }, Name = "Ojo de Ender", Recipe = "1 Perla de Ender + 1 Polvo de Blaze." },
            new CraftEntry { Keys = new string[] { "piedra de afilar", "afiladora", "grindstone" }, Name = "Piedra de afilar", Recipe = "2 Palos (arriba lados) + 1 Losa de piedra (arriba centro) + 2 Tablones (medio lados)." },
            new CraftEntry { Keys = new string[] { "vela", "candle" }, Name = "Vela", Recipe = "1 Hilo arriba + 1 Panal de miel debajo." },
            new CraftEntry { Keys = new string[] { "catalejo", "spyglass" }, Name = "Catalejo", Recipe = "1 Fragmento de amatista (arriba) + 2 Lingotes de cobre (medio y abajo en columna)." },
            new CraftEntry { Keys = new string[] { "maza", "mace" }, Name = "Maza (Mace)", Recipe = "1 Núcleo pesado (Heavy Core, de las Trial Chambers) arriba + 1 Vara de Breeze (Breeze Rod) debajo." }
        };

        public static string TryAnswerLol(string message, LolPatchData lolData)
        {
            string lower = Normalize(message);

            // Specific "X vs Y" matchup check!
            if (lower.Contains(" vs ") || lower.Contains("contra "))
            {
                string vsResp = TryAnswerMatchup(lower);
                if (vsResp != null) return vsResp;
            }

            // Counter query
            if (lower.Contains("counter") || lower.Contains("ganarle a") || lower.Contains("ganar a") || lower.Contains("vencer a") || lower.Contains("matchup"))
            {
                foreach (MatchupEntry e in LolCounters)
                {
                    if (lower.Contains(Normalize(e.Champ)))
                    {
                        return "Mejores counters para " + Cap(e.Champ) + " (" + e.Role + "):\n" +
                               "• Picks recomendados: " + string.Join(", ", e.Counters) + "\n" +
                               "• Consejo clave: " + e.Tip;
                    }
                }
                return "Dime el nombre del campeón o el enfrentamiento (por ejemplo: \"diana vs elise jg\" o \"counter de yasuo\") y te doy los mejores counters y consejos.";
            }

            // Patch notes query
            if (lower.Contains("parche") || lower.Contains("patch") || lower.Contains("buff") || lower.Contains("nerf") || lower.Contains("notas del lol"))
            {
                LolPatchData d = lolData ?? LolService.GetDefaultPatchData();
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Resumen del parche actual de LoL (" + d.PatchVersion + " — " + d.ReleaseDate + "):");
                foreach (string h in d.PatchHighlights)
                {
                    sb.AppendLine("• " + h);
                }
                return sb.ToString().Trim();
            }

            // Best champs / tier list by role
            bool asksLol = lower.Contains("lol") || lower.Contains("league") || lower.Contains("campeon") || lower.Contains("tier") || lower.Contains("meta") || lower.Contains("mejores");
            if (asksLol)
            {
                string role = DetectRole(lower);
                LolPatchData d = lolData ?? LolService.GetDefaultPatchData();
                if (role != null)
                {
                    List<LolChampionTier> top5 = d.Champions.Where(c => c.Role == role).OrderBy(c => c.Rank).Take(5).ToList();
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("Top 5 campeones de " + role + " en el parche " + d.PatchVersion + ":");
                    foreach (LolChampionTier c in top5)
                    {
                        sb.AppendLine("#" + c.Rank + " " + c.Name + " (" + c.Tier + ") — " + c.Tip);
                    }
                    return sb.ToString().Trim();
                }

                // General champion mention
                foreach (MatchupEntry e in LolCounters)
                {
                    if (lower.Contains(Normalize(e.Champ)))
                    {
                        return Cap(e.Champ) + " (" + e.Role + "):\n• Counters fuertes: " + string.Join(", ", e.Counters) + "\n• Tip: " + e.Tip;
                    }
                }

                if (lower.Contains("lol") || lower.Contains("meta") || lower.Contains("tier"))
                {
                    return "En el parche " + d.PatchVersion + " los mejores picks S+ son:\n" +
                           "• Top: Camille, Jax\n" +
                           "• Jungla: Elise, Nocturne\n" +
                           "• Mid: Ahri, Viktor\n" +
                           "• ADC: Jinx, Kai'Sa\n" +
                           "• Support: Rakan, Thresh\n" +
                           "Pregúntame por una línea (\"mejores junglas\"), el parche o un counter (\"diana vs elise jg\").";
                }
            }

            return null;
        }

        private static string TryAnswerMatchup(string lower)
        {
            // Special well-known Diana vs Elise jg matchup!
            if (lower.Contains("diana") && lower.Contains("elise"))
            {
                return "Matchup Diana vs Elise en Jungla:\n" +
                       "• Ventaja general: Diana suele imponerse a partir de nivel 6 y en peleas de equipo porque limpia la jungla mucho más rápido y escala mejor.\n" +
                       "• Early game (niveles 2–5): Elise es más peligrosa en 1v1 temprano y ganks/diveos. Si juegas Diana, haz full clear rápido, coloca wards en el río para evitar invasiones y contrajunglea el lado opuesto si Elise aparece gankeando.\n" +
                       "• Mid/Late game: Diana gana claramente en 5v5 y objetivos (Dragón/Barón) con su R.\n" +
                       "• Tips clave: Si eres Diana, esquiva el Capullo (E) de Elise con tu dash (E) o moviéndote lateral y arma Diente de Nashor / Reloj de Zhonya. Si eres Elise, intenta presionar líneas antes del minuto 6 antes de que Diana te supere en nivel y oro.";
            }

            List<MatchupEntry> found = new List<MatchupEntry>();
            foreach (MatchupEntry e in LolCounters)
            {
                if (lower.Contains(Normalize(e.Champ))) found.Add(e);
            }

            if (found.Count >= 2)
            {
                MatchupEntry a = found[0];
                MatchupEntry b = found[1];
                bool aCountersB = b.Counters.Any(c => Normalize(c) == Normalize(a.Champ));
                bool bCountersA = a.Counters.Any(c => Normalize(c) == Normalize(b.Champ));

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Enfrentamiento " + Cap(a.Champ) + " vs " + Cap(b.Champ) + ":");
                if (aCountersB) sb.AppendLine("• Ventaja de matchup: " + Cap(a.Champ) + " suele tener ventaja directa sobre " + Cap(b.Champ) + ".");
                else if (bCountersA) sb.AppendLine("• Ventaja de matchup: " + Cap(b.Champ) + " suele tener ventaja directa sobre " + Cap(a.Champ) + ".");
                else sb.AppendLine("• Es un enfrentamiento de habilidad (skill matchup) donde define el early y los objetivos.");
                sb.AppendLine("• Contra " + Cap(a.Champ) + ": " + a.Tip);
                sb.AppendLine("• Contra " + Cap(b.Champ) + ": " + b.Tip);
                return sb.ToString().Trim();
            }

            if (found.Count == 1)
            {
                MatchupEntry e = found[0];
                return "Sobre " + Cap(e.Champ) + " (" + e.Role + "):\n• Mejores counters: " + string.Join(", ", e.Counters) + "\n• Consejo del matchup: " + e.Tip;
            }

            return null;
        }

        private static string DetectRole(string lower)
        {
            if (lower.Contains("jungla") || lower.Contains(" jg") || lower.EndsWith("jg") || lower.Contains("jungle")) return "Jungla";
            if (lower.Contains(" mid") || lower.StartsWith("mid") || lower.Contains("medio")) return "Mid";
            if (lower.Contains("adc") || lower.Contains("tirador") || lower.Contains(" bot")) return "ADC";
            if (lower.Contains("supp") || lower.Contains("soporte") || lower.Contains("apoyo")) return "Support";
            if (lower.Contains(" top") || lower.StartsWith("top")) return "Top";
            return null;
        }

        public static string TryAnswerMinecraft(string message)
        {
            string lower = Normalize(message);

            bool mentionsMc = lower.Contains("mine") || lower.Contains("minecraft") || lower.Contains("crafte") ||
                              lower.Contains("chunk") || lower.Contains("slime") || lower.Contains("nether") ||
                              lower.Contains("diamante") || lower.Contains("redstone") || lower.Contains("aldeano") ||
                              lower.Contains("encantamiento") || lower.Contains("shulker") || lower.Contains("beacon") ||
                              lower.Contains("faro") || lower.Contains("yunque") || lower.Contains("tolva") ||
                              lower.Contains("piston") || lower.Contains("pocion") || lower.Contains("ender");

            if (!mentionsMc) return null;

            // 1. Specific crafting recipes
            foreach (CraftEntry c in MinecraftCrafts)
            {
                foreach (string k in c.Keys)
                {
                    if (lower.Contains(Normalize(k)))
                    {
                        return "Crafteo en Minecraft — " + c.Name + ":\n" + c.Recipe;
                    }
                }
            }

            // 2. Chunks (Slime chunks, spawn chunks, chunk borders, chunk loading)
            if (lower.Contains("chunk") || lower.Contains("slime"))
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Guía rápida de Chunks en Minecraft:");
                sb.AppendLine("• Tamaño: Cada chunk mide 16×16 bloques de ancho y va desde Y = -64 hasta Y = 320.");
                sb.AppendLine("• Ver los bordes (Java): Pulsa F3 + G para mostrar las líneas amarillas/azules de cada chunk.");
                if (lower.Contains("slime"))
                {
                    sb.AppendLine("• Slime Chunks: Aprox. el 10% de los chunks generan slimes por debajo de Y = 40 (sin importar la luz). Puedes ubicarlos con la semilla en Chunkbase o minando túneles a Y = 11–30. Alternativa fácil: cazarlos en un Pantano de noche (mejor con luna llena, nunca en luna nueva).");
                }
                else
                {
                    sb.AppendLine("• Carga de chunks (Chunk Loader): En Java, los Spawn Chunks cercanos al punto inicial del mundo siempre cargan (radio reducido a 3×3 desde 1.20.5). También puedes mantener chunks cargados enviando un ítem o vagoneta por un portal del Nether cada 15 segundos.");
                    sb.AppendLine("• Distancia de simulación vs renderizado: Las granjas, hornos y cultivos solo avanzan dentro de la distancia de simulación (y los mobs aparecen entre 24 y 128 bloques del jugador).");
                }
                return sb.ToString().Trim();
            }

            // 3. Mining levels / ores
            if (lower.Contains("diamante") || lower.Contains("capa") || lower.Contains("minar") || lower.Contains("mineral") || lower.Contains("hierro") || lower.Contains("escombros"))
            {
                return "Mejores capas para minar en Minecraft (1.18+ / actual):\n" +
                       "• Diamante: Y = -58 o -59 (evita lava en -54 hacia abajo).\n" +
                       "• Netherite (Escombros Ancestrales): Y = 15 en el Nether (usa camas o TNT).\n" +
                       "• Hierro: Y = 16 bajo tierra o Y = 232 en picos de montañas altas.\n" +
                       "• Oro: Y = -16 (o cualquier altura en bioma Badlands/Mesa).\n" +
                       "• Redstone: Y = -59  |  Lapislázuli: Y = 0  |  Cobre: Y = 48  |  Carbón: Y = 96.";
            }

            // 4. Nether portals & coordinates
            if (lower.Contains("portal") || lower.Contains("nether"))
            {
                return "Portales del Nether (relación 8:1):\n" +
                       "• 1 bloque en el Nether equivale a 8 bloques en el Overworld.\n" +
                       "• Para enlazar portales exactos: toma tus coordenadas X y Z del Overworld, divídelas entre 8 (la altura Y no se divide) y construye el portal del Nether exactamente en esas coordenadas X/8 y Z/8.";
            }

            // 5. Villagers / farms
            if (lower.Contains("aldeano") || lower.Contains("granja"))
            {
                return "Tips rápidos de aldeanos y granjas en Minecraft:\n" +
                       "• Cambiar tradeo (ej. Reparación/Mending): quita y vuelve a poner el Atril antes de haber tradeado con él.\n" +
                       "• Granja de hierro (Java): 3 aldeanos asustados por 1 zombi (con cama y descanso breve), separados al menos 16 bloques de otras camas/gólems.\n" +
                       "• Granja de mobs: construye sobre océano o a +128 bloques de altura para que solo spawneen dentro de tu plataforma.";
            }

            if (lower.Contains("crafte"))
            {
                return "Puedo darte recetas exactas de Minecraft! Pregúntame por ejemplo: \"cómo craftear una tolva\", \"crafteo del observador\", \"mesa de encantamientos\", \"yunque\", \"netherite\", \"faro\" o \"maza\".";
            }

            return "Sé bastante de Minecraft! Pregúntame por crafteos (tolva, pistón, faro, observador, netherite, mesa de encantamientos...), dudas de chunks / slime chunks, mejores capas para minar o portales del Nether.";
        }

        private static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.ToLowerInvariant()
                .Replace("á", "a").Replace("é", "e").Replace("í", "i")
                .Replace("ó", "o").Replace("ú", "u").Replace("ü", "u");
        }

        private static string Cap(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return char.ToUpper(s[0]) + s.Substring(1);
        }
    }
}
