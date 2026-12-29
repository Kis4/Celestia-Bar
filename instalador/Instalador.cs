// Instalador e desinstalador da Celestia Bar. Nao pede administrador: tudo fica na pasta da propria pessoa.
// Montado com o pacote dentro, instala. Montado com DESINSTALAR, so tira o que foi posto.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

#if DESINSTALAR
[assembly: AssemblyTitle("Desinstalar a Celestia Bar")]
#else
[assembly: AssemblyTitle("Instalador da Celestia Bar")]
#endif
[assembly: AssemblyProduct("Celestia Bar")]
[assembly: AssemblyCompany("Celestia Bar")]
[assembly: AssemblyDescription("Barra para o Windows 10 e 11, de codigo aberto. https://github.com/Kis4/Celestia-Bar")]
[assembly: AssemblyCopyright("Kis4 e colaboradores. Licenca GPL-3.0")]
[assembly: AssemblyVersion("11.7.0.0")]
[assembly: AssemblyFileVersion("11.7.0.0")]

namespace CelestiaInstalador
{
    static class Nomes
    {
        public const string UNICA = "BarraLateral_Unica", FECHAR = "BarraLateral_Fechar", RUN = @"Software\Microsoft\Windows\CurrentVersion\Run", VALOR = "BarraLateral";
        public const string LISTA = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\CelestiaBar", MENU = "Celestia Bar.lnk", FEITOS = "instalado.txt", TAREFA = "BarraLateral";
    }

