// Separa musica de todo o resto (videos, chamadas, avisos, jogos). Na duvida, a resposta e "nao e musica".
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Media.Imaging;

namespace BarraLateral
{
    // O que um titulo de janela ou de aba diz. Certeza: 0 nao e musica, 1 so se um catalogo confirmar, 2 e musica
    public class Palpite { public int Certeza; public bool Video, Contra, Toca; public string Exe = "", Titulo = "", Artista = "", Fonte = "", Aba = "", Bruto = ""; }

    [DataContract] public class Faixa { [DataMember] public string artistName, trackName, collectionName, artworkUrl100, kind; }
    [DataContract] public class Faixas { [DataMember] public Faixa[] results; }

    public static class Reconhece
    {
        public static readonly Dictionary<string, string> Navegadores = new Dictionary<string, string> { { "firefox.exe", "Firefox" }, { "chrome.exe", "Chrome" }, { "msedge.exe", "Edge" }, { "brave.exe", "Brave" }, { "opera.exe", "Opera" }, { "vivaldi.exe", "Vivaldi" }, { "zen.exe", "Zen" }, { "librewolf.exe", "LibreWolf" }, { "waterfox.exe", "Waterfox" }, { "floorp.exe", "Floorp" }, { "arc.exe", "Arc" }, { "thorium.exe", "Thorium" }, { "chromium.exe", "Chromium" }, { "comet.exe", "Comet" } };
        // Programas que so tocam musica. "true": o titulo vem como Artista - Musica
        static readonly Dictionary<string, KeyValuePair<string, bool>> programas = Programas();
        static Dictionary<string, KeyValuePair<string, bool>> Programas()
        {
            Dictionary<string, KeyValuePair<string, bool>> d = new Dictionary<string, KeyValuePair<string, bool>>(); string[] l = { "spotify.exe|Spotify|a", "deezer.exe|Deezer|t", "tidal.exe|TIDAL|t", "tidalplayer.exe|TIDAL|t", "amazon music.exe|Amazon Music|t", "applemusic.exe|Apple Music|t", "itunes.exe|iTunes|t", "foobar2000.exe|foobar2000|a", "aimp.exe|AIMP|a", "musicbee.exe|MusicBee|t", "winamp.exe|Winamp|a", "mediamonkey.exe|MediaMonkey|a", "mediamonkeyengine.exe|MediaMonkey|a", "clementine.exe|Clementine|a", "strawberry.exe|Strawberry|a", "youtube music.exe|YouTube Music|t", "youtube-music.exe|YouTube Music|t", "cider.exe|Cider|t", "qobuz.exe|Qobuz|t", "plexamp.exe|Plexamp|a", "dopamine.exe|Dopamine|a", "soundcloud.exe|SoundCloud|t" };
            foreach (string s in l) { string[] p = s.Split('|'); d[p[0]] = new KeyValuePair<string, bool>(p[1], p[2] == "a"); } return d;
        }
        // Tocadores que abrem de tudo: so contam com um arquivo de audio no titulo
        static readonly HashSet<string> mistos = new HashSet<string> { "vlc.exe", "mpc-hc64.exe", "mpc-hc.exe", "mpc-be64.exe", "mpv.exe", "potplayermini64.exe", "wmplayer.exe", "smplayer.exe" };
        static readonly Regex AUDIO = new Regex(@"\.(mp3|flac|m4a|aac|ogg|opus|wav|wma|ape|alac|aiff?)\b", RegexOptions.IgnoreCase), CONTADOR = new Regex(@"^\(\d+\+?\)\s*"), GRUPOS = new Regex(@"[\(\[\{【][^\)\]\}】]*[\)\]\}】]"), FEAT = new Regex(@"\s(ft|feat|featuring|part|prod)\b\.?.*$", RegexOptions.IgnoreCase), SOM = new Regex(@"\s[-–—]\s[^-–—]*\b(playing audio|audio playing|(reproduzindo|tocando|emitindo) (o )?[áa]udio|[áa]udio (est[áa] )?(sendo reproduzido|em reprodu[çc][ãa]o|tocando)|reprodu[çc][ãa]o de [áa]udio|reproduciendo audio)\b.*$", RegexOptions.IgnoreCase);
        static readonly Regex FORTE = new Regex(@"\b(official (music )?(video|audio|lyrics?|visuali[sz]er|mv)|official hd video|music video|lyrics?( video)?|visuali[sz]er|(clipe|[áa]udio|v[íi]deo|videoclipe|lyric) oficial|clipe oficial|letra( oficial)?|(audio|audio oficial))\b", RegexOptions.IgnoreCase);
        static readonly Regex CONTRA = new Regex(@"\b(trailer|teaser|gameplay|walkthrough|let'?s play|react(s|ion|ing)?|reagindo|reage|rea[çc][ãa]o|podcast|podpah|flow|epis[óo]dio|episode|ep\.? ?\d+|cap[íi]tulo|tutorial|como (fazer|tocar|usar)|how to|aula|curso|explained|explicad[oa]|an[áa]lise|analysis|review|unboxing|not[íi]cias?|news|jornal|entrevista|interview|document[áa]rio|documentary|vlog|stream|speedrun|patch notes|gols|melhores momentos|highlights|karaok[êe]|guitar lesson|cover tutorial|making of|behind the scenes|bastidores|ranking|top \d+|tier list|jogo completo|filme completo|full movie|dublado|legendado|asmr|shorts)\b", RegexOptions.IgnoreCase);
        // Paginas que tambem fazem som, mas nao sao musica
        static readonly Regex VIDEO = new Regex(@"(^Netflix$| [-|–] Netflix$|Twitch$|Prime Video|Disney\+|\bHBO ?Max\b|\| Max$|Globoplay|TikTok|Instagram|Facebook|Reddit| / X$|\bMeet\b|^Meet [-–]|Zoom|Microsoft Teams|\| Teams|Discord|WhatsApp|Telegram|\bKick\b|Vimeo|Crunchyroll|Dailymotion|Paramount\+|Pluto TV|Bilibili|Rumble|Udemy|Hotmart|Coursera|Google Classroom)", RegexOptions.IgnoreCase);

