// A barra: janela presa na borda da tela, area de trabalho virtual, fixados, relogio e bandeja.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

[assembly: System.Reflection.AssemblyTitle("Celestia Bar")]
[assembly: System.Reflection.AssemblyProduct("Celestia Bar")]
[assembly: System.Reflection.AssemblyCompany("Celestia Bar")]
[assembly: System.Reflection.AssemblyDescription("Barra para o Windows 10 e 11, de codigo aberto. https://github.com/Kis4/Celestia-Bar")]
[assembly: System.Reflection.AssemblyCopyright("Kis4 e colaboradores. Licenca GPL-3.0")]
[assembly: System.Reflection.AssemblyVersion("11.8.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("11.8.0.0")]

namespace BarraLateral
{
    public class Programa
    {
        public const string UNICA = "BarraLateral_Unica";
        static readonly string[] SINAIS = { "BarraLateral_Fechar", "BarraLateral_Config", "BarraLateral_Esconder", "BarraLateral_Restaurar", "BarraLateral_Remover", "BarraLateral_LoginLigar", "BarraLateral_LoginTirar", "BarraLateral_Apresentar" };

        // Sem argumento: abre a barra ou, se ela ja estiver aberta, as configuracoes.
        // /inicio, /fechar, /esconder, /restaurar e /guarda sao usados pelos atalhos e pela propria barra.
        [STAThread]
        public static void Main(string[] args)
        {
            string a = args.Length > 0 ? args[0].ToLowerInvariant() : "";
            if (a == "/guarda") { int pid; if (args.Length > 1 && int.TryParse(args[1], out pid)) BarraWindows.Guardar(pid, UNICA); return; }
            if (a == "/assinar") { try { Atualiza.Assinar(System.Reflection.Assembly.GetExecutingAssembly().Location, null); } catch (Exception e) { Registro.Erro("assinar", e); } return; } // chamado pelo instalador
            if (a == "/vigiar") { int v; int w = 0; if (args.Length > 2) int.TryParse(args[2], out w); if (args.Length > 1 && int.TryParse(args[1], out v)) Atualiza.Vigiar(v, w); return; }
            if (a == "/vigialogin") { int l; if (args.Length > 1 && int.TryParse(args[1], out l)) TelaLogin.Guardar(l); return; }
            if (a == "/guardaentrada") { Entrada.Guardar(UNICA, TelaLogin.ABERTO); return; }
            if (a == "/menuwindows") { int mx, my, r = 1; if (args.Length > 3 && int.TryParse(args[1], out mx) && int.TryParse(args[2], out my)) try { r = Casca.MenuAqui(mx, my, args[3]); } catch (Exception e) { Registro.Erro("menu do Windows", e); } Environment.Exit(r); }
            bool entrada = a == "/entrada"; if (entrada) { Entrada.Desarmar(); a = "/inicio"; } // o Windows abriu a barra no lugar da area de trabalho
            if (a == "/trocar") Atualiza.Chegou = true; Relogio.Start();
            // Aberta antes como administrador, a barra e intocavel para esta copia: sai sem alarde em vez de cair com erro
            try { using (new Mutex(false, UNICA)) foreach (string n in SINAIS) using (new EventWaitHandle(false, EventResetMode.AutoReset, n)) { } } catch (UnauthorizedAccessException e) { Registro.Erro("a barra ja esta aberta como administrador", e); return; }
            EventWaitHandle[] sinais = new EventWaitHandle[SINAIS.Length];
            for (int i = 0; i < sinais.Length; i++) sinais[i] = new EventWaitHandle(false, EventResetMode.AutoReset, SINAIS[i]);
            using (Mutex m = new Mutex(false, UNICA))
            {
                bool minha; try { minha = m.WaitOne(a == "/trocar" ? 45000 : 0); } catch (AbandonedMutexException) { minha = true; }
                if (!minha)
                {
                    if (entrada) { Entrada.Guardar(UNICA, TelaLogin.ABERTO); return; }
                    int s = a == "/fechar" ? 0 : a == "/esconder" ? 2 : a == "/restaurar" ? 3 : a == "/remover" ? 4 : a == "/login-ligar" ? 5 : a == "/login-tirar" ? 6 : a == "/apresentar" ? 7 : a == "/inicio" || a == "/instalado" || a == "/devolver" ? -1 : 1;
                    if (s >= 0) sinais[s].Set();
                    if (s == 0) { try { minha = m.WaitOne(8000); } catch (AbandonedMutexException) { minha = true; } if (minha) m.ReleaseMutex(); EsperarSaida(); }
                    if (s == 3)
                    {
                        Config r = Config.Ler(); for (int i = 0; i < 30 && r.EstadoOriginal >= 0; i++) { Thread.Sleep(100); r = Config.Ler(); }
                        if (r.EstadoOriginal >= 0) // a barra travou e nao respondeu: encerra e restaura daqui
                        {
                            System.Diagnostics.Process eu = System.Diagnostics.Process.GetCurrentProcess();
                            foreach (System.Diagnostics.Process p in System.Diagnostics.Process.GetProcessesByName(eu.ProcessName)) if (p.Id != eu.Id) try { p.Kill(); p.WaitForExit(2000); } catch (Exception) { }
                            r.EsconderBarra = r.SemBarra = false; r.Salvar(); BarraWindows.Mostrar(r);
                        }
                    }
                    return;
                }
                try
                {
                    if (a == "/fechar") { EsperarSaida(); return; }
                    Config c = Config.Ler(); if (a == "/restaurar") { c.EsconderBarra = c.SemBarra = false; c.Salvar(); BarraWindows.Mostrar(c); return; }
                    if (a == "/login-ligar" || a == "/login-tirar") { TelaLogin.AoIniciar(c, a == "/login-ligar"); return; }
                    if (a == "/devolver") { Tema.C = c; PapelContinuo.Tirar(); Avisos.Devolver(c); c.Avisos.Ligado = c.Login.Ligada = c.Login.AoLigar = c.EsconderBarra = c.SemBarra = c.IniciarComWindows = false; c.Salvar(); Config.Descarregar(); BarraWindows.Mostrar(c); Entrada.Desarmar(); Sistema.Inicio(false); return; } // o desinstalador pede: tudo do Windows volta a ser como era
                    Barra.Volta = a == "/instalado" || a == "/apresentar"; if (a == "/instalado") { c.EsconderBarra = Array.IndexOf(args, "mostrar") < 0; c.SemBarra &= c.EsconderBarra; c.IniciarComWindows = Array.IndexOf(args, "naoiniciar") < 0; c.Salvar(); } // as escolhas feitas no instalador
                    if (a == "/esconder" || a == "/remover") { c.EsconderBarra = true; c.SemBarra |= a == "/remover"; c.Salvar(); }
                    foreach (EventWaitHandle e in sinais) e.Reset(); if (a == "/trocar") c = Assentar(c); BarraWindows.Cedo(c);
                    bool tranca = a == "/inicio" && c.Login.Ligada && c.Login.AoLigar && (entrada || TelaLogin.SessaoNova()); if (tranca) Preto.Abrir();
                    if (entrada) { Entrada.Avisar(); Entrada.Vigiar(); if (!tranca) { Nat.LockWorkStation(); Entrada.Mesa(); } } Rodar(sinais, c, tranca);
                }
                finally { m.ReleaseMutex(); }
            }
            Fim();
        }
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr p, uint codigo);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        // Tudo ja foi gravado e devolvido. O encerramento comum do .NET as vezes fica preso num componente do Windows, e a barra sobrava na memoria sem janela nenhuma
        static void Fim()
        {
            while (Disco.Operando) Thread.Sleep(200); try { System.Runtime.ProfileOptimization.StartProfile(null); } catch (Exception) { } TerminateProcess(GetCurrentProcess(), 0);
        }

        public static readonly System.Diagnostics.Stopwatch Relogio = new System.Diagnostics.Stopwatch();
        // Depois de uma atualizacao: espera a versao antiga sair por inteiro e so entao le as configuracoes de novo.
        // Sem isto as duas ficavam vivas por um instante, disputando o teclado, o mouse e o espaco da barra, e o que era novo so funcionava ao reabrir
        static Config Assentar(Config c)
        {
            int eu; string n; using (System.Diagnostics.Process p = System.Diagnostics.Process.GetCurrentProcess()) { eu = p.Id; n = p.ProcessName; }
            for (int i = 0; i < 60; i++) { bool outra = false; foreach (System.Diagnostics.Process p in System.Diagnostics.Process.GetProcessesByName(n)) using (p) outra |= p.Id != eu; if (!outra) break; Thread.Sleep(100); }
            try { System.IO.File.Delete(System.IO.Path.Combine(Registro.Diario, "inicio.cache")); } catch (Exception) { } c = Config.Ler(); c.Salvar(); Atualiza.Anotar("configuracoes conferidas; montando a barra"); return c;
        }

        // So termina quando os outros processos da barra sairam, para o arquivo .exe ficar livre
        static void EsperarSaida()
        {
            string n = System.Diagnostics.Process.GetCurrentProcess().ProcessName;
            for (int i = 0; i < 50 && System.Diagnostics.Process.GetProcessesByName(n).Length > 1; i++) Thread.Sleep(100);
        }

        static void Depois(double ms, Action a) { System.Windows.Threading.DispatcherTimer t = new System.Windows.Threading.DispatcherTimer(); t.Interval = TimeSpan.FromMilliseconds(ms); t.Tick += delegate { t.Stop(); a(); }; t.Start(); }
        static void Rodar(EventWaitHandle[] sinais, Config c, bool inicio)
        {
            Fluidez.Inicio(); Config.Enfileirar(); RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly; Application app = new Application(); app.ShutdownMode = ShutdownMode.OnMainWindowClose; app.SessionEnding += delegate { Entrada.Armar(); PapelContinuo.Encerrando(); Depois(90000, delegate { Entrada.Desarmar(); TelaLogin.Anotar("o desligamento foi cancelado"); }); Tema.C.Salvar(); Config.Descarregar(); }; // desligando: grava antes de sair
            app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e) { Registro.Erro("barra", e.Exception); e.Handled = true; };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { Exception x = e.ExceptionObject as Exception; if (x != null) Registro.Erro("fatal", x); };
            try { System.Runtime.ProfileOptimization.SetProfileRoot(Registro.Diario); System.Runtime.ProfileOptimization.StartProfile("inicio.cache"); } catch (Exception) { } // abre mais rapido a partir da segunda vez
            foreach (Fixado f in c.Fixados) if (string.IsNullOrWhiteSpace(f.Nome) && f.Arquivo) f.Nome = System.IO.Path.GetFileNameWithoutExtension(f.Id);
            Medidor.Olhar(Dispatcher.CurrentDispatcher); Medidor.Trecho("ler o tema", delegate { Tema.C = c; Aj.Ler(); Tema.Aplicar(); Sistema.Inicio(c.IniciarComWindows); });
            Barra b = null; Medidor.Trecho("criar a barra", delegate { b = new Barra(); }); app.MainWindow = b;
            Action[] fazer = { b.Close, delegate { Central.Abrir(b); }, delegate { b.EsconderWindows(true); }, delegate { Tema.C.SemBarra = false; b.EsconderWindows(false); }, delegate { Tema.C.SemBarra = true; b.EsconderWindows(true); }, delegate { TelaLogin.AoIniciar(Tema.C, true); Central.Redesenhar(); }, delegate { TelaLogin.AoIniciar(Tema.C, false); Central.Redesenhar(); }, delegate { b.Apresentar(); } };
            for (int i = 0; i < sinais.Length; i++) { int n = i; Action f = delegate { if (n == 0 || n > 4 || !TelaLogin.Fechada) fazer[n](); }; ThreadPool.RegisterWaitForSingleObject(sinais[i], delegate { b.Dispatcher.BeginInvoke(f); }, null, -1, false); }
            bool mostrou = false; Action mostrar = delegate { if (mostrou) return; mostrou = true; Entrada.Mesa(); if (TelaLogin.Fechada) b.Topmost = false; Medidor.Trecho("mostrar a barra", b.Show); TelaLogin.PorCima(); }; TelaLogin.Saiu = delegate { if (mostrou) b.Voltar(); }; // nasce por baixo da tela de login e so sobe quando ela sai
            if (inicio) { TelaLogin.Pronta = mostrar; TelaLogin.Trancar(); Fluidez.Preparar(); Action olha = null; olha = delegate { if (mostrou) return; if (!TelaLogin.Fechada) mostrar(); else Depois(2000, olha); }; Depois(6000, olha); } else { Entrada.Desarmar(); mostrar(); } // trancada, a barra so nasce depois da senha
            TelaLogin.Ocio(); app.Run();
        }
    }

    // Um aplicativo na barra: fixado, aberto, ou os dois.
    public class ItemApp { public string Chave, Nome; public Grid Raiz; public Botao B; public Border Marca; public Fixado Pin; public List<Janela> J = new List<Janela>(); public Janela Modelo; }

    public class Barra : Window
    {
        static double LARG { get { return Aj.N("bar.largura"); } } static double PASSO { get { return Aj.N("bar.ponto"); } }
        // A barra pode estar em pe ou deitada: "curto" e a espessura dela, "longo" e o sentido em que os itens se seguem
        static bool Dt { get { return Tema.C.Deitada; } }
        static double Vao { get { return Tema.C.Solta ? Aj.N("bar.vao") : 0; } }
        // Solta, a barra guarda distancia tambem da borda animada da tela
        double Fora { get { return Vao + (Tema.C.Solta && Tema.C.Moldura ? Aj.N("borda.esp") / u : 0); } } double Espessura { get { return LARG + Vao + Fora; } }
        static DependencyProperty Longo { get { return Dt ? WidthProperty : HeightProperty; } }
        static void Caixa(FrameworkElement e, double curto, double longo) { if (Dt) { e.Height = curto; e.Width = longo; } else { e.Width = curto; e.Height = longo; } }
        static Thickness Ao(double v) { return Dt ? new Thickness(v, 0, v, 0) : new Thickness(0, v, 0, v); }
        static T Meio<T>(T e) where T : FrameworkElement { if (Dt) e.VerticalAlignment = VerticalAlignment.Center; else e.HorizontalAlignment = HorizontalAlignment.Center; return e; }
        static StackPanel Pilha() { StackPanel s = new StackPanel(); if (Dt) s.Orientation = Orientation.Horizontal; return s; }
        static double Tam(Size s) { return Dt ? s.Width : s.Height; }
        IntPtr hwnd; uint msgBarra, msgExplorer; bool registrada, cheia; double u = 1, dpi = 1;
        Estado est = new Estado(); Vigia vigia; Painel painel; Botao dono; int esperado = -1; DateTime ate;
        StackPanel pontos, fixados; Border ind; Botao bVol, bMic, bLing, bRede, bBt, bBat, bHora, bMais, bMos, bEsp; Border pStat, pHora; TextBlock tDia, tNum, tH, tM; ScrollViewer rolo;
        DateTime rodaAntes; readonly DispatcherTimer relogio = new DispatcherTimer();
        FundoTela papel; RECT ultimo; int ultLado; bool temUltimo; readonly Border casco = new Border(); Mosaico mosaico; string marca; Topo topo; Previa previa; Moldura moldura; Botao bMenu; bool entrou; Coluna coluna;

        public Barra()
        {
            Title = "Celestia Bar"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true;
            WindowStartupLocation = WindowStartupLocation.Manual; Left = 0; Top = 0; Width = LARG; Height = 700; AllowsTransparency = true; Vestir(); FontFamily = Tema.Fonte; FontWeight = FontWeights.Medium;
            UseLayoutRounding = true; Focusable = false; Nascer();
            SourceInitialized += delegate { Medidor.Trecho("  prender", Prender); };
            Closing += delegate { Soltar(); };
            AceitarArquivos(); PreviewMouseWheel += Roda; PreviewMouseMove += delegate { if (moldura != null) moldura.Tocar(); };
            relogio.Tick += delegate { Hora(); Segundo(); if (DateTime.Now > ate && est.Atual != real && real < est.Areas) { est.Atual = real; Pontos(); } Ritmo(); };
        }

        // Ja nasce no tamanho e no lugar certos: cada mudanca com a janela pronta desenharia a barra inteira outra vez
        void Nascer()
        {
            double w = SystemParameters.PrimaryScreenWidth, h = SystemParameters.PrimaryScreenHeight; if (w < 200 || h < 200) return; u = Math.Max(.72, Math.Min(1.2, h / 860)); double g = Math.Round((Espessura + Aj.N("bar.longe")) * u); int l = Tema.C.Lado;
            Width = Dt ? w : g; Height = Dt ? g : h; Left = l == 2 ? w - g : 0; Top = l == 3 ? h - g : 0; casco.LayoutTransform = new ScaleTransform(u, u);
        }

        // ---------- AppBar: reserva a borda para as janelas maximizadas nao passarem por baixo ----------
        void Prender()
        {
            hwnd = new WindowInteropHelper(this).Handle; HwndSource src = HwndSource.FromHwnd(hwnd);
            dpi = src.CompositionTarget.TransformToDevice.M11;
            Nat.Estilo(hwnd, Nat.TOOLWINDOW | Nat.NOACTIVATE);
            msgBarra = Nat.RegisterWindowMessage("BarraLateral_AppBar"); msgExplorer = Nat.RegisterWindowMessage("TaskbarCreated");
            src.AddHook(Mensagem); Icones.Escala = Math.Max(1, dpi * 1.2);
            Medidor.Trecho("  reservar o espaco", Registrar); Medidor.Trecho("  montar", Montar); Medidor.Trecho("  posicionar", Posicionar); mosaico = new Mosaico(); Medidor.Trecho("  papel e barra do Windows", Segundo);
            Medidor.Fio("tela da barra"); Medidor.Trecho("  avisos", Eventos.Ligar); Medidor.Ligar(); Ritmo(); relogio.Start();
            Cheia.Conferir = delegate { if (Caida() || emCheia != Cheia.Agora || moldura != null && moldura.Caida()) Dispatcher.BeginInvoke(new Action(Firmar)); };
            Cheia.Ligar(delegate { Dispatcher.BeginInvoke(new Action(delegate { TelaCheia(Cheia.Agora); }), DispatcherPriority.Send); }); vigia = new Vigia(delegate(Estado e) { Dispatcher.BeginInvoke(new Action(delegate { Medidor.Obra("atualizar a barra", delegate { Receber(e); }); })); });
            Apps.Carregar(delegate { Dispatcher.BeginInvoke(new Action(PrimeiraVez)); });
            Medidor.Trecho("  painel rapido", delegate { topo = new Topo(this, dpi); }); Medidor.Trecho("  previas", delegate { previa = new Previa(this, dpi); }); Medidor.Trecho("  teclas", Teclas); Vidrar();
            Depois(700, delegate { Medidor.Trecho("  bordas", NovaMoldura); Gatilho.Moveu = delegate { if (moldura != null) moldura.Tocar(); }; Arredondar(); MenuDesk.Ligar(this); CantosApps.Ligar(dpi); Widgets.Ligar(this, dpi); Atualiza.Ligar(delegate { Dispatcher.BeginInvoke(new Action(delegate { AvisarNova(); })); }); Atualiza.Avisar(); Despertador.Ligar(); PapelContinuo.Ligar(); Avisos.Ligar(this); AnimJanelas.Ligar(Dispatcher); PapelDaPasta.Mudou = delegate { Dispatcher.BeginInvoke(new Action(delegate { if (Tema.C.Tema == 0 && Tema.C.FundoCores) Retemar(); else Papel(); })); }; PuxarDoWindows.Ligar(this); Depois(1800, delegate { Organizacao.Arrumar(); if (Atualiza.Chegou) Reatar(); Novidade(); }); });
            Fluidez.Soltos = delegate { if (painel != null) painel.Esvaziar(); if (topo != null) topo.Esvaziar(); };
            Fluidez.Janela(hwnd); Fluidez.Preparar(); Fluidez.Proteger(); Depois(2600, delegate { Fluidez.Aquecer(Dispatcher, delegate { if (painel == null) painel = new Painel(this, dpi); painel.Aquecer(); }, delegate { topo.Aquecer(); }, delegate { MenuModerno.Aquecer(); }, delegate { if (busca == null) busca = new Busca(this, dpi); busca.Aquecer(); }, delegate { Alternar a = Alt; }, delegate { Depois(9000, delegate { ThreadPool.QueueUserWorkItem(delegate { Fluidez.Reservar(); }); }); }); });
        }
        // Logo depois de atualizar: tudo o que se liga ao Windows e ligado de novo, com a versao antiga ja fora do caminho
        void Reatar() { Teclas(); MenuDesk.Ligar(this); CantosApps.Repintar(); AjustarTopo(true); Fixados(); Status(); }
        // Na primeira vez que uma versao abre, as configuracoes mostram o que chegou e onde fica
        void Novidade()
        {
            Config c = Tema.C; string v = Atualiza.Versao; if (c.VersaoVista == v) return; bool avisa = Atualiza.Chegou; c.VersaoVista = v; c.Salvar(); if (avisa && !cheia && !TelaLogin.Fechada) Central.AbrirEm(this, 0);
        }
        void NovaMoldura() { if (moldura != null) moldura.Fechar(); moldura = new Moldura(hwnd, dpi); moldura.Apareceu = delegate { Dispatcher.BeginInvoke(new Action(delegate { NaFrente(); if (topo != null) topo.Ajustar(emCheia && !Tema.C.CheiaPainel); })); }; }
        APPBARDATA Dados() { APPBARDATA d = new APPBARDATA(); d.cbSize = Marshal.SizeOf(typeof(APPBARDATA)); d.hWnd = hwnd; d.uCallbackMessage = msgBarra; return d; }
        void Registrar() { APPBARDATA d = Dados(); Nat.SHAppBarMessage(0, ref d); registrada = true; }
        void Soltar()
        {
            AnimJanelas.Desligar(); Cheia.Desligar(); Despertador.Desligar(); PapelContinuo.Desligar(); Avisos.Desligar(); PuxarDoWindows.Desligar(); SegundoPlano.Parar(ouveBandeja); Atualiza.Desligar(); Widgets.Fechar(); Config.Descarregar(); Medidor.Final(); Fluidez.Fim(); relogio.Stop(); if (vigia != null) vigia.Parar();
            if (mosaico != null) { mosaico.Sair(); mosaico = null; }
            if (BarraWindows.Escondida) BarraWindows.Mostrar(Tema.C); Config.Descarregar(); // depois daqui nada mais e gravado: a versao nova pode estar esperando para ler
            if (papel != null) { papel.Fechar(); papel = null; }
            Teclado.Win = null; Teclado.Captar = null; Teclado.Regras = new Regra[0]; Teclado.Ligar(); CantosApps.Desligar(); if (alternar != null) alternar.Close(); if (busca != null) busca.Close(); MenuDesk.Desligar(); MenuModerno.Encerrar(); Gatilho.Moveu = null; if (moldura != null) { moldura.Fechar(); moldura = null; } Opacidade.Devolver(); if (topo != null) topo.Encerrar(); if (previa != null) previa.Close();
            if (painel != null) painel.Close(); Cantos.Fechar(); Eventos.Desligar();
            if (registrada) { APPBARDATA d = Dados(); Nat.SHAppBarMessage(1, ref d); registrada = false; }
        }
        // Tecla Windows
        public void Teclas() { Teclado.Win = Tema.C.TeclaWin == 2 ? null : (Action)delegate { Na(AoTeclar); }; Teclado.Regras = Atalhos.Regras(this);
            Teclado.Soltou = delegate { Na(delegate { Alt.Soltar(); }); }; Teclado.Cancelar = delegate { Na(delegate { Alt.Cancelar(); }); }; Teclado.Andar = delegate(int x, int y) { Na(delegate { Alt.Andar(x, y); }); }; Teclado.Confirmar = delegate { Na(delegate { Alt.Confirmar(); }); }; Teclado.FecharUma = delegate { Na(delegate { Alt.FecharJanela(); }); }; Teclado.Ligar();
        }
        Alternar alternar; Busca busca; Alternar Alt { get { if (alternar == null) alternar = new Alternar(this, dpi); return alternar; } }
        // O gancho do teclado nunca espera pela barra: ele so entrega o pedido a esta fila, em ordem
        readonly System.Collections.Concurrent.BlockingCollection<Action> pedidos = new System.Collections.Concurrent.BlockingCollection<Action>(); Thread carteiro;
        void Na(Action a) { if (carteiro == null) { carteiro = new Thread(delegate() { foreach (Action p in pedidos.GetConsumingEnumerable()) Dispatcher.BeginInvoke(p, DispatcherPriority.Send); }); carteiro.IsBackground = true; carteiro.Priority = ThreadPriority.AboveNormal; carteiro.Start(); } pedidos.Add(a); }
        public void Cantear() { CantosApps.Ligar(dpi); }
        public void Pedir(Action a) { Na(a); }
        public void TrocarJanela(int p) { Na(delegate { Alt.Passo(p); }); }
        public void VerTudo() { Fechar(); Alt.AlternarGeral(); }
        public void AbrirMenu() { AoTeclar(false); }
        public void AbrirSegundo() { if (Onze.Sim && !SegundoPlano.Legivel) BarraWindows.Setinha(); else { NaFrente(); Abrir(bEsp.IsVisible ? bEsp : bMenu.IsVisible ? bMenu : bMais, SegundoPlano.Painel); } }
        public void AlternarMosaico() { Tema.C.Mosaico = !Tema.C.Mosaico; Tema.C.Salvar(); Eventos.Acordar(); Status(); Central.Redesenhar(); }
        public void AlternarMic() { bool n = !est.MicMudo; est.MicMudo = n; ThreadPool.QueueUserWorkItem(delegate { Som.Mudo(1, n); }); Status(); }
        public void AbrirBusca() { if (busca == null) busca = new Busca(this, dpi); busca.Trocar(); }
        public void AbrirTopo() { if (!topo.Aberto) topo.Abrir(true); }
        public void AlternarTopo() { if (topo.Aberto) topo.Fechar(); else topo.Abrir(true); }
        public bool Embaixo(POINT p) { return p.X >= Left * dpi && p.X < (Left + Width) * dpi && p.Y >= Top * dpi && p.Y < (Top + Height) * dpi; }
        void AoTeclar() { AoTeclar(Tema.C.TeclaWin == 1); }
        void AoTeclar(bool rapido)
        {
            if (TelaLogin.Fechada) return;
            if (rapido) { NaFrente(); if (topo.Aberto) topo.Fechar(); else topo.Abrir(true); return; } if (cheia) { Topmost = true; Nat.SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x13 | 0x40); } NaFrente();
            Botao b = coluna.Children.Contains((UIElement)bMenu.Parent) ? bMenu : bMais; Abrir(b, Paineis.Menu); if (cheia) { Action some = painel.AoFechar; painel.AoFechar = delegate { some(); if (cheia) { Topmost = false; Nat.SetWindowPos(hwnd, new IntPtr(1), 0, 0, 0, 0, 0x13 | 0x80); } }; }
        }
        public bool MonitorAoLado { get { POINT p; int l = Tema.C.Lado; p.X = (int)((l == 2 ? Left + Width + 20 : l == 0 ? Left - 20 : Left + Width / 2) * dpi); p.Y = (int)((l == 1 ? Top - 20 : l == 3 ? Top + Height + 20 : Top + Height / 2) * dpi); return MonitorFromPoint(p, 0) != IntPtr.Zero; } }
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(POINT p, uint f);
        public void AjustarTopo(bool refazer) { if (topo == null) return; if (refazer) topo.Retemar(); topo.Ajustar(emCheia && !Tema.C.CheiaPainel); }
        public void Opacar() { Vestir(); Vidrar(); Arquivos.Opacar(); if (painel != null) painel.Opacar(); Arredondar(); Central.Opacar(); }

        // O fundo fica transparente e os icones continuam solidos
        void Vestir()
        {
            // quase invisivel, mas ainda recebe o mouse
            Brush f = Tema.C.BarraFundo ? Pintura() : Tema.B(Color.FromArgb(1, 0, 0, 0)); bool solta = Tema.C.Solta;
            Background = solta ? Brushes.Transparent : f; casco.Background = solta ? f : null; int l = Tema.C.Lado; casco.Margin = new Thickness(l == 2 ? Vao : Fora, l == 3 ? Vao : Fora, l == 0 ? Vao : Fora, l == 1 ? Vao : Fora); casco.CornerRadius = new CornerRadius(solta ? Aj.N("bar.curva") : 0);
            // solta, o contorno da a volta; presa na borda, so o lado de dentro da tela aparece
            double e = Tema.C.BarraFundo ? Aj.N("bar.contorno") : 0; casco.BorderBrush = e > 0 ? Tema.B(Aj.CorDe("Contorno") ?? Tema.Ac) : null; casco.BorderThickness = solta ? new Thickness(e) : new Thickness(l == 2 ? e : 0, l == 3 ? e : 0, l == 0 ? e : 0, l == 1 ? e : 0);
        }
        public static readonly string[] Degrades = { "Cor lisa", "Dois tons", "Com um toque do destaque", "Destaque forte", "Destaque no meio" }, Pilulas = { "Cheias", "Só o contorno", "Sem pílulas", "Na cor de destaque" };
        static Brush Pintura()
        {
            Color a = Aj.CorDe("FundoBarra") ?? Tema.Fundo; int o = Math.Max(1, Tema.C.OpacBarra), d = Tema.C.BarraDegrade; if (d == 0) return Tema.B(Tema.Vidrar(a, o)); Color b = d == 1 ? Tema.Alto : Tema.Mix(Tema.Ac, d == 2 ? 24 : d == 3 ? 58 : 38, a);
            LinearGradientBrush g = new LinearGradientBrush(); g.StartPoint = new Point(0, 0); g.EndPoint = Dt ? new Point(1, 0) : new Point(0, 1); g.GradientStops.Add(new GradientStop(Tema.Vidrar(a, o), 0)); if (d == 4) { g.GradientStops.Add(new GradientStop(Tema.Vidrar(b, o), .5)); g.GradientStops.Add(new GradientStop(Tema.Vidrar(a, o), 1)); } else g.GradientStops.Add(new GradientStop(Tema.Vidrar(b, o), 1)); g.Freeze(); return g;
        }
        [StructLayout(LayoutKind.Sequential)] struct ACENTO { public int estado, flags; public uint cor; public int anim; }
        [StructLayout(LayoutKind.Sequential)] struct ATRIB { public int id; public IntPtr dado; public int tam; }
        [DllImport("user32.dll")] static extern int SetWindowCompositionAttribute(IntPtr h, ref ATRIB a);
        // Desfoque atras da barra, feito pelo proprio Windows
        public void Vidrar()
        {
            try { ACENTO c = new ACENTO(); c.estado = Tema.C.Vidro && Tema.C.OpacBarra < 100 && !Tema.C.Destacada ? 3 : 0; GCHandle g = GCHandle.Alloc(c, GCHandleType.Pinned); try { ATRIB a; a.id = 19; a.dado = g.AddrOfPinnedObject(); a.tam = Marshal.SizeOf(typeof(ACENTO)); SetWindowCompositionAttribute(hwnd, ref a); } finally { g.Free(); } } catch (EntryPointNotFoundException) { }
        }
        // As bordas da tela tambem reservam uma faixa; a barra continua ocupando a altura toda
        void Esticar(ref APPBARDATA d, RECT m) { if (!Tema.C.Moldura) return; int e = (int)Math.Round(Aj.N("borda.esp") * dpi) + 2; if (Dt) { if (d.rc.Left - m.Left <= e) d.rc.Left = m.Left; if (m.Right - d.rc.Right <= e) d.rc.Right = m.Right; return; } if (d.rc.Top - m.Top <= e) d.rc.Top = m.Top; if (m.Bottom - d.rc.Bottom <= e) d.rc.Bottom = m.Bottom; }

        // A faixa da barra, encostada na borda escolhida
        static void Faixa(ref RECT r, int larg) { int l = Tema.C.Lado; if (l == 0) r.Right = r.Left + larg; else if (l == 1) r.Bottom = r.Top + larg; else if (l == 2) r.Left = r.Right - larg; else r.Top = r.Bottom - larg; }
        static bool Igual(RECT a, RECT b) { return a.Left == b.Left && a.Top == b.Top && a.Right == b.Right && a.Bottom == b.Bottom; }
        static bool Livre(RECT trab, RECT r) { int l = Tema.C.Lado; return l == 0 ? trab.Left == r.Right : l == 1 ? trab.Top == r.Bottom : l == 2 ? trab.Right == r.Left : trab.Bottom == r.Top; }
        int Grossura { get { return Dt ? ultimo.Bottom - ultimo.Top : ultimo.Right - ultimo.Left; } }
        RECT casa; bool adiar;
        // Dentro da faixa: afastada da borda da tela e recuada nas pontas
        void Casa(ref RECT r)
        {
            int l = Tema.C.Lado, d = (int)Math.Round(Aj.N("bar.longe") * u * dpi), p = (int)((Dt ? r.Right - r.Left : r.Bottom - r.Top) * Aj.N("bar.pontas") / 100); if (l == 0) r.Left += d; else if (l == 1) r.Top += d; else if (l == 2) r.Right -= d; else r.Bottom -= d;
            if (Dt) { r.Left += p; r.Right -= p; } else { r.Top += p; r.Bottom -= p; }
        }
        // So move a barra, enquanto a medida ainda esta sendo arrastada; o espaco das janelas muda quando ela for solta
        public void Deslocar() { adiar = true; try { Vestir(); Posicionar(); } finally { adiar = false; } }
        void Posicionar()
        {
            if (!registrada) return;
            MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
            Nat.GetMonitorInfo(Nat.MonitorFromWindow(IntPtr.Zero, 1), ref mi); int lado = Tema.C.Lado; RECT m = mi.rcMonitor;
            double alt = (m.Bottom - m.Top) / dpi; u = Math.Max(.72, Math.Min(1.2, alt / 860)); bool so = Tema.C.EsconderBarra, livre = Tema.C.BarraLivre;
            int larg = (int)Math.Round((Espessura + Aj.N("bar.longe")) * u * dpi), guarda = livre ? 0 : larg; APPBARDATA d = Dados(); d.uEdge = (uint)lado; d.rc = m; Faixa(ref d.rc, guarda); RECT onde = m; Faixa(ref onde, larg); Casa(ref onde);
            // Mudar a reserva faz o Windows reorganizar todas as janelas abertas. Se o espaco ja esta certo, nao ha o que pedir
            bool certa = adiar && temUltimo || so && temUltimo && ultLado == lado && Igual(ultimo, d.rc) && (livre || Livre(mi.rcWork, d.rc));
            if (!certa)
            {
                Nat.SHAppBarMessage(2, ref d); if (so) d.rc = m; Faixa(ref d.rc, guarda); if (!so && !livre) Esticar(ref d, m);
                // so reposiciona se algo mudou: reposicionar a toa faz o Windows avisar todo mundo de novo
                if (!temUltimo || ultLado != lado || !Igual(ultimo, d.rc)) { Medidor.Posicoes++; Nat.SHAppBarMessage(3, ref d); if (so || livre) { d.rc = m; Faixa(ref d.rc, guarda); } else Esticar(ref d, m); ultimo = d.rc; ultLado = lado; temUltimo = true; }
            }
            if (!so && !livre && !adiar) { onde = ultimo; Casa(ref onde); }
            if (Igual(casa, onde)) { Arredondar(); return; } casa = onde;
            Width = Math.Max(40, (onde.Right - onde.Left) / dpi); Height = Math.Max(40, (onde.Bottom - onde.Top) / dpi); Left = onde.Left / dpi; Top = onde.Top / dpi;
            casco.LayoutTransform = new ScaleTransform(u, u); Vestir();
            Dispatcher.BeginInvoke(new Action(Arredondar), DispatcherPriority.Background);
        }
        IntPtr Mensagem(IntPtr h, int m, IntPtr w, IntPtr l, ref bool ok)
        {
            if (m == 0x21) { ok = true; return new IntPtr(3); } // clicar na barra nao rouba o foco
            if ((uint)m == msgBarra)
            {
                long n = w.ToInt64();
                if (n == 1) Posicionar();
                else if (n == 2) { Cheia.Avisar(); Eventos.Acordar(); } // o Windows avisa que algo entrou ou saiu da tela cheia; quem decide e a leitura das janelas
                ok = true;
            }
            else if (m == 0x218 && (w.ToInt64() == 4 || w.ToInt64() == 0x12)) TelaLogin.Dormir(); // vai suspender, ou acabou de acordar
            else if (m == 0x7E) Depois(700, delegate { Posicionar(); Papel(); Widgets.Reposicionar(); });
            else if (m == 0x1A && w.ToInt64() == 0x2F) Dispatcher.BeginInvoke(new Action(Arredondar), DispatcherPriority.Background);
            else if (msgExplorer != 0 && (uint)m == msgExplorer) { temUltimo = false; casa = new RECT(); Registrar(); Posicionar(); if (moldura != null) Depois(900, delegate { NovaMoldura(); Arredondar(); }); }
            return IntPtr.Zero;
        }
        // Confere uma vez por segundo o que depende do explorer estar pronto (ao ligar o PC ele demora um pouco)
        void Segundo()
        {
            if (Tema.C.EsconderBarra && !BarraWindows.Escondida) { BarraWindows.Esconder(Tema.C); if (BarraWindows.Escondida) { Status(); Depois(500, Posicionar); } }
            if (papel == null && Tema.C.Fundo) papel = new FundoTela(dpi, Esq, Dir);
        }
        double Esq { get { return Tema.C.Lado == 0 ? Grossura / dpi : 0; } }
        double Dir { get { return Tema.C.Lado == 2 ? Grossura / dpi : 0; } }
        // Acorda so quando precisa: na virada do minuto, ou logo depois de uma troca de area
        void Ritmo() { DateTime n = DateTime.Now; relogio.Interval = Tema.C.BarraSegundos && Tema.C.BarraRelogio != 2 && !cheia ? TimeSpan.FromMilliseconds(1010 - n.Millisecond) : n < ate || Tema.C.EsconderBarra && !BarraWindows.Escondida ? TimeSpan.FromSeconds(1) : TimeSpan.FromMilliseconds((60 - n.Second) * 1000 - n.Millisecond + 30); }
        public void Voltar() { if (cheia) return; Topmost = true; NaFrente(); }
        public void NaFrente() { if (!TelaLogin.Fechada) Nat.SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x13); if (Tema.C.WidgetsLivres) Widgets.Assentar(); }
        public IntPtr Janela { get { return hwnd; } }
        static void Depois(double ms, Action a) { DispatcherTimer t = new DispatcherTimer(); t.Interval = TimeSpan.FromMilliseconds(ms); t.Tick += delegate { t.Stop(); a(); }; t.Start(); }
        public void Papel() { if (papel != null) papel.Atualizar(Esq, Dir); else Segundo(); }
        public void EsconderWindows(bool sim)
        {
            Tema.C.EsconderBarra = sim; Tema.C.Salvar(); if (sim) BarraWindows.Esconder(Tema.C); else BarraWindows.Mostrar(Tema.C);
            Status(); Depois(500, Posicionar); Central.Redesenhar();
        }
        // Recalcula as cores e redesenha tudo
        // O Windows trocou de cor sozinho: refaz uma parte de cada vez, sem segurar a tela
        void RetemarCalmo()
        {
            Queue<Action> f = new Queue<Action>(); f.Enqueue(delegate { FontFamily = Tema.Fonte; Vestir(); Montar(); Arredondar(); }); f.Enqueue(Papel); f.Enqueue(Arquivos.Retemar); f.Enqueue(delegate { if (topo != null) topo.Retemar(); }); f.Enqueue(delegate { Widgets.Refazer(); }); f.Enqueue(Central.Redesenhar); Action um = null;
            um = delegate { if (f.Count == 0) return; if (Compasso.Ocupado || Eventos.Mexendo) { Depois(200, um); return; } Medidor.Obra("trocar as cores", f.Dequeue()); Dispatcher.BeginInvoke(um, DispatcherPriority.ApplicationIdle); }; um();
        }
        public void Retemar() { Tema.C.Salvar(); Tema.Aplicar(); FontFamily = Tema.Fonte; Vestir(); Montar(); Arredondar(); Papel(); Arquivos.Retemar(); if (topo != null) topo.Retemar(); Widgets.Refazer(); Central.Redesenhar(); }

        // Jogo ou video em tela cheia: a barra, as bordas e o painel rapido somem
        bool emCheia; int voltas;
        void TelaCheia(bool sim)
        {
            bool some = sim && !Tema.C.CheiaBarra; if (emCheia == sim && cheia == some) return; if (emCheia != sim) Medidor.TelaCheia++; emCheia = sim; MenuDesk.Cheia = sim; MenuDesk.Frente(IntPtr.Zero); voltas++;
            if (cheia != some)
            {
                cheia = some; if (some) { Fechar(); Topmost = false; if (busca == null || !busca.Aberta) Nat.SetWindowPos(hwnd, new IntPtr(1), 0, 0, 0, 0, 0x13 | 0x80); } else Reaparecer();
            }
            else if (sim) { Reaparecer(); if (moldura != null) moldura.Subir(); } // a barra foi mantida em tela cheia: por cima do programa que acabou de abrir
            Arredondar(); Widgets.Cheia(sim); CantosApps.Avisar(); Eventos.Acordar(); if (some) return;
            int eu = voltas; foreach (int ms in new[] { 120, 500, 1500 }) Depois(ms, delegate { if (eu == voltas && !cheia && (!Nat.IsWindowVisible(hwnd) || (Nat.GetWindowLongPtr(hwnd, Nat.EXSTYLE).ToInt64() & 8) == 0)) Reaparecer(); }); // um jogo que troca a resolucao pode derrubar a barra de novo enquanto fecha
        }
        // Rede de seguranca: se um jogo, ou o proprio Windows, derrubou ou escondeu a barra e as bordas sem haver nada em tela cheia, elas voltam sozinhas
        void Firmar()
        {
            if (!registrada || TelaLogin.Fechada || !IsLoaded) return; if (emCheia != Cheia.Agora) { TelaCheia(Cheia.Agora); return; } if (cheia) return;
            if (Caida()) { Registro.Nota("tela-cheia.txt", "a barra tinha sumido e voltou"); Reaparecer(); } if (moldura != null && moldura.Caida()) moldura.Subir();
        }
        bool Caida() { return registrada && !cheia && !TelaLogin.Fechada && (!Nat.IsWindowVisible(hwnd) || (Nat.GetWindowLongPtr(hwnd, Nat.EXSTYLE).ToInt64() & 8) == 0); }
        void Reaparecer() { Topmost = true; Nat.SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x13 | 0x40); Posicionar(); }
        public void ReverCheia() { TelaCheia(Cheia.Agora); AjustarTopo(false); }
        void Arredondar()
        {
            MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); Nat.GetMonitorInfo(Nat.MonitorFromWindow(IntPtr.Zero, 1), ref mi);
            Janelas.Ocupa = registrada && !cheia && temUltimo ? Grossura : 0;
            Cantos.Por(mi.rcWork, (int)Math.Round(Aj.N("cantos.raio") * u * dpi), Tema.C.Moldura ? Aj.CorDe("Borda") ?? Tema.Fundo : Tema.Fundo, Tema.C.Cantos && registrada && !cheia && !Tema.C.Moldura, Tema.C.OpacBarra); if (topo != null) topo.Ajustar(emCheia && !Tema.C.CheiaPainel); if (moldura != null && temUltimo) moldura.Ajustar(Grossura, Tema.C.Destacada ? -1 : Tema.C.Lado, registrada && !cheia);
        }

        // ---------- Montagem ----------
        static Border Pilula(UIElement c) { Border b = new Border(); Caixa(b, LARG - 16, double.NaN); b.CornerRadius = new CornerRadius(Math.Min((LARG - 16) / 2, Aj.N("bar.raio"))); b.Padding = Ao(5); b.Child = c; int p = Tema.C.BarraPilula; double e = p == 1 ? Math.Max(1.5, Aj.N("bar.pilborda")) : p == 2 ? 0 : Aj.N("bar.pilborda");
            b.Background = p == 1 || p == 2 ? null : Tema.B(Vidro1(p == 3 ? Tema.Mix(Tema.Ac, 26, Tema.Pilula) : Tema.Pilula, Aj.N("bar.pilopac"))); if (e > 0) { b.BorderBrush = Tema.B(Aj.CorDe("PilulaLinha") ?? Tema.Apagada); b.BorderThickness = new Thickness(e); b.Padding = Ao(Math.Max(0, 5 - e)); } return Meio(b); }
        static Color Vidro1(Color c, double o) { return Color.FromArgb((byte)Math.Round(255 * o / 100), c.R, c.G, c.B); }
        Botao Item(string icone, string dica, Action a) { Botao b = new Botao(Icones.Traco(icone, Aj.N("bar.tray")), dica, a); Caixa(b, LARG - 24, Aj.N("bar.trayalt")); b.Direito = Personalizar; return b; }

        readonly List<Botao> extrasTray = new List<Botao>();
        // Desenho escolhido, imagem propria ou, sem nenhum dos dois, o icone do proprio programa
        public static FrameworkElement IconeMeu(BotaoMeu b, double t)
        {
            if (Icones.Tem(b.Icone)) return Icones.Traco(b.Icone, t); if (!string.IsNullOrEmpty(b.Icone)) { BitmapSource i = Icones.Arquivo(b.Icone); if (i != null) return Icones.Imagem(i, t + 3); }
            string c = (b.Comando ?? "").Trim('"', ' '); return System.IO.File.Exists(c) || System.IO.Directory.Exists(c) ? Icones.App(b.Nome, c, true, null, t + 3) : Icones.Traco(c.StartsWith("http") ? "globe" : c.StartsWith("ms-settings") ? "engrenagem" : "ponto", t);
        }
        // ---------- Icones de outros programas, ao vivo ----------
        readonly Dictionary<string, Botao> vivos = new Dictionary<string, Botao>(); StackPanel bandejaIcones; readonly object ouveBandeja = new object();
        void Avivar()
        {
            if (vivos.Count == 0) { SegundoPlano.Parar(ouveBandeja); return; } if (SegundoPlano.Ultima != null) PorNosVivos(SegundoPlano.Ultima);
            SegundoPlano.Ouvir(ouveBandeja, delegate(List<IconeFundo> l) { Dispatcher.BeginInvoke(new Action(delegate { PorNosVivos(l); })); });
        }
        void PorNosVivos(List<IconeFundo> l)
        {
            bool mudou = false; foreach (KeyValuePair<string, Botao> v in vivos)
            {
                IconeFundo x = l == null ? null : l.Find(delegate(IconeFundo z) { return z.Chave == v.Key; }); Botao b = v.Value; Visibility q = x == null ? Visibility.Collapsed : Visibility.Visible; if (b.Visibility != q) { b.Visibility = q; mudou = true; } if (x == null) continue;
                Image i = b.Child as Image; ImageSource antes = i == null ? null : i.Source; if (i == null && x.Imagem != null) b.Child = null; SegundoPlano.Vestir(b, x); i = b.Child as Image; if (i != null) i.Width = i.Height = Aj.N("bar.tray") + 1; if (antes != null && antes != x.Imagem && Tema.C.VivosPulo) b.Pulsar();
            }
            if (mudou && pStat != null && bVol.Tag != null) Status();
        }
        // Um icone foi solto na barra, ou ligado nas configuracoes (sem lugar escolhido)
        public void PorVivo(string chave, string nome, POINT? onde)
        {
            Config c = Tema.C; string id = "app:" + chave; if (!c.Vivos.Exists(delegate(Vivo v) { return v.Chave == chave; })) { Vivo n = new Vivo(); n.Chave = chave; n.Nome = NomeCurto(chave, nome); c.Vivos.Add(n); }
            string antes = null; if (onde.HasValue && bandejaIcones != null && bandejaIcones.IsVisible) { Point p = bandejaIcones.PointFromScreen(new Point(onde.Value.X, onde.Value.Y)); foreach (FrameworkElement f in bandejaIcones.Children) { Point o = f.TranslatePoint(new Point(0, 0), bandejaIcones); if ((Dt ? f.ActualWidth : f.ActualHeight) > 0 && (Dt ? o.X + f.ActualWidth / 2 : o.Y + f.ActualHeight / 2) > (Dt ? p.X : p.Y)) { antes = f.Tag as string; break; } } }
            if (antes == id) return; c.BandejaOrdem.Remove(id); int k = antes == null ? -1 : c.BandejaOrdem.IndexOf(antes); if (k < 0) c.BandejaOrdem.Add(id); else c.BandejaOrdem.Insert(k, id); if (!c.Blocos.Contains("bandeja")) c.Blocos.Add("bandeja"); Mudou();
        }
        public void TirarVivo(string chave) { Tema.C.Vivos.RemoveAll(delegate(Vivo v) { return v.Chave == chave; }); Tema.C.BandejaOrdem.Remove("app:" + chave); Mudou(); }
        // O texto do icone muda o tempo todo ("Discord - 3 avisos"): na lista fica o nome do programa
        static string NomeCurto(string chave, string nome) { string e = chave.Split('|', '#')[0]; if (!e.EndsWith(".exe")) return string.IsNullOrEmpty(nome) ? "Aplicativo" : nome; e = e.Substring(0, e.Length - 4); int k = (nome ?? "").IndexOf(e, StringComparison.CurrentCultureIgnoreCase); return k >= 0 ? nome.Substring(k, e.Length) : e.Length == 0 ? "Aplicativo" : char.ToUpper(e[0]) + e.Substring(1); }
        // Um aplicativo veio da barra do Windows
        public void FixarEm(string nome, string id, bool arquivo, POINT p) { Fixar(nome, id, arquivo, Vaga(fixados.PointFromScreen(new Point(p.X, p.Y)))); Central.Redesenhar(); }
        int Vaga(Point p) { double onde = Dt ? p.X : p.Y; int n = 0; foreach (FrameworkElement f in fixados.Children) if (f.Tag as string == "pin") { Point o = f.TranslatePoint(new Point(0, 0), fixados); if ((Dt ? o.X + f.ActualWidth / 2 : o.Y + f.ActualHeight / 2) < onde) n++; } return n; }

        Dictionary<string, Botao> tray; double altAntes;
        // A bandeja ou as areas mudaram de tamanho
        void AoArrumar(object s, SizeChangedEventArgs e) { double h = 0; foreach (UIElement x in coluna.Children) if (((FrameworkElement)x).Tag as string != "apps") h += Tam(x.DesiredSize); if (Math.Abs(h - altAntes) < 1) return; altAntes = h; Encaixar(); }
        static List<string> Ids(List<FrameworkElement> l) { List<string> r = new List<string>(); foreach (FrameworkElement f in l) r.Add((string)f.Tag); return r; }
        // A ordem ou os itens da barra mudaram
        public void Mudou() { Tema.C.Salvar(); Dispatcher.BeginInvoke(new Action(delegate { Montar(); Central.Redesenhar(); })); }

        // Um lugar so decide se o balao aparece. O texto continua em cada botao: os leitores de tela usam ele, e religar vale na hora
        static Barra() { EventManager.RegisterClassHandler(typeof(FrameworkElement), ToolTipService.ToolTipOpeningEvent, new ToolTipEventHandler(delegate(object o, ToolTipEventArgs e) { DependencyObject d = o as DependencyObject; if (Tema.C != null && Tema.C.SemBalao && d != null && Window.GetWindow(d) is Barra) e.Handled = true; })); }
        public void Montar()
        {
            Style dica = new Style(typeof(ToolTip));
            dica.Setters.Add(new Setter(Control.BackgroundProperty, Tema.B(Tema.Fundo))); dica.Setters.Add(new Setter(Control.ForegroundProperty, Tema.B(Tema.Tinta))); dica.Setters.Add(new Setter(Control.BorderBrushProperty, Tema.B(Tema.Alto))); dica.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 4, 8, 4)));
            Application.Current.Resources[typeof(ToolTip)] = dica;
            Dictionary<string, FrameworkElement> bl = new Dictionary<string, FrameworkElement>();

            BitmapSource meu = string.IsNullOrEmpty(Tema.C.IconeMenu) ? null : Icones.Arquivo(Tema.C.IconeMenu);
            FrameworkElement lg = meu != null ? Icones.Imagem(meu, Aj.N("bar.menu") - 2) : Icones.Logo(Tema.C.Logo, Aj.N("bar.menu"));
            Botao logo = null; logo = new Botao(lg, "Menu", delegate { Abrir(logo, Paineis.Menu); }); logo.Width = logo.Height = Math.Min(LARG - 4, Aj.N("bar.menu") + 6); Meio(logo);
            MarcasDoMenu.Gesto(lg, logo);
            logo.Direito = Personalizar; bMenu = logo; bl["menu"] = logo;

            double vao = Aj.N("bar.espaco"); Grid ws = new Grid(); Canvas cv = new Canvas(); ind = new Border(); ind.Width = ind.Height = PASSO; ind.CornerRadius = new CornerRadius(Math.Min(PASSO / 2, Aj.N("bar.raio"))); ind.Background = Tema.B(Tema.Ac); double lat = (LARG - 16 - PASSO) / 2; Canvas.SetLeft(ind, Dt ? 0 : lat); Canvas.SetTop(ind, Dt ? lat : 0); cv.Children.Add(ind);
            pontos = Pilha(); ws.Children.Add(cv); ws.Children.Add(pontos);
            Border pw = Pilula(ws); pw.Margin = Ao(vao * 2); bl["areas"] = pw;

            StackPanel dk = Pilha(); dk.Margin = Ao(10); dk.Children.Add(Meio(Icones.Traco("desk", 19)));
            TextBlock td = new TextBlock(); td.Text = "Desktop"; td.FontSize = 14; td.Margin = Dt ? new Thickness(8, 0, 0, 0) : new Thickness(0, 8, 0, 0); if (!Dt) td.LayoutTransform = new RotateTransform(90); if (Tema.C.BarraRotulo) dk.Children.Add(Meio(td));
            Botao novo = new Botao(dk, "Criar nova área de trabalho", delegate { Fechar(); Esperar(est.Areas); Areas.Criar(); }); Caixa(novo, LARG - 20, double.NaN); Meio(novo); novo.Direito = Personalizar; bl["novo"] = novo;

            DockPanel dp = new DockPanel(); if (Dt) dp.HorizontalAlignment = HorizontalAlignment.Right; else dp.VerticalAlignment = VerticalAlignment.Bottom; dp.Margin = Ao(vao * 2);
            bMais = Item("plus", "Fixar um aplicativo", null); bMais.Clique = delegate { Abrir(bMais, Paineis.Adicionar); }; bMais.Tom(Tema.Apagada); Meio(bMais); DockPanel.SetDock(bMais, Dt ? Dock.Right : Dock.Bottom); dp.Children.Add(bMais);
            fixados = Meio(Pilha()); rolo = new ScrollViewer(); rolo.VerticalScrollBarVisibility = Dt ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Hidden; rolo.HorizontalScrollBarVisibility = Dt ? ScrollBarVisibility.Hidden : ScrollBarVisibility.Disabled; rolo.Focusable = false; rolo.Content = fixados; dp.Children.Add(rolo); bl["apps"] = dp;

            StackPanel h = Pilha(); h.Margin = Ao(Dt ? 9 : 5); h.TextBlocks(out tDia, out tNum, out tH, out tM);
            bHora = new Botao(h, "Calendário", null); bHora.Clique = delegate { Abrir(bHora, Paineis.Calendario); }; bHora.Direito = Personalizar; Caixa(bHora, LARG - 22, double.NaN); pHora = Pilula(bHora); pHora.Margin = Ao(vao); bl["hora"] = pHora;

            StackPanel st = Meio(Pilha());
            bVol = Item("vol", "Volume", null); bVol.Clique = delegate { Abrir(bVol, Paineis.Volume); };
            bMic = Item("mic", "Microfone", AlternarMic);
            bLing = Item("mic", "Idioma do teclado", delegate { Nat.Teclas(0x5B, 0x20); });
            bRede = Item("wifi", "Rede", null); bRede.Clique = delegate { Abrir(bRede, PainelRede.Montar); };
            bBt = Item("bt", "Bluetooth", delegate { Apps.Uri("ms-settings:bluetooth"); });
            bBat = Item("bat", "Bateria", null); bBat.Clique = delegate { Abrir(bBat, Paineis.Bateria); };
            bMos = Item("mos", "Mosaico", AlternarMosaico);
            bEsp = Item("up", "Aplicativos em segundo plano", null); bEsp.Clique = delegate { if (Onze.Sim && !SegundoPlano.Legivel) BarraWindows.Setinha(); else Abrir(bEsp, SegundoPlano.Painel); };
            tray = new Dictionary<string, Botao> { { "esp", bEsp }, { "mos", bMos }, { "vol", bVol }, { "mic", bMic }, { "ling", bLing }, { "rede", bRede }, { "bt", bBt }, { "bat", bBat } }; extrasTray.Clear();
            foreach (KeyValuePair<string, string[]> x in BarraLateral.Bandeja.Extras) if (!Tema.C.Ocultos.Contains(x.Key)) { string id = x.Key; Botao q = Item(x.Value[1], x.Value[0], delegate { Fechar(); BarraLateral.Bandeja.Fazer(id, this); }); tray[id] = q; extrasTray.Add(q); if (id == "acordado" && BarraLateral.Bandeja.Acordado) { q.Tom(Tema.Ac); q.ToolTip = "O PC não vai dormir. Clique para desligar."; } }
            foreach (BotaoMeu x in Tema.C.Botoes) if (!Tema.C.Ocultos.Contains("meu:" + x.Id)) { BotaoMeu z = x; Botao q = Item("ponto", x.Nome, delegate { Fechar(); BarraLateral.Bandeja.Rodar(z.Comando); }); q.Child = IconeMeu(z, Aj.N("bar.tray")); tray["meu:" + x.Id] = q; extrasTray.Add(q); }
            vivos.Clear(); foreach (Vivo x in Tema.C.Vivos) { Botao q = Item("ponto", null, null); q.Visibility = Visibility.Collapsed; SegundoPlano.Ligar(q, null); vivos[x.Chave] = q; tray["app:" + x.Chave] = q; }
            foreach (string k in Tema.C.BandejaOrdem) { Botao b; if (!tray.TryGetValue(k, out b)) continue; string id = k; Grid w = new Grid(); w.Tag = id; w.Children.Add(b); st.Children.Add(w); Arrasto.Ligar(w, delegate(FrameworkElement f) { return true; }, delegate(List<FrameworkElement> l) { Tema.C.BandejaOrdem = Ids(l); Mudou(); }, delegate { if (id.StartsWith("app:")) TirarVivo(id.Substring(4)); else { Tema.C.Ocultos.Add(id); Mudou(); } }); } bandejaIcones = st; Avivar();
            pStat = Pilula(st); pStat.Margin = Ao(vao); bl["bandeja"] = pStat;
            bNova = new Botao(Icones.Traco("baixar", 20), "", delegate { Fechar(); if (Atualiza.Pendente && !Atualiza.Trabalhando && Atualiza.Falha == null) Atualizar(); else Central.AbrirEm(this, 0); }); bNova.Direito = delegate { Fechar(); Central.AbrirEm(this, 0); }; novaDe = null; bNova.Width = bNova.Height = 38; Meio(bNova); bNova.Margin = Ao(vao); bNova.Visibility = Visibility.Collapsed;

            Botao en = null; en = new Botao(Icones.Traco("power", 20), "Energia", delegate { Abrir(en, Paineis.Energia); }); en.Width = en.Height = 38; en.Tom(Tema.Perigo); Meio(en); bl["energia"] = en;
            Ellipse pto = new Ellipse(); pto.Width = pto.Height = 9; pto.SetBinding(Shape.FillProperty, new System.Windows.Data.Binding { Path = new PropertyPath(TextElement.ForegroundProperty), RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.Self) });
            Botao ds = new Botao(pto, "Mostrar a área de trabalho", delegate { DepoisDoPainel(delegate { Nat.Teclas(0x5B, 0x44); }); }); Caixa(ds, 38, 24); ds.Tom(Tema.Fraca); Meio(ds); ds.Direito = Personalizar; bl["desktop"] = ds;
            Botao pr = null; pr = new Botao(Icones.Traco("dash", 20), "Painel rápido", AlternarTopo); pr.Width = pr.Height = 38; Meio(pr); pr.Direito = Personalizar; bl["painel"] = pr;

            coluna = new Coluna(); coluna.Deitada = Dt; Caixa(coluna, LARG, double.NaN); coluna.Margin = Ao(Aj.N("bar.margem")); coluna.Background = Brushes.Transparent;
            foreach (string k in Tema.C.Blocos)
            {
                string id = k; Grid w = new Grid(); w.Tag = id; if (id == "espaco") { coluna.Children.Add(w); continue; } if (id == "sep") { w.Background = Brushes.Transparent; w.ToolTip = "Separador. Arraste para mudar de lugar"; w.Children.Add(Risca()); coluna.Children.Add(w); w.MouseRightButtonUp += delegate(object o, MouseButtonEventArgs a) { a.Handled = true; Personalizar(); }; Arrasto.Ligar(w, delegate(FrameworkElement f) { return true; }, delegate(List<FrameworkElement> l) { Tema.C.Blocos = Ids(l); Mudou(); }, delegate { TirarRisca(w); }); continue; }
                FrameworkElement e; if (!bl.TryGetValue(id, out e) || e.Parent != null) continue; w.Children.Add(e); coluna.Children.Add(w);
                if (id != "apps") Arrasto.Ligar(w, delegate(FrameworkElement f) { return true; }, delegate(List<FrameworkElement> l) { Tema.C.Blocos = Ids(l); Mudou(); }, delegate { Tema.C.Blocos.Remove(id); Mudou(); });
            }
            if (!Tema.C.Blocos.Contains("bandeja") || pStat.Parent == null) coluna.Children.Add(bNova); else ((Grid)pStat.Parent).Children.Add(Juntar(pStat, bNova)); AvisarNova();
            coluna.SizeChanged += delegate { Encaixar(); }; foreach (FrameworkElement x in coluna.Children) if (x.Tag as string != "apps" && x.Tag as string != "espaco") x.SizeChanged += AoArrumar;
            coluna.MouseRightButtonUp += delegate { Personalizar(); };
            Vestir(); casco.LayoutTransform = new ScaleTransform(u, u); casco.Child = coluna; if (Content != casco) Content = casco; try { Personalizado.AoMontarBarra(this, coluna); } catch (Exception e) { Registro.Erro("Personalizado.cs", e); }
            anterior = 0; itens.Clear(); ordem = null; Fixados(); Pontos(); Status(); tH.Text = ""; Hora(); if (!entrou) { entrou = true; Dispatcher.BeginInvoke(new Action(delegate { Anim.Cascata(coluna, Tema.C.Lado >= 2 ? 34 : -34, Dt); }), DispatcherPriority.Loaded); }
        }

        // ---------- Separadores ----------
        static FrameworkElement Risca()
        {
            Color? minha = Aj.CorDe("Separador"); Shape r; int t = Tema.C.BarraSep; double g = Aj.N("sep.esp"); if (t == 1) { r = new Ellipse(); r.Width = r.Height = g + 3; } else { Rectangle q = new Rectangle(); q.RadiusX = q.RadiusY = g / 2; Caixa(q, Aj.N("sep.tam"), g); r = q; }
            r.Fill = Tema.B(minha ?? Tema.Apagada); r.Opacity = t == 2 ? 0 : minha == null ? .7 : 1; r.Margin = Ao(Aj.N("sep.vao")); r.HorizontalAlignment = HorizontalAlignment.Center; r.VerticalAlignment = VerticalAlignment.Center; return r;
        }
        static double TamRisca { get { return Aj.N("sep.vao") * 2 + (Tema.C.BarraSep == 1 ? 3 : 0) + Aj.N("sep.esp"); } }
        void TirarRisca(FrameworkElement w) { int n = 0; foreach (FrameworkElement f in coluna.Children) { if (f == w) break; if (f.Tag as string == "sep") n++; } for (int i = 0; i < Tema.C.Blocos.Count; i++) if (Tema.C.Blocos[i] == "sep" && n-- == 0) { Tema.C.Blocos.RemoveAt(i); break; } Mudou(); }
        // Poe um separador entre os aplicativos, antes ou depois de um deles. Sem indicar qual, vai para o fim
        public void Separar(Fixado perto, bool depois) { List<Fixado> l = Tema.C.Fixados; int i = perto == null ? l.Count : l.IndexOf(perto) + (depois ? 1 : 0); l.Insert(Math.Max(0, Math.Min(l.Count, i)), Fixado.Risca()); Tema.C.Salvar(); Fixados(); Central.Redesenhar(); }

        // ---------- Marca do aplicativo aberto ----------
        public static readonly string[] Marcas = { "Risquinho", "Ponto", "Fundo realçado", "Um ponto por janela", "Traço largo", "Anel", "Losango", "Brilho", "Quadradinho" };
        static Border NovaMarca()
        {
            int t = Tema.C.BarraMarca, l = Tema.C.Lado; if (Tema.C.BarraMarcaLugar == 1) l = (l + 2) % 4; double g = Aj.N("bar.marca"), v = Aj.N("bar.marcavao"); Color c = Aj.CorDe("Marca") ?? Tema.Ac; Border m = new Border(); m.IsHitTestVisible = false; m.Background = Tema.B(c);
            if (t == 5 || t == 7)
            {
                m.Opacity = 0; m.Margin = new Thickness(1); m.CornerRadius = new CornerRadius(Aj.N("bar.raiobotao")); if (t == 5) { m.Background = null; m.BorderBrush = Tema.B(c); m.BorderThickness = new Thickness(Math.Max(1, g * .6)); }
                else { RadialGradientBrush b = new RadialGradientBrush(Tema.Vidrar(c, 85), Tema.Vidrar(c, 0)); b.Freeze(); m.Background = b; m.Margin = new Thickness(-3); } return m;
            }
            m.VerticalAlignment = l == 1 ? VerticalAlignment.Top : l == 3 ? VerticalAlignment.Bottom : VerticalAlignment.Center; m.HorizontalAlignment = l == 2 ? HorizontalAlignment.Right : l == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Center; m.Margin = l == 0 ? new Thickness(v, 0, 0, 0) : l == 1 ? new Thickness(0, v, 0, 0) : l == 2 ? new Thickness(0, 0, v, 0) : new Thickness(0, 0, 0, v);
            if (t == 3) { m.Background = null; return m; } bool bola = t == 1 || t == 6 || t == 8; Caixa(m, t == 2 ? 0 : g + (bola ? 2 : 0), 0); m.CornerRadius = new CornerRadius(t == 6 || t == 8 ? 1 : Math.Max(1.5, g / 2 + 1)); if (t == 6) { m.RenderTransformOrigin = new Point(.5, .5); m.RenderTransform = new RotateTransform(45); m.Margin = new Thickness(m.Margin.Left + 1, m.Margin.Top + 1, m.Margin.Right + 1, m.Margin.Bottom + 1); } return m;
        }
        void Marcar(ItemApp i)
        {
            int t = Tema.C.BarraMarca, n = Math.Min(4, i.J.Count); bool ativa = i.J.Exists(delegate(Janela j) { return j.Ativa; }); string k = n == 0 ? "0" : t + (ativa ? "a" : "b") + (t == 3 ? n : 1) + (t == 4 ? "|" + altItem : ""); if (i.Marca.Tag as string == k) return; bool nova = i.Marca.Tag == null; i.Marca.Tag = k;
            double g = Aj.N("bar.marca"), longo = Aj.N("bar.marcalongo"); Color c = Aj.CorDe("Marca") ?? Tema.Ac;
            if (t == 2) { i.B.Fundo(n == 0 ? Colors.Transparent : ativa ? Tema.Mix(c, 34, Tema.Fundo) : Tema.Alto); return; }
            if (t == 5 || t == 7) { Anim.Para(i.Marca, OpacityProperty, n == 0 ? 0 : ativa ? 1 : .4, Anim.Curto(.5), true, null); return; }
            if (t == 3) { StackPanel s = Pilha(); for (int x = 0; x < n; x++) { Ellipse e = new Ellipse(); e.Width = e.Height = g + 1; e.Fill = Tema.B(c); e.Margin = Ao(1.2); s.Children.Add(e); } i.Marca.Child = s; i.Marca.Opacity = ativa ? 1 : .5; if (!nova && n > 0) Anim.Cascata(s, 0); return; }
            double alvo = n == 0 ? 0 : t == 0 ? (ativa ? longo : Math.Max(g, longo / 3)) : t == 4 ? (ativa ? Math.Max(8, altItem - 6) : Math.Max(6, altItem * .4)) : g + 2; if (t != 0) i.Marca.Opacity = ativa ? 1 : .55; Anim.Para(i.Marca, Longo, alvo, .7, true, null);
        }

        // O aviso de atualizacao fica junto da bandeja, ate ela ser aplicada
        Botao bNova; static UIElement Juntar(Border b, Botao n) { ((Grid)b.Parent).Children.Remove(b); StackPanel s = Pilha(); s.Children.Add(n); s.Children.Add(b); return s; }