    // Atalhos do menu Iniciar e da area de trabalho
    static class Atalho
    {
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class Elo { }
        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        interface IElo { void GetPath(IntPtr a, int b, IntPtr c, uint d); void GetIDList(out IntPtr a); void SetIDList(IntPtr a); void GetDescription(IntPtr a, int b); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string a); void GetWorkingDirectory(IntPtr a, int b); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string a); void GetArguments(IntPtr a, int b); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string a); void GetHotkey(out short a); void SetHotkey(short a); void GetShowCmd(out int a); void SetShowCmd(int a); void GetIconLocation(IntPtr a, int b, out int c); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string a, int b); void SetRelativePath(IntPtr a, uint b); void Resolve(IntPtr a, uint b); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string a); }
        public static string Menu { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Nomes.MENU); } }
        public static string Mesa { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Nomes.MENU); } }
        public static void Criar(string onde, string exe) { IElo e = (IElo)new Elo(); e.SetPath(exe); e.SetWorkingDirectory(Path.GetDirectoryName(exe)); e.SetDescription("Celestia Bar"); e.SetIconLocation(exe, 0); ((System.Runtime.InteropServices.ComTypes.IPersistFile)e).Save(onde, true); }
    }

    static class Obra
    {
        public static string Padrao { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Celestia-bar"); } }
        // Quem ja usa a barra atualiza no lugar onde ela esta
        public static string Atual()
        {
            foreach (string cru in new[] { Ler(Nomes.LISTA, "DisplayIcon"), Ler(Nomes.RUN, Nomes.VALOR) })
            {
                string p = (cru ?? "").Trim(); if (p.StartsWith("\"")) { int f = p.IndexOf('"', 1); p = f > 0 ? p.Substring(1, f - 1) : ""; }
                try { if (p != "" && File.Exists(p) && Directory.Exists(Path.Combine(Path.GetDirectoryName(p), "codigo"))) return p; } catch (ArgumentException) { }
            }
            return null;
        }
        static string Ler(string chave, string nome) { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(chave)) return k == null ? null : k.GetValue(nome) as string; }

        // Pede para a barra aberta sair e espera ela gravar tudo
        public static void Fechar(string exe)
        {
            EventWaitHandle e; if (EventWaitHandle.TryOpenExisting(Nomes.FECHAR, out e)) using (e) e.Set();
            using (Mutex m = new Mutex(false, Nomes.UNICA)) { bool meu; try { meu = m.WaitOne(15000); } catch (AbandonedMutexException) { meu = true; } if (!meu) throw new IOException("A Celestia Bar está aberta e não respondeu. Feche a barra e tente de novo."); m.ReleaseMutex(); }
            for (int i = 0; i < 60 && Preso(exe); i++) Thread.Sleep(150);
        }
        static bool Preso(string exe) { if (exe == null || !File.Exists(exe)) return false; try { using (new FileStream(exe, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) return false; } catch (IOException) { return true; } catch (UnauthorizedAccessException) { return true; } }
        public static void Rodar(string exe, string com, bool espera) { ProcessStartInfo p = new ProcessStartInfo(exe, com); p.WorkingDirectory = Path.GetDirectoryName(exe); p.UseShellExecute = false; using (Process x = Process.Start(p)) if (espera) x.WaitForExit(30000); }

#if !DESINSTALAR
        public static string Instalar(string pasta, string exeAntigo, bool esconder, bool iniciar, bool mesa, Action<double> passo)
        {
            string exe = exeAntigo != null && string.Equals(Path.GetDirectoryName(exeAntigo), pasta, StringComparison.OrdinalIgnoreCase) ? exeAntigo : Path.Combine(pasta, "CelestiaBar.exe"); Fechar(exeAntigo ?? exe);
            Directory.CreateDirectory(pasta); string raiz = Path.GetFullPath(pasta).TrimEnd('\\') + "\\"; List<string> postos = new List<string>(); bool meuCodigo = false, naMesma = Directory.Exists(Path.Combine(pasta, "codigo"));
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("pacote.zip")) using (ZipArchive z = new ZipArchive(s, ZipArchiveMode.Read))
            {
                int n = 0; foreach (ZipArchiveEntry a in z.Entries)
                {
                    passo(.9 * ++n / z.Entries.Count); string nome = a.FullName.Replace('/', '\\'); if (nome.EndsWith("\\")) continue; string para = Path.GetFullPath(Path.Combine(pasta, nome)); if (!para.StartsWith(raiz, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Pacote inválido.");
                    if (nome == "CelestiaBar.exe") para = exe; postos.Add(para.Substring(raiz.Length)); byte[] b; using (Stream e = a.Open()) using (MemoryStream m = new MemoryStream()) { e.CopyTo(m); b = m.ToArray(); }
                    // o que e da pessoa fica como esta
                    if (File.Exists(para) && nome.Equals("codigo\\Personalizado.cs", StringComparison.OrdinalIgnoreCase)) { meuCodigo = !Iguais(File.ReadAllBytes(para), b); continue; } if (File.Exists(para) && naMesma && nome.StartsWith("recursos\\paisagem", StringComparison.OrdinalIgnoreCase)) continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(para)); Gravar(para, b);
                }
            }
            // um arquivo de codigo que saiu do programa atrapalharia a proxima atualizacao
            foreach (string f in Directory.GetFiles(Path.Combine(pasta, "codigo"), "*.cs")) if (!postos.Exists(delegate(string p) { return string.Equals(p, "codigo\\" + Path.GetFileName(f), StringComparison.OrdinalIgnoreCase); })) File.Delete(f);
            File.WriteAllLines(Path.Combine(pasta, Nomes.FEITOS), postos.ToArray(), Encoding.UTF8); Rodar(exe, "/assinar", true);
            if (meuCodigo) { string v = Path.Combine(pasta, "versao.txt"); if (File.Exists(v)) { string[] l = File.ReadAllLines(v); if (l.Length > 0) { l[0] = "0"; File.WriteAllLines(v, l); } } } // a barra oferece montar de novo com o codigo da pessoa
            passo(.95); Registrar(pasta, exe); Atalho.Criar(Atalho.Menu, exe); if (mesa && exeAntigo == null) Atalho.Criar(Atalho.Mesa, exe);
            Rodar(exe, exeAntigo != null ? "" : "/instalado " + (esconder ? "esconder" : "mostrar") + " " + (iniciar ? "iniciar" : "naoiniciar"), false); // quem ja usa a barra continua com as proprias escolhas
             passo(1); return exe;
        }
        static bool Iguais(byte[] a, byte[] b) { if (a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false; return true; }
        static void Gravar(string f, byte[] b) { for (int i = 0; ; i++) try { if (File.Exists(f)) File.SetAttributes(f, FileAttributes.Normal); File.WriteAllBytes(f, b); return; } catch (IOException) { if (i > 12) throw; Thread.Sleep(250); } }
        static void Registrar(string pasta, string exe)
        {
            long t = 0; foreach (string f in Directory.GetFiles(pasta, "*", SearchOption.AllDirectories)) t += new FileInfo(f).Length;
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Nomes.LISTA)) { k.SetValue("DisplayName", "Celestia Bar"); k.SetValue("DisplayVersion", Assembly.GetExecutingAssembly().GetName().Version.ToString(2)); k.SetValue("Publisher", "Kis4"); k.SetValue("DisplayIcon", exe); k.SetValue("InstallLocation", pasta); k.SetValue("UninstallString", "\"" + Path.Combine(pasta, "Desinstalar.exe") + "\""); k.SetValue("URLInfoAbout", "https://github.com/Kis4/Celestia-Bar"); k.SetValue("EstimatedSize", (int)(t / 1024), RegistryValueKind.DWord); k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord); }
        }
