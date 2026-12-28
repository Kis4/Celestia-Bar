// O programa de configuracoes: uma janela com tudo o que da para mudar na barra.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;
using Microsoft.Win32;

namespace BarraLateral
{
    public partial class Central : Window
    {
        static Central unica; readonly Barra barra; static int pagina; ScrollViewer rolo; StackPanel corpo;
        public static string[] Paginas { get { return NOMES; } }
        static readonly string[] LADOS = { "Esquerda", "Em cima", "Direita", "Embaixo" };
        // O numero de cada pagina nao muda, porque a barra, a busca e os widgets abrem a pagina por ele. A ordem na tela vem de GRUPOS
        static readonly string[] NOMES = { "Geral", "Cores e tema", "Papel de parede", "Aparência da barra", "Painel rápido", "Janelas", "Animações", "Bordas e menu", "Explorador", "Avançado", "Widgets", "Tela de login", "Itens da barra", "Busca e teclas", "Mosaico", "Desempenho" };
        static readonly string[] ICONES = { "gear", "moon", "img", "pincel", "dash", "janela", "pulso", "quadro", "folder", "term", "cal", "lock", "vao", "lupa", "mos", "cpu" };
        static readonly string[] SOBRE = { "Versão, novidades e como a barra abre.", "As cores, a letra e a transparência de tudo.", "A imagem de fundo e o relógio gigante.", "Onde a barra fica, o formato e as marcas dela.", "Música, clima, notícias e desempenho na borda da tela.", "Prévias, troca de janelas, tela cheia e cantos.", "Como os painéis e os ícones se mexem.", "A moldura da tela e o botão direito na área de trabalho.", "O explorador da barra e o original do Windows.", "Medidas finas e o código do programa.", "Relógio, música, clima e outros na área de trabalho.", "A tela que pede a senha.", "O que aparece na barra e em que ordem.", "A busca no meio da tela e a tecla Windows.", "Janelas lado a lado, organizadas sozinhas.", "Rapidez e uso de memória." };
        static readonly string[] GRUPOS = { "", "Visual", "Barra", "Área de trabalho", "Programas", "Sistema" };
        static readonly int[][] ORDEM = { new[] { 0 }, new[] { 1, 2, 6 }, new[] { 3, 12, 4 }, new[] { 10, 7 }, new[] { 5, 14, 8 }, new[] { 13, 11, 15, 9 } }; public const int PAINEL = 4, WIDGETS = 10, LOGIN = 11;

        public static void Abrir(Barra b)
        {
            if (TelaLogin.Fechada) return; Nova.Espiar(); if (unica == null) { unica = new Central(b); unica.Show(); Opacar(); }
            if (unica.WindowState == WindowState.Minimized) unica.WindowState = WindowState.Normal; unica.Activate();
        }
        public static void AbrirEm(Barra b, int p) { pagina = p; Abrir(b); if (unica != null) unica.Montar(false); }
        public static void Opacar() { if (unica != null) unica.Vestir(); }
        void Vestir() { bool t = AllowsTransparency; Background = t ? Brushes.Transparent : Tema.B(Tema.Fundo); if (raiz != null) { raiz.Background = t ? Tema.B(Tema.Vidrar(Tema.Fundo, Tema.C.OpacPaineis)) : Brushes.Transparent; raiz.CornerRadius = new CornerRadius(t && Tema.C.CantosApps ? Aj.N("apps.raio") : 0); } }
        Border raiz;
        // Uma janela so pode ficar transparente ao nascer: abre outra igual no mesmo lugar
        static void Renascer() { Central v = unica; if (v == null || v.AllowsTransparency || Tema.C.OpacPaineis >= 100) return; double x = v.Left, y = v.Top, w = v.Width, h = v.Height; Barra b = v.barra; double r = v.rolo.VerticalOffset; v.Close(); unica = new Central(b); unica.WindowStartupLocation = WindowStartupLocation.Manual; unica.Left = x; unica.Top = y; unica.Width = w; unica.Height = h; unica.Show(); unica.rolo.ScrollToVerticalOffset(r); }
        // Varios avisos seguidos viram um desenho so, e nunca no meio de um arrasto: trocar a pagina com o botao apertado largaria a barrinha ou a cor pela metade
        static bool pedido; static DispatcherTimer espera;
        public static void Redesenhar() { if (unica == null || pedido) return; pedido = true; unica.Dispatcher.BeginInvoke(new Action(Refaz), DispatcherPriority.Loaded); }
        static void Refaz()
        {
            if (unica == null) { pedido = false; return; }
            if (unica.Puxando) { if (espera == null) { espera = new DispatcherTimer(); espera.Interval = TimeSpan.FromMilliseconds(80); espera.Tick += delegate { espera.Stop(); Refaz(); }; } espera.Start(); return; }
            pedido = false; unica.Montar(true);
        }
        bool Puxando { get { Visual m = Mouse.Captured as Visual; return m != null && IsAncestorOf(m); } }

