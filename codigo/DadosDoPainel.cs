// Informacoes do painel rapido. Nada aqui roda com o painel fechado.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Xml;

namespace BarraLateral
{
    [DataContract] public class OmAgora { [DataMember] public double temperature_2m, apparent_temperature, relative_humidity_2m, wind_speed_10m; [DataMember] public int weather_code, is_day; }
    [DataContract] public class OmDias { [DataMember] public string[] time; [DataMember] public int?[] weather_code; [DataMember] public double?[] temperature_2m_max, temperature_2m_min, precipitation_probability_max; }
    [DataContract] public class OmTudo { [DataMember] public OmAgora current; [DataMember] public OmDias daily; }
    [DataContract] public class Cidade { [DataMember] public string name, admin1, country; [DataMember] public double latitude, longitude; }
    [DataContract] public class Cidades { [DataMember] public Cidade[] results; }
    public class Noticia { public string Titulo, Fonte, Link, Site, Img; public DateTime Quando; }

    public static class Web
    {
        // Alguns servidores mandam uma compressao que o .NET nao abre: nesse caso pede de novo, sem compressao
        public static byte[] Baixar(string url) { try { return Baixar(url, DecompressionMethods.GZip); } catch (InvalidDataException) { return Baixar(url, DecompressionMethods.None); } }
        // Diz o que falhou de verdade, em vez de culpar sempre a internet
        public static string Motivo(Exception e, string oque)
        {
            WebException w = e as WebException; HttpWebResponse r = w == null ? null : w.Response as HttpWebResponse;
            if (r != null) return "O serviço recusou " + oque + " agora (código " + (int)r.StatusCode + "). Tento de novo na próxima vez que o painel abrir."; if (w != null && (w.Status == WebExceptionStatus.NameResolutionFailure || w.Status == WebExceptionStatus.ConnectFailure)) return "Sem conexão para buscar " + oque + ". Se a internet estiver funcionando, veja se o firewall bloqueia o " + Sistema.Arquivo + ".";
            if (w != null && (w.Status == WebExceptionStatus.TrustFailure || w.Status == WebExceptionStatus.SecureChannelFailure)) return "O Windows não aceitou a conexão segura para buscar " + oque + ". Confira a data e a hora do PC."; if (w != null && w.Status == WebExceptionStatus.Timeout) return "O serviço demorou demais para responder. Tento de novo na próxima vez que o painel abrir.";
            return "Não consegui ler a resposta sobre " + oque + ". O detalhe está em registros, no arquivo erros.txt.";
        }
        // So TLS 1.2 e, onde o Windows aceita, 1.3. As versoes antigas podem ser quebradas por quem esta na mesma rede
        static SecurityProtocolType Seguro { get { try { if (Onze.Sim) return (SecurityProtocolType)(3072 | 12288); } catch (Exception) { } return (SecurityProtocolType)3072; } }
        static byte[] Baixar(string url, DecompressionMethods como)
        {
            ServicePointManager.SecurityProtocol = Seguro; HttpWebRequest r = (HttpWebRequest)WebRequest.Create(url); r.UserAgent = "Mozilla/5.0 (Windows NT 10.0) CelestiaBar/11"; r.Timeout = r.ReadWriteTimeout = 12000; r.AutomaticDecompression = como;
            using (WebResponse w = r.GetResponse()) if (url.StartsWith("https:", StringComparison.OrdinalIgnoreCase) && w.ResponseUri.Scheme != "https") throw new IOException("o site mandou para um endereço sem proteção"); else using (Stream s = w.GetResponseStream()) using (MemoryStream m = new MemoryStream()) { byte[] b = new byte[16384]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > 6000000) throw new IOException("resposta grande demais"); } return m.ToArray(); }
        }
        public static T Json<T>(byte[] b) { using (MemoryStream m = new MemoryStream(b)) return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(m); }
    }

    public static class Clima
    {
        public static OmTudo Atual; public static string Erro, ErroCidade; static DateTime quando; static string de; static int indo;
        public static bool TemCidade { get { return !string.IsNullOrEmpty(Tema.C.CidadeNome); } }
        public static void Atualizar(Action pronto)
        {
#if DEMO
            Demo.Encher(); pronto(); return;
#endif
#pragma warning disable 162
            if (!TemCidade || Atual != null && de == Tema.C.CidadeNome && (DateTime.Now - quando).TotalMinutes < 30 || Interlocked.Exchange(ref indo, 1) == 1) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string c = Tema.C.CidadeNome; CultureInfo i = CultureInfo.InvariantCulture;
                    Atual = Web.Json<OmTudo>(Web.Baixar("https://api.open-meteo.com/v1/forecast?latitude=" + Tema.C.CidadeLat.ToString("0.####", i) + "&longitude=" + Tema.C.CidadeLon.ToString("0.####", i) + "&current=temperature_2m,apparent_temperature,relative_humidity_2m,wind_speed_10m,weather_code,is_day&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max&timezone=auto&forecast_days=6")); quando = DateTime.Now; de = c; Erro = null;
                }
                catch (Exception e) { Erro = Web.Motivo(e, "o clima"); quando = DateTime.MinValue; Registro.Erro("clima", e); }
                finally { indo = 0; } pronto();
            });
        }
        public static void Buscar(string nome, Action<Cidade[]> pronto)
        {
            ThreadPool.QueueUserWorkItem(delegate { Cidade[] r = null; try { r = Web.Json<Cidades>(Web.Baixar("https://geocoding-api.open-meteo.com/v1/search?count=6&language=pt&name=" + Uri.EscapeDataString(nome))).results ?? new Cidade[0]; } catch (Exception e) { ErroCidade = Web.Motivo(e, "a cidade"); Registro.Erro("cidade", e); } pronto(r); });
        }
        public static string Nome(int c)
        {
            if (c == 0) return "Céu limpo"; if (c == 1) return "Poucas nuvens"; if (c == 2) return "Parcialmente nublado"; if (c == 3) return "Nublado"; if (c <= 48) return "Neblina"; if (c <= 57) return "Garoa"; if (c <= 65) return c == 65 ? "Chuva forte" : "Chuva"; if (c <= 67) return "Chuva congelante"; if (c <= 77) return "Neve"; if (c <= 82) return c == 82 ? "Pancadas fortes" : "Pancadas de chuva"; if (c <= 86) return "Neve"; return "Tempestade";
        }
        public static string Icone(int c, bool dia) { if (c <= 1) return dia ? "sol" : "moon"; if (c == 2) return "solnuvem"; if (c == 3) return "nuvem"; if (c <= 48) return "neblina"; if (c <= 67 || c >= 80 && c <= 82) return "chuva"; if (c <= 77 || c <= 86) return "neve"; return "raio"; }
    }

    public static class Noticias
    {
        public static readonly string[] Nomes = { "Google Notícias", "Só tecnologia", "G1", "Outro endereço RSS" };
        static readonly string[] urls = { "https://news.google.com/rss?hl=pt-BR&gl=BR&ceid=BR:pt-419", "https://news.google.com/rss/headlines/section/topic/TECHNOLOGY?hl=pt-BR&gl=BR&ceid=BR:pt-419", "https://g1.globo.com/rss/g1/" };
        // Assuntos do Google Noticias
        public static readonly string[][] Temas = { new[] { "Destaques", "" }, new[] { "Brasil", "NATION" }, new[] { "Mundo", "WORLD" }, new[] { "Tecnologia", "TECHNOLOGY" }, new[] { "Negócios", "BUSINESS" }, new[] { "Esportes", "SPORTS" }, new[] { "Diversão", "ENTERTAINMENT" }, new[] { "Ciência", "SCIENCE" }, new[] { "Saúde", "HEALTH" } };
        static readonly Dictionary<string, KeyValuePair<DateTime, List<Noticia>>> guardadas = new Dictionary<string, KeyValuePair<DateTime, List<Noticia>>>();
        public static List<Noticia> Lista; public static string Erro; static string de; static int indo;
        public static void Atualizar(Action pronto)
        {
#if DEMO
            Demo.Encher(); pronto(); return;
#endif
#pragma warning disable 162
            int f = Math.Max(0, Math.Min(3, Tema.C.NoticiasFonte)); string url = f == 3 ? Tema.C.NoticiasUrl : urls[f]; int tm = Math.Max(0, Math.Min(Temas.Length - 1, Tema.C.NoticiasTema)); if (f == 0 && tm > 0) url = "https://news.google.com/rss/headlines/section/topic/" + Temas[tm][1] + "?hl=pt-BR&gl=BR&ceid=BR:pt-419"; if (string.IsNullOrEmpty(url)) { Lista = null; Erro = "Escolha um endereço RSS nas configurações."; pronto(); return; }
            KeyValuePair<DateTime, List<Noticia>> g; lock (guardadas) if (guardadas.TryGetValue(url, out g) && (DateTime.Now - g.Key).TotalMinutes < 20) { if (de != url) { Lista = g.Value; Erro = null; de = url; pronto(); } return; }
            if (de != url) { Lista = null; Erro = null; de = url; pronto(); } if (Interlocked.Exchange(ref indo, 1) == 1) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    XmlDocument d = new XmlDocument(); d.XmlResolver = null; XmlReaderSettings s = new XmlReaderSettings(); s.DtdProcessing = DtdProcessing.Ignore; s.XmlResolver = null; using (MemoryStream m = new MemoryStream(Web.Baixar(url))) using (XmlReader r = XmlReader.Create(m, s)) d.Load(r); List<Noticia> l = Ler(d); lock (guardadas) guardadas[url] = new KeyValuePair<DateTime, List<Noticia>>(DateTime.Now, l); if (de == url) { Lista = l; Erro = l.Count == 0 ? "Esse endereço não trouxe notícias." : null; }
                }
                catch (Exception e) { if (de == url) Erro = Web.Motivo(e, "as notícias"); Registro.Erro("noticias", e); }
                finally { indo = 0; } if (de != url) Atualizar(pronto); else pronto();
            });
        }
        static string Filho(XmlNode n, string nome) { foreach (XmlNode c in n.ChildNodes) if (c.LocalName == nome) return c.InnerText.Trim(); return ""; }
        static List<Noticia> Ler(XmlDocument d)
        {
            List<Noticia> l = new List<Noticia>(); string canal = ""; XmlNodeList t = d.GetElementsByTagName("title"); if (t.Count > 0) canal = t[0].InnerText.Trim();
            foreach (string tag in new[] { "item", "entry" }) foreach (XmlNode n in d.GetElementsByTagName(tag))
                {
                    Noticia o = new Noticia(); o.Titulo = WebUtility.HtmlDecode(Filho(n, "title")); o.Link = Filho(n, "link"); if (o.Link == "") foreach (XmlNode c in n.ChildNodes) if (c.LocalName == "link" && c.Attributes["href"] != null) o.Link = c.Attributes["href"].Value;
                    o.Fonte = Filho(n, "source"); foreach (XmlNode c in n.ChildNodes) { XmlElement el = c as XmlElement; if (el == null) continue; string u = el.GetAttribute("url"); if (el.LocalName == "source") o.Site = u; else if (o.Img == null && u.StartsWith("http") && (el.LocalName == "thumbnail" || el.LocalName == "content" && !el.GetAttribute("type").StartsWith("video") || el.LocalName == "enclosure" && el.GetAttribute("type").StartsWith("image"))) o.Img = u; } if (o.Img == null) { System.Text.RegularExpressions.Match im = System.Text.RegularExpressions.Regex.Match(WebUtility.HtmlDecode(Filho(n, "description")), "<img[^>]+src=[\"']([^\"']+)"); if (im.Success && im.Groups[1].Value.StartsWith("http")) o.Img = im.Groups[1].Value; } if (string.IsNullOrEmpty(o.Site)) o.Site = o.Link; if (o.Fonte != "" && o.Titulo.EndsWith(" - " + o.Fonte)) o.Titulo = o.Titulo.Substring(0, o.Titulo.Length - o.Fonte.Length - 3); if (o.Fonte == "") o.Fonte = canal;
                    string q = Filho(n, "pubDate"); if (q == "") q = Filho(n, "updated"); DateTimeOffset w; if (DateTimeOffset.TryParse(q, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out w)) o.Quando = w.LocalDateTime; if (o.Titulo != "") l.Add(o); if (l.Count >= 30) return l;
                }
            return l;
        }
        public static string Ha(DateTime q) { if (q == DateTime.MinValue) return ""; double m = (DateTime.Now - q).TotalMinutes; return m < 1 ? "agora" : m < 60 ? "há " + (int)m + " min" : m < 1440 ? "há " + (int)(m / 60) + " h" : q.ToString("dd/MM"); }
    }

    // Imagens das noticias e icones dos jornais, guardados so na memoria
    public static class Figura
    {
        static readonly Dictionary<string, BitmapSource> feitas = new Dictionary<string, BitmapSource>(); static readonly Queue<string> ordem = new Queue<string>();
        public static string DoSite(string site) { Uri u; return Uri.TryCreate(site, UriKind.Absolute, out u) ? "https://www.google.com/s2/favicons?sz=64&domain=" + u.Host : null; }
        public static void Pedir(string url, int larg, Action<BitmapSource> pronto)
        {
            if (string.IsNullOrEmpty(url)) return; BitmapSource b; lock (feitas) if (feitas.TryGetValue(url, out b)) { if (b != null) pronto(b); return; }
#if !DEMO
            ThreadPool.QueueUserWorkItem(delegate { BitmapSource r = null; try { using (MemoryStream m = new MemoryStream(Web.Baixar(url))) { BitmapImage i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.DecodePixelWidth = larg; i.StreamSource = m; i.EndInit(); i.Freeze(); r = i; } } catch (Exception) { } lock (feitas) { if (!feitas.ContainsKey(url)) ordem.Enqueue(url); feitas[url] = r; while (ordem.Count > 80) feitas.Remove(ordem.Dequeue()); } if (r != null) pronto(r); });
#endif
        }
    }