#else
        // As ferramentas de administrador guardam em copia.json como o Windows estava. Sem desfazer isso, nada e apagado
        static void Desfazer(string pasta, string nome, string arq, string com, string oque)
        {
            string d = Path.Combine(pasta, "ferramentas", nome), copia = Path.Combine(d, "copia.json"), b = Path.Combine(d, arq); if (!File.Exists(copia)) return; if (!File.Exists(b)) throw new IOException("Falta o arquivo " + b + ", que devolve " + oque + ".");
            ProcessStartInfo p = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"), "-NoProfile -ExecutionPolicy Bypass -File \"" + b + "\" " + com); p.WorkingDirectory = Environment.SystemDirectory; p.UseShellExecute = true; p.Verb = "runas"; try { using (Process x = Process.Start(p)) if (x != null) x.WaitForExit(); } catch (System.ComponentModel.Win32Exception) { } for (int i = 0; i < 20 && File.Exists(copia); i++) Thread.Sleep(500); if (File.Exists(copia)) throw new IOException("Nada foi removido, porque ainda falta devolver " + oque + ". Tente de novo e aceite o pedido de permissão do Windows.");
        }
        static int Tarefa(string com, bool admin) { ProcessStartInfo p = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), com + " /tn " + Nomes.TAREFA); p.UseShellExecute = admin; if (admin) p.Verb = "runas"; else p.CreateNoWindow = true; using (Process x = Process.Start(p)) { x.WaitForExit(); return x.ExitCode; } }
        static void Preparar(string pasta)
        {
            Desfazer(pasta, "Tela de login", "login.ps1", "-Tirar -Usuario \"" + Environment.UserDomainName + "\\" + Environment.UserName + "\"", "a tela de login do Windows"); Desfazer(pasta, "Otimizacao do PC", "otimizar.ps1", "-Desfazer", "os ajustes de desempenho do Windows"); if (Tarefa("/query", false) != 0) return;
            try { Tarefa("/delete /f", true); } catch (System.ComponentModel.Win32Exception) { } if (Tarefa("/query", false) == 0) throw new IOException("Nada foi removido, porque a barra ainda está marcada para abrir com o Windows. Tente de novo e aceite o pedido de permissão.");
        }
        // So sai o que o instalador pos ou o que a propria barra criou. Qualquer outro arquivo da pasta fica
        public static void Tirar(string pasta, bool guardar, Action<double> passo)
        {
            string exe = Atual(); if (exe == null || !string.Equals(Path.GetDirectoryName(exe), pasta, StringComparison.OrdinalIgnoreCase)) exe = Path.Combine(pasta, "CelestiaBar.exe"); passo(.1); Preparar(pasta); Fechar(exe); passo(.3); if (File.Exists(exe)) { string config = Path.Combine(pasta, "config.json"); byte[] c = guardar && File.Exists(config) ? File.ReadAllBytes(config) : null; Rodar(exe, "/devolver", true); if (c != null) { string r = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BarraLateral"); Directory.CreateDirectory(r); File.WriteAllBytes(Path.Combine(r, "config.json"), c); } } passo(.6);
            foreach (string a in new[] { Atalho.Menu, Atalho.Mesa }) if (File.Exists(a)) File.Delete(a); using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Nomes.RUN)) k.DeleteValue(Nomes.VALOR, false);
            string lista = Path.Combine(pasta, Nomes.FEITOS), raiz = Path.GetFullPath(pasta).TrimEnd('\\') + "\\"; if (!File.Exists(lista)) throw new IOException("Não encontrei a lista do que foi instalado em " + pasta + "."); List<string> l = new List<string>(File.ReadAllLines(lista, Encoding.UTF8)); l.AddRange(new[] { Nomes.FEITOS, "versao.txt", "nova.exe", "config.json", "config.json.copia", "config.json.novo", "config.json.antigo", "config.json.ruim" }); string nome = Path.GetFileNameWithoutExtension(exe); l.Add(nome + ".anterior.exe");
            string ot = Path.Combine(pasta, "ferramentas", "Otimizacao do PC"); if (Directory.Exists(ot)) foreach (string f in Directory.GetFiles(ot, "copia-desfeita-*.json")) l.Add(f.Substring(raiz.Length)); foreach (string sub in new[] { "codigo", "registros" }) if (Directory.Exists(Path.Combine(pasta, sub))) foreach (string f in Directory.GetFiles(Path.Combine(pasta, sub), "*", SearchOption.AllDirectories)) if (sub == "registros" || f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)) l.Add(f.Substring(raiz.Length));
            HashSet<string> pastas = new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach (string x in l) { string f; try { f = Path.GetFullPath(Path.Combine(pasta, x)); } catch (ArgumentException) { continue; } if (!f.StartsWith(raiz, StringComparison.OrdinalIgnoreCase)) continue; for (int i = 0; i < 12 && File.Exists(f); i++) try { File.SetAttributes(f, FileAttributes.Normal); File.Delete(f); } catch (IOException) { Thread.Sleep(250); } catch (UnauthorizedAccessException) { Thread.Sleep(250); } for (string d = Path.GetDirectoryName(f); d != null && d.Length >= raiz.Length - 1; d = Path.GetDirectoryName(d)) pastas.Add(d); }
            List<string> o = new List<string>(pastas); o.Sort(delegate(string a, string b) { return b.Length.CompareTo(a.Length); }); foreach (string d in o) try { if (Directory.Exists(d) && Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d); } catch (IOException) { }
            if (!guardar) { string g = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BarraLateral"); if (Directory.Exists(g)) { foreach (string x in new[] { "config.json", "pin.dat", "papel-animado-a.jpg", "papel-animado-b.jpg" }) try { File.Delete(Path.Combine(g, x)); } catch (IOException) { } if (Directory.GetFileSystemEntries(g).Length == 0) Directory.Delete(g); } }
            Registry.CurrentUser.DeleteSubKeyTree(Nomes.LISTA, false); passo(1);
        }