        public static bool Navegador(string exe) { return Navegadores.ContainsKey(exe); }
        public static bool Tocador(string exe) { return programas.ContainsKey(exe) || mistos.Contains(exe); }
        public static bool SoMusica(string exe) { return programas.ContainsKey(exe); }
        public static string NomeDe(string exe) { KeyValuePair<string, bool> p; string n; return programas.TryGetValue(exe, out p) ? p.Key : Navegadores.TryGetValue(exe, out n) ? n : ""; }

        // O navegador marca no nome da aba qual delas esta com som. Devolve o titulo sem a marca, ou nulo se ela esta quieta
        public static string AbaComSom(string nome) { if (string.IsNullOrEmpty(nome)) return null; Match m = SOM.Match(nome); return m.Success ? nome.Substring(0, m.Index).Trim() : null; }

        public static string SemNavegador(string t)
        {
            foreach (string s in new[] { " — ", " - ", " – " }) { int k = t.LastIndexOf(s, StringComparison.Ordinal); if (k <= 0) continue; string f = t.Substring(k + s.Length); foreach (string n in Navegadores.Values) if (f.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0) return t.Substring(0, k); } return t;
        }
        static bool Tira(ref string t, params string[] fins) { foreach (string f in fins) if (t.EndsWith(f, StringComparison.OrdinalIgnoreCase)) { t = t.Substring(0, t.Length - f.Length).Trim(); return true; } return false; }
        static bool Partir(string t, string sep, bool artistaAntes, Palpite p) { int k = t.IndexOf(sep, StringComparison.OrdinalIgnoreCase); if (k < 1 || k + sep.Length >= t.Length) { p.Titulo = t; return false; } string a = t.Substring(0, k).Trim(), b = t.Substring(k + sep.Length).Trim(); p.Artista = artistaAntes ? a : b; p.Titulo = artistaAntes ? b : a; return true; }
        static Palpite Sim(Palpite p, int certeza, string fonte) { p.Certeza = certeza; p.Fonte = fonte; return p; }

