// Ctrl+Espaco: uma busca no meio da tela para aplicativos, janelas, arquivos, configuracoes, contas e a web.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BarraLateral
{
    public class Achado { public string Id, Nome, Detalhe, Icone, AppId, Caminho; public int Tipo; public double Nota; public IntPtr H; public Action Fazer; } // tipo: 1 aplicativo, 2 janela, 3 arquivo, 4 configuracao, 5 conta, 6 web

    // Nomes dos arquivos das suas pastas. So existe enquanto a busca esta em uso.
    public static class Indice
    {
        public class Arq { public string Nome, Caminho; public bool Pasta; public long Data; }
        static volatile List<Arq> lista; static int indo; static readonly HashSet<string> PULA = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "node_modules", "intermediate", "deriveddatacache", "saved", "binaries", "__pycache__", "appdata", "$recycle.bin", "obj", "venv" }; static DateTime uso, feito;
        public static bool Pronto { get { return lista != null; } }
        public static void Preparar(Action pronto)
        {
            uso = DateTime.Now; if (lista != null && (DateTime.Now - feito).TotalMinutes < 4 || Interlocked.Exchange(ref indo, 1) == 1) return;
            Thread t = new Thread(delegate()
            {
                Medidor.Fio("indice da busca"); Fluidez.SegundoPlano(); List<Arq> l = new List<Arq>(); Queue<KeyValuePair<string, int>> f = new Queue<KeyValuePair<string, int>>(); HashSet<string> ja = new HashSet<string>(StringComparer.OrdinalIgnoreCase); string u = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); List<string> ini = new List<string> { Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Path.Combine(u, "Downloads"), Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), Environment.GetFolderPath(Environment.SpecialFolder.MyVideos) }; ini.AddRange(Tema.C.ArqFavoritos);
                foreach (string p in ini) if (!string.IsNullOrEmpty(p) && Directory.Exists(p)) f.Enqueue(new KeyValuePair<string, int>(p, 0));
                while (f.Count > 0 && l.Count < 50000) { KeyValuePair<string, int> d = f.Dequeue(); if (!ja.Add(d.Key)) continue; try { foreach (FileSystemInfo x in new DirectoryInfo(d.Key).EnumerateFileSystemInfos()) { if ((x.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0 || x.Name.Length > 0 && x.Name[0] == '.') continue; Arq a = new Arq(); a.Nome = x.Name; a.Caminho = x.FullName; a.Pasta = (x.Attributes & FileAttributes.Directory) != 0; a.Data = x.LastWriteTimeUtc.Ticks; l.Add(a); if (a.Pasta && d.Value < 7 && (x.Attributes & FileAttributes.ReparsePoint) == 0 && !PULA.Contains(x.Name)) f.Enqueue(new KeyValuePair<string, int>(x.FullName, d.Value + 1)); } } catch (Exception) { } }
                lista = l; feito = DateTime.Now; indo = 0; pronto(); Thread.Sleep(1000); while ((DateTime.Now - uso).TotalMinutes < 5) Thread.Sleep(30000); lista = null; Medidor.Aliviar(); // devolve a memoria
            }); t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.Start();
        }
        public static List<Arq> Lista { get { uso = DateTime.Now; return lista; } }
    }

    public static class Conta
    {
        // Calculadora simples: + - * / ^ % ( ) e virgula ou ponto. Devolve false se o texto nao for uma conta.
        public static bool Fazer(string s, out double r)
        {
            r = 0; if (string.IsNullOrEmpty(s)) return false; string t = s.Trim().TrimEnd('=').Replace("×", "*").Replace("÷", "/").Replace("x", "*").Replace("X", "*").Replace(" ", ""); if (t.Length > 200) return false; if (t.IndexOf(',') >= 0) t = t.Replace(".", "").Replace(',', '.'); bool op = false, num = false;
            for (int k = 0; k < t.Length; k++) { char c = t[k]; if (char.IsDigit(c)) num = true; else if ("+-*/^%".IndexOf(c) >= 0) { if (k > 0) op = true; } else if (c != '.' && c != '(' && c != ')') return false; } if (!op || !num) return false;
            try { int i = 0; r = Soma(t, ref i); return i == t.Length && !double.IsNaN(r) && !double.IsInfinity(r); } catch (FormatException) { return false; }
        }
        static double Soma(string t, ref int i) { double a = Vezes(t, ref i); while (i < t.Length && (t[i] == '+' || t[i] == '-')) { char o = t[i++]; int ini = i; double b = Vezes(t, ref i); if (i > ini && t[i - 1] == '%' ) b = a * b; a = o == '+' ? a + b : a - b; } return a; }
        static double Vezes(string t, ref int i) { double a = Pot(t, ref i); while (i < t.Length && (t[i] == '*' || t[i] == '/')) { char o = t[i++]; double b = Pot(t, ref i); a = o == '*' ? a * b : a / b; } return a; }
        static double Pot(string t, ref int i) { double a = Item(t, ref i); if (i < t.Length && t[i] == '^') { i++; return Math.Pow(a, Pot(t, ref i)); } return a; }
        static double Item(string t, ref int i)
        {
            if (i >= t.Length) throw new FormatException(); if (t[i] == '-') { i++; return -Pot(t, ref i); } if (t[i] == '+') { i++; return Item(t, ref i); } double v; if (t[i] == '(') { i++; v = Soma(t, ref i); if (i >= t.Length || t[i] != ')') throw new FormatException(); i++; } else { int a = i; while (i < t.Length && (char.IsDigit(t[i]) || t[i] == '.')) i++; if (a == i) throw new FormatException(); v = double.Parse(t.Substring(a, i - a), CultureInfo.InvariantCulture); }
            while (i < t.Length && t[i] == '%') { i++; v /= 100; } return v;
        }
    }

    public class Busca : Window
    {
        const double W = 720, PILULA = 64, VAO = 10, CARTA = 432, SOBRA = 24; const int COLUNAS = 6; static readonly string[] FILTROS = { "Tudo", "Aplicativos", "Janelas", "Arquivos", "Configurações" }; static readonly int[] TIPOS = { 0, 1, 2, 3, 4 }; static readonly string[] SINAIS = { "dash", "mos", "quadro", "folder", "engrenagem" };
        readonly Barra barra; readonly IntPtr hwnd; readonly double dpi; readonly Border casca = new Border(); readonly Cortina cortina; bool aberta, acima; int quadros; Grid carta; ColumnDefinition colDetalhe; ScrollViewer rolo; FrameworkElement pilula, cartao; TextBox q; StackPanel lista; Border detalhe; readonly List<Botao> fichas = new List<Botao>(); readonly List<Achado> achados = new List<Achado>(); readonly List<Botao> linhas = new List<Botao>(); int sel, filtro; IntPtr antes; readonly DispatcherTimer digitou = new DispatcherTimer(); bool saindo; POINT rato; // so conta quando o mouse anda de verdade
        public bool Aberta { get { return aberta; } }

        // Paginas do Windows, com as palavras que as pessoas costumam digitar
        static readonly string[][] AJUSTES = {
            new[] { "Tela, brilho e resolução", "ms-settings:display", "monitor escala brilho resolucao hdr", "desk" }, new[] { "Som", "ms-settings:sound", "volume audio saida microfone fone alto falante", "vol" }, new[] { "Bluetooth e dispositivos", "ms-settings:bluetooth", "fone controle parear", "bt" }, new[] { "Rede e internet", "ms-settings:network", "wifi cabo ethernet conexao ip", "wifi" }, new[] { "Wi-Fi", "ms-settings:network-wifi", "rede sem fio internet", "wifi" }, new[] { "Personalização", "ms-settings:personalization", "tema fundo aparencia", "pincel" }, new[] { "Plano de fundo", "ms-settings:personalization-background", "papel de parede imagem", "img" }, new[] { "Cores do Windows", "ms-settings:personalization-colors", "escuro claro destaque", "pincel" }, new[] { "Tela de bloqueio", "ms-settings:lockscreen", "bloquear", "lock" }, new[] { "Aplicativos instalados", "ms-settings:appsfeatures", "desinstalar programas remover", "mos" }, new[] { "Aplicativos padrão", "ms-settings:defaultapps", "navegador padrao abrir com", "mos" }, new[] { "Aplicativos que abrem com o PC", "ms-settings:startupapps", "inicializar iniciar inicio", "power" }, new[] { "Windows Update", "ms-settings:windowsupdate", "atualizar atualizacao", "redo" }, new[] { "Armazenamento", "ms-settings:storagesense", "disco espaco limpar", "disco" }, new[] { "Energia e suspensão", "ms-settings:powersleep", "suspender bateria dormir", "power" }, new[] { "Notificações", "ms-settings:notifications", "avisos nao perturbe", "sino" }, new[] { "Luz noturna", "ms-settings:nightlight", "azul olhos noite", "moon" }, new[] { "Mouse", "ms-settings:mousetouchpad", "ponteiro cursor sensibilidade", "ponto" }, new[] { "Teclado e digitação", "ms-settings:typing", "idioma corretor", "term" }, new[] { "Data e hora", "ms-settings:dateandtime", "relogio fuso", "cal" }, new[] { "Idioma e região", "ms-settings:regionlanguage", "lingua portugues", "globe" }, new[] { "Contas", "ms-settings:yourinfo", "usuario senha perfil", "engrenagem" }, new[] { "Privacidade", "ms-settings:privacy", "permissoes camera microfone", "lock" }, new[] { "Impressoras", "ms-settings:printers", "imprimir scanner", "jornal" }, new[] { "Sobre o PC", "ms-settings:about", "versao memoria processador nome", "cpu" }, new[] { "Modo de jogo", "ms-settings:gaming-gamemode", "jogos game", "tocar" }, new[] { "Área de transferência", "ms-settings:clipboard", "copiar colar historico", "colar" }, new[] { "Acessibilidade", "ms-settings:easeofaccess-display", "texto maior lupa contraste", "olho" },
            new[] { "Gerenciador de Tarefas", "taskmgr", "processos matar travou cpu", "pulso" }, new[] { "Painel de Controle", "control", "classico antigo", "engrenagem" }, new[] { "Gerenciador de Dispositivos", "devmgmt.msc", "driver placa", "cpu" }, new[] { "Lixeira", "shell:RecycleBinFolder", "apagados excluidos", "lixo" }, new[] { "Todas as configurações do Windows", "ms-settings:", "ajustes", "engrenagem" } };

        public Busca(Barra b, double d)
        {
            barra = b; dpi = d; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; Topmost = true; WindowStartupLocation = WindowStartupLocation.Manual; UseLayoutRounding = true; Title = "Busca"; Width = W + SOBRA * 2; Height = PILULA + VAO + CARTA + SOBRA * 2;
            Grid m = new Grid(); casca.Margin = new Thickness(SOBRA); m.Children.Add(casca); Content = m; cortina = new Cortina(casca); cortina.Passo = delegate(double k) { casca.Opacity = Math.Max(0, Math.Min(1, k * 1.5)); };
            hwnd = new WindowInteropHelper(this).EnsureHandle(); Fluidez.Janela(hwnd); Nat.Estilo(hwnd, Nat.TOOLWINDOW); cortina.Ligar("busca", this, hwnd, true, delegate { return lista; }); Deactivated += delegate { if (!saindo) Fechar(false); }; PreviewKeyDown += Teclas; casca.MouseMove += delegate { Andar(); }; casca.MouseLeftButtonUp += delegate { Largar(); }; casca.LostMouseCapture += delegate { Largar(); }; digitou.Interval = TimeSpan.FromMilliseconds(35); digitou.Tick += delegate { digitou.Stop(); Procurar(); };
        }
        // Fica onde foi solta da ultima vez. Perto do pe da tela, os resultados sobem em vez de descer
        void Lugar(IntPtr janela)
        {
            MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); Nat.GetMonitorInfo(Nat.MonitorFromWindow(janela, 1), ref mi); RECT t = mi.rcWork; double tx = t.Left / dpi, ty = t.Top / dpi, tw = (t.Right - t.Left) / dpi, th = (t.Bottom - t.Top) / dpi; bool livre = Tema.C.BuscaX >= 0 && Tema.C.BuscaY >= 0;
            double x = tx + tw * (livre ? Tema.C.BuscaX : .5) - W / 2, y = ty + th * (livre ? Tema.C.BuscaY : .2); x = Math.Max(tx + 8, Math.Min(tx + tw - W - 8, x)); y = Math.Max(ty + 8, Math.Min(ty + th - PILULA - 8, y)); acima = y + PILULA + VAO + CARTA > ty + th && y - ty > ty + th - y - PILULA; Left = x - SOBRA; Top = acima ? y + PILULA + SOBRA - Height : y - SOBRA; cortina.Dy = acima ? -12 : 12;
            if (pilula != null) Empilhar();
        }
        void Empilhar() { pilula.VerticalAlignment = acima ? VerticalAlignment.Bottom : VerticalAlignment.Top; cartao.VerticalAlignment = pilula.VerticalAlignment; cartao.Margin = acima ? new Thickness(0, 0, 0, PILULA + VAO) : new Thickness(0, PILULA + VAO, 0, 0); }
        void Arrastar(MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2) { Tema.C.BuscaX = Tema.C.BuscaY = -1; Tema.C.Salvar(); Lugar(hwnd); Focar(); return; }
            RECT w; NatJ.GetWindowRect(hwnd, out w); NatJ.GetCursorPos(out pego); pegoX = w.Left; pegoY = w.Top; arrastando = true; Mouse.Capture(casca); cortina.Parar();
        }
        bool arrastando; POINT pego; int pegoX, pegoY;
        void Andar() { if (!arrastando) return; POINT p; NatJ.GetCursorPos(out p); Nat.SetWindowPos(hwnd, IntPtr.Zero, pegoX + p.X - pego.X, pegoY + p.Y - pego.Y, 0, 0, 0x15); }
        void Largar()
        {
            if (!arrastando) return; arrastando = false; Mouse.Capture(null); POINT p; NatJ.GetCursorPos(out p); RECT w; NatJ.GetWindowRect(hwnd, out w); if (Math.Abs(p.X - pego.X) + Math.Abs(p.Y - pego.Y) > 3)
            {
                MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); Nat.GetMonitorInfo(Nat.MonitorFromWindow(hwnd, 2), ref mi); RECT a = mi.rcWork; double y = acima ? w.Bottom - (SOBRA + PILULA) * dpi : w.Top + SOBRA * dpi; Func<double, double> um = delegate(double v) { return Math.Round(Math.Max(0, Math.Min(1, v)), 4); };
                Tema.C.BuscaX = um(((w.Left + w.Right) / 2.0 - a.Left) / (a.Right - a.Left)); Tema.C.BuscaY = um((y - a.Top) / (a.Bottom - a.Top)); Tema.C.Salvar(); Lugar(hwnd);
            }
            Focar();
        }
        public void Trocar() { bool caida = NatJ.IsIconic(hwnd); Fluidez.Erguer(hwnd); if (aberta && !caida) Fechar(true); else if (!TelaLogin.Fechada) Abrir(); }
        void Abrir()
        {
            Medidor.Pediu("busca"); aberta = true; saindo = false; NatJ.GetCursorPos(out rato); antes = Nat.GetForegroundWindow(); Medidor.Paineis++; filtro = 0; Medidor.Obra("montar busca", Montar); Lugar(antes);
            cortina.Parar(); cortina.Por(0); if (!IsVisible) Show(); Activate(); Frente.Trazer(hwnd); Nat.SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x13); Focar(); Dispatcher.BeginInvoke(new Action(Focar), DispatcherPriority.Input); cortina.Ir(1, Tema.Ms * .26, Tema.Suave, delegate { if (aberta && Nat.GetForegroundWindow() != hwnd) { Activate(); Frente.Trazer(hwnd); } Focar(); });
            Indice.Preparar(delegate { Dispatcher.BeginInvoke(new Action(delegate { if (aberta && q.Text.Trim().Length > 1) Procurar(); })); }); if (Apps.Lista.Count == 0) Apps.Carregar(delegate { Dispatcher.BeginInvoke(new Action(delegate { if (aberta) Procurar(); })); });
        }
        // Monta e mostra uma vez sem nada visivel, logo depois que a barra abre
        public void Aquecer() { if (aberta || IsVisible) return; saindo = true; cortina.Por(0); Montar(); Left = -4000; ShowActivated = false; Show(); Hide(); ShowActivated = true; casca.Child = null; }
        void Focar() { if (aberta && q != null) { q.Focus(); Keyboard.Focus(q); } }
        public void Fechar(bool voltar) { if (!aberta) return; aberta = false; saindo = true; digitou.Stop(); cortina.Ir(0, Tema.Ms * .13, Tema.Suave, delegate { if (!aberta) { Hide(); casca.Child = null; achados.Clear(); linhas.Clear(); } }); if (voltar && antes != IntPtr.Zero && NatJ.IsWindow(antes)) Frente.Trazer(antes); }

        // ---------- Tela ----------
        // Sombra feita de camadas: bem mais barata que o desfoque de verdade
        static Grid Flutuar(FrameworkElement c, double raio) { Grid g = new Grid(); for (int i = 7; i > 0; i--) { Border b = new Border(); b.Margin = new Thickness(-i * 2.4, -i * 1.6, -i * 2.4, -i * 3); b.CornerRadius = new CornerRadius(raio + i * 2.4); b.Background = Tema.B(Color.FromArgb(9, 0, 0, 0)); b.IsHitTestVisible = false; g.Children.Add(b); } g.Children.Add(c); return g; }
        void Montar()
        {
            FontFamily = Tema.Fonte; Brush vidro = Tema.B(Tema.Vidrar(Tema.Fundo, Math.Max(82, Tema.C.OpacPaineis))); Grid tudo = new Grid();
            // a pilula: arrastar por ela muda a busca de lugar
            Border pi = new Border(); pi.Height = PILULA; pi.CornerRadius = new CornerRadius(PILULA / 2); pi.Background = vidro; pi.BorderBrush = Tema.B(Tema.Alto); pi.BorderThickness = new Thickness(1); pi.Cursor = Cursors.SizeAll; DockPanel cx = new DockPanel(); pi.Child = cx;
            Border bola = new Border(); bola.Width = bola.Height = 44; bola.CornerRadius = new CornerRadius(22); bola.Margin = new Thickness(9, 0, 4, 0); bola.Background = Tema.B(Tema.Ac); System.Windows.Documents.TextElement.SetForeground(bola, Tema.B(Tema.On)); FrameworkElement lupa = Icones.Traco("lupa", 21); lupa.HorizontalAlignment = HorizontalAlignment.Center; lupa.VerticalAlignment = VerticalAlignment.Center; bola.Child = lupa; bola.ToolTip = "Arraste para mudar de lugar. Dois cliques voltam ao meio"; DockPanel.SetDock(bola, Dock.Left); cx.Children.Add(bola);
            StackPanel fs = new StackPanel(); fs.Orientation = Orientation.Horizontal; fs.Margin = new Thickness(6, 0, 11, 0); fs.VerticalAlignment = VerticalAlignment.Center; fs.Cursor = Cursors.Arrow; fichas.Clear(); for (int i = 0; i < FILTROS.Length; i++) { int k = i; Botao b = new Botao(Icones.Traco(SINAIS[i], 18), FILTROS[i], delegate { filtro = k; for (int j = 0; j < fichas.Count; j++) fichas[j].Ativo = j == k; Procurar(); Focar(); }); b.Width = b.Height = 40; b.CornerRadius = new CornerRadius(20); b.Margin = new Thickness(2, 0, 0, 0); b.Tom(Tema.Fraca); b.Ativo = i == filtro; fichas.Add(b); fs.Children.Add(b); } DockPanel.SetDock(fs, Dock.Right); cx.Children.Add(fs);
            Grid tx = new Grid(); TextBlock dica = Ui.Texto("Buscar ou calcular", 20, Tema.Apagada, false); dica.VerticalAlignment = VerticalAlignment.Center; dica.Margin = new Thickness(12, 0, 0, 0); dica.IsHitTestVisible = false; dica.TextWrapping = TextWrapping.NoWrap; tx.Children.Add(dica);
            q = new TextBox(); q.Background = Brushes.Transparent; q.BorderThickness = new Thickness(0); q.Foreground = Tema.B(Tema.Tinta); q.CaretBrush = Tema.B(Tema.Ac); q.SelectionBrush = Tema.B(Tema.Ac); q.FontSize = 20; q.VerticalContentAlignment = VerticalAlignment.Center; q.Margin = new Thickness(9, 0, 6, 0); q.FocusVisualStyle = null; q.TextChanged += delegate { dica.Visibility = q.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden; digitou.Stop(); digitou.Start(); }; tx.Children.Add(q); cx.Children.Add(tx);
            pi.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Arrastar(e); }; q.PreviewMouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { if (q.Text.Length == 0) { e.Handled = true; Arrastar(e); } }; pilula = Flutuar(pi, PILULA / 2); tudo.Children.Add(pilula);
            // a carta de resultados
            Border ca = new Border(); ca.CornerRadius = new CornerRadius(28); ca.Background = vidro; ca.BorderBrush = Tema.B(Tema.Alto); ca.BorderThickness = new Thickness(1); ca.MaxHeight = CARTA; carta = new Grid(); carta.RowDefinitions.Add(new RowDefinition()); carta.RowDefinitions.Add(new RowDefinition { Height = new GridLength(34) }); carta.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.35, GridUnitType.Star) }); colDetalhe = new ColumnDefinition(); carta.ColumnDefinitions.Add(colDetalhe); ca.Child = carta;
            lista = new StackPanel(); rolo = new ScrollViewer(); rolo.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden; rolo.Focusable = false; rolo.Content = lista; rolo.Margin = new Thickness(12, 10, 12, 0); carta.Children.Add(rolo); detalhe = new Border(); detalhe.CornerRadius = new CornerRadius(20); detalhe.Background = Tema.B(Tema.Pilula); detalhe.Margin = new Thickness(0, 14, 14, 0); Grid.SetColumn(detalhe, 1); carta.Children.Add(detalhe);
            TextBlock pe = Ui.Texto("Enter abre   ·   Tab muda o filtro   ·   Esc fecha   ·   Arraste a barra para mudar de lugar", 12, Tema.Apagada, false); pe.HorizontalAlignment = HorizontalAlignment.Center; pe.VerticalAlignment = VerticalAlignment.Center; Grid.SetRow(pe, 1); Grid.SetColumnSpan(pe, 2); carta.Children.Add(pe); cartao = Flutuar(ca, 28); tudo.Children.Add(cartao); Empilhar(); casca.Child = tudo; Procurar();
        }
        void Teclas(object s, KeyEventArgs e)
        {
            Key k = e.Key == Key.System ? e.SystemKey : e.Key; bool c = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
            if (k == Key.Escape) { e.Handled = true; Fechar(true); } else if (k == Key.Down || k == Key.Up) { e.Handled = true; if (achados.Count > 0) Marcar(Vizinho(k == Key.Down), true); } else if ((k == Key.Left || k == Key.Right) && quadros > 0 && q.Text.Length == 0) { e.Handled = true; if (achados.Count > 0) Marcar((sel + (k == Key.Right ? 1 : -1) + achados.Count) % achados.Count, true); } else if (k == Key.Tab) { e.Handled = true; int n = (filtro + ((Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? FILTROS.Length - 1 : 1)) % FILTROS.Length; fichas[n].Clique(); }
            else if (k == Key.Enter) { e.Handled = true; if (digitou.IsEnabled) { digitou.Stop(); Procurar(); } if (sel >= 0 && sel < achados.Count) { if (c && achados[sel].Caminho != null) Local(achados[sel]); else Usar(achados[sel]); } }
        }

        // Nos quadrados de aplicativos, as setas andam de linha em linha
        int Vizinho(bool desce)
        {
            int n = achados.Count; if (sel < 0) return 0; if (desce) { if (sel >= quadros) return (sel + 1) % n; if (sel + COLUNAS < quadros) return sel + COLUNAS; return sel / COLUNAS < (quadros - 1) / COLUNAS ? quadros - 1 : quadros < n ? quadros : sel % COLUNAS; }
            if (sel > quadros) return sel - 1; if (sel == quadros && quadros > 0) return (quadros - 1) / COLUNAS * COLUNAS; return sel >= COLUNAS ? sel - COLUNAS : n - 1;
        }

        // ---------- Procura ----------
        static string Limpo(string s) { StringBuilder b = new StringBuilder(s.Length); foreach (char c in s.Normalize(NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(char.ToLowerInvariant(c)); return b.ToString(); }
        // Quanto "nome" combina com o que foi digitado; aceita comeco de palavra, iniciais e letras puladas
        public static double Combina(string nome, string t)
        {
            string n = Limpo(nome); if (n == t) return 120; if (n.StartsWith(t)) return 100 - Math.Min(20, (n.Length - t.Length) * .5); int i = n.IndexOf(t, StringComparison.Ordinal); if (i > 0) return (char.IsLetterOrDigit(n[i - 1]) ? 48 : 80) - Math.Min(20, i * .4); string[] ps = t.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); if (ps.Length > 1) { foreach (string p in ps) if (n.IndexOf(p, StringComparison.Ordinal) < 0) return 0; return 62; }
            if (t.Length < 2) return 0; StringBuilder ini = new StringBuilder(); for (int k = 0; k < n.Length; k++) if (char.IsLetterOrDigit(n[k]) && (k == 0 || !char.IsLetterOrDigit(n[k - 1]))) ini.Append(n[k]); if (ini.ToString().StartsWith(t)) return 58; if (t.Length < 3 || nome.Length > 40) return 0; int a = 0, buraco = 0, ult = -1; for (int k = 0; k < n.Length && a < t.Length; k++) if (n[k] == t[a]) { if (ult >= 0) buraco += k - ult - 1; ult = k; a++; } return a == t.Length && n[0] == t[0] && buraco < 6 ? 34 - buraco * 2 : 0;
        }
        double Uso(string id) { foreach (Num n in Tema.C.Usos) if (n.K == id) return Math.Min(22, 5 * Math.Log(1 + n.V)); return 0; }
        void Procurar()
        {
            string cru = q.Text.Trim(), t = Limpo(cru); int so = TIPOS[filtro]; List<Achado> r = new List<Achado>(); List<Janela> js = new List<Janela>(Midia.Abertas);
            if (so == 0 || so == 1) foreach (AppInfo z in Apps.Lista) { AppInfo a = z; double n = t == "" ? (Uso(a.Id) > 0 ? 10 : 0) : Combina(a.Nome, t); if (n <= 0 && !(so == 1 && t == "")) continue; Achado o = new Achado(); o.Tipo = 1; o.Id = a.Id; o.Nome = a.Nome; o.Detalhe = "Aplicativo"; o.AppId = a.Id; o.Nota = n + 8 + Uso(a.Id); o.Fazer = delegate { Apps.Abrir(a.Id, a.Arquivo); }; r.Add(o); }
            if (so == 0 && t == "") foreach (Fixado z in Tema.C.Fixados) { Fixado f = z; if (f.Separador) continue; if (r.Count >= COLUNAS * 2 || r.Exists(delegate(Achado y) { return y.Id == f.Id; })) continue; Achado o = new Achado(); o.Tipo = 1; o.Id = f.Id; o.Nome = f.Nome; o.Detalhe = "Fixado na barra"; o.AppId = f.Arquivo ? null : f.Id; o.Caminho = f.Arquivo ? f.Id : null; o.Nota = 12 - r.Count * .1; o.Fazer = delegate { if (Tema.C.ArqPadrao && Janelas.Explorador(f)) Arquivos.Abrir(null); else Apps.Abrir(f.Id, f.Arquivo); }; r.Add(o); }
            if (so == 0 || so == 2) foreach (Janela z in js) { Janela j = z; string exe = j.Exe == null ? "" : Path.GetFileNameWithoutExtension(j.Exe); double n = t == "" ? 6 - r.Count * .001 : Math.Max(Combina(j.Titulo, t), Combina(exe, t) * .9); if (n <= 0) continue; Achado o = new Achado(); o.Tipo = 2; o.Id = "j" + j.H; o.Nome = j.Titulo; o.Detalhe = "Janela aberta  ·  " + exe; o.AppId = j.AppId; o.Caminho = null; o.H = j.H; o.Icone = j.Exe; o.Nota = n + 4; o.Fazer = delegate { Janelas.Forcar(j.H); }; r.Add(o); }
            if ((so == 0 || so == 4) && (t != "" || so == 4))
            {
                foreach (string[] z in AJUSTES) { string[] a = z; double n = t == "" ? 5 : Combina(a[0], t); if (n <= 0 && t.Length > 2 && a[2].Contains(t)) n = 52; if (n <= 0) continue; Achado o = new Achado(); o.Tipo = 4; o.Id = a[1]; o.Nome = a[0]; o.Detalhe = "Configuração do Windows"; o.Icone = a[3]; o.Nota = n + Uso(a[1]); o.Fazer = delegate { Bandeja.Rodar(a[1]); }; r.Add(o); }
                for (int i = 0; i < Central.Paginas.Length; i++) { int k = i; double n = t == "" ? 4 : Combina(Central.Paginas[i], t); if (n <= 0) continue; Achado o = new Achado(); o.Tipo = 4; o.Id = "p" + i; o.Nome = Central.Paginas[i]; o.Detalhe = "Configuração da barra"; o.Icone = "gear"; o.Nota = n - 6; o.Fazer = delegate { Central.AbrirEm(barra, k); }; r.Add(o); }
                foreach (string[] z in new[] { new[] { "Bloquear o PC", "bloquear", "lock" }, new[] { "Manter o PC acordado", "acordado", "caneca" }, new[] { "Capturar a tela", "captura", "recorte" }, new[] { "Emojis", "emoji", "rosto" }, new[] { "Painel rápido", "rapido", "dash" }, new[] { "Terminal", "terminal", "term" } }) { string[] a = z; double n = t == "" ? 3 : Combina(a[0], t); if (n <= 0) continue; Achado o = new Achado(); o.Tipo = 4; o.Id = a[1]; o.Nome = a[0]; o.Detalhe = "Ação"; o.Icone = a[2]; o.Nota = n + Uso(a[1]); o.Fazer = delegate { Bandeja.Fazer(a[1], barra); }; r.Add(o); }
            }
            if ((so == 0 || so == 3) && (t.Length > 1 || so == 3)) { List<Indice.Arq> l = Indice.Lista; if (l != null) { List<Achado> fs = new List<Achado>(); double agora = DateTime.UtcNow.Ticks; foreach (Indice.Arq z in l) { double n = t == "" ? 1 : Rapido(z.Nome, t); if (n <= 0) continue; Achado o = new Achado(); o.Tipo = 3; o.Id = o.Caminho = z.Caminho; o.Nome = z.Nome; o.Detalhe = Path.GetDirectoryName(z.Caminho); double dias = (agora - z.Data) / TimeSpan.TicksPerDay; o.Nota = n - 14 + Math.Max(0, 16 - dias * .5) + (z.Pasta ? 3 : 0); fs.Add(o); } fs.Sort(Ordem); for (int i = 0; i < Math.Min(so == 3 ? 40 : 12, fs.Count); i++) { Achado o = fs[i]; string p = o.Caminho; o.Fazer = delegate { if (Directory.Exists(p)) Arquivos.Abrir(p); else Disco.Abrir(p); }; r.Add(o); } } }
            double conta; if (so == 0 && Conta.Fazer(cru, out conta)) { string v = conta.ToString("#,0.##########", CultureInfo.GetCultureInfo("pt-BR")); Achado o = new Achado(); o.Tipo = 5; o.Id = "conta"; o.Nome = v; o.Detalhe = cru.TrimEnd('=') + " =   Enter copia"; o.Icone = "calc"; o.Nota = 500; o.Fazer = delegate { try { Clipboard.SetText(v); } catch (COMException) { } }; r.Add(o); }
            r.Sort(Ordem); if (so == 0 && t == "") { int na = 0, nj = 0; r.RemoveAll(delegate(Achado o) { return o.Tipo == 1 ? ++na > COLUNAS * 2 : o.Tipo == 2 ? ++nj > 4 : true; }); r.Sort(delegate(Achado x, Achado y) { return x.Tipo != y.Tipo ? x.Tipo.CompareTo(y.Tipo) : Ordem(x, y); }); } int max = so == 0 ? (t == "" ? 16 : 9) : 40; if (r.Count > max) r.RemoveRange(max, r.Count - max);
            if (so == 0 && cru != "") { bool site = cru.IndexOf(' ') < 0 && (cru.StartsWith("http://") || cru.StartsWith("https://") || System.Text.RegularExpressions.Regex.IsMatch(cru, @"^[\w-]+(\.[\w-]+)*\.(com|net|org|br|io|gg|tv|dev|app|me|ai|co)(/\S*)?$")); string u = site ? (cru.Contains("://") ? cru : "https://" + cru) : "https://www.google.com/search?q=" + Uri.EscapeDataString(cru); Achado o = new Achado(); o.Tipo = 6; o.Id = "web"; o.Nome = site ? "Abrir " + cru : "Pesquisar “" + cru + "” na web"; o.Detalhe = site ? "Site" : "Google"; o.Icone = "globe"; o.Nota = site ? 200 : 0; o.Fazer = delegate { Apps.Uri(u); }; if (site) r.Insert(0, o); else r.Add(o); }
            achados.Clear(); achados.AddRange(r); Mostrar(t == "" && so == 0);
        }
        static int Ordem(Achado a, Achado b) { int r = b.Nota.CompareTo(a.Nota); return r != 0 ? r : string.Compare(a.Nome, b.Nome, StringComparison.CurrentCultureIgnoreCase); }
        // Versao rapida para muitos arquivos: sem acentos so quando precisa
        static double Rapido(string nome, string t) { int i = CultureInfo.InvariantCulture.CompareInfo.IndexOf(nome, t.IndexOf(' ') > 0 ? t.Substring(0, t.IndexOf(' ')) : t, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace); return i < 0 ? 0 : Combina(nome, t); }

        FrameworkElement Icone(Achado a, double t)
        {
            if (a.Tipo == 1) return a.AppId == null ? Icones.App(a.Nome, a.Caminho, true, null, t) : Icones.App(a.Nome, a.AppId, false, null, t); if (a.Tipo == 2) return Icones.App(a.Nome, a.AppId, false, a.Icone, null, t); if (a.Tipo != 3) { Border b = new Border(); b.Width = b.Height = t; b.CornerRadius = new CornerRadius(t * .32); b.Background = Tema.B(Tema.Mix(Tema.Ac, 22, Tema.Pilula)); System.Windows.Documents.TextElement.SetForeground(b, Tema.B(Tema.Ac)); FrameworkElement i = Icones.Traco(a.Icone, t * .58); i.HorizontalAlignment = HorizontalAlignment.Center; i.VerticalAlignment = VerticalAlignment.Center; b.Child = i; return b; }
            if (Tema.C.ArqPastaTema && Directory.Exists(a.Caminho)) return Vitrine.Pastinha(t); Image im = new Image(); im.Width = im.Height = t; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.LowQuality); ItemArq x = new ItemArq(); x.Caminho = a.Caminho; x.Ext = Path.GetExtension(a.Caminho).ToLowerInvariant(); x.Nome = a.Nome; Miniaturas.Pedir(x, (int)(t * dpi), delegate { Dispatcher.BeginInvoke(new Action(delegate { im.Source = x.Img; }), DispatcherPriority.Background); }); return im;
        }
        void Mostrar(bool inicio)
        {
            lista.Children.Clear(); linhas.Clear(); quadros = 0; rolo.ScrollToTop(); colDetalhe.Width = inicio ? new GridLength(0) : new GridLength(1, GridUnitType.Star); detalhe.Visibility = inicio ? Visibility.Collapsed : Visibility.Visible; carta.Height = inicio ? double.NaN : CARTA - 2; rolo.Margin = new Thickness(12, 10, inicio ? 12 : 8, 0); WrapPanel mosaico = null; int grupo = -1; string[] nomes = { "", "Aplicativos", "Janelas abertas", "Arquivos e pastas", "Configurações e ações", "Conta", "Na web" };
            for (int i = 0; i < achados.Count; i++)
            {
                int k = i; Achado a = achados[i]; if (i == 0 && !inicio || i == 1 && !inicio && filtro == 0 || inicio && a.Tipo != grupo) { TextBlock t = Ui.Texto(i == 0 && !inicio ? "Melhor resultado" : inicio ? (a.Tipo == 1 ? "Aplicativos" : nomes[a.Tipo]) : "Outros resultados", 12.5, Tema.Apagada, true); t.Margin = new Thickness(10, i == 0 ? 6 : 10, 0, 4); if (!(filtro != 0 && i == 0)) lista.Children.Add(t); grupo = a.Tipo; }
                if (inicio && a.Tipo == 1)
                {
                    if (mosaico == null) { mosaico = new WrapPanel(); lista.Children.Add(mosaico); } quadros++; StackPanel z = new StackPanel(); z.VerticalAlignment = VerticalAlignment.Center; FrameworkElement ig = Icone(a, 38); ig.HorizontalAlignment = HorizontalAlignment.Center; z.Children.Add(ig); TextBlock nz = Ui.Rotulo(a.Nome, 12.5); nz.TextTrimming = TextTrimming.None; nz.TextAlignment = TextAlignment.Center; nz.TextWrapping = TextWrapping.Wrap; nz.LineHeight = 15; nz.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; nz.MaxHeight = 30; nz.HorizontalAlignment = HorizontalAlignment.Center; nz.MaxWidth = 102; nz.Margin = new Thickness(0, 7, 0, 0); z.Children.Add(nz);
                    Botao bz = new Botao(z, null, delegate { Usar(a); }); bz.Width = Math.Floor((W - 28) / COLUNAS) - 4; bz.Height = 96; bz.CornerRadius = new CornerRadius(20); bz.Margin = new Thickness(2); bz.MouseMove += delegate { POINT p; NatJ.GetCursorPos(out p); if (p.X == rato.X && p.Y == rato.Y) return; rato = p; if (sel != k) Marcar(k, false); }; linhas.Add(bz); mosaico.Children.Add(bz); continue;
                }
                DockPanel d = new DockPanel(); d.Margin = new Thickness(10, 0, 10, 0); bool grande = i == 0 && !inicio && filtro == 0; FrameworkElement ic = Icone(a, grande ? 36 : 26); ic.Margin = new Thickness(0, 0, 12, 0); ic.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(ic, Dock.Left); d.Children.Add(ic); StackPanel s = new StackPanel(); s.VerticalAlignment = VerticalAlignment.Center; TextBlock n = Ui.Rotulo(a.Nome, grande ? 16 : 14.5); if (grande) n.FontWeight = FontWeights.SemiBold; s.Children.Add(n); TextBlock dt = Ui.Texto(a.Detalhe, 12, Tema.Fraca, false); dt.TextWrapping = TextWrapping.NoWrap; dt.TextTrimming = TextTrimming.CharacterEllipsis; s.Children.Add(dt); d.Children.Add(s);
                Botao b = new Botao(d, null, delegate { Usar(a); }); b.Height = grande ? 60 : 46; b.CornerRadius = new CornerRadius(14); b.Margin = new Thickness(0, 0, 0, 2); b.MouseMove += delegate { POINT p; NatJ.GetCursorPos(out p); if (p.X == rato.X && p.Y == rato.Y) return; rato = p; if (sel != k) Marcar(k, false); }; linhas.Add(b); lista.Children.Add(b);
            }
            if (achados.Count == 0) { TextBlock t = Ui.Nota(filtro == 3 && !Indice.Pronto ? "Lendo suas pastas..." : inicio ? "Digite para começar." : "Nada encontrado."); t.Margin = new Thickness(12, 14, 0, 0); lista.Children.Add(t); } sel = -1; Marcar(achados.Count > 0 ? 0 : -1, false);
        }
        void Marcar(int i, bool rolar)
        {
            if (sel >= 0 && sel < linhas.Count) linhas[sel].Fundo(Colors.Transparent); sel = i; if (i < 0 || i >= linhas.Count) { detalhe.Child = null; return; } linhas[i].Fundo(Tema.Alto); if (rolar) linhas[i].BringIntoView(); if (detalhe.Visibility != Visibility.Visible) { detalhe.Child = null; return; } Achado a = achados[i]; StackPanel s = new StackPanel(); s.Margin = new Thickness(16, 24, 16, 12);
            FrameworkElement ic = Icone(a, 72); ic.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(ic); TextBlock n = Ui.Texto(a.Nome, a.Tipo == 5 ? 26 : 17, Tema.Tinta, true); n.HorizontalAlignment = HorizontalAlignment.Center; n.TextAlignment = TextAlignment.Center; n.MaxHeight = 70; n.TextTrimming = TextTrimming.CharacterEllipsis; n.Margin = new Thickness(0, 14, 0, 2); s.Children.Add(n); TextBlock dt = Ui.Texto(a.Detalhe, 12.5, Tema.Fraca, false); dt.HorizontalAlignment = HorizontalAlignment.Center; dt.TextAlignment = TextAlignment.Center; dt.MaxHeight = 50; dt.TextTrimming = TextTrimming.CharacterEllipsis; dt.Margin = new Thickness(0, 0, 0, 14); s.Children.Add(dt);
            Action<string, string, Action> ac = delegate(string icone, string nome, Action f) { Botao b = Ui.Linha(Icones.Traco(icone, 17), nome, f); b.Height = 38; s.Children.Add(b); }; ac(a.Tipo == 5 ? "copiar" : a.Tipo == 6 ? "globe" : "tocar", a.Tipo == 5 ? "Copiar o resultado" : a.Tipo == 2 ? "Ir para a janela" : a.Tipo == 6 ? "Abrir no navegador" : "Abrir", delegate { Usar(a); });
            if (a.Tipo == 1 && a.AppId != null) { ac("lock", "Abrir como administrador", delegate { Fechar(false); try { ProcessStartInfo p = new ProcessStartInfo(Sistema.Do("explorer.exe"), "\"shell:AppsFolder\\" + a.AppId + "\""); string exe = CaminhoDo(a.AppId); if (exe != null) p = new ProcessStartInfo(exe); p.Verb = "runas"; p.UseShellExecute = true; using (Process.Start(p)) { } } catch (System.ComponentModel.Win32Exception) { } }); bool tem = Tema.C.Fixados.Exists(delegate(Fixado f) { return f.Id == a.AppId; }); if (!tem) ac("plus", "Fixar na barra", delegate { barra.Fixar(a.Nome, a.AppId, false); Marcar(sel, false); Focar(); }); }
            if (a.Tipo == 2) ac("x", "Fechar a janela", delegate { Janelas.Fechar(a.H); achados.Remove(a); Mostrar(false); Focar(); }); if (a.Tipo == 3) { ac("folder", "Abrir a pasta onde está", delegate { Local(a); }); ac("copiar", "Copiar o caminho", delegate { try { Clipboard.SetText(a.Caminho); } catch (COMException) { } Fechar(true); }); } detalhe.Child = s;
        }
        // Alguns aplicativos tem o caminho do programa no proprio identificador
        static string CaminhoDo(string id) { if (id == null) return null; if (File.Exists(id)) return id; if (id.StartsWith("{") && id.IndexOf('}') > 0) { Guid g; if (Guid.TryParse(id.Substring(0, id.IndexOf('}') + 1), out g)) { string b = g == new Guid("6D809377-6AF0-444B-8957-A3773F02200E") ? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) : g == new Guid("7C5A40EF-A0FB-4BFC-874A-C0F2E0B9FA8E") ? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) : g == new Guid("1AC14E77-02E7-4E5D-B744-2EB1AE5198B7") ? Environment.SystemDirectory : g == new Guid("F38BF404-1D43-42F2-9305-67DE0B28FC23") ? Environment.GetFolderPath(Environment.SpecialFolder.Windows) : null; if (b != null) { string p = b + id.Substring(id.IndexOf('}') + 1); if (File.Exists(p)) return p; } } } return null; }
        void Local(Achado a) { Fechar(false); Arquivos.Abrir(Path.GetDirectoryName(a.Caminho)); }
        void Usar(Achado a) { Fechar(false); if (a.Tipo == 1 || a.Tipo == 4) { Num n = Tema.C.Usos.Find(delegate(Num z) { return z.K == a.Id; }); if (n == null) Tema.C.Usos.Add(n = new Num { K = a.Id }); n.V++; if (Tema.C.Usos.Count > 60) { Tema.C.Usos.Sort(delegate(Num x, Num y) { return y.V.CompareTo(x.V); }); Tema.C.Usos.RemoveRange(50, Tema.C.Usos.Count - 50); } Tema.C.Salvar(); } if (a.Fazer != null) Dispatcher.BeginInvoke(a.Fazer, DispatcherPriority.Background); }
    }
}