#endif
    }

    class Janela : Window
    {
        static readonly Color FUNDO = Cor("#0d1220"), CARTAO = Cor("#182034"), TINTA = Cor("#eef2ff"), FRACA = Cor("#9aa6c4"), AC = Cor("#9fc0ff");
        static Color Cor(string s) { return (Color)ColorConverter.ConvertFromString(s); } static Brush B(Color c) { SolidColorBrush b = new SolidColorBrush(c); b.Freeze(); return b; }
        readonly StackPanel corpo = new StackPanel(); Border barra; readonly string alvo; string pasta, antigo; CheckBox esconder, iniciar, mesa, guardar; bool ocupado;
        static TextBlock T(string s, double t, Color c, bool f) { TextBlock x = new TextBlock(); x.Text = s; x.FontSize = t; x.Foreground = B(c); x.TextWrapping = TextWrapping.Wrap; if (f) x.FontWeight = FontWeights.SemiBold; return x; }

        public Janela(string onde)
        {
            alvo = onde; Title = "Celestia Bar"; Width = 520; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.NoResize; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; WindowStartupLocation = WindowStartupLocation.CenterScreen; FontFamily = new FontFamily("Segoe UI"); UseLayoutRounding = true;
            Border fora = new Border(); fora.CornerRadius = new CornerRadius(20); fora.Background = B(FUNDO); fora.BorderBrush = B(Cor("#2a3552")); fora.BorderThickness = new Thickness(1); StackPanel t = new StackPanel(); fora.Child = t; Content = fora;
            Grid topo = new Grid(); topo.Height = 168; Border foto = new Border(); foto.CornerRadius = new CornerRadius(19, 19, 0, 0); ImageBrush ib = new ImageBrush(Imagem("capa.jpg")); ib.Stretch = Stretch.UniformToFill; foto.Background = ib; topo.Children.Add(foto); Image logo = new Image(); logo.Source = Imagem("logo.png"); logo.Width = logo.Height = 76; RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality); topo.Children.Add(logo);
            Border x = Bt("✕", false, delegate { if (!ocupado) Close(); }); x.Width = x.Height = 32; x.CornerRadius = new CornerRadius(16); x.HorizontalAlignment = HorizontalAlignment.Right; x.VerticalAlignment = VerticalAlignment.Top; x.Margin = new Thickness(0, 12, 12, 0); x.Padding = new Thickness(0); topo.Children.Add(x); t.Children.Add(topo); corpo.Margin = new Thickness(32, 22, 32, 28); t.Children.Add(corpo);
            topo.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); }; PreviewKeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape && !ocupado) Close(); }; Closing += delegate(object s, System.ComponentModel.CancelEventArgs e) { e.Cancel = ocupado; }; Inicio();
        }
        static BitmapImage Imagem(string n) { BitmapImage i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.StreamSource = Assembly.GetExecutingAssembly().GetManifestResourceStream(n); i.EndInit(); i.Freeze(); return i; }
        Border Bt(string s, bool forte, Action a)
        {
            Border b = new Border(); b.CornerRadius = new CornerRadius(12); b.Padding = new Thickness(24, 11, 24, 12); b.Cursor = Cursors.Hand; b.Focusable = true; Color c = forte ? AC : CARTAO; b.Background = B(c); TextBlock t = T(s, 15, forte ? FUNDO : TINTA, true); t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; b.Child = t; System.Windows.Automation.AutomationProperties.SetName(b, s);
            b.MouseEnter += delegate { b.Opacity = .86; }; b.MouseLeave += delegate { b.Opacity = 1; }; b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; }; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; a(); }; b.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Enter || e.Key == Key.Space) { e.Handled = true; a(); } }; return b;
        }
        CheckBox Marca(string s, bool v)
        {
            CheckBox c = new CheckBox(); c.IsChecked = v; c.Margin = new Thickness(0, 0, 0, 12); c.Cursor = Cursors.Hand; c.Foreground = B(TINTA); c.FontSize = 15; c.Content = s; FrameworkElementFactory d = new FrameworkElementFactory(typeof(DockPanel)); d.SetValue(Panel.BackgroundProperty, Brushes.Transparent); FrameworkElementFactory q = new FrameworkElementFactory(typeof(Border), "q"); q.SetValue(WidthProperty, 22.0); q.SetValue(HeightProperty, 22.0); q.SetValue(Border.CornerRadiusProperty, new CornerRadius(7)); q.SetValue(Border.BackgroundProperty, B(CARTAO)); q.SetValue(Border.BorderBrushProperty, B(Cor("#46557c"))); q.SetValue(Border.BorderThicknessProperty, new Thickness(1.5));
            FrameworkElementFactory v1 = new FrameworkElementFactory(typeof(System.Windows.Shapes.Path), "v"); v1.SetValue(System.Windows.Shapes.Path.DataProperty, Geometry.Parse("M4,9.5 L8,13.5 L15,5.5")); v1.SetValue(System.Windows.Shapes.Shape.StrokeProperty, B(FUNDO)); v1.SetValue(System.Windows.Shapes.Shape.StrokeThicknessProperty, 2.4); v1.SetValue(VisibilityProperty, Visibility.Collapsed); q.AppendChild(v1); d.AppendChild(q); FrameworkElementFactory p = new FrameworkElementFactory(typeof(ContentPresenter)); p.SetValue(MarginProperty, new Thickness(12, 0, 0, 0)); p.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center); d.AppendChild(p);
            ControlTemplate m = new ControlTemplate(typeof(CheckBox)); m.VisualTree = d; Trigger g = new Trigger(); g.Property = ToggleButton.IsCheckedProperty; g.Value = true; g.Setters.Add(new Setter(Border.BackgroundProperty, B(AC), "q")); g.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(0), "q")); g.Setters.Add(new Setter(VisibilityProperty, Visibility.Visible, "v")); m.Triggers.Add(g); c.Template = m; return c;
        }
        void Fim(string cab, string linha, string botao, Action a) { ocupado = false; corpo.Children.Clear(); corpo.Children.Add(T(cab, 24, TINTA, true)); TextBlock l = T(linha, 14.5, FRACA, false); l.Margin = new Thickness(0, 6, 0, 22); corpo.Children.Add(l); corpo.Children.Add(Bt(botao, true, a)); }
        void Andando(string cab)
        {
            ocupado = true; corpo.Children.Clear(); corpo.Children.Add(T(cab, 24, TINTA, true)); TextBlock l = T("Leva só alguns segundos.", 14.5, FRACA, false); l.Margin = new Thickness(0, 6, 0, 24); corpo.Children.Add(l); Border f = new Border(); f.Height = 10; f.CornerRadius = new CornerRadius(5); f.Background = B(CARTAO); barra = new Border(); barra.CornerRadius = new CornerRadius(5); barra.Background = B(AC); barra.HorizontalAlignment = HorizontalAlignment.Left; barra.Width = 10; f.Child = barra; f.Margin = new Thickness(0, 0, 0, 18); corpo.Children.Add(f);
        }
        void Passo(double k) { Dispatcher.BeginInvoke(new Action(delegate { barra.BeginAnimation(WidthProperty, new DoubleAnimation(Math.Max(10, 454 * k), TimeSpan.FromMilliseconds(200))); })); }
        void Fazer(string cab, Action obra, Action pronto)
        {
            Andando(cab); Thread t = new Thread(delegate() { Exception erro = null; try { obra(); } catch (Exception e) { erro = e; } Thread.Sleep(350); Dispatcher.BeginInvoke(new Action(delegate { if (erro == null) pronto(); else Fim("Não deu certo", erro.Message, "Tentar de novo", Inicio); })); }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
        }
#if !DESINSTALAR
        void Inicio()
        {
            antigo = alvo == null ? Obra.Atual() : null; if (pasta == null) pasta = alvo ?? (antigo != null ? Path.GetDirectoryName(antigo) : Obra.Padrao); corpo.Children.Clear(); corpo.Children.Add(T("Celestia Bar", 26, TINTA, true)); TextBlock l = T(antigo != null ? "Você já usa a barra. Suas configurações continuam como estão." : "Uma barra nova para o seu Windows. Não precisa de administrador.", 14.5, FRACA, false); l.Margin = new Thickness(0, 4, 0, 22); corpo.Children.Add(l);
            esconder = Marca("Remover a barra antiga do Windows", true); iniciar = Marca("Abrir junto com o Windows", true); mesa = Marca("Criar atalho na área de trabalho", false); if (antigo == null) foreach (CheckBox c in new[] { esconder, iniciar, mesa }) corpo.Children.Add(c); TextBlock n = T("A barra antiga só fica escondida. Ela volta nas configurações ou ao desinstalar.", 13, FRACA, false); n.Margin = new Thickness(0, 2, 0, 16); if (antigo == null) corpo.Children.Add(n);
            DockPanel d = new DockPanel(); d.Margin = new Thickness(0, 0, 0, 20); TextBlock onde = T(pasta, 13, FRACA, false); onde.TextWrapping = TextWrapping.NoWrap; onde.TextTrimming = TextTrimming.CharacterEllipsis; onde.VerticalAlignment = VerticalAlignment.Center; TextBlock muda = T("Mudar pasta", 13, AC, true); muda.Cursor = Cursors.Hand; muda.Margin = new Thickness(14, 0, 0, 0); DockPanel.SetDock(muda, Dock.Right); if (antigo == null) d.Children.Add(muda); d.Children.Add(onde); corpo.Children.Add(d);
            muda.MouseLeftButtonUp += delegate { SaveFileDialog f = new SaveFileDialog(); f.Title = "Escolha onde instalar"; f.FileName = "Celestia-bar"; f.Filter = "Pasta|*."; f.CheckPathExists = true; f.OverwritePrompt = false; f.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); if (f.ShowDialog(this) == true) { pasta = f.FileName; onde.Text = pasta; } };
            corpo.Children.Add(Bt(antigo != null ? "Atualizar" : "Instalar", true, delegate
            {
                bool e = esconder.IsChecked == true, i = iniciar.IsChecked == true, m = mesa.IsChecked == true; string p = pasta, a = antigo; Fazer(a != null ? "Atualizando..." : "Instalando...", delegate { Obra.Instalar(p, a, e, i, m, Passo); }, delegate { Fim("Pronto!", a != null ? "A barra foi atualizada e já está abrindo." : "A Celestia Bar já está abrindo. Ela vai mostrar uma volta rápida pelos recursos.", "Concluir", Close); });
            }));
        }