        // So pelo titulo, sem internet
        public static Palpite Titulo(string exe, string titulo)
        {
            Palpite p = new Palpite(); string t = (titulo ?? "").Replace("\u200e", "").Replace("\u200b", "").Replace("\u202a", "").Replace("\u202c", "").Trim(); KeyValuePair<string, bool> pr;
            if (programas.TryGetValue(exe, out pr))
            {
                t = Regex.Replace(t, @"\s*[\[\(-]?\s*(foobar2000|AIMP|MusicBee|Winamp|Deezer|TIDAL|YouTube Music|Qobuz|Apple Music|Cider)[^\]]*\]?$", "", RegexOptions.IgnoreCase).Trim(); p.Aba = t; if (t == "" || !Partir(t, " - ", pr.Value, p) && !Partir(t, " – ", pr.Value, p)) return p; return Sim(p, 2, pr.Key);
            }
            if (mistos.Contains(exe)) { Match m = AUDIO.Match(t); if (!m.Success) return p; t = t.Substring(0, m.Index); int b = Math.Max(t.LastIndexOf('\\'), t.LastIndexOf('/')); if (b >= 0) t = t.Substring(b + 1); t = Regex.Replace(t, @"^\d{1,3}[\s._-]+", ""); p.Aba = t; Partir(t, " - ", true, p); return Sim(p, 2, "Arquivo de música"); }
            if (!Navegador(exe)) return p;

            t = CONTADOR.Replace(SemNavegador(t), "").TrimStart('▶', '►', ' '); p.Aba = t; if (t == "") return p;
            if (Tira(ref t, " - YouTube Music", " | YouTube Music")) { if (t == "" || t == "YouTube Music") return p; p.Titulo = t; return Sim(p, 2, "YouTube Music"); }
            if (Tira(ref t, " - Deezer", " | Deezer")) { if (!Partir(t, " - ", false, p)) return p; return Sim(p, 2, "Deezer"); }
            if (Tira(ref t, " - TIDAL", " | TIDAL", " on TIDAL")) { if (!Partir(t, " - ", false, p) && !Partir(t, " by ", false, p)) return p; return Sim(p, 2, "TIDAL"); }
            if (Tira(ref t, " | Listen online for free on SoundCloud", " | Free Listening on SoundCloud", " | SoundCloud", " - SoundCloud")) { if (t.StartsWith("Stream ")) t = t.Substring(7); if (!Partir(t, " by ", false, p)) return p; return Sim(p, 2, "SoundCloud"); }
            if (Tira(ref t, " on Apple Music", " - Apple Music", " – Apple Music")) { if (!Partir(t, " by ", false, p) && !Partir(t, " - ", false, p)) return p; return Sim(p, 1, "Apple Music"); }
            if (Tira(ref t, " | Amazon Music", " - Amazon Music", " on Amazon Music")) { if (!Partir(t, " by ", false, p) && !Partir(t, " - ", false, p)) return p; return Sim(p, 1, "Amazon Music"); }
            if (Tira(ref t, " | Bandcamp")) { if (!Partir(t, " | ", false, p) && !Partir(t, ", by ", false, p)) return p; return Sim(p, 1, "Bandcamp"); }
            if (Tira(ref t, " - YouTube"))
            {
                p.Video = true; p.Fonte = "YouTube"; p.Bruto = t; p.Exe = exe; bool forte = FORTE.IsMatch(t); if (CONTRA.IsMatch(t)) { p.Contra = true; return p; } string limpo = Limpar(t); if (!Partir(limpo, " - ", true, p) && !Partir(limpo, " – ", true, p) && !Partir(limpo, " | ", true, p)) { if (!forte) return p; return Sim(p, 1, "YouTube"); }
                return Sim(p, forte ? 2 : 1, "YouTube");
            }
            if (VIDEO.IsMatch(t)) { p.Video = true; return p; }
            if (t.IndexOf("Spotify", StringComparison.OrdinalIgnoreCase) < 0) foreach (string s in new[] { " • ", " · " }) if (Partir(t, s, false, p)) return Sim(p, 1, "Spotify"); // o Spotify na web mostra Musica • Artista enquanto toca
            p.Titulo = ""; return p;
        }