        Central(Barra b)
        {
            barra = b; Title = "Configurações da Celestia Bar"; Width = 940; Height = Math.Max(480, Math.Min(790, SystemParameters.WorkArea.Height - 40)); MinWidth = 640; MinHeight = 440; WindowStartupLocation = WindowStartupLocation.CenterScreen; WindowStyle = WindowStyle.None; AllowsTransparency = Tema.C.OpacPaineis < 100; FontFamily = Tema.Fonte; UseLayoutRounding = true;
            WindowChrome w = new WindowChrome(); w.CaptionHeight = 52; w.ResizeBorderThickness = new Thickness(6); w.GlassFrameThickness = new Thickness(0, 0, 0, AllowsTransparency ? 0 : 1); w.CornerRadius = new CornerRadius(0); w.UseAeroCaptionButtons = false; WindowChrome.SetWindowChrome(this, w);
            Closed += delegate { if (unica == this) unica = null; FundoLogin.Esquecer(); System.Threading.ThreadPool.QueueUserWorkItem(delegate { System.Threading.Thread.Sleep(1000); Medidor.Aliviar(); }); }; StateChanged += delegate { if (WindowState == WindowState.Maximized) WindowState = WindowState.Normal; }; Fluidez.Janela(new WindowInteropHelper(this).EnsureHandle()); Montar(false);
        }

        void Montar(bool manter)
        {
            double y = !manter || rolo == null ? 0 : rolo.IsArrangeValid && rolo.IsLoaded ? rolo.VerticalOffset : altura; FontFamily = Tema.Fonte;
            Grid g = new Grid(); g.Margin = new Thickness(8); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(212) }); g.ColumnDefinitions.Add(new ColumnDefinition());
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(44) }); g.RowDefinitions.Add(new RowDefinition());
            StackPanel marca = Fila(); marca.VerticalAlignment = VerticalAlignment.Center; marca.Margin = new Thickness(10, 0, 0, 0); marca.Children.Add(Icones.Logo(Tema.C.Logo, 26));
            TextBlock nome = Ui.Texto("Celestia Bar", 16, Tema.Tinta, true); nome.VerticalAlignment = VerticalAlignment.Center; nome.Margin = new Thickness(10, 0, 0, 0); marca.Children.Add(nome); g.Children.Add(marca);
            StackPanel jan = Fila(); jan.HorizontalAlignment = HorizontalAlignment.Right; jan.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(jan, 1);
            Botao mi = new Botao(Icones.Traco("menos", 17), "Minimizar", delegate { WindowState = WindowState.Minimized; }), fe = new Botao(Icones.Traco("x", 17), "Fechar", Close);
            foreach (Botao b in new[] { mi, fe }) { b.Width = 38; b.Height = 34; WindowChrome.SetIsHitTestVisibleInChrome(b, true); jan.Children.Add(b); } g.Children.Add(jan);

            DockPanel lateral = new DockPanel(); Grid.SetRow(lateral, 1); FrameworkElement campo = CampoProcura(); DockPanel.SetDock(campo, Dock.Top); lateral.Children.Add(campo); StackPanel nav = new StackPanel(); nav.Margin = new Thickness(4, 4, 12, 0);