#else
        void Inicio()
        {
            corpo.Children.Clear(); corpo.Children.Add(T("Desinstalar a Celestia Bar?", 24, TINTA, true)); TextBlock l = T("A barra do Windows volta para o lugar dela, e o que foi mudado no Windows é desfeito.", 14.5, FRACA, false); l.Margin = new Thickness(0, 4, 0, 22); corpo.Children.Add(l); guardar = Marca("Guardar minhas configurações para depois", true); corpo.Children.Add(guardar);
            Border b = Bt("Desinstalar", true, delegate { bool g = guardar.IsChecked == true; Fazer("Desinstalando...", delegate { Obra.Tirar(alvo, g, Passo); }, delegate { Fim("Até mais!", "A Celestia Bar foi removida.", "Fechar", Close); }); }); b.Margin = new Thickness(0, 10, 0, 0); corpo.Children.Add(b);
        }
#endif
    }

    static class Programa
    {
        [STAThread]
        static void Main(string[] args)
        {
#if DESINSTALAR
            // Para poder apagar a propria pasta, o desinstalador trabalha de uma copia na pasta temporaria
            string eu = Assembly.GetExecutingAssembly().Location; if (args.Length < 2 || args[0] != "/de") { string t = Path.Combine(Path.GetTempPath(), "Desinstalar Celestia Bar.exe"); File.Copy(eu, t, true); ProcessStartInfo p = new ProcessStartInfo(t, "/de \"" + Path.GetDirectoryName(eu) + "\""); p.WorkingDirectory = Path.GetTempPath(); p.UseShellExecute = false; Process.Start(p); return; }
            string alvo = args[1];
#else
            string alvo = args.Length > 1 && args[0] == "/pasta" ? Path.GetFullPath(args[1]) : null;
#endif
            Application a = new Application(); a.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e) { e.Handled = true; MessageBox.Show(e.Exception.Message, "Celestia Bar"); }; a.Run(new Janela(alvo));
        }
    }
}