        // ---------- Comparacao com o catalogo ----------
        public static string Limpar(string t) { t = GRUPOS.Replace(t, " "); t = FORTE.Replace(t, " "); t = Regex.Replace(t, @"\b(4k|hd|hq|remaster(ed|izado)?( \d{4})?|\d{4} remaster(ed)?)\b", " ", RegexOptions.IgnoreCase); return Regex.Replace(t, @"\s+", " ").Trim(' ', '-', '|', '–', '"'); }
        static List<string> Palavras(string t)
        {
            StringBuilder b = new StringBuilder(); foreach (char c in (t ?? "").ToLowerInvariant().Normalize(NormalizationForm.FormD)) { if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark || c == '\'' || c == '’') continue; b.Append(char.IsLetterOrDigit(c) ? c : ' '); }
            return new List<string>(b.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        }
        static double Tem(List<string> todas, List<string> quais) { if (quais.Count == 0) return 0; int n = 0; foreach (string q in quais) if (todas.Contains(q)) n++; return (double)n / quais.Count; }
        // A faixa do catalogo e mesmo esta? Precisa bater o artista, o nome, e sobrar pouco no titulo
        public static bool Bate(string titulo, Faixa f)
        {
            if (f == null || string.IsNullOrEmpty(f.artistName) || string.IsNullOrEmpty(f.trackName)) return false; List<string> t = Palavras(Limpar(titulo)), art = Palavras(Regex.Split(f.artistName, @"\s*(,|&| x | e | and | feat)\s*", RegexOptions.IgnoreCase)[0]), nome = Palavras(FEAT.Replace(Limpar(f.trackName), "")), tudo = Palavras(f.artistName + " " + f.trackName);
            if (t.Count == 0 || nome.Count == 0) return false; return Tem(t, art) >= .99 && Tem(t, nome) >= .8 && Tem(tudo, t) >= .7;
        }

        class Visto { public DateTime Quando; public Faixa F; public BitmapSource Capa; public bool Pronto, Falhou; }
        static readonly Dictionary<string, Visto> vistos = new Dictionary<string, Visto>(); static readonly object trava = new object();
        // Pergunta ao catalogo em segundo plano. Nulo: ainda sem resposta. A capa fica guardada so para as ultimas musicas
        static Visto Catalogo(string busca)
        {
            if (!Tema.C.MusicaWeb) return new Visto { Pronto = true, Falhou = true }; string k = string.Join(" ", Palavras(busca).ToArray()); if (k == "") return new Visto { Pronto = true };
            lock (trava)
            {
                Visto v; if (vistos.TryGetValue(k, out v) && !(v.Falhou && (DateTime.Now - v.Quando).TotalSeconds > 60)) { v.Quando = v.Pronto && !v.Falhou ? DateTime.Now : v.Quando; return v; }
                v = new Visto(); v.Quando = DateTime.Now; vistos[k] = v; while (vistos.Count > 12) { string velho = null; DateTime d = DateTime.MaxValue; foreach (KeyValuePair<string, Visto> x in vistos) if (x.Key != k && x.Value.Quando < d) { d = x.Value.Quando; velho = x.Key; } if (velho == null) break; vistos.Remove(velho); }
                Visto meu = v; ThreadPool.QueueUserWorkItem(delegate { Perguntar(busca, meu); }); return v;
            }
        }
        static void Perguntar(string busca, Visto v)
        {
            try
            {
                string pais = "BR"; try { pais = RegionInfo.CurrentRegion.TwoLetterISORegionName; if (pais.Length != 2) pais = "BR"; } catch (Exception) { }
                foreach (string p in pais == "US" ? new[] { "US" } : new[] { pais, "US" })
                {
                    Faixas r = Web.Json<Faixas>(Web.Baixar("https://itunes.apple.com/search?media=music&entity=song&limit=8&country=" + p + "&term=" + Uri.EscapeDataString(Limpar(busca)))); if (r != null && r.results != null) foreach (Faixa f in r.results) if (Bate(busca, f)) { v.F = f; break; } if (v.F != null) break;
                }
                if (v.F != null && DaApple(v.F.artworkUrl100)) try { v.Capa = Imagem(Web.Baixar(v.F.artworkUrl100.Replace("100x100", "300x300"))); } catch (Exception) { }
            }
            catch (Exception) { v.Falhou = true; }
            v.Pronto = true;
        }
        static BitmapSource Imagem(byte[] b) { using (MemoryStream m = new MemoryStream(b)) { BitmapImage i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.DecodePixelWidth = 300; i.StreamSource = m; i.EndInit(); i.Freeze(); return i; } }

