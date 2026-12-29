using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace MiAmorApp
{
    public static class KnowledgeBase
    {
        private static readonly HttpClient WikiHttp = CreateWikiClient();
        private static readonly JavaScriptSerializer WikiJson = new JavaScriptSerializer();

        private static HttpClient CreateWikiClient()
        {
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12; } catch { }
            HttpClient c = new HttpClient();
            c.Timeout = TimeSpan.FromSeconds(8);
            c.DefaultRequestHeaders.Add("User-Agent", "ForHoney/1.7.1 (Minecraft Helper)");
            return c;
        }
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
            new CraftEntry { Keys = new string[] { "maza", "mace", "nucleo pesado", "heavy core" }, Name = "Maza (Mace)", Recipe = "1 Núcleo pesado (Heavy Core, se obtiene en las Bóvedas Ominosas de las Trial Chambers) arriba + 1 Vara de Breeze (Breeze Rod) debajo." },
            new CraftEntry { Keys = new string[] { "cuerno", "cabra", "goat horn" }, Name = "Cómo conseguir un Cuerno de Cabra", Recipe = "1) Busca cabras en montañas nevadas (Picos helados / Laderas nevadas).\n2) Atrae una cabra con trigo y quédate quieto delante de un bloque sólido natural (tronco, piedra, mena de hierro/carbón/cobre/esmeralda o hielo compacto).\n3) Cuando la cabra baje la cabeza para embestirte, hazte a un lado para que choque contra el bloque: ¡soltará su cuerno!\n• Cada cabra puede soltar hasta 2 cuernos. Hay 8 sonidos distintos (4 de cabras normales y 4 raros de cabras gritonas). También aparecen en cofres de Puestos de Saqueadores." },
            new CraftEntry { Keys = new string[] { "elitro", "elytra", "alas" }, Name = "Cómo conseguir Elitros (Elytra)", Recipe = "1) Derrota al Ender Dragon y cruza el portal pequeño del End (End Gateway) con una Perla de Ender.\n2) Explora las End Cities hasta encontrar una con un Barco del End flotando.\n3) Dentro del barco (protegido por 1 Shulker) están los Elitros colgados en un marco.\n• Encántalos siempre con Irrompibilidad III y Reparación (Mending), y repáralos con Membranas de Phantom." },
            new CraftEntry { Keys = new string[] { "tridente", "trident" }, Name = "Cómo conseguir un Tridente", Recipe = "Los tridentes NO se craftean: los sueltan los Ahogados (Drowned) que aparecen llevando uno en la mano en océanos y ríos.\n• En Java Edition solo tienen ~8.5% de probabilidad de soltarlo (sube hasta 11.5% con Saqueo III).\n• Mejores encantamientos: Lealtad III (regresa solo), Empalamiento V, Conductividad (rayos en tormenta) o Propulsión/Riptide III (volar en lluvia/agua)." },
            new CraftEntry { Keys = new string[] { "totem", "tótem", "inmortalidad" }, Name = "Cómo conseguir el Tótem de Inmortalidad", Recipe = "Los sueltan los Evocadores (Evokers):\n• En las Mansiones del Bosque (Woodland Mansion), o\n• Mucho más fácil: iniciando una Invasión (Raid) en una aldea tras beber una Botella Ominosa (de un capitán saqueador). Llévalo en la mano secundaria para revivir automáticamente si mueres." },
            new CraftEntry { Keys = new string[] { "conducto", "corazon del mar", "corazón del mar", "conduit" }, Name = "Corazón del Mar y Conducto", Recipe = "• Corazón del Mar: encuéntralo en Tesoros Enterrados usando mapas de naufragios o ruinas oceánicas (cava en X=9, Z=9 dentro del chunk del tesoro).\n• Conducto: 8 Caparazones de Nautilo alrededor + 1 Corazón del Mar en el centro. Rodéalo bajo el agua con un marco de prismarina para respirar, ver y minar rápido bajo el agua." },
            new CraftEntry { Keys = new string[] { "esponja", "sponge" }, Name = "Cómo conseguir Esponjas", Recipe = "Se consiguen en Monumentos Oceánicos (salas de esponjas o matando a los 3 Guardianes Ancianos).\n• Para secar esponjas mojadas: mételas en un horno o simplemente colócalas en el Nether (se secan al instante)." },
            new CraftEntry { Keys = new string[] { "wither", "estrella del nether", "cabeza de wither" }, Name = "Cómo invocar al Wither y conseguir la Estrella del Nether", Recipe = "1) Consigue 3 Cráneos de Esqueleto Wither en Fortalezas del Nether (usa Saqueo III).\n2) Coloca 4 bloques de Arena de Almas o Tierra de Almas en forma de T y pon los 3 cráneos encima.\n3) Al derrotarlo suelta la Estrella del Nether (necesaria para craftear el Faro/Beacon)." },
            new CraftEntry { Keys = new string[] { "warden", "ciudad antigua", "ancient city", "sculk" }, Name = "Warden y Ciudad Antigua", Recipe = "Se encuentra bajo montañas altas alrededor de Y = -51.\n• Usa lana o agáchate (Shift) para no activar sensores/chilladores de Sculk (al cuarto aviso aparece el Warden).\n• Lleva bolas de nieve para distraerlo, azada para romper bloques de Sculk y busca los cofres con el encantamiento Sigilo Veloz (Swift Sneak)." },
            new CraftEntry { Keys = new string[] { "curar aldeano", "aldeano zombi", "aldeano zombie" }, Name = "Cómo curar un Aldeano Zombi (descuentos enormes)", Recipe = "1) Lánzale una Poción arrojadiza de Debilidad (Ojo de araña fermentado + pólvora).\n2) Dale una Manzana Dorada (clic derecho).\n3) Empezará a temblar con partículas rojas; protégelo del sol y en 2–5 minutos volverá a ser aldeano con precios súper baratos." },
            new CraftEntry { Keys = new string[] { "armadillo", "armadura de lobo", "lobo", "perro" }, Name = "Armadillo y Armadura de Lobo", Recipe = "• Los armadillos aparecen en Sabanas y Badlands.\n• Usa un Pincel (1 pluma + 1 lingote de cobre + 1 palo) sobre un armadillo para sacarle Escamas de Armadillo sin hacerle daño.\n• Crafteo de Armadura de Lobo: 6 Escamas de Armadillo en forma de H/silla en la mesa de crafteo." },
            new CraftEntry { Keys = new string[] { "sniffer", "olfateador", "huevo de sniffer" }, Name = "Cómo conseguir al Sniffer", Recipe = "Usa un Pincel sobre Arena Sospechosa en Ruinas Oceánicas cálidas para encontrar un Huevo de Sniffer.\n• Pon el huevo sobre un bloque de Musgo (eclosiona en 10 min en lugar de 20 min). Al crecer desentierra semillas antiguas." },
            new CraftEntry { Keys = new string[] { "ajolote", "axolotl" }, Name = "Cómo conseguir un Ajolote", Recipe = "Aparecen en Cuevas Frondosas (Lush Caves) en agua sobre bloques de arcilla.\n• Recógelo con un Cubo de Agua y reprodúcelos con Cubos de Peces Tropicales." },
            new CraftEntry { Keys = new string[] { "etiqueta", "name tag", "silla de montar", "montura" }, Name = "Etiquetas de nombre y Sillas de montar", Recipe = "• Etiqueta de nombre (Name Tag): tradeo nivel Maestro con un aldeano Bibliotecario (20 esmeraldas), pescando o en cofres de mazmorras/minas.\n• Silla de montar: tradeo con Peletero (Leatherworker), pescando, en cofres de fortalezas/templos o matando Devastadores." },
            new CraftEntry { Keys = new string[] { "disco", "musica", "música", "jukebox", "tocadiscos" }, Name = "Cómo conseguir Discos de Música", Recipe = "Haz que un Esqueleto mate a un Creeper con una flecha (bájale vida al Creeper primero): soltará un disco aleatorio. También hay discos especiales en Bastiones (Pigstep), Ciudades Antiguas (5) y Trial Chambers (Creator/Precipice)." },
            new CraftEntry { Keys = new string[] { "pocion", "poción", "pociones", "alquimia", "verruga" }, Name = "Recetas clave de Pociones en Minecraft", Recipe = "Base (Poción Rara): Botella de agua + Verruga del Nether.\n• Curación: + Sandía reluciente  |  Regeneración: + Lágrima de Ghast\n• Fuerza: + Polvo de Blaze  |  Velocidad: + Azúcar\n• Resistencia al fuego: + Crema de Magma  |  Respiración acuática: + Pez globo\n• Visión nocturna: + Zanahoria dorada (+ Ojo fermentado = Invisibilidad)\n• Caída lenta: + Membrana de Phantom  |  Debilidad: Agua + Ojo fermentado\n• Modificadores: + Redstone (más tiempo), + Piedra luminosa (nivel II), + Pólvora (arrojadiza)." },
            new CraftEntry { Keys = new string[] { "reparacion", "reparación", "mending", "fortuna", "toque de seda", "encantamiento", "encantar" }, Name = "Mejores Encantamientos en Minecraft", Recipe = "• Reparación (Mending): no sale en mesa; consíguelo poniendo y quitando un Atril frente a un aldeano sin tradeos hasta que ofrezca el libro.\n• Pico principal: Eficiencia V + Irrompibilidad III + Reparación + Fortuna III (y otro con Toque de Seda).\n• Armadura: Protección IV + Irrompibilidad III + Reparación (+ Caída de Pluma IV en botas, Respiración III en casco).\n• Espada: Filo V + Saqueo III + Aspecto Ígneo II + Irrompibilidad III + Reparación." }
        };

        public static string DetectRecentGameTopic(List<ChatMessage> history)
        {
            if (history == null || history.Count == 0) return null;
            int checkedCount = 0;
            for (int i = history.Count - 1; i >= 0 && checkedCount < 6; i--)
            {
                ChatMessage m = history[i];
                if (m == null || string.IsNullOrWhiteSpace(m.Content)) continue;
                // Skip the default welcome message because it mentions both LoL and Minecraft
                if (m.Role == "assistant" && m.Content.Contains("asistente de For honey")) continue;

                checkedCount++;
                string lower = Normalize(m.Content);
                bool isMc = IsMinecraftQuestion(lower) || lower.Contains("minecraft wiki") || lower.Contains("overworld") || lower.Contains("bedrock");
                bool isLol = IsLolQuestion(lower);

                if (isMc && !isLol) return "minecraft";
                if (isLol && !isMc) return "lol";
            }
            return null;
        }

        public static bool IsLolQuestion(string lower)
        {
            if (lower.Contains("lol") || lower.Contains("league") || lower.Contains("campeon") ||
                lower.Contains("matchup") || lower.Contains("jungla") || lower.Contains("parche") ||
                lower.Contains("counter") || lower.Contains("riot") || lower.Contains("tier"))
            {
                return true;
            }
            foreach (MatchupEntry e in LolCounters)
            {
                if (Regex.IsMatch(lower, @"\b" + Regex.Escape(Normalize(e.Champ)) + @"\b")) return true;
            }
            return false;
        }

        public static string TryAnswerLol(string message, LolPatchData lolData)
        {
            return TryAnswerLol(message, lolData, false);
        }

        public static string TryAnswerLol(string message, LolPatchData lolData, bool assumeLolContext)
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

            // Best champs / tier list by role (also activates on follow-up questions when active topic is LoL!)
            bool asksLol = assumeLolContext || lower.Contains("lol") || lower.Contains("league") || lower.Contains("campeon") || lower.Contains("tier") || lower.Contains("meta") || lower.Contains("mejores");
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
                    if (Regex.IsMatch(lower, @"\b" + Regex.Escape(Normalize(e.Champ)) + @"\b"))
                    {
                        return Cap(e.Champ) + " (" + e.Role + "):\n• Counters fuertes: " + string.Join(", ", e.Counters) + "\n• Tip: " + e.Tip;
                    }
                }

                if (!assumeLolContext && (lower.Contains("lol") || lower.Contains("meta") || lower.Contains("tier")))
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

        public static string TryAnswerMinecraftLocal(string message, bool assumeMinecraftContext)
        {
            string lower = Normalize(message);

            // 1. Specific crafting / obtaining entries (always check even if word "minecraft" wasn't repeated)
            foreach (CraftEntry c in MinecraftCrafts)
            {
                foreach (string k in c.Keys)
                {
                    if (lower.Contains(Normalize(k)))
                    {
                        return c.Name + ":\n" + c.Recipe;
                    }
                }
            }

            bool mentionsMc = assumeMinecraftContext || IsMinecraftQuestion(lower);
            if (!mentionsMc) return null;

            // 2. Build height & world limits (altura máxima/mínima de construcción, techo, bedrock, nivel del mar)
            if (lower.Contains("altura") || lower.Contains("construc") || lower.Contains("limite") ||
                lower.Contains("techo") || lower.Contains("nivel del mar") || lower.Contains("bedrock") ||
                lower.Contains("hasta donde") || lower.Contains("capas del mundo"))
            {
                return "Límites de altura y construcción en Minecraft (1.18+ / actual):\n" +
                       "• Overworld (mundo normal): puedes construir desde Y = -64 hasta Y = 319 (el límite máximo es Y = 320, 384 bloques de altura total).\n" +
                       "• Referencias útiles: Bedrock en Y = -64 a -60  |  Nivel del mar en Y = 63  |  Nubes en Y = 192.\n" +
                       "• Nether: de Y = 0 a Y = 255 (el techo de bedrock está en Y = 127; en Java Edition puedes subir y construir arriba del techo hasta Y = 255, en Bedrock Edition no).\n" +
                       "• El End: de Y = 0 a Y = 255.";
            }

            // 3. Chunks (Slime chunks, spawn chunks, chunk borders, chunk loading)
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
                    sb.AppendLine("• Carga de chunks (Chunk Loader): En Java, los Spawn Chunks cercanos al punto inicial del mundo siempre cargan (radio 3×3 desde 1.20.5). También puedes mantener chunks cargados enviando un ítem o vagoneta por un portal del Nether cada 15 segundos.");
                    sb.AppendLine("• Distancia de simulación vs renderizado: Las granjas, hornos y cultivos solo avanzan dentro de la distancia de simulación (y los mobs aparecen entre 24 y 128 bloques del jugador).");
                }
                return sb.ToString().Trim();
            }

            // 4. Mining levels / ores
            if (lower.Contains("diamante") || lower.Contains("capa") || lower.Contains("minar") || lower.Contains("mineral") || lower.Contains("hierro") || lower.Contains("escombros"))
            {
                return "Mejores capas para minar en Minecraft (1.18+ / actual):\n" +
                       "• Diamante: Y = -58 o -59 (evita lava en -54 hacia abajo).\n" +
                       "• Netherite (Escombros Ancestrales): Y = 15 en el Nether (usa camas o TNT).\n" +
                       "• Hierro: Y = 16 bajo tierra o Y = 232 en picos de montañas altas.\n" +
                       "• Oro: Y = -16 (o cualquier altura en bioma Badlands/Mesa).\n" +
                       "• Redstone: Y = -59  |  Lapislázuli: Y = 0  |  Cobre: Y = 48  |  Carbón: Y = 96.";
            }

            // 5. Nether portals & coordinates
            if (lower.Contains("portal") || lower.Contains("nether"))
            {
                return "Portales del Nether (relación 8:1):\n" +
                       "• 1 bloque en el Nether equivale a 8 bloques en el Overworld.\n" +
                       "• Para enlazar portales exactos: toma tus coordenadas X y Z del Overworld, divídelas entre 8 (la altura Y no se divide) y construye el portal del Nether exactamente en esas coordenadas X/8 y Z/8.";
            }

            // 6. Villagers / farms
            if (lower.Contains("aldeano") || lower.Contains("granja"))
            {
                return "Tips rápidos de aldeanos y granjas en Minecraft:\n" +
                       "• Cambiar tradeo (ej. Reparación/Mending): quita y vuelve a poner el Atril antes de haber tradeado con él.\n" +
                       "• Granja de hierro (Java): 3 aldeanos asustados por 1 zombi (con cama y descanso breve), separados al menos 16 bloques de otras camas/gólems.\n" +
                       "• Granja de mobs: construye sobre océano o a +128 bloques de altura para que solo spawneen dentro de tu plataforma.";
            }

            // 7. Day/night cycle & ticks
            if ((lower.Contains("dura") && (lower.Contains("dia") || lower.Contains("noche"))) || lower.Contains("ciclo") || lower.Contains("tick"))
            {
                return "Duración del día y tiempo en Minecraft:\n" +
                       "• Un día completo dura 20 minutos reales (24 000 ticks, a 20 ticks por segundo).\n" +
                       "• Día: 10 min  |  Atardecer: 1.5 min  |  Noche: 7 min  |  Amanecer: 1.5 min.\n" +
                       "• Puedes dormir a partir del tick 12 542 (o en cualquier momento durante una tormenta eléctrica).";
            }

            // 8. Mob spawning & lighting
            if (lower.Contains("spawn") || lower.Contains("ilumin") || lower.Contains("antorcha") ||
                lower.Contains("luz") || lower.Contains("aparec") || lower.Contains("aparez") ||
                lower.Contains("monstruo") || lower.Contains("hostil"))
            {
                return "Reglas de aparición de mobs hostiles en Minecraft (1.18+):\n" +
                       "• Los mobs hostiles comunes solo aparecen con nivel de luz 0 (antes era 7), así que basta con luz ≥ 1 para evitar que aparezcan.\n" +
                       "• Distancia: aparecen entre 24 y 128 bloques del jugador, y desaparecen al instante al alejarte más de 128 bloques.\n" +
                       "• Tampoco aparecen sobre losas inferiores, vidrio, hojas, alfombras o botones.";
            }

            // 9. Ender Dragon & Stronghold
            if (lower.Contains("dragon") || lower.Contains("stronghold") || lower.Contains("fortaleza del end") || lower.Contains("portal del end"))
            {
                return "Cómo llegar al End y vencer al Ender Dragon:\n" +
                       "• Lanza Ojos de Ender (Perla de Ender + Polvo de Blaze) y síguelos hasta que bajen hacia el suelo: ahí está la Fortaleza (Stronghold) con el portal (necesitas hasta 12 Ojos de Ender).\n" +
                       "• En el End: rompe primero todos los Cristales del End en las torres (lleva arco/nieve y bloques o cubos de agua). Cuando baje al centro, golpéalo con espada o usa camas (poniendo un bloque delante para no morir por la explosión).";
            }

            // 10. Trial Chambers
            if (lower.Contains("trial") || lower.Contains("boveda") || lower.Contains("camara de prueba") || lower.Contains("llave de prueba") || lower.Contains("breeze"))
            {
                return "Cámaras de Pruebas (Trial Chambers — 1.21+):\n" +
                       "• Se generan bajo tierra entre Y = -40 y Y = -20; puedes comprar un mapa de explorador a un aldeano Cartógrafo nivel Oficial.\n" +
                       "• Los generadores sueltan Llaves de Prueba para abrir Bóvedas.\n" +
                       "• Si bebes una Botella Ominosa (de un Capitán Saqueador) activas Pruebas Ominosas, que dan Llaves Ominosas para las Bóvedas Ominosas (donde sale el Núcleo Pesado para craftear la Maza).";
            }

            return null;
        }

        public static bool IsMinecraftQuestion(string lower)
        {
            return lower.Contains("mine") || lower.Contains("minecraft") || lower.Contains("crafte") ||
                   lower.Contains("chunk") || lower.Contains("slime") || lower.Contains("nether") ||
                   lower.Contains("diamante") || lower.Contains("redstone") || lower.Contains("aldeano") ||
                   lower.Contains("encantamiento") || lower.Contains("shulker") || lower.Contains("beacon") ||
                   lower.Contains("faro") || lower.Contains("yunque") || lower.Contains("tolva") ||
                   lower.Contains("piston") || lower.Contains("pocion") || lower.Contains("ender") ||
                   lower.Contains("cuerno") || lower.Contains("elitro") || lower.Contains("tridente") ||
                   lower.Contains("warden") || lower.Contains("wither") || lower.Contains("bioma") ||
                   lower.Contains("mob") || lower.Contains("bloque") || lower.Contains("bedrock") ||
                   lower.Contains("overworld") || lower.Contains("stronghold") || lower.Contains("trial");
        }

        public static Task<string> TryAnswerMinecraftAsync(string message)
        {
            return TryAnswerMinecraftAsync(message, false);
        }

        public static async Task<string> TryAnswerMinecraftAsync(string message, bool assumeMinecraftContext)
        {
            string local = TryAnswerMinecraftLocal(message, assumeMinecraftContext);
            if (local != null) return local;

            string lower = Normalize(message);
            if (!assumeMinecraftContext && !IsMinecraftQuestion(lower)) return null;

            // Consulta automática en vivo a la Wiki oficial de Minecraft en español (¡sin necesidad de API key!)
            string wiki = await TrySearchMinecraftWikiAsync(message);
            if (!string.IsNullOrWhiteSpace(wiki)) return wiki;

            if (assumeMinecraftContext) return null;
            return "Pregúntame algo más específico de Minecraft (por ejemplo: altura máxima, cómo conseguir cuerno de cabra, elitros, tridente, tótem, crafteos, pociones, encantamientos, chunks o capas de minería).";
        }

        private static async Task<string> TrySearchMinecraftWikiAsync(string rawMessage)
        {
            try
            {
                string q = Normalize(rawMessage);
                // Correcciones rápidas de errores comunes al escribir
                q = q.Replace("construcion", "construccion")
                     .Replace("encantamieto", "encantamiento")
                     .Replace("diamnte", "diamante")
                     .Replace("pociones", "pocion")
                     .Replace("aldeanos", "aldeano");
                q = Regex.Replace(q, @"\b(como|cual|cuales|cuanto|cuantos|donde|cuando|porque|puedo|puede|consigo|conseguir|hacer|hago|craftear|crafteo|se|hace|un|una|unos|unas|el|la|los|las|de|del|en|para|sobre|que|es|son|esta|estan|hay|dime|explicame|minecraft|mine|por|favor|y)\b", " ");
                q = Regex.Replace(q, @"[^a-z0-9 ]", " ");
                q = Regex.Replace(q, @"\s+", " ").Trim();
                if (q.Length < 2) return null;

                string title = await FindWikiTitleAsync(q);
                if (string.IsNullOrWhiteSpace(title)) return null;

                string extractUrl = "https://es.minecraft.wiki/api.php?action=query&prop=extracts&exintro=1&explaintext=1&exchars=560&titles=" + Uri.EscapeDataString(title) + "&format=json";
                string eJson = await WikiHttp.GetStringAsync(extractUrl);
                Dictionary<string, object> eRoot = J.D(WikiJson.DeserializeObject(eJson));
                Dictionary<string, object> pages = J.C(J.C(eRoot, "query"), "pages");
                if (pages == null) return null;

                foreach (KeyValuePair<string, object> kv in pages)
                {
                    string extract = J.S(J.D(kv.Value), "extract").Trim();
                    if (extract.Length > 20)
                    {
                        return title + " (Minecraft Wiki):\n" + extract;
                    }
                }
            }
            catch { }
            return null;
        }

        private static async Task<string> FindWikiTitleAsync(string query)
        {
            string searchUrl = "https://es.minecraft.wiki/api.php?action=query&list=search&srinfo=suggestion&srsearch=" + Uri.EscapeDataString(query) + "&srlimit=3&format=json";
            string sJson = await WikiHttp.GetStringAsync(searchUrl);
            Dictionary<string, object> sRoot = J.D(WikiJson.DeserializeObject(sJson));
            Dictionary<string, object> queryObj = J.C(sRoot, "query");
            List<object> hits = J.A(queryObj != null && queryObj.ContainsKey("search") ? queryObj["search"] : null);
            if (hits.Count > 0)
            {
                return J.S(J.D(hits[0]), "title");
            }

            // Si no hubo resultados (ej. falta de ortografía), usa la sugerencia automática de MediaWiki
            Dictionary<string, object> sInfo = J.C(queryObj, "searchinfo");
            string suggestion = J.S(sInfo, "suggestion");
            if (!string.IsNullOrWhiteSpace(suggestion) && !suggestion.Equals(query, StringComparison.OrdinalIgnoreCase))
            {
                string retryUrl = "https://es.minecraft.wiki/api.php?action=query&list=search&srsearch=" + Uri.EscapeDataString(suggestion) + "&srlimit=1&format=json";
                string rJson = await WikiHttp.GetStringAsync(retryUrl);
                Dictionary<string, object> rRoot = J.D(WikiJson.DeserializeObject(rJson));
                Dictionary<string, object> rQuery = J.C(rRoot, "query");
                List<object> rHits = J.A(rQuery != null && rQuery.ContainsKey("search") ? rQuery["search"] : null);
                if (rHits.Count > 0) return J.S(J.D(rHits[0]), "title");
            }

            return null;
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
