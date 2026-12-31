// Widgets da area de trabalho: ficam logo acima do papel de parede, atras de todos os programas.
// Cada um so se redesenha quando o que ele mostra muda, e todos param quando algo cobre a tela.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace BarraLateral
{
    [DataContract] public class WidgetConf
    {
        [DataMember] public string Id, Tipo, Texto, Imagem;
        [DataMember] public double X, Y;               // lugar na area livre da tela, de 0 a 1
        [DataMember] public int Tamanho, Opac;         // em %
        [DataMember] public bool SemFundo, Destaque;   // sem cartao atras; cartao na cor de destaque
        [DataMember] public DateTime Data;
        // fotos, videos e GIFs
        [DataMember] public string Pasta;              // com uma pasta, o widget passa os arquivos dela
        [DataMember] public int Tempo, Troca, Encaixe; // segundos em cada um; ver Widget.Trocas e Widget.Encaixes
        [DataMember] public int Largura, Altura;       // o maior tamanho que a foto ou o video pode ter
        [DataMember] public int Quadro;                // ver Widget.Quadros
        [DataMember] public bool Sortear, Subpastas, Legenda, Pausado;
        [DataMember] public int Som;                   // volume do video; 0 e sem som
        // aparencia de qualquer widget
        [DataMember] public int Raio, Borda, Girar;
        [DataMember] public string Cor, BordaCor;      // vazio: a cor do tema
        // contadores: copos de agua e habitos
        [DataMember] public int Meta, Conta;
        [DataMember] public string Marcas;
        public WidgetConf() { Padrao(); }
        [OnDeserializing] void Antes(StreamingContext c) { Padrao(); }
        void Padrao() { Tamanho = 100; Opac = 90; Tempo = 10; Largura = 280; Altura = 420; Raio = 24; Meta = 8; }
        static int Entre(int v, int a, int b) { return v < a ? a : v > b ? b : v; }
        public void Conferir()
        {
            Tamanho = Entre(Tamanho, 50, 220); Opac = Entre(Opac, 10, 100); Tempo = Entre(Tempo, 2, 86400); Largura = Entre(Largura, 80, 1600); Altura = Entre(Altura, 60, 1200); Raio = Entre(Raio, 0, 80); Borda = Entre(Borda, 0, 40); Girar = Entre(Girar, -45, 45);
            Som = Entre(Som, 0, 100); Meta = Entre(Meta, 1, 30); Conta = Entre(Conta, 0, 99); Troca = Entre(Troca, 0, Widget.Trocas.Length - 1); Encaixe = Entre(Encaixe, 0, Widget.Encaixes.Length - 1); Quadro = Entre(Quadro, 0, Widget.Quadros.Length - 1);
        }
        public WidgetConf Copia() { return (WidgetConf)MemberwiseClone(); }
    }

    public static class Widgets
    {
        // tipo, nome, icone
        public static readonly string[][] Tipos = { new[] { "hora", "Relógio", "cal" }, new[] { "ponteiros", "Relógio de ponteiros", "ponto" }, new[] { "clima", "Clima", "nuvem" }, new[] { "musica", "Música", "music" }, new[] { "pc", "Desempenho", "pulso" }, new[] { "mes", "Calendário", "cal" }, new[] { "nota", "Nota", "pincel" }, new[] { "foto", "Foto", "img" }, new[] { "conta", "Contagem para uma data", "ponto" }, new[] { "foco", "Foco (cronômetro)", "caneca" }, new[] { "mascote", "Mascote dançante", "rosto" }, new[] { "vitrola", "Disco de música", "music" }, new[] { "tarefas", "Tarefas", "certo" }, new[] { "noticias", "Notícias", "jornal" }, new[] { "rede", "Internet", "wifi" }, new[] { "discos", "Discos", "disco" }, new[] { "mundo", "Relógio mundial", "globe" }, new[] { "passou", "Progresso do ano", "pulso" }, new[] { "ola", "Saudação", "sol" }, new[] { "lua", "Fase da lua", "moon" },
            new[] { "video", "Vídeo ou GIF", "tocar" }, new[] { "cartoes", "Relógio de cartões", "cal" }, new[] { "empe", "Relógio em pé", "cal" }, new[] { "extenso", "Hora por extenso", "cal" }, new[] { "aneis", "Anéis do tempo", "ponto" }, new[] { "semana", "Semana", "cal" }, new[] { "cronometro", "Cronômetro", "ponto" }, new[] { "ondas", "Ondas do som", "pulso" }, new[] { "faixa", "Música compacta", "music" }, new[] { "volume", "Volume", "vol" },
            new[] { "temperatura", "Clima compacto", "solnuvem" }, new[] { "sol", "Nascer e pôr do sol", "sol" }, new[] { "atalhos", "Atalhos dos fixados", "mos" }, new[] { "bateria", "Bateria", "bat" }, new[] { "agua", "Copos de água", "caneca" }, new[] { "habito", "Hábito da semana", "certo" }, new[] { "texto", "Texto livre", "pincel" }, new[] { "frase", "Frase do dia", "estrela" }, new[] { "dado", "Dado e moeda", "quadro" } };
        // como a lista aparece nas configuracoes
        public static readonly string[][] Grupos = { new[] { "Fotos e vídeos", "foto", "video" }, new[] { "Relógios e datas", "hora", "ponteiros", "cartoes", "empe", "extenso", "aneis", "mundo", "mes", "semana", "conta", "passou" }, new[] { "Música e som", "musica", "faixa", "vitrola", "ondas", "volume", "mascote" }, new[] { "Clima e céu", "clima", "temperatura", "sol", "lua" }, new[] { "Dia a dia", "nota", "tarefas", "habito", "agua", "foco", "cronometro", "texto", "frase", "ola", "noticias", "dado" }, new[] { "Computador", "pc", "rede", "discos", "bateria", "atalhos" } };
        static readonly List<Widget> abertos = new List<Widget>(); static readonly DispatcherTimer relogio = new DispatcherTimer(DispatcherPriority.Background); static Barra barra; static double dpi = 1; static IntPtr[] hs = new IntPtr[0]; static bool cheia;
        public static readonly Maquina Pc = new Maquina();
        public static string[] Tipo(string t) { foreach (string[] x in Tipos) if (x[0] == t) return x; return null; }

        public static void Ligar(Barra b, double d) { barra = b; dpi = d; if (olho == null) olho = new System.Threading.Timer(delegate { Espiar(); }, null, 1000, 200); relogio.Tick -= Tique; relogio.Tick += Tique; Refazer(); }
        // O aviso de "area de trabalho na frente" chega ate dois segundos depois quando ela e aberta por Win+D. Perguntar quem esta na frente nao custa nada
        static System.Threading.Timer olho; static IntPtr ultima; static void Espiar() { try { if (hs.Length == 0 || cheia) return; IntPtr f = Nat.GetForegroundWindow(); if (f == ultima || f == IntPtr.Zero) return; ultima = f; Frente(f); } catch (Exception e) { Registro.Erro("widgets", e); } }
        // Recria tudo: mudou o tema, a lista ou a tela
        public static void Refazer()
        {
            if (barra == null) return; foreach (Widget w in abertos) w.Encerrar(); abertos.Clear();
            if (Tema.C.WidgetsLigados) foreach (WidgetConf c in Tema.C.Widgets) if (Tipo(c.Tipo) != null) try { abertos.Add(new Widget(c, barra, dpi)); } catch (Exception e) { Registro.Erro("widget " + c.Tipo, e); }
            Junta(); Tique(null, null);
        }
        public static void Refazer(WidgetConf c) { int i = abertos.FindIndex(delegate(Widget w) { return w.C == c; }); if (i < 0) { Refazer(); return; } abertos[i].Montar(); Tique(null, null); }
        static void Junta() { List<IntPtr> l = new List<IntPtr>(); foreach (Widget w in abertos) l.Add(w.H); hs = l.ToArray(); Assentar(); }
        public static void Fechar() { relogio.Stop(); foreach (Widget w in abertos) w.Encerrar(); abertos.Clear(); hs = new IntPtr[0]; }
        public static void Cheia(bool sim) { if (cheia == sim) return; cheia = sim; foreach (Widget w in abertos) w.Visibility = sim ? Visibility.Hidden : Visibility.Visible; if (!sim) { foreach (Widget w in abertos) w.Acordar(); Teimar(); Tique(null, null); } }
        public static void Refrescar() { Tique(null, null); }
        public static void Reposicionar() { foreach (Widget w in abertos) w.Lugar(); }

        public static WidgetConf Novo(string tipo)
        {
            WidgetConf c = new WidgetConf(); c.Id = Guid.NewGuid().ToString("n").Substring(0, 8); c.Tipo = tipo; int n = Tema.C.Widgets.Count; c.X = .06 + n % 3 * .3; c.Y = .12 + n / 3 % 3 * .3; c.Data = DateTime.Today.AddDays(30); if (tipo == "conta") c.Texto = "Minha viagem"; if (tipo == "habito") c.Texto = "Exercício"; if (tipo == "texto") c.Texto = "Escreva o que quiser";
            List<WidgetConf> l = new List<WidgetConf>(Tema.C.Widgets); l.Add(c); bool todos = !Tema.C.WidgetsLigados || barra == null; Tema.C.Widgets = l; Tema.C.WidgetsLigados = true; Tema.C.Salvar(); if (todos) { Refazer(); return c; }
            // so ele nasce: refazer os outros faria tudo piscar, e videos e fotos recomecarem
            try { Widget w = new Widget(c, barra, dpi); abertos.Add(w); if (cheia) w.Visibility = Visibility.Hidden; } catch (Exception e) { Registro.Erro("widget " + c.Tipo, e); } Junta(); Tique(null, null); return c;
        }
        public static void Tirar(WidgetConf c) { List<WidgetConf> l = new List<WidgetConf>(Tema.C.Widgets); l.Remove(c); Tema.C.Widgets = l; Tema.C.Salvar(); Widget w = abertos.Find(delegate(Widget x) { return x.C == c; }); if (w == null) return; abertos.Remove(w); Junta(); w.Encerrar(); }

        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h); [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint c); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr d, string c, string t);
        static int giros; static volatile bool coberta;
        static void Tique(object s, EventArgs e)
        {
            relogio.Stop(); if (abertos.Count == 0) return; if (cheia) { bool conta = false; foreach (Widget w in abertos) if (w.Contando) { conta = true; w.Passar(); } if (conta) { relogio.Interval = TimeSpan.FromSeconds(1); relogio.Start(); } return; } IntPtr f = Nat.GetForegroundWindow(); bool coberto = coberta = f != IntPtr.Zero && IsZoomed(f); double espera = 60; bool leu = false;
            foreach (Widget w in abertos) { double t = w.Intervalo; if (t <= 0) continue; if (!coberto || w.Contando) { if ((w.C.Tipo == "pc" || w.C.Tipo == "rede") && !leu) { leu = true; Pc.Ler(); } w.Passar(); } espera = Math.Min(espera, coberto ? Math.Max(2, t) : t); }
            DateTime n = DateTime.Now; if (++giros % 5 == 0) Assentar(); if (espera >= 60) espera = 60.05 - n.Second - n.Millisecond / 1000.0; relogio.Interval = TimeSpan.FromSeconds(Math.Max(.2, espera)); relogio.Start();
        }
        static string Classe(IntPtr h) { StringBuilder b = new StringBuilder(32); Nat.GetClassName(h, b, 32); return b.ToString(); }
        // Chamado pelo fio de avisos: "mostrar a area de trabalho" traz a area para cima de tudo, e os widgets vao junto
        public static void Frente(IntPtr h) { if (hs.Length == 0) return; string c = Classe(h); Barra b = barra; if (coberta && b != null && !IsZoomed(h)) { coberta = false; b.Dispatcher.BeginInvoke(new Action(delegate { Tique(null, null); })); } if (b != null && (segura || Tema.C.WidgetsLivres || c == "WorkerW" || c == "Progman")) b.Dispatcher.BeginInvoke(new Action(Teimar), DispatcherPriority.Send); }
        // O Windows avisa antes de terminar de subir a area de trabalho, e as janelas ainda trocam de ordem depois disso: confere algumas vezes ate tudo parar
        static readonly int[] PASSOS = { 30, 90, 180, 400, 800, 1500, 3000 }; static int passo; static readonly DispatcherTimer confere = new DispatcherTimer(DispatcherPriority.Send);
        static void Teimar() { passo = 0; Assentar(); confere.Tick -= DeNovo; confere.Tick += DeNovo; confere.Stop(); confere.Interval = TimeSpan.FromMilliseconds(PASSOS[0]); confere.Start(); }
        static void DeNovo(object s, EventArgs e) { confere.Stop(); Assentar(); if (++passo < PASSOS.Length && abertos.Count > 0) { confere.Interval = TimeSpan.FromMilliseconds(PASSOS[passo] - PASSOS[passo - 1]); confere.Start(); } }
        // Logo acima da area de trabalho, abaixo de qualquer programa. So mexe se algum widget estiver fora do lugar
        public static void Assentar()
        {
            IntPtr[] l = hs; if (l.Length == 0) return; HashSet<IntPtr> livres = Livres(); IntPtr mesa = IntPtr.Zero, comum = IntPtr.Zero, alta = IntPtr.Zero; HashSet<IntPtr> certos = new HashSet<IntPtr>();
            Nat.EnumWindows(delegate(IntPtr h, IntPtr p)
            {
                bool cima = (Nat.GetWindowLongPtr(h, Nat.EXSTYLE).ToInt64() & 8) != 0; if (Array.IndexOf(l, h) >= 0) { certos.Add(h); return true; } if (FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) { mesa = h; return false; }
                int fora; if (!Nat.IsWindowVisible(h) || NatJ.IsIconic(h) || Nat.DwmGetWindowAttribute(h, 14, out fora, 4) == 0 && fora != 0) return true; if (cima) alta = h; else { comum = h; certos.Clear(); } return true; // um programa a vista embaixo do widget: o widget esta alto demais
            }, IntPtr.Zero); if (mesa == IntPtr.Zero) return; bool alguma = false;
            foreach (IntPtr h in l)
            {
                if (livres.Contains(h)) { alguma = true; continue; } if (!certos.Contains(h)) { if (comum != IntPtr.Zero) Nat.SetWindowPos(h, comum, 0, 0, 0, 0, 0x213); else { Nat.SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x213); if (alta != IntPtr.Zero) Nat.SetWindowPos(h, alta, 0, 0, 0, 0, 0x213); } }
                alguma |= (Nat.GetWindowLongPtr(h, Nat.EXSTYLE).ToInt64() & 8) != 0;
            }
            segura = alguma;
        }
        // Com a opcao ligada, um widget que encosta na barra fica por cima dela, a nao ser que um programa esteja no mesmo lugar: ai ele volta para tras, como os outros
        static HashSet<IntPtr> Livres()
        {
            HashSet<IntPtr> r = new HashSet<IntPtr>(); if (!Tema.C.WidgetsLivres || barra == null || abertos.Count == 0 || !barra.Dispatcher.CheckAccess()) return r; IntPtr hb = barra.Janela; RECT rb; if (hb == IntPtr.Zero || !NatJ.GetWindowRect(hb, out rb)) return r;
            Dictionary<IntPtr, RECT> toca = new Dictionary<IntPtr, RECT>(); foreach (Widget w in abertos) { RECT q; if (w.Arrastando) r.Add(w.H); else if (NatJ.GetWindowRect(w.H, out q) && Cruza(q, rb)) toca[w.H] = q; } if (toca.Count == 0) return r; HashSet<IntPtr> cobertos = new HashSet<IntPtr>(), acima = new HashSet<IntPtr>(); bool passou = false;
            Nat.EnumWindows(delegate(IntPtr h, IntPtr p)
            {
                if (h == hb) { passou = true; return true; } if (toca.ContainsKey(h)) { if (!passou) acima.Add(h); return true; } if (Array.IndexOf(hs, h) >= 0) return true; long ex = Nat.GetWindowLongPtr(h, Nat.EXSTYLE).ToInt64(); if ((ex & 8) != 0) return true; if (FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) return false;
                int fora; if (!Nat.IsWindowVisible(h) || NatJ.IsIconic(h) || Nat.DwmGetWindowAttribute(h, 14, out fora, 4) == 0 && fora != 0) return true; RECT j; if (!NatJ.GetWindowRect(h, out j)) return true; j.Left += 8; j.Right -= 8; j.Bottom -= 8; foreach (KeyValuePair<IntPtr, RECT> t in toca) if (Cruza(t.Value, j)) cobertos.Add(t.Key); return true;
            }, IntPtr.Zero);
            foreach (IntPtr h in toca.Keys) { if (cobertos.Contains(h)) continue; r.Add(h); if (!acima.Contains(h)) Nat.SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x213); } return r;
        }
        static bool Cruza(RECT a, RECT b) { return a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom; }
        public static void Soltar(bool sim)
        {
            Dictionary<Widget, RECT> onde = new Dictionary<Widget, RECT>(); foreach (Widget w in abertos) { RECT r; if (NatJ.GetWindowRect(w.H, out r)) onde[w] = r; } Tema.C.WidgetsLivres = sim; foreach (KeyValuePair<Widget, RECT> p in onde) p.Key.Fixar(p.Value); Tema.C.Salvar(); Reposicionar(); Teimar(); // ninguem sai do lugar ao trocar a opcao
        }
        // Com a area de trabalho na frente de tudo, o Windows poe atras dela qualquer janela comum de um programa em segundo plano. So nessa hora o widget fica "sempre visivel", e volta ao normal assim que um programa aparece
        static bool segura;
    }

    public partial class Widget : Window
    {
        public readonly WidgetConf C; public readonly IntPtr H; readonly Barra barra; readonly double dpi; readonly Border casca = new Border(); Action passar; double cada; bool fim, arrasta; POINT pego; int px, py; TextBox caixa;
        public double Intervalo { get { return cada; } }
        public void Passar() { if (passar != null) try { passar(); } catch (Exception e) { Registro.Erro("widget " + C.Tipo, e); passar = null; } }

        public Widget(WidgetConf c, Barra b, double d)
        {
            C = c; barra = b; dpi = d; Title = "Widget"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false; UseLayoutRounding = true; WindowStartupLocation = WindowStartupLocation.Manual; Left = -4000; Top = 0; SizeToContent = SizeToContent.WidthAndHeight; Content = casca;
            H = new WindowInteropHelper(this).EnsureHandle(); Nat.Estilo(H, Escreve ? Nat.TOOLWINDOW : Nat.TOOLWINDOW | Nat.NOACTIVATE); Fluidez.Janela(H); HwndSource.FromHwnd(H).AddHook(Msg); Deactivated += delegate { Keyboard.ClearFocus(); Widgets.Assentar(); };
            casca.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (Tema.C.WidgetsPresos) return; arrasta = true; NatJ.GetCursorPos(out pego); RECT r; NatJ.GetWindowRect(H, out r); px = r.Left; py = r.Top; if (Tema.C.WidgetsLivres) Nat.SetWindowPos(H, new IntPtr(-1), 0, 0, 0, 0, 0x213); casca.CaptureMouse(); };
            casca.MouseMove += delegate { if (!arrasta) return; POINT p; NatJ.GetCursorPos(out p); Nat.SetWindowPos(H, IntPtr.Zero, px + p.X - pego.X, py + p.Y - pego.Y, 0, 0, 0x15); };
            casca.MouseLeftButtonUp += delegate { Largar(); }; casca.LostMouseCapture += delegate { Largar(); }; casca.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; Opcoes(); }; SizeChanged += delegate { Lugar(); };
            Montar(); Show(); Lugar();
        }
        bool Escreve { get { return C.Tipo == "nota" || C.Tipo == "tarefas"; } } // estes aceitam o teclado
        IntPtr Msg(IntPtr h, int m, IntPtr w, IntPtr l, ref bool ok) { if (m == 0x21 && !Escreve) { ok = true; return new IntPtr(3); } return IntPtr.Zero; }
        // Volta a ser vista por inteiro: desfaz uma minimizacao, confere o lugar e desenha de novo
        public void Acordar() { if (fim) return; Fluidez.Erguer(H); Lugar(); casca.InvalidateVisual(); }
        public void Encerrar() { if (fim) return; Gravar(null, null); fim = true; if (limpa != null) limpa(); Midia.Parar(this); Close(); }

        RECT Area() { RECT a, m; Janelas.Livre(H, out a, out m); return Tema.C.WidgetsLivres ? m : a; }
        public bool Arrastando { get { return arrasta; } }
        public void Fixar(RECT r) { RECT a = Area(); C.X = Math.Round(Ima(r.Left, a.Left, a.Right - (r.Right - r.Left), 0), 4); C.Y = Math.Round(Ima(r.Top, a.Top, a.Bottom - (r.Bottom - r.Top), 0), 4); }
        public void Lugar()
        {
            if (arrasta || fim || ActualWidth < 1) return; RECT a = Area(); int w = (int)(ActualWidth * dpi), h = (int)(ActualHeight * dpi), x = a.Left + (int)Math.Round((a.Right - a.Left - w) * C.X), y = a.Top + (int)Math.Round((a.Bottom - a.Top - h) * C.Y); Nat.SetWindowPos(H, IntPtr.Zero, x, y, 0, 0, 0x15);
        }
        void Largar()
        {
            if (!arrasta) return; arrasta = false; casca.ReleaseMouseCapture(); RECT r, a = Area(); NatJ.GetWindowRect(H, out r); int w = r.Right - r.Left, h = r.Bottom - r.Top; if (r.Left == px && r.Top == py) { if (Tema.C.WidgetsLivres) Widgets.Assentar(); return; } int ima = (int)(14 * dpi);
            // encosta com a mesma margem nos cantos e no meio da tela
            double x = Ima(r.Left, a.Left, a.Right - w, ima), y = Ima(r.Top, a.Top, a.Bottom - h, ima); C.X = Math.Round(x, 4); C.Y = Math.Round(y, 4); Tema.C.Salvar(); Lugar(); if (Tema.C.WidgetsLivres) Widgets.Assentar();
        }
        static double Ima(int v, int ini, int fim, int ima) { if (fim <= ini) return 0; foreach (int alvo in new[] { ini + ima, (ini + fim) / 2, fim - ima }) if (Math.Abs(v - alvo) < ima) v = alvo; return Math.Max(0, Math.Min(1, (double)(v - ini) / (fim - ini))); }
        void Opcoes()
        {
            POINT p; NatJ.GetCursorPos(out p); List<Opcao> l = new List<Opcao>(); AcoesDaMidia(l); l.Add(new Opcao("Personalizar", "pincel", delegate { Central.AbrirEm(barra, Central.WIDGETS); })); l.Add(new Opcao("Maior", "plus", delegate { C.Tamanho = Math.Min(220, C.Tamanho + 10); Mudou(); })); l.Add(new Opcao("Menor", "menos", delegate { C.Tamanho = Math.Max(50, C.Tamanho - 10); Mudou(); }));
            if (!DeMidia) l.Add(new Opcao(C.SemFundo ? "Mostrar o fundo" : "Tirar o fundo", "quadro", delegate { C.SemFundo = !C.SemFundo; Mudou(); })); l.Add(new Opcao(Tema.C.WidgetsPresos ? "Soltar os widgets" : "Prender no lugar", Tema.C.WidgetsPresos ? "certo" : null, delegate { Tema.C.WidgetsPresos = !Tema.C.WidgetsPresos; Tema.C.Salvar(); })); l.Add(new Opcao(null, null, null)); l.Add(new Opcao("Remover", "lixo", delegate { Widgets.Tirar(C); Central.Redesenhar(); })); MenuModerno.Mostrar(p.X, p.Y, l);
        }
        void Mudou() { Tema.C.Salvar(); Montar(); Passar(); Central.Redesenhar(); }

        // ---------- Aparencia ----------
        Color tinta, fraca, ac, alto;
        public void Montar()
        {
            Gravar(null, null); bool d = C.Destaque && !C.SemFundo; tinta = d ? Tema.On : Tema.Tinta; fraca = d ? Tema.Mix(Tema.On, 72, Tema.Ac) : Tema.Fraca; ac = d ? Tema.On : MinhaCor(C.Cor, Tema.Ac); alto = d ? Tema.Mix(Tema.On, 18, Tema.Ac) : Tema.Alto; FontFamily = Tema.Fonte; if (limpa != null) { limpa(); limpa = null; } Midia.Parar(this); passar = null; avanca = null; mostrando = null; cada = 0; caixa = null; focado = null;
            casca.Background = C.SemFundo ? Tema.B(Color.FromArgb(1, 0, 0, 0)) : Tema.B(Tema.Vidrar(d ? MinhaCor(C.Cor, Tema.Ac) : Tema.Fundo, C.Opac)); casca.CornerRadius = new CornerRadius(C.Raio); casca.BorderThickness = new Thickness(C.SemFundo || DeMidia ? 0 : C.Borda); casca.BorderBrush = Tema.B(MinhaCor(C.BordaCor, d ? Tema.On : Tema.Ac)); casca.Padding = new Thickness(C.SemFundo ? 6 : 20); casca.Cursor = Tema.C.WidgetsPresos ? null : Cursors.SizeAll;
            FrameworkElement e; switch (C.Tipo) { case "hora": e = Hora(); break; case "ponteiros": e = Ponteiros(); break; case "clima": e = MontarClima(); break; case "musica": e = Musica(); break; case "pc": e = Computador(); break; case "mes": e = Mes(); break; case "nota": e = Nota(); break; case "foto": e = Foto(); break; case "conta": e = Conta(); break; case "mascote": e = Bicho(); break; case "vitrola": e = Vitrola(); break; case "tarefas": e = Tarefas(); break; case "noticias": e = Manchetes(); break; case "rede": e = Internet(); break; case "discos": e = Unidades(); break; case "mundo": e = Mundo(); break; case "passou": e = Progresso(); break; case "ola": e = Ola(); break; case "lua": e = FaseDaLua(); break; case "foco": e = Foco(); break; default: e = MontarMais(); break; }
            TransformGroup tg = new TransformGroup(); tg.Children.Add(new ScaleTransform(C.Tamanho / 100.0, C.Tamanho / 100.0)); if (C.Girar != 0) tg.Children.Add(new RotateTransform(C.Girar)); casca.LayoutTransform = tg; casca.Child = e; Passar();
        }
        static TextBlock Txt(double t, Color c, bool f) { TextBlock b = Ui.Texto("", t, c, f); b.TextWrapping = TextWrapping.NoWrap; b.TextTrimming = TextTrimming.CharacterEllipsis; return b; }
        static void Por(TextBlock t, string s) { if (t.Text != s) t.Text = s; }
        static readonly CultureInfo PT = CultureInfo.GetCultureInfo("pt-BR"); static string Maiuscula(string s) { return s.Length == 0 ? s : char.ToUpper(s[0]) + s.Substring(1); }

        FrameworkElement Hora()
        {
            StackPanel s = new StackPanel(); TextBlock h = Txt(76, ac, true), d = Txt(17, tinta, false); h.LineHeight = 78; h.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; h.HorizontalAlignment = d.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(h); s.Children.Add(d); cada = 60;
            passar = delegate { DateTime n = DateTime.Now; Por(h, n.ToString(Tema.C.Relogio12 ? "h:mm" : "HH:mm")); Por(d, Maiuscula(n.ToString("dddd, d 'de' MMMM", PT))); }; return s;
        }
        FrameworkElement Ponteiros()
        {
            const double T = 190; Canvas c = new Canvas(); c.Width = c.Height = T; for (int i = 0; i < 12; i++) { Rectangle m = new Rectangle(); bool g = i % 3 == 0; m.Width = g ? 5 : 3; m.Height = g ? 15 : 8; m.RadiusX = m.RadiusY = 2; m.Fill = Tema.B(g ? tinta : fraca); m.RenderTransform = new RotateTransform(i * 30, m.Width / 2, T / 2); Canvas.SetLeft(m, T / 2 - m.Width / 2); c.Children.Add(m); }
            Rectangle h = Ponteiro(c, 9, 50, T, tinta), n = Ponteiro(c, 6, 74, T, ac); Ellipse o = new Ellipse(); o.Width = o.Height = 14; o.Fill = Tema.B(ac); Canvas.SetLeft(o, T / 2 - 7); Canvas.SetTop(o, T / 2 - 7); c.Children.Add(o); cada = 60;
            passar = delegate { DateTime a = DateTime.Now; ((RotateTransform)h.RenderTransform).Angle = (a.Hour % 12 + a.Minute / 60.0) * 30; ((RotateTransform)n.RenderTransform).Angle = a.Minute * 6; }; return c;
        }
        static Rectangle Ponteiro(Canvas c, double w, double h, double t, Color k) { Rectangle r = new Rectangle(); r.Width = w; r.Height = h; r.RadiusX = r.RadiusY = w / 2; r.Fill = Tema.B(k); r.RenderTransform = new RotateTransform(0, w / 2, h); Canvas.SetLeft(r, t / 2 - w / 2); Canvas.SetTop(r, t / 2 - h); c.Children.Add(r); return r; }

        DateTime buscou;
        FrameworkElement MontarClima()
        {
            StackPanel s = new StackPanel(); s.Width = 268; Action pinta = delegate
            {
                s.Children.Clear(); OmTudo a = Clima.Atual; if (a == null || a.current == null) { TextBlock v = Ui.Texto(Clima.TemCidade ? "Buscando o clima..." : "Escolha sua cidade em Painel rápido, nas configurações.", 15, fraca, false); s.Children.Add(v); return; }
                Grid g = new Grid(); FrameworkElement i = Topo.Tr(Clima.Icone(a.current.weather_code, a.current.is_day == 1), 58, ac); i.HorizontalAlignment = HorizontalAlignment.Right; StackPanel t = new StackPanel(); TextBlock gr = Txt(44, tinta, true), no = Txt(15, fraca, false), ci = Txt(14, fraca, false); gr.Text = Math.Round(a.current.temperature_2m) + "°"; no.Text = Clima.Nome(a.current.weather_code); ci.Text = (Tema.C.CidadeNome ?? "").Split(',')[0]; t.Children.Add(ci); t.Children.Add(gr); t.Children.Add(no); g.Children.Add(t); g.Children.Add(i); s.Children.Add(g);
                if (a.daily == null || a.daily.time == null || a.daily.temperature_2m_max == null) return; int dias = Math.Min(a.daily.time.Length, a.daily.temperature_2m_max.Length); Grid f = new Grid(); f.Margin = new Thickness(0, 14, 0, 0); for (int k = 1; k <= 4 && k < dias; k++)
                {
                    f.ColumnDefinitions.Add(new ColumnDefinition()); StackPanel q = new StackPanel(); DateTime dia; DateTime.TryParse(a.daily.time[k], CultureInfo.InvariantCulture, DateTimeStyles.None, out dia); TextBlock n = Txt(13, fraca, false), m = Txt(14, tinta, true); n.HorizontalAlignment = m.HorizontalAlignment = HorizontalAlignment.Center; n.Text = dia.ToString("ddd", PT).TrimEnd('.'); m.Text = a.daily.temperature_2m_max[k].HasValue ? Math.Round(a.daily.temperature_2m_max[k].Value) + "°" : "";
                    q.Children.Add(n); FrameworkElement ic = Topo.Tr(Clima.Icone(a.daily.weather_code != null && k < a.daily.weather_code.Length && a.daily.weather_code[k].HasValue ? a.daily.weather_code[k].Value : 3, true), 22, ac); ic.Margin = new Thickness(0, 6, 0, 6); q.Children.Add(ic); q.Children.Add(m); Grid.SetColumn(q, k - 1); f.Children.Add(q);
                } s.Children.Add(f);
            };
            pinta(); cada = 60; passar = delegate { if ((DateTime.Now - buscou).TotalMinutes < (Clima.Atual == null ? 1 : 20)) return; buscou = DateTime.Now; if (Clima.TemCidade) Clima.Atualizar(delegate { Dispatcher.BeginInvoke(new Action(delegate { if (!fim) pinta(); })); }); }; buscou = DateTime.MinValue; return s;
        }

        FrameworkElement Musica()
        {
            Grid g = new Grid(); g.Width = 330; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(92) }); g.ColumnDefinitions.Add(new ColumnDefinition()); Border capa; Border cb = Topo.Capa(92, 16, out capa); cb.HorizontalAlignment = HorizontalAlignment.Left; g.Children.Add(cb);
            StackPanel s = new StackPanel(); s.VerticalAlignment = VerticalAlignment.Center; s.Margin = new Thickness(16, 0, 0, 0); Grid.SetColumn(s, 1); g.Children.Add(s); TextBlock t = Txt(17, tinta, true), a = Txt(14, fraca, false); s.Children.Add(t); s.Children.Add(a); StackPanel co = new StackPanel(); co.Orientation = Orientation.Horizontal; co.Margin = new Thickness(-6, 6, 0, 0); s.Children.Add(co); Botao[] bs = new Botao[3]; string[] ic = { "antes", "tocar", "depois" }, cm = { "TrySkipPreviousAsync", "TryTogglePlayPauseAsync", "TrySkipNextAsync" };
            for (int i = 0; i < 3; i++) { string k = cm[i]; Botao b = bs[i] = new Botao(Icones.Traco(ic[i], 17), null, delegate { Midia.Comando(k); }); b.Width = b.Height = 36; b.CornerRadius = new CornerRadius(18); b.Margin = new Thickness(0, 0, 4, 0); b.Tom(ac); co.Children.Add(b); }
            string visto = null; Action<Musica> pinta = delegate(Musica m) { Por(t, m.Tem ? m.Titulo : "Nada tocando"); Por(a, m.Tem ? (m.Artista == "" ? m.Fonte : m.Artista) : "Só músicas aparecem aqui"); co.Visibility = m.Tem ? Visibility.Visible : Visibility.Collapsed; Topo.PorCapa(capa, m.Capa); string p = m.Tocando ? "pausa" : "tocar"; if (p != visto) { visto = p; bs[1].Child = Icones.Traco(p, 17); } };
            pinta(Midia.Agora); Midia.Ouvir(this, delegate(Musica m) { Dispatcher.BeginInvoke(new Action(delegate { if (!fim) pinta(m); })); }, true); return g;
        }

        FrameworkElement Computador()
        {
            StackPanel s = new StackPanel(); s.Orientation = Orientation.Horizontal; Anel[] an = new Anel[3]; TextBlock[] tx = new TextBlock[3]; string[] nomes = { "CPU", "RAM", "Disco" };
            for (int i = 0; i < 3; i++) { StackPanel q = new StackPanel(); q.Margin = new Thickness(i == 0 ? 0 : 18, 0, 0, 0); Grid g = new Grid(); g.Width = g.Height = 76; an[i] = new Anel(8, alto, ac); g.Children.Add(an[i]); tx[i] = Txt(16, tinta, true); tx[i].HorizontalAlignment = HorizontalAlignment.Center; tx[i].VerticalAlignment = VerticalAlignment.Center; g.Children.Add(tx[i]); q.Children.Add(g); TextBlock n = Txt(14, fraca, false); n.Text = nomes[i]; n.HorizontalAlignment = HorizontalAlignment.Center; n.Margin = new Thickness(0, 8, 0, 0); q.Children.Add(n); s.Children.Add(q); }
            cada = 3; passar = delegate { double[] v = { Widgets.Pc.Cpu, Widgets.Pc.Mem, Widgets.Pc.Disco }; for (int i = 0; i < 3; i++) { string t = Math.Round(v[i] * 100) + "%"; if (tx[i].Text == t) continue; tx[i].Text = t; an[i].SetValue(Anel.ValorProperty, v[i]); } }; return s;
        }

        FrameworkElement Mes()
        {
            Border b = new Border(); b.Width = 268; b.Height = 270; DateTime visto = DateTime.MinValue; cada = 60; passar = delegate { if (visto == DateTime.Today) return; visto = DateTime.Today; b.Child = Topo.Calendario(b, new DateTime(visto.Year, visto.Month, 1), tinta, ac, C.Destaque && !C.SemFundo ? Tema.Ac : Tema.On); }; return b;
        }

        readonly DispatcherTimer grava = new DispatcherTimer();
        FrameworkElement Nota()
        {
            caixa = new TextBox(); caixa.Width = 240; caixa.MinHeight = 130; caixa.MaxHeight = 460; caixa.AcceptsReturn = true; caixa.TextWrapping = TextWrapping.Wrap; caixa.Background = Brushes.Transparent; caixa.BorderThickness = new Thickness(0); caixa.Foreground = Tema.B(tinta); caixa.CaretBrush = Tema.B(ac); caixa.SelectionBrush = Tema.B(ac); caixa.FontFamily = Tema.Fonte; caixa.FontSize = 16; caixa.Text = C.Texto ?? ""; caixa.Cursor = Cursors.IBeam; caixa.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden; caixa.ContextMenu = null;
            grava.Interval = TimeSpan.FromMilliseconds(700); grava.Tick -= Gravar; grava.Tick += Gravar; TextBlock dica = Ui.Texto("Escreva aqui", 16, fraca, false); dica.IsHitTestVisible = false; dica.Margin = new Thickness(4, 1, 0, 0); dica.Visibility = caixa.Text == "" ? Visibility.Visible : Visibility.Hidden; caixa.TextChanged += delegate { dica.Visibility = caixa.Text == "" ? Visibility.Visible : Visibility.Hidden; grava.Stop(); grava.Start(); };
            caixa.PreviewMouseLeftButtonDown += delegate { Activate(); }; caixa.LostKeyboardFocus += delegate { if (grava.IsEnabled) Gravar(null, null); }; DockPanel d = new DockPanel(); Border alca = new Border(); alca.Height = 18; alca.Margin = new Thickness(0, -10, 0, 4); alca.Background = Brushes.Transparent; Border risco = new Border(); risco.Width = 34; risco.Height = 4; risco.CornerRadius = new CornerRadius(2); risco.Background = Tema.B(alto); alca.Child = risco; DockPanel.SetDock(alca, Dock.Top); d.Children.Add(alca); Grid g = new Grid(); g.Children.Add(caixa); g.Children.Add(dica); d.Children.Add(g); return d;
        }
        void Gravar(object s, EventArgs e) { grava.Stop(); if (caixa == null || C.Texto == caixa.Text) return; C.Texto = caixa.Text; Tema.C.Salvar(); }

        FrameworkElement Conta()
        {
            StackPanel s = new StackPanel(); s.MinWidth = 170; TextBlock n = Txt(60, ac, true), d = Txt(15, fraca, false), t = Txt(17, tinta, true); t.MaxWidth = 260; foreach (TextBlock x in new[] { t, n, d }) { x.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(x); } cada = 60;
            passar = delegate { int k = (int)(C.Data.Date - DateTime.Today).TotalDays; Por(t, C.Texto ?? ""); Por(n, k == 0 ? "Hoje" : Math.Abs(k).ToString()); Por(d, k == 0 ? "chegou o dia" : k == 1 ? "dia" : k > 1 ? "dias" : k == -1 ? "dia atrás" : "dias atrás"); }; return s;
        }

        [DllImport("user32.dll")] static extern bool MessageBeep(uint t);
        // A contagem fica guardada fora da janela: trocar o tema refaz os widgets e nao pode zerar o tempo
        class Conta1 { public DateTime Ate; public TimeSpan Resta = TimeSpan.FromMinutes(25); public bool Anda; public double Total = 25 * 60; }
        static readonly Dictionary<string, Conta1> contas = new Dictionary<string, Conta1>(); Conta1 focado; public bool Contando { get { return focado != null && focado.Anda; } }
        FrameworkElement Foco()
        {
            int[] ms = { 5, 15, 25, 50 }; Conta1 q; if (!contas.TryGetValue(C.Id ?? "", out q)) contas[C.Id ?? ""] = q = new Conta1(); focado = q; StackPanel s = new StackPanel(); Grid g = new Grid(); g.Width = g.Height = 170; Anel an = new Anel(10, alto, ac); g.Children.Add(an); TextBlock t = Txt(38, tinta, true); t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(t); s.Children.Add(g); StackPanel co = new StackPanel(); co.Orientation = Orientation.Horizontal; co.HorizontalAlignment = HorizontalAlignment.Center; co.Margin = new Thickness(0, 12, 0, 0); s.Children.Add(co); Botao go = null; Action botao = delegate { FrameworkElement ic = Icones.Traco(q.Anda ? "pausa" : "tocar", 18); ic.VerticalAlignment = VerticalAlignment.Center; go.Child = ic; cada = q.Anda ? 1 : 0; };
            passar = delegate { TimeSpan r = q.Anda ? q.Ate - DateTime.Now : q.Resta; if (q.Anda && r.TotalSeconds <= 0) { q.Anda = false; r = q.Resta = TimeSpan.FromSeconds(q.Total); botao(); MessageBeep(0x30); } int seg = (int)Math.Ceiling(r.TotalSeconds); Por(t, seg / 60 + ":" + (seg % 60).ToString("00")); an.SetValue(Anel.ValorProperty, q.Total <= 0 ? 0 : Math.Min(1, seg / q.Total)); };
            go = new Botao(null, null, delegate { if (q.Anda) { q.Resta = q.Ate - DateTime.Now; q.Anda = false; } else { q.Ate = DateTime.Now + q.Resta; q.Anda = true; } botao(); Widgets.Refrescar(); }); go.Width = 44; go.Height = 36; go.Tom(ac); co.Children.Add(go); botao(); foreach (int m in ms) { int k = m; Botao b = new Botao(null, null, delegate { q.Anda = false; q.Total = k * 60; q.Resta = TimeSpan.FromMinutes(k); botao(); Passar(); }); TextBlock x = Txt(14, tinta, false); x.Text = k + ""; x.HorizontalAlignment = HorizontalAlignment.Center; x.VerticalAlignment = VerticalAlignment.Center; b.Child = x; b.Tom(tinta); b.Width = 34; b.Height = 36; co.Children.Add(b); } return s;
        }
    }
}
