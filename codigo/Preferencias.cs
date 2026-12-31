// Preferencias, salvas em config.json ao lado do programa.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace BarraLateral
{
    [DataContract] public class Fixado
    {
        [DataMember] public string Nome;
        [DataMember] public string Id;
        [DataMember] public bool Arquivo;
        [DataMember] public string Icone;
        public bool Separador { get { return Id != null && Id.StartsWith("sep:"); } }
        public static Fixado Risca() { Fixado f = new Fixado(); f.Nome = "Separador"; f.Id = "sep:" + Guid.NewGuid().ToString("n").Substring(0, 8); return f; }
    }

    [DataContract] public class Opaco { [DataMember] public string Chave; [DataMember] public string Nome; [DataMember] public int Valor; }

    [DataContract] public class Config
    {
        [DataMember] public bool Direita;               // ate a versao 9; hoje quem manda e Lado
        [DataMember] public int Lado;                   // 0 esquerda, 1 em cima, 2 direita, 3 embaixo
        public bool Deitada { get { return Lado == 1 || Lado == 3; } }
        [DataMember] public bool BarraSolta;            // flutua, com espaco em volta
        [DataMember] public bool BarraFundo;            // false: so as pilulas aparecem
        // Sem encostar na borda: solta, ou sem fundo. Paineis e bordas se comportam como se a barra nao estivesse colada
        public bool Destacada { get { return Solta || !BarraFundo; } }
        public bool Solta { get { return BarraSolta || Aj.N("bar.longe") > 0 || Aj.N("bar.pontas") > 0; } }
        [DataMember] public bool BarraLivre;            // nao reserva espaco: as janelas passam por baixo dela
        [DataMember] public int BarraMarcaLugar;        // 0 do lado da borda da tela, 1 do outro lado do icone
        [DataMember] public int BarraSep;               // separadores: 0 linha, 1 ponto, 2 so o espaco
        [DataMember] public bool SepAuto;               // separa sozinho os fixados do que so esta aberto
        [DataMember] public int BarraRelogio;           // 0 data e hora, 1 so a hora, 2 so a data
        [DataMember] public int BarraMarca;             // aplicativo aberto: ver Barra.Marcas
        [DataMember] public bool BarraRotulo;           // a palavra Desktop
        [DataMember] public int AnimIcone;              // mouse no icone: 0 lupa, 1 subir, 2 os dois, 3 crescer sozinho, 4 afundar
        [DataMember] public int AnimEntrada;            // como os paineis entram: ver Voo.Entradas
        [DataMember] public int AnimAbrir;              // ao abrir um programa: 0 pular, 1 balancar, 2 pulsar, 3 virar, 4 tremer, 5 saltitar
        [DataMember] public string MinhaCor;            // base do tema Minhas cores
        [DataMember] public string MinhaCor2;           // e o destaque dele; vazio: a mesma cor
        [DataMember] public bool MusicaWeb;             // confirma musicas e busca capas num catalogo da internet
        [DataMember] public bool WidgetsLigados, WidgetsPresos;
        [DataMember] public List<WidgetConf> Widgets;
        [DataMember] public bool Placa;                 // janelas opacas desenhadas pela placa de video; gasta bem mais memoria
        [DataMember] public int Cor;
        [DataMember] public int LogoCor;               // icone do menu: 0 cores originais, 1 a do tema, 2 a escolhida
        [DataMember] public int LogoFundo;             // 0 sem fundo, 1 circulo, 2 quadrado, 3 anel, 4 moldura
        [DataMember] public int LogoGesto;             // o que ele faz com o mouse em cima, ver MarcasDoMenu.Gestos
        [DataMember] public int Logo;
        [DataMember] public string IconeMenu;
        [DataMember] public int Curva;
        [DataMember] public int Duracao;
        [DataMember] public bool Animar;
        [DataMember] public bool Cantos;
        [DataMember] public bool Iniciada;
        [DataMember] public int Tema;            // 0 papel de parede, 1 cor do Windows, 2+ temas prontos
        [DataMember] public int Destaque;        // -1 = cor do proprio tema
        [DataMember] public int Modo;            // 0 escuro, 1 claro, 2 igual ao Windows
        [DataMember] public bool EsconderBarra;
        [DataMember] public int EstadoOriginal;  // como a barra do Windows estava antes; -1 = intacta
        [DataMember] public bool IniciarComWindows;
        [DataMember] public bool Fundo;
        [DataMember] public int FundoTipo;       // 0 paisagem, 1 o do Windows, 2 imagem propria
        [DataMember] public string FundoImagem;
        [DataMember] public string FundoFrente;
        [DataMember] public bool Relogio;
        [DataMember] public int RelogioTamanho;
        [DataMember] public int RelogioAltura;
        [DataMember] public bool Mosaico;
        [DataMember] public int MosaicoVao;
        [DataMember] public bool MosaicoAnimar;
        [DataMember] public List<string> MosaicoFora;
        [DataMember] public List<string> Blocos;        // ordem do que aparece na barra
        [DataMember] public List<string> BandejaOrdem;
        [DataMember] public bool Previas;
        [DataMember] public bool Novidades; // procura versoes novas de tempos em tempos
        [DataMember] public int PreviaMais; // onde fica o contador de janelas: 0 em cima, 1 embaixo
        [DataMember] public int TeclaWin;               // 0 abre o menu da barra, 1 o painel rapido, 2 o Iniciar do Windows
        [DataMember] public bool TopoLigado;
        [DataMember] public int TopoBorda;              // 0 em cima, 1 embaixo, 2 esquerda, 3 direita
        static readonly int[] LADO_TOPO = { 1, 3, 0, 2 }, OPOSTA = { 1, 0, 3, 2 };
        // Se a barra ocupa a borda escolhida, o painel rapido usa a de frente
        public int BordaTopo { get { int b = Math.Max(0, Math.Min(3, TopoBorda)); return LADO_TOPO[b] == Lado ? OPOSTA[b] : b; } }
        [DataMember] public int TopoPos;
        [DataMember] public int TopoEspera;
        [DataMember] public string CidadeNome;
        [DataMember] public double CidadeLat;
        [DataMember] public double CidadeLon;
        [DataMember] public int NoticiasFonte;
        [DataMember] public string NoticiasUrl;
        [DataMember] public string Boneco;
        [DataMember] public string Mascote;            // quem danca com a musica; vazio: a capivara
        [DataMember] public int TopoTema;              // cores so do painel rapido: 0 as da barra, n o tema n - 1
        [DataMember] public int TopoFundo;             // desenho de fundo do painel rapido (TemasDoPainel.Fundos)
        [DataMember] public bool SemBalao;             // true: nada de balao com o nome ao passar o mouse na barra
        [DataMember] public bool SomFora;              // true: nao ouvir o som para descobrir se e musica
        [DataMember] public int OpacBarra;
        [DataMember] public int OpacPaineis;
        [DataMember] public List<Opaco> Opacos;
        [DataMember] public bool Vidro;                 // desfoque atras da barra
        [DataMember] public List<Num> Numeros;          // medidas mudadas pelo usuario (ver Ajustes.cs)
        [DataMember] public List<CorMinha> CoresMinhas;
        [DataMember] public List<BotaoMeu> Botoes;
        [DataMember] public string Fonte;
        [DataMember] public double[] MinhaCurva;
        [DataMember] public bool Moldura;
        [DataMember] public int MolduraModo;            // ver Moldura.Modos
        [DataMember] public bool MolduraLinha;
        [DataMember] public bool MolduraBarra;          // a onda tambem segue o mouse no lado da barra
        [DataMember] public bool AnimLupa;
        [DataMember] public bool AnimCascata;
        [DataMember] public bool AnimPulo;
        [DataMember] public int RelogioLado;
        [DataMember] public bool RelogioData;
        [DataMember] public bool Relogio12;
        [DataMember] public int RelogioPeso;
        [DataMember] public int RelogioOpac;
        [DataMember] public bool MenuDesk;
        public bool NoLugar { get { return ArqNovo && ArqPadrao; } } // o explorador novo atende no lugar do original
        [DataMember] public bool ArqPadrao;             // Win+E e o Explorador fixado abrem o explorador novo
        [DataMember] public bool ArqLista;
        [DataMember] public bool ArqOcultos;
        [DataMember] public bool ArqExtensoes;
        [DataMember] public bool ArqPastaTema;
        [DataMember] public int ArqOrdem;
        [DataMember] public bool ArqInverso;
        [DataMember] public List<string> ArqFavoritos;
        [DataMember] public int ArqGrupo;               // 0 sem grupos, 1 tipo, 2 data, 3 tamanho, 4 primeira letra
        [DataMember] public bool ArqPainel, ArqCaixas;  // o painel de detalhes, e as caixas de selecao
        [DataMember] public bool ArqLembrar;            // abre com as abas da ultima vez
        [DataMember] public List<string> ArqAbas;
        [DataMember] public int BuscaTecla;             // 0 Ctrl+Espaco, 1 Alt+Espaco, 2 desligada
        [DataMember] public List<string> BuscaFora;     // programas que usam esse atalho para outra coisa
        [DataMember] public List<Num> Usos;             // quantas vezes cada item foi aberto pela busca
        [DataMember] public bool AltTab;
        [DataMember] public bool WinTab;
        [DataMember] public List<Atalho> Atalhos;       // todos os atalhos de teclado; os tres campos de cima ficam para versoes antigas
        [DataMember] public List<Vivo> Vivos;           // icones de outros programas postos na barra
        [DataMember] public bool VivosPulo;             // o icone da um pulinho quando o programa o troca
        [DataMember] public bool CantosApps;
        [DataMember] public List<string> CantosFora;
        [DataMember] public bool CheiaPainel, CheiaBarra; // continuam aparecendo em tela cheia
        [DataMember] public int NoticiasTema;
        [DataMember] public bool SemBarra;              // a barra do Windows fica fora de vez
        [DataMember] public bool Protecao;
        [DataMember] public bool Rapida;                // paineis abrem em no maximo um quarto de segundo
        [DataMember] public bool DesenhoPlaca;          // sem uso desde a versao 8: cada janela usa sempre o desenho mais rapido para o tipo dela
        [DataMember] public bool TopoArrasto;           // o painel rapido so abre deslizando pela borda ate o centro
        [DataMember] public bool RespeitaBarra;
        [DataMember] public bool SetaTudo;              // a setinha mostra tambem os icones que o Windows deixa a vista
        [DataMember] public bool BuscaCheia, BuscaSemBorda; // o atalho da busca vale em tela cheia, e em tela cheia sem borda
        [DataMember] public bool PapelConvive;          // sai da frente do Wallpaper Engine e parecidos
        [DataMember] public bool PapelAcorda;           // pede ao Wallpaper Engine para continuar quando a animacao nao volta
        [DataMember] public bool PapelContinua;         // um quadro do papel animado fica no lugar do papel de parede do Windows
        [DataMember] public string PapelAntes, PapelAntesAjuste; // a imagem que estava la, para devolver
        [DataMember] public bool PapelBloqueio;         // e tambem na tela de bloqueio do Windows
        [DataMember] public int OpacConfig;             // opacidade so do programa de configuracoes
        [DataMember] public int OpacMenu;               // opacidade dos menus do botao direito
        [DataMember] public int MolduraLinhaTipo;       // 0 ao passar o mouse, 1 sempre acesa, 2 em degrade, 3 arco-iris
        [DataMember] public string VersaoVista;         // ultima versao que ja mostrou as novidades
        [DataMember] public bool ArqNovo, ArqExtrair, ArqZoom, ArqFotos; // o explorador novo e cada recurso dele
        [DataMember] public bool CurvaJanela, CurvaMax, CurvaCheia;
        [DataMember] public double BuscaX, BuscaY;      // lugar da busca, de 0 a 1 da tela; negativo: o de sempre
        [DataMember] public LoginConf Login;
        [DataMember] public AvisoConf Avisos;           // as notificacoes no visual da barra
        [DataMember] public bool WidgetsLivres;         // os widgets podem ficar por cima da barra
        // chegaram na 11.8
        [DataMember] public bool JanAnim;               // animar as janelas dos programas
        [DataMember] public int JanAbre, JanFecha, JanMove; // ver AnimJanelas
        [DataMember] public List<string> JanFora;
        [DataMember] public int BarraDegrade;           // fundo da barra: ver Barra.Degrades
        [DataMember] public int BarraPilula;            // pilulas: ver Barra.Pilulas
        [DataMember] public bool Barra12, BarraSegundos; // o relogio da barra
        [DataMember] public bool MenuSemIcones, MenuSemRapidas, MenuSemTeclas; // menu do botao direito
        [DataMember] public int MenuAnim;               // ver MenuModerno.Entradas
        [DataMember] public List<string> MenuFora;      // linhas escondidas do menu da area de trabalho
        [DataMember] public bool MesaDuplo;             // dois cliques no vazio escondem os icones
        [DataMember] public string FundoPasta;          // papel de parede que troca sozinho
        [DataMember] public int FundoTempo;             // minutos em cada imagem
        [DataMember] public bool FundoSortear, FundoCores;
        [DataMember] public int FundoEscuro, FundoTinta, FundoBorrao;
        [DataMember] public List<string> Ocultos;
        [DataMember] public List<Fixado> Fixados;

        public Config() { Padrao(); }
        [OnDeserializing] void Antes(StreamingContext c) { Padrao(); }
        void Padrao()
        {
            Login = new LoginConf(); Avisos = new AvisoConf(); Duracao = 600; Animar = true; Cantos = true; Ocultos = new List<string>(); Fixados = new List<Fixado>();
            Destaque = -1; EstadoOriginal = -1; IniciarComWindows = true; Fundo = true; Relogio = true; RelogioTamanho = 100; RelogioAltura = 10; MosaicoVao = 10; MosaicoAnimar = true; MosaicoFora = new List<string>();
            Blocos = new List<string>(BLOCOS); BandejaOrdem = new List<string>(BANDEJA); Previas = true; TopoLigado = true; TopoPos = 50; TopoEspera = 160; OpacBarra = 100; OpacPaineis = 100; Opacos = new List<Opaco>();
            Numeros = new List<Num>(); CoresMinhas = new List<CorMinha>(); Botoes = new List<BotaoMeu>(); MinhaCurva = new[] { .2, .9, .2, 1.08 }; Moldura = true; MolduraLinha = MolduraBarra = true; AnimLupa = AnimCascata = AnimPulo = true; RelogioLado = 50; RelogioData = true; RelogioPeso = 800; RelogioOpac = 100; MenuDesk = true; Novidades = true; ArqExtensoes = SetaTudo = PapelConvive = PapelAcorda = ArqNovo = ArqExtrair = ArqZoom = ArqFotos = true; ArqPastaTema = true; ArqFavoritos = new List<string>();
            JanAbre = 1; JanFecha = 1; JanFora = new List<string>(); MenuFora = new List<string>(); FundoTempo = 30; FundoCores = true; BuscaFora = new List<string>(); Protecao = Rapida = true; MusicaWeb = WidgetsLigados = SepAuto = true; Widgets = new List<WidgetConf>(); MinhaCor = "#7aa2ff"; Lado = -1; BarraFundo = BarraRotulo = true; TopoArrasto = RespeitaBarra = CurvaJanela = CurvaMax = true; BuscaX = BuscaY = -1; Usos = new List<Num>(); AltTab = WinTab = CantosApps = true; CantosFora = new List<string>();
        }
        public static readonly string[] BLOCOS = { "menu", "areas", "novo", "espaco", "apps", "hora", "bandeja", "energia", "desktop" }, BANDEJA = { "esp", "mos", "vol", "mic", "ling", "rede", "bt", "bat", "config" };
        static int Entre(int v, int a, int b) { return v < a ? a : v > b ? b : v; }
        static bool Numero(double v) { return !double.IsNaN(v) && !double.IsInfinity(v); }
        // Um arquivo estragado ou mexido a mao nao pode impedir a barra de abrir
        void Limpar()
        {
            foreach (List<string> l in new[] { MosaicoFora, Blocos, BandejaOrdem, ArqFavoritos, ArqAbas, BuscaFora, CantosFora, Ocultos, JanFora, MenuFora }) if (l != null) l.RemoveAll(delegate(string s) { return string.IsNullOrEmpty(s); });
            if (Fixados != null) Fixados.RemoveAll(delegate(Fixado f) { return f == null || !f.Separador && string.IsNullOrEmpty(f.Id); }); if (Botoes != null) Botoes.RemoveAll(delegate(BotaoMeu b) { return b == null || string.IsNullOrEmpty(b.Id); }); if (Opacos != null) Opacos.RemoveAll(delegate(Opaco o) { return o == null || string.IsNullOrEmpty(o.Chave); });
            if (Numeros != null) Numeros.RemoveAll(delegate(Num n) { return n == null || n.K == null || !Numero(n.V); }); if (Usos != null) Usos.RemoveAll(delegate(Num n) { return n == null || n.K == null || !Numero(n.V); }); if (CoresMinhas != null) CoresMinhas.RemoveAll(delegate(CorMinha m) { return m == null || m.K == null; });
            if (Widgets != null) foreach (WidgetConf w in Widgets) if (w != null) { if (!Numero(w.X)) w.X = .5; if (!Numero(w.Y)) w.Y = .5; w.Conferir(); } if (Array.Exists(MinhaCurva ?? new double[0], delegate(double v) { return !Numero(v); })) MinhaCurva = null; if (!Numero(BuscaX)) BuscaX = -1; if (!Numero(BuscaY)) BuscaY = -1; if (!Numero(CidadeLat) || !Numero(CidadeLon)) { CidadeLat = CidadeLon = 0; CidadeNome = null; }
            JanAbre = Entre(JanAbre, 0, AnimJanelas.Abre.Length - 1); JanFecha = Entre(JanFecha, 0, AnimJanelas.Fecha.Length - 1); JanMove = Entre(JanMove, 0, AnimJanelas.Move.Length - 1); BarraDegrade = Entre(BarraDegrade, 0, Barra.Degrades.Length - 1); BarraPilula = Entre(BarraPilula, 0, Barra.Pilulas.Length - 1); MenuAnim = Entre(MenuAnim, 0, MenuModerno.Entradas.Length - 1);
            FundoTempo = Entre(FundoTempo, 1, 1440); FundoEscuro = Entre(FundoEscuro, 0, 80); FundoTinta = Entre(FundoTinta, 0, 70); FundoBorrao = Entre(FundoBorrao, 0, 60); FundoTipo = Entre(FundoTipo, 0, 3); RelogioTamanho = Entre(RelogioTamanho, 20, 300); RelogioAltura = Entre(RelogioAltura, 0, 100); RelogioLado = Entre(RelogioLado, 0, 100); RelogioPeso = Entre(RelogioPeso, 100, 900); RelogioOpac = Entre(RelogioOpac, 5, 100); MosaicoVao = Entre(MosaicoVao, 0, 100); TopoPos = Entre(TopoPos, 0, 100); TopoEspera = Entre(TopoEspera, 30, 5000); TopoBorda = Entre(TopoBorda, 0, 3);
        }
        public void Conferir()
        {
            Limpar();
            if (Avisos == null) Avisos = new AvisoConf(); Avisos.Conferir(); if (Login == null) Login = new LoginConf(); if (Widgets == null) Widgets = new List<WidgetConf>(); Widgets.RemoveAll(delegate(WidgetConf w) { return w == null; }); if (Numeros == null) Numeros = new List<Num>(); if (CoresMinhas == null) CoresMinhas = new List<CorMinha>(); if (Botoes == null) Botoes = new List<BotaoMeu>(); if (ArqFavoritos == null) ArqFavoritos = new List<string>(); if (BuscaFora == null) BuscaFora = new List<string>(); if (Usos == null) Usos = new List<Num>(); if (JanFora == null) JanFora = new List<string>(); if (MenuFora == null) MenuFora = new List<string>(); if (CantosFora == null) CantosFora = new List<string>(); if (MinhaCurva == null || MinhaCurva.Length != 4) MinhaCurva = new[] { .2, .9, .2, 1.08 };
            foreach (string b in Bandeja.Extras.Keys) if (BandejaOrdem != null && !BandejaOrdem.Contains(b)) { BandejaOrdem.Add(b); if (Ocultos != null && b != "config" && !Ocultos.Contains(b)) Ocultos.Add(b); }
            foreach (BotaoMeu b in Botoes) if (BandejaOrdem != null && !BandejaOrdem.Contains("meu:" + b.Id)) BandejaOrdem.Add("meu:" + b.Id);
            if (Ocultos == null) Ocultos = new List<string>(); Ocultos = new List<string>(new HashSet<string>(Ocultos)); if (Fixados == null) Fixados = new List<Fixado>(); if (MosaicoFora == null) MosaicoFora = new List<string>(); if (Opacos == null) Opacos = new List<Opaco>();
            if (Blocos == null || Blocos.Count == 0) Blocos = new List<string>(BLOCOS); if (BandejaOrdem == null) BandejaOrdem = new List<string>(BANDEJA); foreach (string b in BANDEJA) if (!BandejaOrdem.Contains(b)) BandejaOrdem.Add(b);
            if (Ocultos.Remove("hora")) Blocos.Remove("hora"); // na versao 3 a hora se escondia por outra lista
            if (Lado < 0 || Lado > 3) { Lado = Direita ? 2 : 0; if (TopoBorda == 2 && !Direita) TopoBorda = 3; } Direita = Lado == 2; // vindo da versao 9, tudo fica no mesmo lugar
            Atalhos = BarraLateral.Atalhos.Conferir(Atalhos, this); if (Vivos == null) Vivos = new List<Vivo>(); Vivos.RemoveAll(delegate(Vivo v) { return v == null || string.IsNullOrEmpty(v.Chave); }); BandejaOrdem.RemoveAll(delegate(string b) { return b != null && b.StartsWith("app:") && !Vivos.Exists(delegate(Vivo v) { return "app:" + v.Chave == b; }); }); foreach (Vivo v in Vivos) if (!BandejaOrdem.Contains("app:" + v.Chave)) BandejaOrdem.Add("app:" + v.Chave);
            Duracao = Math.Max(150, Math.Min(1500, Duracao)); OpacBarra = Math.Max(30, Math.Min(100, OpacBarra)); OpacPaineis = Math.Max(30, Math.Min(100, OpacPaineis)); OpacConfig = OpacConfig == 0 ? OpacPaineis : Math.Max(30, Math.Min(100, OpacConfig)); OpacMenu = OpacMenu == 0 ? Math.Max(80, OpacPaineis) : Math.Max(30, Math.Min(100, OpacMenu)); // ate a 11.4 as duas eram uma so
        }

        static readonly string arq = Path.Combine(Registro.Pasta, "config.json");
// Segunda copia, em outra pasta: vale se a primeira se perder
        static readonly string reserva = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BarraLateral", "config.json");
        static Config Abrir(string a)
        {
            for (int i = 0; ; i++) try
                {
                    if (!File.Exists(a)) return null; byte[] b = File.ReadAllBytes(a); if (b.Length < 20) return null; Config c; using (MemoryStream m = new MemoryStream(b)) c = (Config)new DataContractJsonSerializer(typeof(Config)).ReadObject(m); if (c == null) return null; c.Conferir(); return c;
                }
                catch (IOException e) { if (i >= 15) { Registro.Erro("ler config", e); return null; } System.Threading.Thread.Sleep(120); } // logo depois de ligar, o antivirus pode estar com o arquivo
                catch (Exception e) { Registro.Erro("ler config", e); return null; }
        }
        // Nunca comeca do zero se existir alguma copia boa
        public static Config Ler()
        {
            string[] onde = { arq, arq + ".copia", arq + ".novo", reserva, arq + ".antigo" }; bool havia = false;
            for (int i = 0; i < onde.Length; i++) { Config c = Abrir(onde[i]); if (c == null) { havia |= File.Exists(onde[i]); continue; } if (i > 0) { try { if (File.Exists(arq)) File.Copy(arq, arq + ".ruim", true); } catch (Exception) { } Registro.Erro("config recuperada de " + Path.GetFileName(onde[i]), null); c.Salvar(); } return c; }
            if (havia) try { File.Copy(arq, arq + ".ruim", true); } catch (Exception) { } Config z = new Config(); z.Conferir(); return z;
        }
        // A gravacao acontece em outro fio: com o disco ocupado, esperar por ele travaria a tela
        static readonly object trava = new object(); static byte[] falta; static bool emFila, gravando;
        public static void Enfileirar() { emFila = true; }
        public static void Descarregar() { emFila = false; for (int i = 0; i < 100; i++) { lock (trava) if (!gravando && falta == null) return; System.Threading.Thread.Sleep(20); } }
        public void Salvar()
        {
            try
            {
                byte[] b = null;
                // outra parte do programa pode mexer numa lista bem na hora de gravar; antes disso a mudanca se perdia
                for (int i = 0; b == null; i++) try { using (MemoryStream m = new MemoryStream()) { new DataContractJsonSerializer(typeof(Config)).WriteObject(m, this); b = m.ToArray(); } } catch (InvalidOperationException) { if (i >= 9) { if (emFila) System.Threading.ThreadPool.QueueUserWorkItem(delegate { System.Threading.Thread.Sleep(400); if (emFila) Salvar(); }); return; } System.Threading.Thread.Sleep(3); }
                if (!emFila) { Gravar(b); return; }
                lock (trava) { falta = b; if (gravando) return; gravando = true; }
                System.Threading.ThreadPool.QueueUserWorkItem(delegate { while (true) { byte[] g; lock (trava) { g = falta; falta = null; if (g == null) { gravando = false; return; } } Gravar(g); } });
            }
            catch (Exception e) { Registro.Erro("salvar config", e); }
        }
// Escreve em um arquivo novo, confere que chegou ao disco e so entao troca; o anterior fica como copia
        static void Gravar(byte[] b)
        {
            try
            {
                string n = arq + ".novo"; Escrever(n, b);
                // um antivirus ou um programa de copia pode segurar o arquivo por um instante: tenta de novo antes de desistir
                for (int i = 0; ; i++) try { if (File.Exists(arq)) File.Replace(n, arq, arq + ".copia", true); else File.Move(n, arq); break; } catch (Exception) { if (i < 5) { System.Threading.Thread.Sleep(120); continue; } Escrever(arq, b); File.Delete(n); break; }
                try { Directory.CreateDirectory(Path.GetDirectoryName(reserva)); Escrever(reserva, b); } catch (Exception) { }
            }
            catch (Exception e) { Registro.Erro("salvar config", e); }
        }
        static void Escrever(string a, byte[] b) { using (FileStream f = new FileStream(a, FileMode.Create, FileAccess.Write, FileShare.Read, 4096, FileOptions.WriteThrough)) { f.Write(b, 0, b.Length); f.Flush(true); } }
    }
}