string novaDe, contada = "";
        // O aviso tem quatro caras: pendente, trabalhando, aplicada (por alguns segundos) e falhou
        void AvisarNova()
        {
            if (bNova == null) return; string e = Atualiza.Trabalhando ? "indo" : Atualiza.Falha != null ? "falhou" : Atualiza.Chegou ? "pronta" : Atualiza.Pendente ? "nova" : ""; if (e == novaDe) return; bool primeira = novaDe == null; novaDe = e; bNova.Visibility = e == "" ? Visibility.Collapsed : Visibility.Visible; bNova.Ativo = e != "" && e != "falhou"; bNova.Tom(e == "falhou" ? Tema.Perigo : Tema.Tinta);
            bNova.Child = Icones.Traco(e == "indo" ? "redo" : e == "pronta" ? "certo" : e == "falhou" ? "x" : "baixar", 20); bNova.Dica(e == "indo" ? "Atualizando. A barra fecha e volta em alguns segundos" : e == "pronta" ? "Atualizada para a versão " + Atualiza.Versao : e == "falhou" ? "A atualização não deu certo. Clique para ver o motivo" : "Atualização pendente. Clique para atualizar agora");
            if (e == "indo") { RotateTransform g = new RotateTransform(); bNova.Child.RenderTransformOrigin = new Point(.5, .5); bNova.Child.RenderTransform = g; System.Windows.Media.Animation.DoubleAnimation v = new System.Windows.Media.Animation.DoubleAnimation(0, 360, TimeSpan.FromSeconds(1.1)); v.RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever; g.BeginAnimation(RotateTransform.AngleProperty, v); } else if (e != "" && !primeira) Anim.Pular(bNova);
            if (e == "pronta") Depois(9000, delegate { Atualiza.Chegou = false; AvisarNova(); }); if (e != contada) { contada = e; Central.Redesenhar(); }
        }
        public void Atualizar() { Atualiza.Aplicar(delegate { Dispatcher.BeginInvoke(new Action(Close)); }); }
        // Medidas mudaram: confere o espaco reservado, os cantos e as bordas
        public void Encostar() { Posicionar(); Arredondar(); if (Math.Abs(Grossura - papelLarg) > .5) { papelLarg = Grossura; Papel(); } }
        double papelLarg = 56;
        public void Refazer(bool posicao) { Tema.C.Salvar(); Fechar(); if (!posicao) Montar(); if (posicao) { entrou = false; Posicionar(); Montar(); Papel(); Vidrar(); Depois(300, delegate { if (topo != null) topo.Retemar(); Widgets.Reposicionar(); }); } else Arredondar(); }

        // Troca a borda da barra; tudo o que se prende a ela vai junto
        public void Mover(int lado) { if (lado == Tema.C.Lado) return; Tema.C.Lado = lado; Tema.C.Direita = lado == 2; Refazer(true); }

        // A volta rapida pelos recursos: sozinha so na primeira vez; depois, pelo Inicio das configuracoes
        public void Apresentar() { BoasVindas.Abrir(this); }
        public static bool Volta; // o instalador acabou de rodar: mostra mesmo para quem tinha configuracoes guardadas de antes
        void PrimeiraVez()
        {
            if (!Tema.C.Iniciada && Apps.Lista.Count > 0)
            {
                // comeca com o explorador e o navegador padrao de quem instalou
                string pa = Sistema.NavegadorPadrao(); foreach (AppInfo a in Apps.Lista) if (a.Id == "Microsoft.Windows.Explorer") { Fixar(a.Nome, a.Id, false); break; }
                if (pa != null) foreach (AppInfo a in Apps.Lista) if (a.Nome.IndexOf(pa, StringComparison.OrdinalIgnoreCase) >= 0 && a.Nome.Length < pa.Length + 12 && a.Nome.IndexOf("Priv", StringComparison.OrdinalIgnoreCase) < 0) { Fixar(a.Nome, a.Id, false); break; }
                Tema.C.Iniciada = Volta = true; Tema.C.Salvar();
            }
            if (Volta) { Volta = false; Depois(1500, Apresentar); }
        }
        public void Fixar(string nome, string id, bool arquivo) { Fixar(nome, id, arquivo, -1); }
        public void Fixar(string nome, string id, bool arquivo, int lugar)
        {
            foreach (Fixado f in Tema.C.Fixados) if (string.Equals(f.Id, id, StringComparison.OrdinalIgnoreCase)) return; bool fim = lugar < 0 || lugar >= Tema.C.Fixados.Count;
            Fixado n = new Fixado(); n.Nome = nome; n.Id = id; n.Arquivo = arquivo; Tema.C.Fixados.Insert(fim ? Tema.C.Fixados.Count : lugar, n); Tema.C.Salvar(); Fixados(); if (!fim) return; if (Dt) rolo.ScrollToRightEnd(); else rolo.ScrollToEnd();
        }
        // Como "Fixar na barra" do menu: pela lista de aplicativos quando ele esta la, senao pelo arquivo do programa
        public static bool ComoFixar(Janela j, out string id, out bool arquivo) { bool lista = Apps.Lista.Exists(delegate(AppInfo a) { return a.Id == j.AppId; }); id = lista ? j.AppId : j.Exe; arquivo = !lista; return id != null; }
        // Um aplicativo aberto foi arrastado: fica fixado onde caiu
        void FixarSolto(ItemApp k, List<FrameworkElement> l)
        {
            string id; bool arq; if (k.Modelo == null || !ComoFixar(k.Modelo, out id, out arq)) return; int n = 0; foreach (FrameworkElement f in l) { if (f == k.Raiz) break; if (f.Tag as string == "pin") n++; }
            Dispatcher.BeginInvoke(new Action(delegate { Fixar(k.Nome, id, arq, n); Central.Redesenhar(); }));
        }
        // Programas e atalhos arrastados da area de trabalho ou do explorador tambem ficam fixados
        static string[] Soltavel(DragEventArgs e) { try { string[] l = e.Data.GetDataPresent(DataFormats.FileDrop) ? e.Data.GetData(DataFormats.FileDrop) as string[] : null; return l == null ? null : Array.FindAll(l, delegate(string a) { string x = System.IO.Path.GetExtension(a).ToLowerInvariant(); return x == ".exe" || x == ".lnk" || x == ".url" || x == ".bat"; }); } catch (Exception) { return null; } }
        void AceitarArquivos()
        {
            AllowDrop = true; DragEventHandler passa = delegate(object s, DragEventArgs e) { string[] l = Soltavel(e); e.Effects = l != null && l.Length > 0 ? DragDropEffects.Link & e.AllowedEffects : DragDropEffects.None; if (e.Effects == DragDropEffects.None && l != null && l.Length > 0) e.Effects = DragDropEffects.Copy & e.AllowedEffects; e.Handled = true; };
            DragEnter += passa; DragOver += passa; Drop += delegate(object s, DragEventArgs e)
            {
                string[] l = Soltavel(e); e.Handled = true; if (l == null || l.Length == 0) return; int n = Vaga(e.GetPosition(fixados));
                Dispatcher.BeginInvoke(new Action(delegate { foreach (string a in l) { string nome = System.IO.Path.GetFileNameWithoutExtension(a), alvo = Atalho(a); AppInfo app = Apps.Lista.Find(delegate(AppInfo x) { return string.Equals(x.Nome, nome, StringComparison.CurrentCultureIgnoreCase); }); if (app != null) Fixar(app.Nome, app.Id, app.Arquivo, n++); else Fixar(nome, alvo, true, n++); } Central.Redesenhar(); }));
            };
        }
        // O programa de um atalho, para a janela dele ser reconhecida. Atalhos com argumentos continuam sendo o proprio atalho
        static string Atalho(string a)
        {
            if (!a.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return a; object w = null, k = null;
            try { Type t = Type.GetTypeFromProgID("WScript.Shell"); w = Activator.CreateInstance(t); k = t.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, w, new object[] { a }); Func<string, string> le = delegate(string q) { return k.GetType().InvokeMember(q, System.Reflection.BindingFlags.GetProperty, null, k, null) as string; }; string alvo = le("TargetPath"); return !string.IsNullOrEmpty(alvo) && string.IsNullOrEmpty(le("Arguments")) && alvo.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(alvo) ? alvo : a; }
            catch (Exception e) { Registro.Erro("atalho", e); return a; }
            finally { if (k != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(k); if (w != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(w); }
        }
        readonly Dictionary<string, ItemApp> itens = new Dictionary<string, ItemApp>(); readonly List<string> extras = new List<string>(); string ordem;

        public static string NomeDe(Janela j)
        {
            if (j.Exe == null || j.Exe.EndsWith("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase)) return j.Titulo;
            foreach (AppInfo a in Apps.Lista) if (a.Id == j.AppId) return a.Nome;
            try { string d = System.Diagnostics.FileVersionInfo.GetVersionInfo(j.Exe).FileDescription; if (!string.IsNullOrWhiteSpace(d)) return d.Trim(); } catch (Exception) { }
            return System.IO.Path.GetFileNameWithoutExtension(j.Exe);
        }
        ItemApp Pegar(string chave, Fixado pin, Janela j)
        {
            ItemApp i; if (itens.TryGetValue(chave, out i)) return i;
            i = new ItemApp(); i.Chave = chave; i.Pin = pin; i.Modelo = j; i.Nome = pin != null ? pin.Nome : NomeDe(j);
            if (pin != null && pin.Separador)
            {
                ItemApp z = i; Action some = delegate { Tema.C.Fixados.Remove(z.Pin); Tema.C.Salvar(); Dispatcher.BeginInvoke(new Action(delegate { Fixados(); Central.Redesenhar(); })); }; i.B = new Botao(Risca(), "Separador. Arraste para mudar de lugar", null); Caixa(i.B, LARG - 22, TamRisca); i.Marca = new Border();
                i.B.Direito = delegate { Abrir(z.B, delegate(Painel p) { p.Corpo.Children.Add(Ui.Titulo("Separador", 0)); p.Corpo.Children.Add(Ui.Linha(Icones.Traco("pincel", 19), "Mudar a aparência", delegate { p.Fechar(); Central.AbrirEm(this, 19); })); p.Corpo.Children.Add(Ui.Linha(Icones.Traco("x", 19), "Tirar da barra", delegate { p.Fechar(); some(); })); }); };
                i.Raiz = new Grid(); i.Raiz.Tag = "pin"; i.Raiz.Background = Brushes.Transparent; Caixa(i.Raiz, LARG - 10, double.NaN); i.Raiz.Children.Add(i.B); Arrasto.Ligar(i.Raiz, delegate(FrameworkElement f) { return f.Tag as string == "pin"; }, delegate(List<FrameworkElement> l) { ReordenarPins(l); }, some); itens[chave] = i; return i;
            }
            FrameworkElement ic = pin != null ? Icones.App(pin.Nome, pin.Id, pin.Arquivo, null, pin.Icone, Aj.N("bar.app")) : Icones.App(i.Nome, j.AppId, false, j.Exe, null, Aj.N("bar.app"));
            ItemApp k = i; i.B = new Botao(ic, i.Nome, delegate { Clicar(k); }); Caixa(i.B, LARG - 22, altItem); i.B.Meio = delegate { Nova(k); };
            i.B.Direito = delegate { Abrir(k.B, delegate(Painel p) { Paineis.Aplicativo(p, k); }); };
            i.Marca = NovaMarca(); if (Tema.C.BarraMarca == 7) Panel.SetZIndex(i.B, 1);
            i.B.MouseEnter += delegate { if (previa != null && (painel == null || !painel.Aberto)) previa.Entrou(k); Lupa(k); }; i.B.MouseLeave += delegate { if (previa != null) previa.Saiu(); Lupa(null); };
            i.Raiz = new Grid(); i.Raiz.Tag = pin != null ? "pin" : "extra"; if (pin == null) Arrasto.Ligar(i.Raiz, delegate(FrameworkElement f) { return f.Tag as string == "pin" || f.Tag as string == "extra"; }, delegate(List<FrameworkElement> l) { FixarSolto(k, l); }, delegate { }); else Arrasto.Ligar(i.Raiz, delegate(FrameworkElement f) { return f.Tag as string == "pin"; }, delegate(List<FrameworkElement> l) { ReordenarPins(l); }, delegate { Tema.C.Fixados.Remove(k.Pin); Tema.C.Salvar(); Dispatcher.BeginInvoke(new Action(delegate { Fixados(); Central.Redesenhar(); })); });
            Caixa(i.Raiz, LARG - 10, double.NaN); i.Raiz.Children.Add(i.B); i.Raiz.Children.Add(i.Marca); itens[chave] = i; return i;
        }
        // O icone sob o mouse cresce e puxa os vizinhos junto
        void Lupa(ItemApp i)
        {
            int modo = Tema.C.AnimIcone; bool sobe = Tema.C.AnimLupa && (modo == 1 || modo == 2); if (sobe) foreach (ItemApp x in itens.Values) x.B.Subir(x == i && !Arrasto.Ativo ? 5 : 0);
            double k = modo == 1 ? 1 : Aj.N("mov.lupa") / 100; if (modo == 4) { if (Tema.C.AnimLupa && !Arrasto.Ativo || i == null) foreach (ItemApp x in itens.Values) x.B.Repouso(x == i ? .86 : 1); return; } if (!Tema.C.AnimLupa || k <= 1.001 || Arrasto.Ativo) { if (i != null) return; k = 1; } int em = i == null ? -99 : fixados.Children.IndexOf(i.Raiz);
            foreach (ItemApp x in itens.Values) { if (x.Pin != null && x.Pin.Separador) continue; int d = i == null ? 99 : Math.Abs(fixados.Children.IndexOf(x.Raiz) - em); x.B.Repouso(d == 0 ? k : modo == 3 ? 1 : d == 1 ? 1 + (k - 1) * .45 : d == 2 ? 1 + (k - 1) * .12 : 1); }
        }
        int quantos, riscas; bool temLinha; double altItem = 34;
        // Com muitos aplicativos os icones se aproximam, para caber tudo sem precisar rolar
        void Encaixar()
        {
            double cabe = coluna == null ? 0 : Dt ? coluna.ActualWidth : coluna.ActualHeight; if (cabe < 100 || quantos == 0) return; double outros = 0; foreach (FrameworkElement e in coluna.Children) if (e.Tag as string != "apps" && e.Tag as string != "espaco") outros += Tam(e.DesiredSize);
            double a = Math.Max(Math.Min(25, Aj.N("bar.appalt")), Math.Min(Aj.N("bar.appalt"), Math.Floor((cabe - outros - 46 - (temLinha ? TamRisca : 0) - riscas * TamRisca) / quantos))); altItem = a;
            foreach (ItemApp i in itens.Values) if ((i.Pin == null || !i.Pin.Separador) && (double)i.B.GetValue(Longo) != a) { i.B.SetValue(Longo, a); i.Raiz.BeginAnimation(Longo, null); i.Raiz.SetValue(Longo, double.NaN); }
        }
        void ReordenarPins(List<FrameworkElement> l)
        {
            List<Fixado> n = new List<Fixado>(); foreach (FrameworkElement f in l) foreach (ItemApp i in itens.Values) if (i.Raiz == f && i.Pin != null) n.Add(i.Pin); if (n.Count != Tema.C.Fixados.Count) return;
            Tema.C.Fixados.Clear(); Tema.C.Fixados.AddRange(n); Tema.C.Salvar(); Dispatcher.BeginInvoke(new Action(delegate { Fixados(); Central.Redesenhar(); }));
        }
        // Fixados primeiro; abaixo da linha, o que esta aberto nesta area e nao foi fixado.
        public void Fixados()
        {
            List<Janela> livres = new List<Janela>(); foreach (Janela j in est.Janelas) if (j.Aqui) livres.Add(j);
            List<ItemApp> lista = new List<ItemApp>(); System.Text.StringBuilder s = new System.Text.StringBuilder();
            foreach (Fixado f in Tema.C.Fixados)
            {
                Fixado q = f; ItemApp i = Pegar("pin:" + f.Id + "|" + f.Icone, f, null); i.J = livres.FindAll(delegate(Janela j) { return Janelas.Combina(q, j); });
                livres.RemoveAll(delegate(Janela j) { return Janelas.Combina(q, j); }); lista.Add(i); s.Append(i.Chave).Append('\n');
            }
            int pins = lista.Count; extras.RemoveAll(delegate(string c) { return !livres.Exists(delegate(Janela j) { return j.Chave == c; }); });
            foreach (Janela j in livres) if (!extras.Contains(j.Chave)) extras.Insert(extras.Count, j.Chave);
            foreach (string c in extras) { string q = c; List<Janela> l = livres.FindAll(delegate(Janela j) { return j.Chave == q; }); ItemApp i = Pegar("app:" + c, null, l[0]); i.J = l; lista.Add(i); s.Append(i.Chave).Append('\n'); }
            riscas = Tema.C.Fixados.FindAll(delegate(Fixado f) { return f.Separador; }).Count; bool linha = pins > 0 && lista.Count > pins && Tema.C.SepAuto && !lista[pins - 1].Pin.Separador;
            if (s.ToString() != ordem)
            {
                HashSet<UIElement> tinha = new HashSet<UIElement>(); foreach (UIElement e in fixados.Children) tinha.Add(e);
                bool primeira = ordem == null; ordem = s.ToString(); fixados.Children.Clear();
                for (int k = 0; k < lista.Count; k++)
                {
                    if (k == pins && linha) fixados.Children.Add(Risca());
                    Grid g = lista[k].Raiz; fixados.Children.Add(g);
                    if (!primeira && !tinha.Contains(g)) { g.BeginAnimation(Longo, null); g.SetValue(Longo, 0.0); g.Opacity = 0; Anim.Para(g, Longo, lista[k].Pin != null && lista[k].Pin.Separador ? TamRisca : altItem, .8, true, null); Anim.Para(g, OpacityProperty, 1, .8, true, null); }
                }
                List<string> velhas = new List<string>(); foreach (KeyValuePair<string, ItemApp> p in itens) if (!lista.Contains(p.Value)) velhas.Add(p.Key); foreach (string v in velhas) itens.Remove(v);
            }
            quantos = lista.Count - riscas; temLinha = linha; Encaixar(); if (previa != null) previa.Conferir();
            foreach (ItemApp i in lista)
            {
                if (i.Pin != null && i.Pin.Separador) continue; Marcar(i);
                i.B.ToolTip = i.J.Count > 0 && Tema.C.Previas ? null : i.J.Count == 1 ? i.J[0].Titulo : i.J.Count > 1 ? i.Nome + " (" + i.J.Count + " janelas)" : i.Nome;
            }
        }
        void Clicar(ItemApp i)
        {
            Fechar(); if (i.J.Count == 0) { Nova(i); return; }
            IntPtr f = Nat.GetForegroundWindow(); int k = NatJ.IsIconic(f) ? -1 : i.J.FindIndex(delegate(Janela j) { return j.H == f; }); // minimizada, ela ainda pode constar como a da frente
            if (k < 0) Janelas.Ativar(i.J[0].H); // a ultima usada
            else if (i.J.Count == 1) Janelas.Minimizar(f);
            else Janelas.Ativar(i.J[i.J.Count - 1].H); // passa por todas, uma a cada clique
        }
        public void Nova(ItemApp i)
        {
            Fechar(); Anim.Pular(i.B); if (i.Pin != null && Tema.C.NoLugar && Janelas.Explorador(i.Pin)) { Arquivos.Abrir(null); return; } if (i.Modelo != null && i.Modelo.AppId == Arquivos.APP) { Arquivos.Abrir(null); return; } if (i.Pin != null) { Apps.Abrir(i.Pin.Id, i.Pin.Arquivo); return; }
            foreach (AppInfo a in Apps.Lista) if (a.Id == i.Modelo.AppId) { Apps.Abrir(a.Id, false); return; }
            if (i.Modelo.Exe != null) Apps.Abrir(i.Modelo.Exe, true);
        }

        // ---------- Areas de trabalho ----------
        int anterior, real; // real = area informada pelo Windows
        void Esperar(int alvo) { esperado = alvo; ate = DateTime.Now.AddMilliseconds(1200); Ritmo(); }
        public void NovaArea() { Fechar(); Esperar(est.Areas); Areas.Criar(); }
        // Trocar de area ou limpar a tela com um painel ainda se fechando levaria o painel junto
        void DepoisDoPainel(Action a) { bool tem = painel != null && painel.IsVisible || topo != null && topo.IsVisible; Fechar(); if (topo != null) topo.Fechar(); if (!tem) { a(); return; } int n = 0; Action olha = null; olha = delegate { if (++n < 14 && (painel != null && painel.IsVisible || topo != null && topo.IsVisible)) Depois(30, olha); else a(); }; Depois(30, olha); }
        public void IrPara(int i)
        {
            i = Math.Max(0, Math.Min(est.Areas - 1, i)); int passos = i - est.Atual; if (passos == 0) { Fechar(); return; }
            DepoisDoPainel(delegate { Esperar(i); est.Atual = i; Pontos(); Areas.Ir(passos); });
        }
        public void FecharArea(int i) { if (est.Areas < 2) return; Fechar(); Esperar(-2); Areas.Fechar(i - est.Atual); }

        void Pontos()
        {
            while (pontos.Children.Count < est.Areas)
            {
                int i = pontos.Children.Count; Botao b = new Botao(null, "Área " + (i + 1) + " (botão direito fecha)", delegate { IrPara(i); }); b.Direito = delegate { FecharArea(i); }; Caixa(b, LARG - 24, PASSO);
                pontos.Children.Add(b);
                if (IsLoaded) { b.SetValue(Longo, 0.0); b.Opacity = 0; Anim.Para(b, Longo, PASSO, 1, true, null); Anim.Para(b, UIElement.OpacityProperty, 1, 1, true, null); }
            }
            while (pontos.Children.Count > est.Areas) pontos.Children.RemoveAt(pontos.Children.Count - 1);
            for (int i = 0; i < est.Areas; i++)
            {
                Botao b = (Botao)pontos.Children[i]; BitmapSource ic = i < est.Icones.Count ? est.Icones[i] : null;
                if (b.Child == null || b.Tag != (object)ic)
                {
                    b.Tag = ic;
                    if (ic != null) b.Child = Icones.Imagem(ic, 17);
                    else { Ellipse e = new Ellipse(); e.Width = e.Height = 6; e.SetBinding(Shape.FillProperty, new System.Windows.Data.Binding { Path = new PropertyPath(TextElement.ForegroundProperty), RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.Self) }); b.Child = e; }
                }
                b.Tom(i == est.Atual ? Tema.On : Tema.Fraca);
            }
            int de = anterior, para = est.Atual; anterior = para;
            double t0 = de * PASSO, t1 = para * PASSO, dist = Math.Abs(t1 - t0);
            DependencyProperty eixo = Dt ? Canvas.LeftProperty : Canvas.TopProperty; if (dist < 1) { if (!IsLoaded) ind.SetValue(eixo, t1); return; }
            // a borda da frente sai antes e a de tras alcanca
            Anim.Quadros(ind, eixo, t1 > t0 ? t0 + dist * .25 : t1 + dist * .2, t1);
            Anim.Quadros(ind, Longo, PASSO + dist * .55, PASSO);
        }

        void Roda(object s, MouseWheelEventArgs e)
        {
            if (rolo.IsMouseOver && (Dt ? rolo.ScrollableWidth : rolo.ScrollableHeight) > 1) { if (Dt) { e.Handled = true; rolo.ScrollToHorizontalOffset(rolo.HorizontalOffset - e.Delta * .5); } return; }
            e.Handled = true;
            if (bVol.IsMouseOver) { MudarVolume(est.Vol + Math.Sign(e.Delta) * .04); return; }
            if ((DateTime.Now - rodaAntes).TotalMilliseconds < 220) return;
            rodaAntes = DateTime.Now; IrPara(est.Atual - Math.Sign(e.Delta));
        }

        // ---------- Estado do sistema ----------
        DateTime volAte;
        public Estado Est { get { return est; } }
        public void MudarVolume(double v)
        {
            v = Math.Max(0, Math.Min(1, v)); est.Vol = v; est.Mudo = false; volAte = DateTime.Now.AddMilliseconds(1500);
            ThreadPool.QueueUserWorkItem(delegate { Som.Volume(est.Vol); }); Status(); if (painel != null) painel.Avisar();
        }
        public void AlternarMudo() { bool n = !est.Mudo; est.Mudo = n; volAte = DateTime.Now.AddMilliseconds(1500); ThreadPool.QueueUserWorkItem(delegate { Som.Mudo(0, n); }); Status(); if (painel != null) painel.Avisar(); }

        // O papel de parede do Windows mudou: so redesenha a barra se alguma cor mudou junto
        void Talvez() { if (Eventos.Mexendo || Compasso.Ocupado) { Medidor.Adiados++; Depois(400, Talvez); return; } string a = Tema.Assinatura; Tema.Aplicar(); if (a != Tema.Assinatura) RetemarCalmo(); else Papel(); } // os cantos dos programas se repintam quando o papel novo fica pronto (FundoTela.Avisar)
        void Receber(Estado e)
        {
            real = e.Atual;
            if (marca == null) marca = e.Marca; else if (marca != e.Marca) { marca = e.Marca; if (Tema.C.Modo == 2 || Tema.C.Tema == 1 || !Tema.C.Fundo || Tema.C.FundoTipo == 1) Dispatcher.BeginInvoke(new Action(Talvez)); }
            if (DateTime.Now < ate && esperado >= 0 && e.Atual != esperado) e.Atual = Math.Min(est.Atual, e.Areas - 1); else if (esperado >= 0 && e.Atual == esperado) esperado = -1;
            if (DateTime.Now < volAte) { e.Vol = est.Vol; e.Mudo = est.Mudo; }
            est = e; Firmar(); Pontos(); Fixados(); Status(); if (painel != null) painel.Avisar();
        }
        string icVol;
        void Status()
        {
            string iv = est.Mudo || est.Vol < .005 ? "mute" : "vol"; if (icVol != iv || bVol.Tag == null) { icVol = iv; bVol.Tag = iv; bVol.Child = Icones.Traco(iv, Aj.N("bar.tray")); }
            bVol.ToolTip = "Volume: " + Math.Round(est.Vol * 100) + "%"; bVol.Tom(iv == "mute" ? Tema.Apagada : Tema.Tinta);
            bMic.Tom(est.MicMudo ? Tema.Apagada : Tema.Tinta); bMic.ToolTip = est.MicMudo ? "Microfone mudo" : "Microfone ligado";
            TextBlock t = bLing.Child as TextBlock; if (t == null) { t = Ui.Rotulo("", 14); t.HorizontalAlignment = HorizontalAlignment.Center; bLing.Child = t; } t.Text = est.Idioma;
            bRede.Tom(est.Rede ? Tema.Tinta : Tema.Apagada); bRede.ToolTip = est.Rede ? "Rede conectada" : "Sem rede"; bBat.ToolTip = "Bateria: " + est.Bateria + "%";
            Ver(bVol, "vol", est.TemSom); Ver(bMic, "mic", est.TemMic); Ver(bLing, "ling", est.Idioma != ""); Ver(bRede, "rede", true); Ver(bBt, "bt", true); Ver(bBat, "bat", est.TemBateria); Ver(bMos, "mos", true); Ver(bEsp, "esp", true); bMos.Tom(Tema.C.Mosaico ? Tema.Ac : Tema.Fraca); bMos.ToolTip = Tema.C.Mosaico ? "Mosaico ligado" : "Mosaico desligado";
            bool algum = extrasTray.Count > 0; foreach (Botao b in vivos.Values) if (b.Visibility == Visibility.Visible) algum = true; foreach (Botao b in new[] { bEsp, bMos, bVol, bMic, bLing, bRede, bBt, bBat }) if (b.Visibility == Visibility.Visible) algum = true;
            pStat.Visibility = algum ? Visibility.Visible : Visibility.Collapsed;
        }
        static void Ver(UIElement e, string k, bool existe) { e.Visibility = existe && !Tema.C.Ocultos.Contains(k) ? Visibility.Visible : Visibility.Collapsed; }
        public void Bandeja() { Tema.C.Salvar(); Eventos.Acordar(); Montar(); }

        void Hora()
        {
            DateTime n = DateTime.Now; string h = n.ToString(Tema.C.Barra12 ? "%h" : "HH"), m = n.ToString(Tema.C.BarraSegundos ? "mm:ss" : "mm"); if (tH.Text == h && tM.Text == m) return; bool virou = tM.Text.Length < 2 || !m.StartsWith(tM.Text.Substring(0, 2));
            CultureInfo pt = CultureInfo.GetCultureInfo("pt-BR"); tDia.Text = n.ToString("ddd", pt).Replace(".", ""); tNum.Text = n.Day.ToString(); tH.Text = h; tM.Text = m;
            bHora.ToolTip = n.ToString("dddd, d 'de' MMMM", pt);
            if (IsLoaded && virou) { tM.Opacity = 0; Anim.Para(tM, UIElement.OpacityProperty, 1, 1, true, null); }
        }

        // ---------- Paineis ----------
        void Personalizar() { Fechar(); Central.Abrir(this); }
        public void Fechar() { if (painel != null) painel.Fechar(); if (previa != null) previa.Fechar(); }
        void Abrir(Botao b, Action<Painel> conteudo)
        {
            bool mesmo = painel != null && painel.NaTela && dono == b; if (mesmo) { Fechar(); return; }
            if (previa != null) previa.Fechar(); if (painel == null) painel = new Painel(this, dpi); if (dono != null) dono.Ativo = false; dono = b; b.Ativo = true;
            painel.AoFechar = delegate { if (dono != null) dono.Ativo = false; dono = null; };
            Point c = b.PointToScreen(new Point(b.ActualWidth / 2, b.ActualHeight / 2)); painel.Abrir((Dt ? c.X : c.Y) / dpi, conteudo);
        }
    }

    static class Extra
    {
        public static void TextBlocks(this StackPanel s, out TextBlock dia, out TextBlock num, out TextBlock h, out TextBlock m)
        {
            double z = Aj.N("bar.texto"); dia = Ui.Rotulo("", z - 2.5); num = Ui.Rotulo("", z); h = Ui.Rotulo("", z); m = Ui.Rotulo("", z);
            bool dt = Tema.C.Deitada; int o = Tema.C.BarraRelogio; Rectangle l = new Rectangle(); l.Height = dt ? 16 : 1; l.Width = dt ? 1 : 20; l.Fill = Tema.B(Tema.Apagada); l.Margin = dt ? new Thickness(8, 0, 8, 0) : new Thickness(0, 6, 0, 6); TextBlock pontos = Ui.Rotulo(":", z);
            foreach (TextBlock t in new[] { dia, num, h, m, pontos }) if (dt) t.VerticalAlignment = VerticalAlignment.Center; else t.HorizontalAlignment = HorizontalAlignment.Center; if (dt) { l.VerticalAlignment = VerticalAlignment.Center; num.Margin = new Thickness(5, 0, 0, 0); pontos.Margin = new Thickness(1, 0, 1, 2); }
            dia.Opacity = .75; if (o != 1) { s.Children.Add(dia); s.Children.Add(num); } if (o == 0) s.Children.Add(l); if (o != 2) { s.Children.Add(h); if (dt) s.Children.Add(pontos); s.Children.Add(m); }
        }
    }
}