#if DEMO
    public static class Demo
    {
        public static void Encher()
        {
            Tema.C.CidadeNome = "Cidade de exemplo"; OmTudo o = new OmTudo(); o.current = new OmAgora(); o.current.temperature_2m = 27; o.current.apparent_temperature = 29; o.current.relative_humidity_2m = 64; o.current.wind_speed_10m = 11; o.current.weather_code = 2; o.current.is_day = 1;
            o.daily = new OmDias(); o.daily.time = new string[6]; for (int d = 0; d < 6; d++) o.daily.time[d] = DateTime.Today.AddDays(d).ToString("yyyy-MM-dd"); o.daily.weather_code = new int?[] { 2, 0, 3, 61, 95, 45 }; o.daily.temperature_2m_max = new double?[] { 29, 31, 28, 25, 24, 26 }; o.daily.temperature_2m_min = new double?[] { 19, 20, 20, 18, 17, null }; o.daily.precipitation_probability_max = new double?[] { 10, 0, 25, 80, 95, 15 }; Clima.Atual = o;
            Noticias.Lista = new List<Noticia>(); for (int i = 1; i < 9; i++) { Noticia n = new Noticia(); n.Titulo = "Manchete de exemplo número " + i + (i % 2 == 0 ? ", com um título um pouco mais comprido para testar a quebra de linha dentro do cartão de notícias do painel rápido" : ""); n.Fonte = new[] { "Jornal", "Diário", "Gazeta", "Revista" }[i % 4]; n.Link = "https://example.com"; n.Quando = DateTime.Now.AddMinutes(-37 * i); Noticias.Lista.Add(n); }
        }
    }