        // ---------- YouTube: a categoria que o proprio video declara ----------
        class Ficha { public DateTime Quando; public int Vezes; public bool Pronto, Falhou, Achou, Musica, PediuCapa; public string Canal = "", Titulo = "", Id, Genero = ""; public BitmapSource Capa; }
        static readonly Dictionary<string, Ficha> fichas = new Dictionary<string, Ficha>();
        static Ficha NoTube(string titulo)
        {
            if (!Tema.C.MusicaWeb) return new Ficha { Pronto = true };
            lock (trava)
            {
                Ficha v; if (fichas.TryGetValue(titulo, out v))
                {
                    if (!v.Falhou || (DateTime.Now - v.Quando).TotalSeconds <= Espera(v.Vezes)) return v;
                    // tenta de novo sem perder a resposta que ja havia: a nova so toma o lugar quando chega
                    v.Quando = DateTime.Now; v.Vezes++; Ficha outra = new Ficha(); outra.Quando = v.Quando; outra.Vezes = v.Vezes; outra.Id = v.Id;
                    ThreadPool.QueueUserWorkItem(delegate { Consultar(titulo, outra); lock (trava) if (fichas.ContainsKey(titulo)) fichas[titulo] = outra; }); return v;
                }
                if (fichas.Count > 14) fichas.Clear(); v = new Ficha(); v.Quando = DateTime.Now; fichas[titulo] = v; Ficha meu = v; ThreadPool.QueueUserWorkItem(delegate { Consultar(titulo, meu); }); return v;
            }
        }
        // Quando o YouTube recusa, insistir nao ajuda: 1 minuto, depois 4, 16 e no maximo meia hora
        public static double Espera(int vezes) { return Math.Min(1800, 60 * Math.Pow(4, Math.Min(vezes, 5))); }
        static bool DaApple(string s) { Uri u; return !string.IsNullOrEmpty(s) && Uri.TryCreate(s, UriKind.Absolute, out u) && u.Scheme == "https" && u.Host.EndsWith(".mzstatic.com", StringComparison.OrdinalIgnoreCase); }
        static string Solto(string s) { return Regex.Replace(s, @"\\(u([0-9a-fA-F]{4})|.)", delegate(Match m) { return m.Groups[2].Success ? ((char)Convert.ToInt32(m.Groups[2].Value, 16)).ToString() : m.Groups[1].Value; }); }
        static readonly Regex VIDEOS = new Regex("\"videoRenderer\":\\{\"videoId\":\"([\\w-]{11})\".*?\"title\":\\{\"runs\":\\[\\{\"text\":\"((?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.Singleline), GENERO = new Regex("itemprop=\"genre\" content=\"([^\"]+)\""), CATEGORIA = new Regex("\"playerMicroformatRenderer\".*?\"category\":\"([^\"]+)\"", RegexOptions.Singleline), CANAL = new Regex("\"ownerChannelName\":\"((?:[^\"\\\\]|\\\\.)*)\""), AUTOR = new Regex("\"author\":\"((?:[^\"\\\\]|\\\\.)*)\"");
        public static string AcharVideo(string pagina, string titulo)
        {
            List<string> t = Palavras(titulo); string melhor = null; double nota = .84; int n = 0; foreach (Match m in VIDEOS.Matches(pagina)) { if (++n > 12) break; List<string> p = Palavras(Solto(m.Groups[2].Value)); double v = Math.Min(Tem(t, p), Tem(p, t)); if (v > nota) { nota = v; melhor = m.Groups[1].Value; if (v >= 1) break; } } return melhor;
        }
        public static bool EMusica(string pagina, out string canal) { Match c = CANAL.Match(pagina), k = GENERO.Match(pagina); if (!c.Success) c = AUTOR.Match(pagina); if (!k.Success) k = CATEGORIA.Match(pagina); canal = c.Success ? Solto(c.Groups[1].Value) : ""; string g = k.Success ? k.Groups[1].Value.ToLowerInvariant() : ""; return g == "music" || g.StartsWith("m\u00fasica") || g == "musica" || canal.EndsWith(" - Topic") || canal.EndsWith("VEVO"); }
        static void Consultar(string titulo, Ficha v)
        {
            try
            {
                string id = v.Id; if (id == null) { id = Procurar(titulo); Largar(); } if (id == null) { v.Pronto = true; return; }
                v.Id = id; Ler(id, v); Largar();
                if (v.Musica) try { v.Capa = Quadrada(Imagem(Web.Baixar("https://i.ytimg.com/vi/" + id + "/mqdefault.jpg"))); } catch (Exception) { }
            }
            catch (Exception e) { v.Falhou = true; Motivo = "sem resposta do YouTube: " + e.Message; Largar(); }
            v.Pronto = true; Fluidez.Recolher();
        }
        // Em metodos separados, para a pagina de um passo ja estar solta no passo seguinte
        static string Procurar(string titulo) { return AcharVideo(Encoding.UTF8.GetString(Web.Baixar("https://www.youtube.com/results?hl=pt-BR&search_query=" + Uri.EscapeDataString(titulo))), titulo); }
        // Cada busca guarda o ultimo texto lido, e uma pagina do YouTube tem varios MB: um texto vazio toma o lugar, e a coleta nao para a tela
        static void Largar() { foreach (Regex r in new[] { VIDEOS, GENERO, CATEGORIA, CANAL, AUTOR }) r.IsMatch(""); GC.Collect(2, GCCollectionMode.Forced, false); }
        static void Ler(string id, Ficha v)
        {
            string canal, p = Encoding.UTF8.GetString(Web.Baixar("https://www.youtube.com/watch?hl=pt-BR&v=" + id)); Match ge = GENERO.Match(p); if (!ge.Success) ge = CATEGORIA.Match(p); if (ge.Success) v.Genero = ge.Groups[1].Value.ToLowerInvariant(); v.Musica = EMusica(p, out canal); v.Canal = canal.Replace(" - Topic", ""); v.Achou = v.Musica || GENERO.IsMatch(p) || CATEGORIA.IsMatch(p); if (!v.Achou) { v.Falhou = true; Motivo = "o YouTube nao informou a categoria"; }
        }
        static BitmapSource Quadrada(BitmapSource b) { int l = Math.Min(b.PixelWidth, b.PixelHeight); CroppedBitmap c = new CroppedBitmap(b, new System.Windows.Int32Rect((b.PixelWidth - l) / 2, (b.PixelHeight - l) / 2, l, l)); CachedBitmap k = new CachedBitmap(c, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); k.Freeze(); return k; }