Botao aqui = null; for (int n = 0; n < GRUPOS.Length; n++)
            {
                if (GRUPOS[n] != "") { TextBlock tg = Ui.Texto(GRUPOS[n], 12.5, Tema.Fraca, true); tg.Margin = new Thickness(12, 9, 0, 4); nav.Children.Add(tg); }
                foreach (int i in ORDEM[n]) { int k = i; Botao b = Ui.Linha(Icones.Traco(ICONES[i], 17), NOMES[i], delegate { pagina = k; Montar(false); Entrar(); }); b.Height = 32; b.Margin = new Thickness(0, 0, 0, 1); b.Ativo = i == pagina; if (b.Ativo) aqui = b; nav.Children.Add(b); }
            }
            ScrollViewer rn = new ScrollViewer(); rn.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden; rn.Focusable = false; rn.Content = nav; double ny = menuY; rn.Loaded += delegate { rn.ScrollToVerticalOffset(ny); if (aqui != null) aqui.BringIntoView(); }; rn.ScrollChanged += delegate { if (rn.IsLoaded) menuY = rn.VerticalOffset; }; lateral.Children.Add(rn); g.Children.Add(lateral);

            corpo = new StackPanel(); corpo.Margin = new Thickness(8, 6, 16, 24); corpo.MaxWidth = 640; corpo.HorizontalAlignment = HorizontalAlignment.Stretch;
            TextBlock t = Ui.Texto(NOMES[pagina], 28, Tema.Tinta, true); t.Margin = new Thickness(4, 0, 0, 0); vistaLogin = null; if (pagina != LOGIN) { corpo.Children.Add(t); TextBlock so = Ui.Nota(SOBRE[pagina]); so.Margin = new Thickness(4, 2, 0, 14); corpo.Children.Add(so); FundoLogin.Esquecer(); }
            if (Atualiza.Pendente && pagina != 0) { StackPanel av = Cartao(null); Acao(av, "baixar", "Atualização pendente. Ver e aplicar.", delegate { pagina = 0; Montar(false); Entrar(); }); }
            base1 = corpo.Children.Count; Desenhos()[pagina]();
            rolo = new ScrollViewer(); rolo.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden; rolo.Focusable = false; rolo.Content = corpo; FrameworkElement lugar = rolo; if (pagina == LOGIN) { DockPanel d = new DockPanel(); FrameworkElement alto = TopoLogin(); DockPanel.SetDock(alto, Dock.Top); d.Children.Add(alto); d.Children.Add(rolo); lugar = d; } vaga = new Border(); vaga.Child = normal = lugar; Grid.SetRow(vaga, 1); Grid.SetColumn(vaga, 1); g.Children.Add(vaga);
            raiz = new Border(); raiz.Child = g; Content = raiz; Vestir(); altura = y; if (y <= 0) return;
            // Sem medir a pagina antes, a altura ainda e zero e a rolagem volta para o topo
            ScrollViewer novo = rolo; if (IsVisible) UpdateLayout(); novo.ScrollToVerticalOffset(y); if (IsVisible) UpdateLayout();
        }
        double menuY, altura; // onde a pagina estava, para dois desenhos seguidos nao perderem o lugar
        // Uma cor de destaque feita a mao ganharia da escolhida agora, e o clique pareceria nao funcionar
        static void SemAc() { Aj.MudarCor("Ac", null); Aj.MudarCor("On", null); }
        Action[] Desenhos() { return new Action[] { Geral, Aparencia, PapelDeParede, AparenciaBarra, Rapido, PaginaJanelas, Animacoes, Bordas, Explorador, Avancado, PaginaWidgets, PaginaLogin, Itens, BuscaTeclas, Mosaico, Desempenho }; }
        void Entrar()
        {
            TranslateTransform x = new TranslateTransform(0, 26); corpo.RenderTransform = x; corpo.Opacity = 0;
            Anim.Para(x, TranslateTransform.YProperty, 0, .7, false, null); Anim.Para(corpo, OpacityProperty, 1, .5, true, null); Anim.Cascata(corpo, 0);
        }

        static StackPanel Fila() { StackPanel s = new StackPanel(); s.Orientation = Orientation.Horizontal; return s; }
        StackPanel Cartao(string titulo)
        {
            Border b = new Border(); b.CornerRadius = new CornerRadius(18); b.Background = Tema.B(Tema.Pilula); b.Padding = new Thickness(16, 14, 16, 14); b.Margin = new Thickness(0, 0, 0, 12);
            StackPanel s = new StackPanel(); if (titulo != null) { TextBlock t = Ui.Texto(titulo, 16, Tema.Tinta, true); t.Margin = new Thickness(4, 0, 0, 10); s.Children.Add(t); } b.Child = s; corpo.Children.Add(b); return s;
        }
        static void Nota(Panel s, string t) { TextBlock n = Ui.Nota(t); n.Margin = new Thickness(4, 4, 4, 4); s.Children.Add(n); }
        static void Chave(Panel s, string t, bool v, Action<bool> a) { FrameworkElement e = Ui.Chave(t, v, a); ((Botao)e).Tom(Tema.Tinta); s.Children.Add(e); }
        static void Opcoes(Panel s, string[] nomes, int sel, Action<int> a)
        {
            WrapPanel w = new WrapPanel(); w.Margin = new Thickness(4, 0, 0, 0);
            for (int i = 0; i < nomes.Length; i++) { int k = i; w.Children.Add(Ui.Ficha(nomes[i], i == sel, delegate { a(k); })); } s.Children.Add(w);
        }
        static void Medida(Panel s, string nome, double min, double max, double passo, double v, string un, Action<double> muda, Action solta)
        {
            TextBlock t = Ui.Texto("", 15, Tema.Tinta, false); t.Margin = new Thickness(4, 6, 0, 0); double at = v;
            Action diz = delegate { t.Text = nome + ": " + at.ToString("0.##", CultureInfo.GetCultureInfo("pt-BR")) + un; }; diz(); s.Children.Add(t);
            Regua r = new Regua((v - min) / (max - min), delegate(double q) { at = Math.Round((min + q * (max - min)) / passo) * passo; diz(); muda(at); }); r.Margin = new Thickness(4, 0, 4, 0);
            r.Soltou = delegate { Tema.C.Salvar(); if (solta != null) solta(); }; s.Children.Add(r);
        }
        void Acao(Panel s, string icone, string t, Action a) { s.Children.Add(Ui.Linha(Icones.Traco(icone, 19), t, a)); }
        string Arquivo(string titulo) { OpenFileDialog d = new OpenFileDialog(); d.Title = titulo; d.Filter = Paineis.IMG; return d.ShowDialog(this) == true ? d.FileName : null; }

        // ---------- Paginas ----------
        void Geral()
        {
            CartaoVersao(); CartaoNotas(); Config c = Tema.C; StackPanel s = Cartao("Início");
            Chave(s, "Abrir a barra quando o PC ligar", c.IniciarComWindows, delegate(bool v) { c.IniciarComWindows = v; c.Salvar(); Sistema.Inicio(v); });
            Nota(s, "Ela aparece alguns segundos depois de você entrar na sua conta.");
            s = Cartao("Barra do Windows");
            Chave(s, "Esconder a barra do Windows", c.EsconderBarra, delegate(bool v) { barra.EsconderWindows(v); });
            Nota(s, "Os ícones dos programas em segundo plano abrem pela setinha da Celestia Bar.");
            Nota(s, "Se a Celestia Bar fechar ou travar, a do Windows volta sozinha. Para tirá-la de vez, use o arquivo Remover, na pasta ferramentas, em Barra do Windows. O Restaurar desfaz.");
            s = Cartao("Programa");
            Acao(s, "folder", "Abrir a pasta do programa", delegate { Apps.Uri(Registro.Pasta); });
            Acao(s, "x", "Fechar a barra", delegate { barra.Close(); });
        }

        void BuscaTeclas()
        {
            CartaoBusca(); Config c = Tema.C; StackPanel s = Cartao("Tecla Windows"); Opcoes(s, new[] { "Abre o menu da barra", "Abre o painel rápido", "Abre o Iniciar do Windows" }, c.TeclaWin, delegate(int i) { c.TeclaWin = i; c.Salvar(); barra.Teclas(); Montar(true); });
            Nota(s, "Vale para apertar e soltar só a tecla Windows. Win+D, Win+L e os outros atalhos continuam iguais. O Win+E é escolhido em Explorador, e o Alt+Tab em Janelas.");
        }
        void Desempenho() { CartaoFluidez(); }

        void Aparencia()
        {
            Config c = Tema.C; StackPanel s = Cartao("Tema"); Amostras(s);
            if (c.Tema == Tema.MINHAS) { Titulo(s, "Cor de base"); Escolhedor(s, "base", c.MinhaCor, delegate(string v) { c.MinhaCor = v; }); Titulo(s, "Cor de destaque"); if (string.IsNullOrEmpty(c.MinhaCor2)) Acao(s, "plus", "Usar outra cor no destaque", delegate { c.MinhaCor2 = c.MinhaCor; barra.Retemar(); }); else { Escolhedor(s, "destaque", c.MinhaCor2, delegate(string v) { c.MinhaCor2 = v; }); Acao(s, "x", "Usar a mesma cor da base", delegate { c.MinhaCor2 = null; barra.Retemar(); }); } }
            Nota(s, c.Tema == 0 ? "As cores são tiradas do papel de parede e mudam junto com ele." : c.Tema == 1 ? "Acompanha a cor de destaque escolhida no Windows." : c.Tema == Tema.MINHAS ? "O resto das cores é calculado a partir destas, para tudo combinar." : "Todas as cores da barra seguem este tema.");
            s = Cartao("Claro ou escuro"); Opcoes(s, new[] { "Escuro", "Claro", "Igual ao Windows" }, c.Modo, delegate(int i) { c.Modo = i; barra.Retemar(); });
            s = Cartao("Cor de destaque"); WrapPanel w = new WrapPanel(); w.Margin = new Thickness(4, 0, 0, 0); Botao dt = Ui.Ficha("Do tema", c.Destaque < 0, delegate { c.Destaque = -1; SemAc(); barra.Retemar(); }); dt.Margin = new Thickness(0, 4, 8, 4); w.Children.Add(dt);
            for (int i = 0; i < Tema.Cores.Length; i++)
            {
                int k = i; Border o = new Border(); o.Width = o.Height = 26; o.CornerRadius = new CornerRadius(13); o.Background = Tema.B(Tema.Cor(Tema.Cores[i][0]));
                Botao q = new Botao(o, Tema.Cores[i][2], delegate { c.Destaque = k; SemAc(); barra.Retemar(); }); q.Width = q.Height = 44; q.CornerRadius = new CornerRadius(22); if (c.Destaque == i) q.Fundo(Tema.Alto); w.Children.Add(q);
            }
            s.Children.Add(w);
            CartaoFonte(); s = Cartao("Transparência");
            Medida(s, "Barra", 30, 100, 1, c.OpacBarra, "%", delegate(double v) { c.OpacBarra = (int)v; barra.Opacar(); }, null);
            Medida(s, "Painéis da barra", 30, 100, 1, c.OpacPaineis, "%", delegate(double v) { c.OpacPaineis = (int)v; barra.Opacar(); }, delegate { Dispatcher.BeginInvoke(new Action(Renascer)); }); Chave(s, "Desfoque atrás da barra", c.Vidro, delegate(bool v) { c.Vidro = v; c.Salvar(); barra.Vidrar(); }); Nota(s, "O desfoque aparece quando a opacidade da barra está abaixo de 100%. Os ícones ficam sempre sólidos. A opacidade dos programas fica em Janelas.");
            CartaoCores(); CartaoVisuais();
        }

        void IconeDoMenu()
        {
            Config c = Tema.C; StackPanel s; s = Cartao("Ícone do menu"); StackPanel h = Fila(); h.Margin = new Thickness(4, 0, 0, 6);
            for (int i = 0; i < 3; i++) { int k = i; Botao q = new Botao(Icones.Logo(i, 42), new[] { "Vidro", "Cubo", "Janela" }[i], delegate { c.Logo = k; c.IconeMenu = null; barra.Refazer(false); Montar(true); }); q.Width = q.Height = 60; q.CornerRadius = new CornerRadius(16); q.Margin = new Thickness(0, 0, 8, 0); if (c.Logo == i && string.IsNullOrEmpty(c.IconeMenu)) q.Fundo(Tema.Alto); h.Children.Add(q); }
            s.Children.Add(h); Acao(s, "img", string.IsNullOrEmpty(c.IconeMenu) ? "Usar uma imagem minha (.ico ou .png)" : "Trocar a minha imagem", delegate { string a = Arquivo("Ícone do menu"); if (a != null && Icones.Arquivo(a) != null) { c.IconeMenu = a; barra.Refazer(false); Montar(true); } });
        }

        void PapelDeParede()
        {
            Config c = Tema.C; StackPanel s = Cartao(null);
            Chave(s, "Papel de parede da barra", c.Fundo, delegate(bool v) { c.Fundo = v; barra.Retemar(); });
            Chave(s, "Dar lugar ao Wallpaper Engine e parecidos", c.PapelConvive, delegate(bool v) { c.PapelConvive = v; barra.Retemar(); }); Nota(s, FundoTela.Cedido ? "Outro programa está cuidando do papel de parede agora, então o da barra saiu da frente." : "Quando outro programa anima o papel de parede, a imagem e o relógio da barra saem da frente. Eles voltam quando esse programa fecha.");
            Nota(s, "Fica por cima do papel de parede do Windows e atrás dos ícones da área de trabalho. Desligando, o seu original volta.");
            if (!c.Fundo) return;
            s = Cartao("Imagem"); Opcoes(s, new[] { "Paisagem", "O mesmo do Windows", "Imagem minha" }, c.FundoTipo, delegate(int i) { if (i == 2) { string a = Arquivo("Papel de parede"); if (a == null) return; c.FundoImagem = a; c.FundoFrente = null; } c.FundoTipo = i; barra.Retemar(); });
            if (c.FundoTipo == 2)
            {
                Acao(s, "img", "Imagem da frente, com fundo transparente (.png)", delegate { string a = Arquivo("Imagem que passa na frente do relógio"); if (a != null) { c.FundoFrente = a; barra.Retemar(); } });
                if (!string.IsNullOrEmpty(c.FundoFrente)) Acao(s, "x", "Tirar a imagem da frente", delegate { c.FundoFrente = null; barra.Retemar(); });
                Nota(s, "A imagem da frente cria o efeito de profundidade: o personagem ou objeto passa na frente do relógio. Ela precisa ter o mesmo tamanho do papel de parede.");
            }
            s = Cartao("Relógio"); Chave(s, "Mostrar relógio gigante", c.Relogio, delegate(bool v) { c.Relogio = v; c.Salvar(); barra.Papel(); Montar(true); });
            if (c.Relogio)
            {
                Medida(s, "Tamanho", 40, 130, 5, c.RelogioTamanho, "%", delegate(double v) { c.RelogioTamanho = (int)v; }, barra.Papel);
                Medida(s, "Distância do topo", 0, 70, 1, c.RelogioAltura, "%", delegate(double v) { c.RelogioAltura = (int)v; }, barra.Papel);
                Medida(s, "Posição", 0, 100, 1, c.RelogioLado, "%", delegate(double v) { c.RelogioLado = (int)v; }, barra.Papel); Nota(s, "0% encosta na esquerda, 50% centraliza e 100% encosta na direita.");
                Medida(s, "Peso das letras", 100, 900, 100, c.RelogioPeso, "", delegate(double v) { c.RelogioPeso = (int)v; }, barra.Papel); Medida(s, "Opacidade do relógio", 10, 100, 1, c.RelogioOpac, "%", delegate(double v) { c.RelogioOpac = (int)v; }, barra.Papel);
                Chave(s, "Mostrar a data", c.RelogioData, delegate(bool v) { c.RelogioData = v; c.Salvar(); barra.Papel(); }); Chave(s, "Formato de 12 horas", c.Relogio12, delegate(bool v) { c.Relogio12 = v; c.Salvar(); barra.Papel(); }); Nota(s, "A cor do relógio e a letra ficam em Cores e tema.");
            }
        }

        static readonly Dictionary<string, string[]> BLOCO = new Dictionary<string, string[]> { { "menu", new[] { "Botão do menu", "mos" } }, { "areas", new[] { "Áreas de trabalho", "ponto" } }, { "novo", new[] { "Botão Desktop (nova área)", "desk" } }, { "espaco", new[] { "Espaço flexível", "vao" } }, { "sep", new[] { "Separador", "menos" } }, { "apps", new[] { "Aplicativos", "globe" } }, { "hora", new[] { "Data e hora", "cal" } }, { "bandeja", new[] { "Bandeja", "vol" } }, { "energia", new[] { "Energia", "power" } }, { "desktop", new[] { "Ponto: mostrar a área de trabalho", "ponto" } }, { "painel", new[] { "Botão do painel rápido", "dash" } } };
        static readonly Dictionary<string, string[]> TRAY = new Dictionary<string, string[]> { { "mos", new[] { "Mosaico", "mos" } }, { "vol", new[] { "Volume", "vol" } }, { "mic", new[] { "Microfone", "mic" } }, { "ling", new[] { "Idioma do teclado", "term" } }, { "rede", new[] { "Rede", "wifi" } }, { "bt", new[] { "Bluetooth", "bt" } }, { "bat", new[] { "Bateria (só em notebook)", "bat" } }, { "esp", new[] { "Setinha dos apps em segundo plano", "up" } } };

        // Linha com icone, nome e botoes de mover e remover
        static DockPanel Movel(FrameworkElement ic, string nome, Action sobe, Action desce, Action tira, Botao extra)
        {
            DockPanel d = new DockPanel(); d.Height = 42; d.Margin = new Thickness(4, 0, 0, 0); Botao x = Ui.Mini("x", "Remover", tira), b = Ui.Mini("up", "Descer", desce), u = Ui.Mini("up", "Subir", sobe); ((FrameworkElement)b.Child).LayoutTransform = new RotateTransform(180);
            foreach (Botao q in new[] { x, b, u, extra }) if (q != null) { DockPanel.SetDock(q, Dock.Right); d.Children.Add(q); }
            ic.Margin = new Thickness(0, 0, 12, 0); ic.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(ic, Dock.Left); d.Children.Add(ic); System.Windows.Documents.TextElement.SetForeground(d, Tema.B(Tema.Fraca)); TextBlock t = Ui.Rotulo(nome, 15); t.Foreground = Tema.B(Tema.Tinta); d.Children.Add(t); return d;
        }
        static void Trocar<T>(List<T> l, int i, int p) { int j = i + p; if (j < 0 || j >= l.Count) return; T x = l[i]; l[i] = l[j]; l[j] = x; }

        void Itens()
        {
            Config c = Tema.C; Action feito = delegate { barra.Mudou(); }; StackPanel s = Cartao("Aplicativos em segundo plano");
            Chave(s, "Mostrar a setinha na barra", !c.Ocultos.Contains("esp") && c.Blocos.Contains("bandeja"), delegate(bool v) { c.Ocultos.RemoveAll(delegate(string z) { return z == "esp"; }); if (!v) c.Ocultos.Add("esp"); else { if (!c.BandejaOrdem.Contains("esp")) c.BandejaOrdem.Insert(0, "esp"); if (!c.Blocos.Contains("bandeja")) c.Blocos.Add("bandeja"); } feito(); });
            Chave(s, "Incluir os ícones que o Windows deixa sempre à vista", c.SetaTudo, delegate(bool v) { c.SetaTudo = v; c.Salvar(); }); Nota(s, "A setinha abre os programas que ficam rodando sem janela, como na barra do Windows. Clique abre o programa e o botão direito mostra o menu dele.");
            s = Cartao("Ordem na barra"); Nota(s, "Também dá para arrastar qualquer item direto na barra. Soltar longe dela remove o item.");
            for (int i = 0; i < c.Blocos.Count; i++) { int k = i; string[] q; if (!BLOCO.TryGetValue(c.Blocos[i], out q)) continue; s.Children.Add(Movel(Icones.Traco(q[1], 19), q[0], delegate { Trocar(c.Blocos, k, -1); feito(); }, delegate { Trocar(c.Blocos, k, 1); feito(); }, delegate { c.Blocos.RemoveAt(k); feito(); }, null)); }
            WrapPanel w = new WrapPanel(); w.Margin = new Thickness(4, 8, 0, 0); foreach (string z in BLOCO.Keys) { string id = z; if (id == "espaco" || id == "sep" || !c.Blocos.Contains(id)) w.Children.Add(Ui.Ficha("+ " + BLOCO[id][0], false, delegate { c.Blocos.Add(id); feito(); })); } s.Children.Add(w);
            Acao(s, "redo", "Voltar à ordem original", delegate { c.Blocos = new List<string>(Config.BLOCOS); feito(); });

            s = Cartao("Aplicativos fixados"); if (c.Fixados.Count == 0) Nota(s, "Nenhum aplicativo fixado. Use o botão + da barra."); Action pins = delegate { c.Salvar(); barra.Fixados(); Montar(true); };
            for (int i = 0; i < c.Fixados.Count; i++)
            {
                int n = i; Fixado k = c.Fixados[i]; if (k.Separador) { s.Children.Add(Movel(Icones.Traco("menos", 19), "Separador", delegate { Trocar(c.Fixados, n, -1); pins(); }, delegate { Trocar(c.Fixados, n, 1); pins(); }, delegate { c.Fixados.RemoveAt(n); pins(); }, null)); continue; }
                Botao m = Ui.Mini("img", "Trocar ícone (o botão direito volta ao original)", delegate { string a = Arquivo("Ícone para " + k.Nome); if (a != null && Icones.Arquivo(a) != null) { k.Icone = a; pins(); } }); m.Direito = delegate { k.Icone = null; pins(); };
                s.Children.Add(Movel(Icones.App(k.Nome, k.Id, k.Arquivo, k.Icone, 26), k.Nome, delegate { Trocar(c.Fixados, n, -1); pins(); }, delegate { Trocar(c.Fixados, n, 1); pins(); }, delegate { c.Fixados.RemoveAt(n); pins(); }, m));
            }
            Acao(s, "menos", "Adicionar um separador", delegate { barra.Separar(null, true); });
            Nota(s, "Clique para abrir, trazer para a frente ou minimizar. O botão do meio abre outra janela. O botão direito mostra mais opções.");

            s = Cartao("Bandeja"); List<string> vis = c.BandejaOrdem.FindAll(delegate(string z) { return !c.Ocultos.Contains(z); });
            for (int i = 0; i < vis.Count; i++) { int n = i; string id = vis[i]; string[] q; if ((q = Tray(id)) == null) continue; Action<int> mv = delegate(int p) { if (n + p < 0 || n + p >= vis.Count) return; int a = c.BandejaOrdem.IndexOf(id), b = c.BandejaOrdem.IndexOf(vis[n + p]); c.BandejaOrdem[a] = vis[n + p]; c.BandejaOrdem[b] = id; feito(); }; s.Children.Add(Movel(IconeTray(id, q), q[0], delegate { mv(-1); }, delegate { mv(1); }, delegate { c.Ocultos.Add(id); feito(); }, null)); }
            w = new WrapPanel(); w.Margin = new Thickness(4, 8, 0, 0); foreach (string z in c.BandejaOrdem) { string id = z; string[] q = Tray(id); if (q != null && c.Ocultos.Contains(id)) w.Children.Add(Ui.Ficha("+ " + q[0], false, delegate { c.Ocultos.RemoveAll(delegate(string o) { return o == id; }); feito(); })); } s.Children.Add(w);
            Nota(s, "A seta só aparece quando a barra do Windows está escondida."); MeusBotoes();
        }
        static FrameworkElement IconeTray(string id, string[] q) { foreach (BotaoMeu b in Tema.C.Botoes) if ("meu:" + b.Id == id) return Barra.IconeMeu(b, 19); return Icones.Traco(q[1], 19); }

        Cidade[] achadas; string buscou;
        void Rapido()
        {
            Config c = Tema.C; StackPanel s = Cartao(null); Chave(s, "Mostrar com o mouse na borda", c.TopoLigado, delegate(bool v) { c.TopoLigado = v; c.Salvar(); barra.AjustarTopo(false); }); Chave(s, "Só abrir deslizando pela borda até o centro", c.TopoArrasto, delegate(bool v) { c.TopoArrasto = v; c.Salvar(); barra.AjustarTopo(false); Montar(true); }); if (c.TopoArrasto) Ajustes(s, "Arrasto"); Nota(s, c.TopoArrasto ? "Leve o mouse até a borda, longe do centro, e deslize por ela até o meio, vindo da esquerda ou da direita." : "Basta encostar o mouse no centro da borda.");
            Nota(s, "Música com bonequinho, clima, notícias, calendário e desempenho. Só trabalha enquanto está aberto.");
            s = Cartao("Onde aparece"); Opcoes(s, new[] { "Em cima", "Embaixo", "Esquerda", "Direita" }, c.TopoBorda, delegate(int i) { c.TopoBorda = i; c.Salvar(); barra.AjustarTopo(false); Montar(true); });
            Medida(s, "Posição na borda", 0, 100, 1, c.TopoPos, "%", delegate(double v) { c.TopoPos = (int)v; }, delegate { barra.AjustarTopo(false); }); Nota(s, "0% fica no começo da borda, 50% no centro e 100% no fim.");
            if (!c.TopoArrasto) Medida(s, "Espera antes de abrir", .05, 1, .05, c.TopoEspera / 1000.0, " s", delegate(double v) { c.TopoEspera = (int)Math.Round(v * 1000); }, null);

            ServicoMidia(); s = Cartao("Cidade do clima"); if (Clima.TemCidade && Clima.Erro != null) Nota(s, "Última tentativa: " + Clima.Erro); if (Clima.TemCidade) Nota(s, "Agora: " + c.CidadeNome); TextBox q; Border cx = Ui.Busca("Digite a cidade e aperte Enter", out q); cx.Background = Tema.B(Tema.Alto); s.Children.Add(cx); if (buscou != null) q.Text = buscou;
            q.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key != Key.Enter || q.Text.Trim().Length < 2) return; buscou = q.Text.Trim(); Clima.Buscar(buscou, delegate(Cidade[] r) { Dispatcher.BeginInvoke(new Action(delegate { achadas = r; if (pagina == 4) Montar(true); if (r == null) MessageBox.Show(this, Clima.ErroCidade ?? "Não consegui buscar a cidade.", Title); })); }); };
            if (achadas != null) { if (achadas.Length == 0) Nota(s, "Nenhuma cidade com esse nome."); foreach (Cidade z in achadas) { Cidade k = z; string n = k.name + (string.IsNullOrEmpty(k.admin1) ? "" : ", " + k.admin1) + (string.IsNullOrEmpty(k.country) ? "" : ", " + k.country); Acao(s, "nuvem", n, delegate { c.CidadeNome = n; c.CidadeLat = k.latitude; c.CidadeLon = k.longitude; c.Salvar(); achadas = null; buscou = null; barra.AjustarTopo(true); Montar(true); }); } }
            Nota(s, "O clima vem do Open-Meteo.com, que recebe só as coordenadas da cidade.");

            s = Cartao("Notícias"); Opcoes(s, Noticias.Nomes, c.NoticiasFonte, delegate(int i) { c.NoticiasFonte = i; c.Salvar(); barra.AjustarTopo(true); Montar(true); });
            if (c.NoticiasFonte == 3) { TextBox r; Border rx = Ui.Busca("https://... (endereço RSS) e Enter", out r); rx.Background = Tema.B(Tema.Alto); r.Text = c.NoticiasUrl ?? ""; s.Children.Add(rx); r.KeyDown += delegate(object o, KeyEventArgs e) { string u = r.Text.Trim(); if (e.Key != Key.Enter) return; if (u.StartsWith("http://") || u.StartsWith("https://")) { c.NoticiasUrl = u; c.Salvar(); barra.AjustarTopo(true); Montar(true); } }; if (!string.IsNullOrEmpty(c.NoticiasUrl)) Nota(s, "Usando " + c.NoticiasUrl); }

            s = Cartao("Bonequinho"); Nota(s, string.IsNullOrEmpty(c.Boneco) ? "A capivara dança quando a música toca." : "Usando " + System.IO.Path.GetFileName(c.Boneco));
            Acao(s, "img", "Usar um GIF ou imagem minha", delegate { OpenFileDialog d = new OpenFileDialog(); d.Filter = "GIF e imagens|*.gif;*.png;*.jpg;*.jpeg"; if (d.ShowDialog(this) == true) { c.Boneco = d.FileName; c.Salvar(); barra.AjustarTopo(true); Montar(true); } }); if (!string.IsNullOrEmpty(c.Boneco)) Acao(s, "redo", "Voltar à capivara", delegate { c.Boneco = null; c.Salvar(); barra.AjustarTopo(true); Montar(true); });
        }

        void Opaca(Panel s, string nome, string chave)
        {
            Medida(s, nome, 30, 100, 1, Opacidade.De(chave), "%", delegate(double v) { Opacidade.Mudar(chave, nome, (int)v); if (chave == Arquivos.APP && v >= 100) { List<Opaco> l = new List<Opaco>(Tema.C.Opacos); l.Add(new Opaco { Chave = chave, Nome = nome, Valor = 100 }); Tema.C.Opacos = l; } if (chave == Arquivos.APP || chave == Opacidade.EXPLORADOR) Arquivos.Opacar(); }, null);
        }

        void PaginaJanelas()
        {
            Config c = Tema.C; StackPanel s = Cartao("Prévias"); Chave(s, "Mostrar prévia ao passar o mouse no ícone", c.Previas, delegate(bool v) { c.Previas = v; c.Salvar(); barra.Fixados(); Montar(true); });
            if (c.Previas) { Titulo(s, "Contador de janelas (+1) na prévia"); Opcoes(s, new[] { "Em cima", "Embaixo" }, c.PreviaMais, delegate(int i) { c.PreviaMais = i; c.Salvar(); Montar(true); }); Nota(s, "Aparece quando o programa tem mais de uma janela aberta. Passe o mouse nele para ver todas."); }
            Trocas(); s = Cartao("Opacidade dos programas");
            Opaca(s, "Explorador de Arquivos", Opacidade.EXPLORADOR); Opaca(s, "Explorador novo", Arquivos.APP); Opaca(s, "Configurações do Windows", Opacidade.CONFIG);
            foreach (Opaco o in new List<Opaco>(c.Opacos)) if (o.Chave != Arquivos.APP && !string.Equals(o.Chave, Opacidade.EXPLORADOR, StringComparison.OrdinalIgnoreCase) && !string.Equals(o.Chave, Opacidade.CONFIG, StringComparison.OrdinalIgnoreCase)) Opaca(s, o.Nome, o.Chave);
            Nota(s, "Para outro programa, clique nele com o botão direito na barra e ajuste a opacidade.");
        }

        void Mosaico()
        {
            Config c = Tema.C; StackPanel s = Cartao("Mosaico");
            Chave(s, "Organizar janelas em mosaico", c.Mosaico, delegate(bool v) { c.Mosaico = v; barra.Bandeja(); });
            Nota(s, "Cada janela nova divide o espaço com as outras, no monitor principal. Arraste uma janela sobre outra para trocar as duas de lugar. Maximizar deixa a janela por cima.");
            Nota(s, "Ao desligar, as janelas voltam para onde estavam.");
            Medida(s, "Espaço entre as janelas", 0, 40, 1, c.MosaicoVao, " px", delegate(double v) { c.MosaicoVao = (int)v; }, Eventos.Acordar);
            Chave(s, "Animar as janelas", c.MosaicoAnimar, delegate(bool v) { c.MosaicoAnimar = v; c.Salvar(); });
            s = Cartao("Programas fora do mosaico"); if (c.MosaicoFora.Count == 0) Nota(s, "Nenhum. Para tirar um programa, clique nele com o botão direito na barra e desligue Participa do mosaico.");
            foreach (string z in c.MosaicoFora)
            {
                string k = z; DockPanel d = new DockPanel(); d.Height = 40; d.Margin = new Thickness(4, 0, 0, 0); Botao x = Ui.Mini("x", "Voltar ao mosaico", delegate { List<string> l = new List<string>(c.MosaicoFora); l.Remove(k); c.MosaicoFora = l; c.Salvar(); Montar(true); });
                DockPanel.SetDock(x, Dock.Right); d.Children.Add(x); TextBlock t = Ui.Rotulo(k, 15); t.Foreground = Tema.B(Tema.Tinta); d.Children.Add(t); s.Children.Add(d);
            }
        }

        void Animacoes()
        {
            Config c = Tema.C; StackPanel s = Cartao(null); Chave(s, "Animações ligadas", c.Animar, delegate(bool v) { c.Animar = v; c.Salvar(); });
            s = Cartao("Curva"); Opcoes(s, Tema.NomesCurva, c.Curva, delegate(int i) { c.Curva = i; c.Salvar(); Montar(true); Entrar(); });
            Medida(s, "Duração", .2, 1.4, .05, c.Duracao / 1000.0, " s", delegate(double v) { c.Duracao = (int)Math.Round(v * 1000); }, Entrar); if (c.Curva == 3) EditorCurva(s);
            s = Cartao("Como os painéis entram"); Opcoes(s, Voo.Entradas, c.AnimEntrada, delegate(int i) { c.AnimEntrada = i; c.Salvar(); Montar(true); }); Nota(s, new[] { "O painel desliza de dentro da borda.", "Surge aos poucos, com um deslize curto.", "Fica parado e é revelado a partir da borda.", "O meio chega primeiro e as pontas vêm atrás. Em cima e embaixo, vira cortina." }[Math.Max(0, Math.Min(3, c.AnimEntrada))]);
            Nota(s, "O deslize entre áreas de trabalho é do próprio Windows e não segue esta curva.");
            s = Cartao("Efeitos"); Chave(s, "Ícones reagem ao mouse", c.AnimLupa, delegate(bool v) { c.AnimLupa = v; c.Salvar(); Montar(true); }); if (c.AnimLupa) Opcoes(s, new[] { "Lupa", "Subir", "Lupa e subir" }, c.AnimIcone, delegate(int i) { c.AnimIcone = i; c.Salvar(); Montar(true); }); Chave(s, "Itens entram em cascata", c.AnimCascata, delegate(bool v) { c.AnimCascata = v; c.Salvar(); }); Chave(s, "Ícone se mexe ao abrir um programa", c.AnimPulo, delegate(bool v) { c.AnimPulo = v; c.Salvar(); Montar(true); }); if (c.AnimPulo) Opcoes(s, new[] { "Pular", "Balançar", "Pulsar" }, c.AnimAbrir, delegate(int i) { c.AnimAbrir = i; c.Salvar(); Montar(true); });
            Ajustes(s, "Movimento"); Padroes(s, "Movimento");
        }
    }
}