#endif

    public class Musica { public bool Tem, Tocando; public string Titulo = "", Artista = "", Album = "", Fonte = "", Aba = ""; public BitmapSource Capa; public double Pos, Dur; public DateTime Lida; }

    // Le o que esta tocando em qualquer programa (Spotify, navegador...) pelo controle de midia do Windows 10.
    // Usa reflexao para nao depender de nenhum pacote de desenvolvimento instalado.
    public class Midia
    {
        readonly Action<Musica> aviso; readonly AutoResetEvent ev = new AutoResetEvent(false); volatile bool ativo; string pedido; Musica ultima = new Musica(); public static bool Falta;
        object ger; Type tGer, tSes, tProp; MethodInfo asTask; string capaDe; BitmapSource capa;
        Midia(Action<Musica> a) { aviso = a; Thread t = new Thread(Rodar); t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.SetApartmentState(ApartmentState.MTA); t.Start(); }
        // Um leitor so para todo mundo (painel rapido e widgets). Sem ninguem olhando, ele dorme
        static Midia unica; static readonly Dictionary<object, KeyValuePair<Action<Musica>, bool>> ouvintes = new Dictionary<object, KeyValuePair<Action<Musica>, bool>>(); volatile bool calmo;
        public static Musica Agora { get { Midia u = unica; return u == null ? new Musica() : u.ultima; } }
        // calmo: basta conferir a cada dois segundos e meio
        public static void Ouvir(object quem, Action<Musica> a, bool calmo) { lock (ouvintes) { ouvintes[quem] = new KeyValuePair<Action<Musica>, bool>(a, calmo); if (unica == null) unica = new Midia(Espalhar); unica.Ritmo(); } }
        public static void Parar(object quem) { lock (ouvintes) { ouvintes.Remove(quem); if (unica != null) unica.Ritmo(); } }
        public static bool Pronta { get { return unica != null; } }
        public static void Comando(string c) { if (unica != null) unica.Pedir(c); }
        static void Espalhar(Musica m) { List<Action<Musica>> l = new List<Action<Musica>>(); lock (ouvintes) foreach (KeyValuePair<Action<Musica>, bool> o in ouvintes.Values) l.Add(o.Key); foreach (Action<Musica> a in l) a(m); }
        void Ritmo() { bool so = true; foreach (KeyValuePair<Action<Musica>, bool> o in ouvintes.Values) if (!o.Value) so = false; bool antes = ativo; calmo = so; ativo = ouvintes.Count > 0; if (ativo) ev.Set(); }
        int Espera { get { return !ativo ? -1 : calmo ? 2500 : 1000; } }
        // "TryTogglePlayPauseAsync", "TrySkipNextAsync" ou "TrySkipPreviousAsync"
        void Pedir(string c) { pedido = c; ev.Set(); }

        static Type T(string n, string a) { return Type.GetType(n + ", " + a + ", ContentType=WindowsRuntime", false); }
        object Esperar(object op, Type r) { Task t = (Task)asTask.MakeGenericMethod(r).Invoke(null, new[] { op }); if (!t.Wait(4000)) throw new TimeoutException(); return t.GetType().GetProperty("Result").GetValue(t, null); }
        static object P(Type t, object o, string n) { return t.GetProperty(n).GetValue(o, null); }

        bool Preparar()
        {
            const string N = "Windows.Media.Control.GlobalSystemMediaTransportControlsSession"; tGer = T(N + "Manager", "Windows.Media.Control"); tSes = T(N, "Windows.Media.Control"); tProp = T(N + "MediaProperties", "Windows.Media.Control"); if (tGer == null || tSes == null || tProp == null) return false;
            Type x = Assembly.Load("System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089").GetType("System.WindowsRuntimeSystemExtensions");
            foreach (MethodInfo m in x.GetMethods()) if (m.Name == "AsTask" && m.IsGenericMethodDefinition && m.GetGenericArguments().Length == 1 && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType.Name == "IAsyncOperation`1") asTask = m;
            ger = Esperar(tGer.GetMethod("RequestAsync").Invoke(null, null), tGer); return ger != null;
        }
        void Rodar()
        {
#if DEMO
            Musica demo = new Musica(); demo.Tem = demo.Tocando = true; demo.Titulo = "Faixa de exemplo"; demo.Artista = "Artista"; demo.Album = "Álbum"; demo.Dur = 214; demo.Pos = 61; demo.Lida = DateTime.Now;
            while (true) { ev.WaitOne(Espera); if (pedido != null) { pedido = null; demo.Tocando = !demo.Tocando; } if (ativo) aviso(demo); }
#else
            bool ok = false; try { ok = Servico() != -1 && Preparar(); } catch (Exception e) { Registro.Erro("musica", e); } Falta = !ok; 
            while (true)
            {
                ev.WaitOne(Espera);
                if (!ok)
                {
                    // Sem o servico de midia do Windows: le o titulo das janelas e ve se ha som saindo
                    if (pedido != null) { string c = pedido.Contains("Next") ? "next" : pedido.Contains("Previous") ? "prev" : "play"; pedido = null; if (c == "play" && ultima.Tem) { Musica o = Copia(ultima); o.Tocando = !ultima.Tocando; aviso(o); } Controle.Mandar(alvoExe, ultima, c, ultima.Tocando); if (c == "play" && ultima.Tocando && ouvidos.ContainsKey(alvoExe)) ouvidos[alvoExe] = DateTime.Now.AddSeconds(-4); Thread.Sleep(c == "play" ? 250 : 500); }
                    if (!ativo) continue; try { ultima = Escutar(Sessoes.Soando()); aviso(ultima); } catch (Exception e) { Registro.Erro("ouvir musica", e); Thread.Sleep(1500); } continue;
                }
                try
                {
                    Musica m; object s = Escolher(out m); string p = pedido; pedido = null; if (p != null && s != null) { tSes.GetMethod(p).Invoke(s, null); Thread.Sleep(250); s = Escolher(out m); }
                    if (ativo) { ultima = m; aviso(m); }
                }
                catch (Exception e) { Registro.Erro("musica", e.InnerException ?? e); Thread.Sleep(2000); }
            }
#endif
        }
        public static List<Janela> Abertas = new List<Janela>(); // preenchida pelo Vigia
        static readonly Dictionary<string, Musica> guardadas = new Dictionary<string, Musica>(); static readonly Dictionary<string, DateTime> ouvidos = new Dictionary<string, DateTime>();
        static string alvoExe = ""; static Musica Copia(Musica m) { Musica n = new Musica(); n.Tem = m.Tem; n.Tocando = m.Tocando; n.Titulo = m.Titulo; n.Artista = m.Artista; n.Album = m.Album; n.Fonte = m.Fonte; n.Aba = m.Aba; n.Capa = m.Capa; n.Lida = m.Lida; return n; }
        public static bool Tocador(string e) { return Reconhece.Tocador(e); }
        public static string Exe(Janela j) { return j.Exe == null ? "" : System.IO.Path.GetFileName(j.Exe).ToLowerInvariant(); }

        static readonly Dictionary<string, KeyValuePair<DateTime, List<string>>> abas = new Dictionary<string, KeyValuePair<DateTime, List<string>>>();
        // Titulos das abas que o navegador marca como "com som". Nulo: este navegador nao informa
        static List<string> AbasComSom(string exe, List<Janela> js)
        {
            string assina = ""; foreach (Janela j in js) if (Exe(j) == exe) assina += j.Titulo + "|"; KeyValuePair<DateTime, List<string>> c; if (abas.TryGetValue(exe, out c) && (DateTime.Now - c.Key).TotalSeconds < (assina == assinaAbas ? 6 : 1.5)) return c.Value; assinaAbas = assina;
            List<string> r = new List<string>(); foreach (Janela j in js) if (Exe(j) == exe) foreach (string n in Controle.Abas(j.H)) { string t = Reconhece.AbaComSom(n); if (t != null) r.Add(t); } if (r.Count == 0) r = null; abas[exe] = new KeyValuePair<DateTime, List<string>>(DateTime.Now, r); return r;
        }
        static string assinaAbas = "", assinaTodas = ""; static DateTime todasEm; static List<string> todas = new List<string>();
        static List<string> TodasAbas(string exe, List<Janela> js)
        {
            string assina = exe; foreach (Janela j in js) if (Exe(j) == exe) assina += j.Titulo + "|"; if (assina == assinaTodas && (DateTime.Now - todasEm).TotalSeconds < 12) return todas;
            List<string> r = new List<string>(); foreach (Janela j in js) if (Exe(j) == exe) foreach (string a in Controle.Abas(j.H)) r.Add(Reconhece.AbaComSom(a) ?? a); assinaTodas = assina; todasEm = DateTime.Now; todas = r; return r;
        }
        static void Escolha(string e, List<string> ts, ref Musica achou, ref bool outro, bool som, bool sozinha)
        {
            foreach (string t in ts) { Palpite p = Reconhece.Titulo(e, t); p.Toca = som && sozinha; Musica m = som || p.Certeza == 2 ? Reconhece.Decidir(p) : null; if (som && (p.Certeza > 0 || p.Video)) Diario = e + ": \"" + p.Aba + "\" -> " + (m != null ? "musica (" + m.Fonte + ")" : Reconhece.Motivo); if (m != null && (achou == null || achou.Artista == "" && m.Artista != "")) achou = m; else if (m == null && (p.Video || p.Certeza == 1)) outro = true; }
        }
        public static string Diario = ""; // ultima decisao, para o relatorio

        // Sem o servico de midia: o Windows diz qual programa faz som, e o titulo da janela ou da aba diz o que e. So passa o que for musica com certeza.
        static Musica Escutar(HashSet<string> soando)
        {
            DateTime n = DateTime.Now; List<Janela> js = Abertas; HashSet<string> vivos = new HashSet<string>(); foreach (Janela j in js) vivos.Add(Exe(j));
            foreach (string e in vivos)
            {
                bool nav = Reconhece.Navegador(e), som = soando.Contains(e); if (!nav && !Reconhece.Tocador(e)) continue; Musica achou = null; bool outro = false; List<string> ts = nav && som ? AbasComSom(e, js) : null; bool certo = ts != null;
                if (ts == null) { ts = new List<string>(); foreach (Janela j in js) if (Exe(j) == e) ts.Add(j.Titulo ?? ""); }
                // so da para ouvir quando se sabe de qual aba vem o som
                bool sozinha = nav && som && (certo ? ts.Count == 1 : TodasAbas(e, js).FindAll(delegate(string t) { return t != null && t.Contains(" - YouTube"); }).Count == 1);
                Escolha(e, ts, ref achou, ref outro, som, sozinha);
                // a aba da frente nao tem nada a ver com o som: procura nas outras
                if (achou == null && !outro && !certo && nav && som && !guardadas.ContainsKey(e)) Escolha(e, TodasAbas(e, js), ref achou, ref outro, true, sozinha);
                if (achou != null) guardadas[e] = achou;
                // o som vem de um video ou de uma chamada, ou ficou quieto e voltou em outra pagina: nao e mais aquela musica
                else if (som && (certo || outro || ouvidos.ContainsKey(e) && (n - ouvidos[e]).TotalSeconds > 8)) guardadas.Remove(e);
                if (som) ouvidos[e] = n;
            }
            foreach (string e in new List<string>(guardadas.Keys)) if (!vivos.Contains(e)) guardadas.Remove(e);
            string melhor = null; DateTime quando = DateTime.MinValue; foreach (KeyValuePair<string, DateTime> o in ouvidos) if (guardadas.ContainsKey(o.Key) && o.Value > quando) { quando = o.Value; melhor = o.Key; }
            if (melhor == null) return new Musica(); // nada tocou desde que a barra abriu
            alvoExe = melhor; Musica r = guardadas[melhor]; r.Lida = n; r.Tocando = (n - quando).TotalSeconds < 3; return r;
        }
        // Servico do Windows que entrega capa, tempo e controles de qualquer navegador. -1: nao existe neste Windows; 4: desligado
        public static int Servico() { try { using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\NPSMSvc")) { object v = k == null ? null : k.GetValue("Start"); return v is int ? (int)v : -1; } } catch (Exception) { return -1; } }
// Entre tudo o que o Windows informa, a musica que esta tocando; depois, a que esta pausada
        object Escolher(out Musica m)
        {
            m = new Musica(); object melhor = null; List<string> ts = new List<string>(); foreach (Janela j in Abertas) if (Reconhece.Navegador(Exe(j))) ts.Add(j.Titulo ?? "");
            System.Collections.IEnumerable l = tGer.GetMethod("GetSessions").Invoke(ger, null) as System.Collections.IEnumerable; if (l == null) return null;
            foreach (object s in l) { Musica x; try { x = Ler(s, ts); } catch (Exception) { continue; } if (x.Tem && (melhor == null || x.Tocando && !m.Tocando)) { m = x; melhor = s; } } return melhor;
        }

        Musica Ler(object s, List<string> ts)
        {
            Musica m = new Musica(); object p = Esperar(tSes.GetMethod("TryGetMediaPropertiesAsync").Invoke(s, null), tProp); if (p == null) return m;
            m.Titulo = (string)P(tProp, p, "Title") ?? ""; m.Artista = (string)P(tProp, p, "Artist") ?? ""; m.Album = (string)P(tProp, p, "AlbumTitle") ?? ""; 
            MethodInfo gi = tSes.GetMethod("GetPlaybackInfo"); object info = gi.Invoke(s, null); m.Tocando = P(gi.ReturnType, info, "PlaybackStatus").ToString() == "Playing"; object tp = P(gi.ReturnType, info, "PlaybackType"); int tipo = tp == null ? 0 : Convert.ToInt32(tp);
            Palpite pa = Reconhece.Sessao(P(tSes, s, "SourceAppUserModelId") as string, m.Titulo, m.Artista, m.Album, tipo, ts, delegate(string ex) { return TodasAbas(ex, Abertas); }); pa.Toca = m.Tocando; Musica certa = Reconhece.Decidir(pa); if (certa == null) return new Musica(); m.Tem = true; m.Fonte = certa.Fonte; m.Aba = certa.Aba; m.Titulo = certa.Titulo; m.Artista = certa.Artista; if (m.Album == "") m.Album = certa.Album;
            MethodInfo gt = tSes.GetMethod("GetTimelineProperties"); object t = gt.Invoke(s, null); if (t != null) { m.Dur = ((TimeSpan)P(gt.ReturnType, t, "EndTime")).TotalSeconds; m.Pos = ((TimeSpan)P(gt.ReturnType, t, "Position")).TotalSeconds; DateTimeOffset q = (DateTimeOffset)P(gt.ReturnType, t, "LastUpdatedTime"); m.Lida = q.Year > 2000 ? q.LocalDateTime : DateTime.Now; }
            string id = m.Titulo + "|" + m.Artista; if (id != capaDe || capa == null) { capa = null; try { capa = Capa(P(tProp, p, "Thumbnail")); } catch (Exception) { } capaDe = id; } m.Capa = capa ?? certa.Capa; return m;
        }
        BitmapSource Capa(object refe)
        {
            if (refe == null) return null; Type tr = T("Windows.Storage.Streams.IRandomAccessStreamReference", "Windows.Storage.Streams"), tc = T("Windows.Storage.Streams.IRandomAccessStreamWithContentType", "Windows.Storage.Streams"); object st = Esperar(tr.GetMethod("OpenReadAsync").Invoke(refe, null), tc);
            Type x = asTask.DeclaringType.Assembly.GetType("System.IO.WindowsRuntimeStreamExtensions"); MethodInfo f = null; foreach (MethodInfo m in x.GetMethods()) if (m.Name == "AsStreamForRead" && m.GetParameters().Length == 1) f = m;
            using (Stream s = (Stream)f.Invoke(null, new[] { st })) using (MemoryStream m = new MemoryStream()) { s.CopyTo(m); m.Position = 0; BitmapImage b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 320; b.StreamSource = m; b.EndInit(); b.Freeze(); return b; }
        }
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioSessionManager2 { [PreserveSig] int A(IntPtr a, int b, out IntPtr c); [PreserveSig] int B(IntPtr a, int b, out IntPtr c); [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator e); }
    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioSessionEnumerator { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetSession(int i, [MarshalAs(UnmanagedType.IUnknown)] out object s); }
    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioSessionControl2
    {
        [PreserveSig] int GetState(out int s); [PreserveSig] int B(out IntPtr s); [PreserveSig] int C(IntPtr a, IntPtr b); [PreserveSig] int D(out IntPtr s); [PreserveSig] int E(IntPtr a, IntPtr b); [PreserveSig] int F(out Guid g); [PreserveSig] int G(IntPtr a, IntPtr b); [PreserveSig] int H(IntPtr a); [PreserveSig] int I(IntPtr a); [PreserveSig] int J(out IntPtr s); [PreserveSig] int K(out IntPtr s); [PreserveSig] int GetProcessId(out uint pid);
    }
    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ISimpleAudioVolume { [PreserveSig] int SetMasterVolume(float v, ref Guid g); [PreserveSig] int GetMasterVolume(out float v); [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid g); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m); }
    public class SomApp { public string Chave, Nome, Exe; public double Vol; public bool Mudo, Toca; }
    // Volume de cada programa, o mesmo do mixer do Windows
    public static class Mixer
    {
        static readonly Dictionary<string, string> nomes = new Dictionary<string, string>();
        static string Nome(string exe) { string n; lock (nomes) if (nomes.TryGetValue(exe, out n)) return n; n = null; try { n = System.Diagnostics.FileVersionInfo.GetVersionInfo(exe).FileDescription; } catch (Exception) { } if (string.IsNullOrWhiteSpace(n)) n = Path.GetFileNameWithoutExtension(exe); lock (nomes) nomes[exe] = n.Trim(); return n.Trim(); }
        static void Cada(Action<IAudioSessionControl2, ISimpleAudioVolume, IAudioMeterInformation, uint, string> f)
        {
            object en = null, g = null; IMMDevice d = null; IAudioSessionEnumerator l = null; try
            {
                en = new MMDeviceEnumerator(); if (((IMMDeviceEnumerator)en).GetDefaultAudioEndpoint(0, 1, out d) != 0 || d == null) return; Guid iid = typeof(IAudioSessionManager2).GUID; if (d.Activate(ref iid, 23, IntPtr.Zero, out g) != 0 || g == null || ((IAudioSessionManager2)g).GetSessionEnumerator(out l) != 0 || l == null) return; int n; l.GetCount(out n);
                for (int i = 0; i < n; i++) { object s; if (l.GetSession(i, out s) != 0 || s == null) continue; try { IAudioSessionControl2 c = s as IAudioSessionControl2; ISimpleAudioVolume v = s as ISimpleAudioVolume; uint pid; if (c == null || v == null || c.GetProcessId(out pid) < 0) continue; string exe = pid == 0 ? "" : Janelas.CaminhoExe(pid); if (exe != null) f(c, v, s as IAudioMeterInformation, pid, exe); } finally { Marshal.ReleaseComObject(s); } }
            }
            catch (Exception e) { Registro.Erro("mixer", e); }
            finally { if (l != null) Marshal.ReleaseComObject(l); if (g != null) Marshal.ReleaseComObject(g); if (d != null) Marshal.ReleaseComObject(d); if (en != null) Marshal.ReleaseComObject(en); }
        }
        public static List<SomApp> Ler()
        {
#if DEMO
            return new List<SomApp> { new SomApp { Chave = "a", Nome = "Navegador", Exe = "a", Vol = .8, Toca = true }, new SomApp { Chave = "b", Nome = "Conversa", Exe = "b", Vol = .35, Toca = true }, new SomApp { Chave = "c", Nome = "Um programa de nome bem comprido", Exe = "c", Vol = 1, Mudo = true } };
#else
            List<SomApp> r = new List<SomApp>(); Cada(delegate(IAudioSessionControl2 c, ISimpleAudioVolume v, IAudioMeterInformation m, uint pid, string exe)
            {
                int st; float x; bool mudo; if (c.GetState(out st) != 0 || st == 2 || v.GetMasterVolume(out x) != 0 || v.GetMute(out mudo) != 0) return; float pico = 0; if (m != null) m.GetPeakValue(out pico); string k = exe.ToLowerInvariant(); SomApp a = r.Find(delegate(SomApp z) { return z.Chave == k; });
                if (a == null) { a = new SomApp(); a.Chave = k; a.Exe = exe; a.Nome = exe == "" ? "Sons do Windows" : Nome(exe); a.Vol = x; a.Mudo = mudo; r.Add(a); } a.Toca |= st == 1; a.Vol = Math.Max(a.Vol, x); a.Mudo &= mudo;
            }); return r;
#endif
        }
        public static void Volume(string chave, double v) { Guid g = Guid.Empty; Cada(delegate(IAudioSessionControl2 c, ISimpleAudioVolume s, IAudioMeterInformation m, uint pid, string exe) { if (exe.ToLowerInvariant() != chave) return; s.SetMasterVolume((float)Math.Max(0, Math.Min(1, v)), ref g); if (v > 0) s.SetMute(false, ref g); }); }
        public static void Mudo(string chave, bool sim) { Guid g = Guid.Empty; Cada(delegate(IAudioSessionControl2 c, ISimpleAudioVolume s, IAudioMeterInformation m, uint pid, string exe) { if (exe.ToLowerInvariant() == chave) s.SetMute(sim, ref g); }); }
    }
    // Quais programas estao fazendo som agora
    public static class Sessoes
    {
        public static HashSet<string> Soando()
        {
            HashSet<string> r = new HashSet<string>(); object en = null, g = null; IMMDevice d = null; IAudioSessionEnumerator l = null; List<object> ss = new List<object>();
            try
            {
                en = new MMDeviceEnumerator(); if (((IMMDeviceEnumerator)en).GetDefaultAudioEndpoint(0, 1, out d) != 0 || d == null) return r; Guid iid = typeof(IAudioSessionManager2).GUID; if (d.Activate(ref iid, 23, IntPtr.Zero, out g) != 0 || g == null) return r;
                if (((IAudioSessionManager2)g).GetSessionEnumerator(out l) != 0 || l == null) return r; int n; l.GetCount(out n); for (int i = 0; i < n; i++) { object s; if (l.GetSession(i, out s) == 0 && s != null) ss.Add(s); }
                for (int volta = 0; volta < 5; volta++) { foreach (object s in ss) { IAudioMeterInformation m = s as IAudioMeterInformation; IAudioSessionControl2 c = s as IAudioSessionControl2; float v; uint pid; if (m == null || c == null || m.GetPeakValue(out v) != 0 || v < .002 || c.GetProcessId(out pid) < 0 || pid == 0) continue; string e = Janelas.NomeExe(pid); if (!string.IsNullOrEmpty(e)) r.Add(e); } if (r.Count > 0) break; Thread.Sleep(25); }
            }
            catch (Exception) { }
            finally { foreach (object s in ss) Marshal.ReleaseComObject(s); if (l != null) Marshal.ReleaseComObject(l); if (g != null) Marshal.ReleaseComObject(g); if (d != null) Marshal.ReleaseComObject(d); if (en != null) Marshal.ReleaseComObject(en); }
            return r;
        }
    }

    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioMeterInformation { [PreserveSig] int GetPeakValue(out float v); }

    // Intensidade do som que esta saindo agora, de 0 a 1
    public class Medida
    {
        IAudioMeterInformation m; DateTime tentar;
        public double Ler()
        {
#if DEMO
            double t = DateTime.Now.TimeOfDay.TotalSeconds; return .35 + .35 * Math.Abs(Math.Sin(t * 6.5)) + .2 * Math.Abs(Math.Sin(t * 13.7));
#else
            if (m == null) { if (DateTime.Now < tentar) return 0; tentar = DateTime.Now.AddSeconds(5); Abrir(); if (m == null) return 0; } float v; if (m.GetPeakValue(out v) != 0) { Fechar(); return 0; } return v;
#endif
        }
        void Abrir()
        {
            object en = null, o = null; IMMDevice d = null; try { en = new MMDeviceEnumerator(); if (((IMMDeviceEnumerator)en).GetDefaultAudioEndpoint(0, 1, out d) == 0 && d != null) { Guid g = typeof(IAudioMeterInformation).GUID; if (d.Activate(ref g, 23, IntPtr.Zero, out o) == 0) m = o as IAudioMeterInformation; } } catch (Exception) { }
            finally { if (d != null) Marshal.ReleaseComObject(d); if (en != null) Marshal.ReleaseComObject(en); }
        }
        public void Fechar() { if (m != null) { Marshal.ReleaseComObject(m); m = null; } }
    }

    public class Maquina
    {
        [StructLayout(LayoutKind.Sequential)] struct MEM { public uint tam, uso; public ulong total, livre, a, b, c, d, e; }
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long ocioso, out long nucleo, out long usuario);
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEM m);
        [DllImport("kernel32.dll")] static extern ulong GetTickCount64();
        long o0, k0, u0, rx0, tx0; DateTime t0 = DateTime.MinValue; public double Cpu, Mem, MemGb, MemTotal, Disco, DiscoLivre, DiscoTotal, Desce, Sobe; public readonly List<double> Hist = new List<double>(); public string Unidade = "";
        public void Ler()
        {
            long o, k, u; if (GetSystemTimes(out o, out k, out u)) { long tot = k - k0 + u - u0; if (k0 != 0 && tot > 0) Cpu = Math.Max(0, Math.Min(1, 1 - (double)(o - o0) / tot)); o0 = o; k0 = k; u0 = u; } Hist.Add(Cpu); if (Hist.Count > 60) Hist.RemoveAt(0);
            MEM m = new MEM(); m.tam = (uint)Marshal.SizeOf(typeof(MEM)); if (GlobalMemoryStatusEx(ref m) && m.total > 0) { MemTotal = m.total / 1073741824.0; MemGb = (m.total - m.livre) / 1073741824.0; Mem = MemGb / MemTotal; }
            try { DriveInfo d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)); Unidade = d.Name.TrimEnd('\\'); DiscoTotal = d.TotalSize / 1073741824.0; DiscoLivre = d.AvailableFreeSpace / 1073741824.0; Disco = 1 - DiscoLivre / DiscoTotal; } catch (Exception) { }
            try
            {
                long rx = 0, tx = 0; foreach (System.Net.NetworkInformation.NetworkInterface n in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()) { if (n.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up || n.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback || n.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Tunnel) continue; System.Net.NetworkInformation.IPv4InterfaceStatistics s = n.GetIPv4Statistics(); rx += s.BytesReceived; tx += s.BytesSent; }
                double dt = (DateTime.Now - t0).TotalSeconds; if (dt < 30 && dt > .2) { Desce = Math.Max(0, (rx - rx0) / dt); Sobe = Math.Max(0, (tx - tx0) / dt); } rx0 = rx; tx0 = tx; t0 = DateTime.Now;
            }
            catch (Exception) { }
        }
        public static string Ligado() { TimeSpan t = TimeSpan.FromMilliseconds(GetTickCount64()); return "ligado há " + (t.Days > 0 ? t.Days + (t.Days == 1 ? " dia e " : " dias e ") + t.Hours + " h" : t.Hours > 0 ? t.Hours + " h " + t.Minutes + " min" : t.Minutes + " min"); }
        public static string Taxa(double b) { return b > 1048576 ? (b / 1048576).ToString("0.0") + " MB/s" : (b / 1024).ToString("0") + " KB/s"; }
    }
}