        public static string Motivo = "";
        // Junta o titulo com o que a internet sabe dele. Nulo: nao e musica, ou ainda nao da para afirmar
        public static Musica Decidir(Palpite p)
        {
            if (p.Bruto != "")
            {
                Ficha f = NoTube(p.Bruto); if (!f.Pronto) { if (p.Certeza < 2) { Motivo = "consultando"; return null; } }
                else if (f.Achou)
                {
                    if (!f.Musica) { Musica s = PeloSom(p, f); if (s == null) Motivo = "o YouTube diz que nao e musica; " + Ouvido.Relato(p.Bruto); return s; } Palpite q = new Palpite(); q.Certeza = 2; q.Fonte = "YouTube"; q.Aba = p.Aba; if (p.Titulo == "" || !Partir(Limpar(p.Bruto), " - ", true, q) && !Partir(Limpar(p.Bruto), " \u2013 ", true, q)) { q.Titulo = Limpar(p.Bruto); q.Artista = f.Canal; }
                    Musica r = Juntar(q); if (r.Capa == null) r.Capa = f.Capa; return r;
                }
                // sem internet para confirmar, um titulo no formato Artista - Musica basta
                else if (f.Falhou && p.Certeza == 1 && p.Artista != "") p.Certeza = 2;
                if (p.Certeza < 2) { Musica c = p.Certeza == 1 ? Juntar(p) : null; if (c != null) return c; string porque = p.Certeza == 1 ? Motivo : "nao parece musica"; if (f.Pronto) c = PeloSom(p, f); if (c == null) Motivo = porque + "; " + Ouvido.Relato(p.Bruto); return c; }
            }
            if (p.Certeza == 0) { Motivo = "nao parece musica"; return null; } return Juntar(p);
        }
        // Categorias em que a trilha de fundo engana: ali o som precisa de mais provas
        static readonly Regex OUTRA = new Regex("gaming|jogos|news|not[\u00edi]cias|education|educa|sports|esport|howto|dicas|science|ci[\u00eae]ncia|film|filme", RegexOptions.IgnoreCase);
        // Nada escrito diz que e musica: quem decide e o ouvido
        static Musica PeloSom(Palpite p, Ficha f)
        {
            if (Tema.C.SomFora || p.Contra || p.Exe == "" || !Ouvido.Musica(p.Bruto, p.Exe, p.Toca, OUTRA.IsMatch(f.Genero) ? 5 : 3)) return null; Palpite q = new Palpite(); q.Certeza = 2; q.Fonte = "YouTube"; q.Aba = p.Aba; string limpo = Limpar(p.Bruto); if (!Partir(limpo, " - ", true, q) && !Partir(limpo, " \u2013 ", true, q)) { q.Titulo = limpo == "" ? p.Bruto : limpo; q.Artista = f.Canal; }
            if (f.Id != null && f.Capa == null && !f.PediuCapa && Tema.C.MusicaWeb) { f.PediuCapa = true; ThreadPool.QueueUserWorkItem(delegate { try { f.Capa = Quadrada(Imagem(Web.Baixar("https://i.ytimg.com/vi/" + f.Id + "/mqdefault.jpg"))); } catch (Exception) { } }); }
            Musica r = Juntar(q); if (r != null && r.Capa == null) r.Capa = f.Capa; return r;
        }
        static Musica Juntar(Palpite p)
        {
            string tudo = p.Artista == "" ? p.Titulo : p.Artista + " " + p.Titulo; Visto v = p.Artista == "" && p.Certeza == 2 ? null : Catalogo(tudo); Faixa f = v == null ? null : v.F; if (p.Certeza == 1 && (v == null || !v.Pronto || f == null)) { Motivo = v != null && v.Falhou ? "catalogo sem resposta" : "nao esta no catalogo"; return null; }
            Musica m = new Musica(); m.Tem = true; m.Fonte = p.Fonte; m.Aba = p.Aba; m.Titulo = p.Titulo; m.Artista = p.Artista; if (f != null && v.Pronto) { m.Titulo = GRUPOS.Replace(f.trackName, "").Trim(); if (m.Titulo == "") m.Titulo = f.trackName; m.Artista = f.artistName; m.Album = f.collectionName ?? ""; m.Capa = v.Capa; } return m;
        }

        // Quando o Windows informa a midia: "tipo" e 1 para musica, 2 para video, 0 se o programa nao disse
        public static Palpite Sessao(string app, string titulo, string artista, string album, int tipo, IEnumerable<string> abas, Func<string, IEnumerable<string>> resto)
        {
            Palpite p = new Palpite(); p.Titulo = titulo ?? ""; p.Artista = artista ?? ""; if (p.Titulo == "" || CONTRA.IsMatch(p.Titulo) && string.IsNullOrEmpty(album)) return p; string a = (app ?? "").ToLowerInvariant(), exe = null;
            foreach (KeyValuePair<string, KeyValuePair<string, bool>> x in programas) if (a.Contains(x.Key.Replace(".exe", "").Replace(" ", "")) || a.Contains(x.Key)) return Sim(p, 2, x.Value.Key); if (a.Contains("zunemusic")) return Sim(p, tipo == 2 ? 0 : 2, "Windows Media Player");
            foreach (string n in Navegadores.Keys) { string c = n.Replace(".exe", ""); if (a.Contains(c)) exe = n; } if (a.Contains("mozilla") || Regex.IsMatch(a, "^[0-9a-f]{16}$")) exe = "firefox.exe";
            if (exe == null) return tipo == 1 && p.Artista != "" ? Sim(p, 2, "Música") : p;
            if (p.Artista.EndsWith(" - Topic") || p.Artista.EndsWith("VEVO")) { p.Artista = p.Artista.Replace(" - Topic", ""); return Sim(p, 2, "YouTube"); }
            // um navegador diz "musica" para tudo: quem decide e o site, o album e o catalogo
            Palpite tv = null; for (int volta = 0; volta < 2 && tv == null; volta++) foreach (string aba in volta == 0 ? abas : resto(exe))
            {
                if (aba == null || aba.IndexOf(p.Titulo, StringComparison.OrdinalIgnoreCase) < 0) continue; Palpite q = Titulo(exe, AbaComSom(aba) ?? aba); if (q.Certeza == 2) { p.Aba = q.Aba; return Sim(p, 2, q.Fonte); } if (q.Video && q.Certeza == 0 && q.Bruto == "") { p.Video = true; return p; } if (q.Bruto != "") { tv = q; break; }
            }
            // um video do YouTube sem nada claro no titulo: vale a categoria dele e, se preciso, o som
            if (tv != null && string.IsNullOrEmpty(album)) return tv;
            if (!string.IsNullOrEmpty(album)) return Sim(p, 2, NomeDe(exe)); if (FORTE.IsMatch(p.Titulo) && p.Titulo.Contains(" - ")) { Palpite q = Titulo(exe, p.Titulo + " - YouTube"); return q.Certeza > 0 ? q : p; } return Sim(p, 1, NomeDe(exe));
        }
    }
}
