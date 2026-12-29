// Explorador de arquivos novo: abas, miniaturas, busca, favoritos e as cores da barra.
// Copiar, mover e excluir usam o proprio Windows (com desfazer, Lixeira e os avisos de sempre).
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;

namespace BarraLateral
{
    // Operacoes em arquivos
    public static class Disco
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct SHOP { public IntPtr h; public uint func; [MarshalAs(UnmanagedType.LPWStr)] public string de; [MarshalAs(UnmanagedType.LPWStr)] public string para; public ushort flags; [MarshalAs(UnmanagedType.Bool)] public bool abortou; public IntPtr mapa; [MarshalAs(UnmanagedType.LPWStr)] public string titulo; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref SHOP o);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern bool SHObjectProperties(IntPtr h, uint tipo, string obj, string pag);
        [DllImport("shell32.dll")] static extern void SHChangeNotify(int ev, uint f, IntPtr a, IntPtr b);

        // func: 1 mover, 2 copiar, 3 excluir, 4 renomear. Roda fora da janela para nao travar.
        static int operando; public static bool Operando { get { return Thread.VolatileRead(ref operando) > 0; } }
        static void Operar(IntPtr h, uint func, IList<string> de, string para, ushort flags, Action fim)
        {
            Thread t = new Thread(delegate() { try { SHOP o = new SHOP(); o.h = h; o.func = func; o.de = string.Join("\0", de) + "\0\0"; o.para = para == null ? null : para + "\0\0"; o.flags = flags; int r = SHFileOperation(ref o); if (r != 0 && !o.abortou && r != 1223) Registro.Erro("arquivos", new IOException("operacao " + func + " codigo " + r)); } catch (Exception e) { Registro.Erro("arquivos", e); } finally { Interlocked.Decrement(ref operando); } if (fim != null) fim(); });
            Interlocked.Increment(ref operando); t.SetApartmentState(ApartmentState.STA); t.IsBackground = false; t.Start();
        }
        public static void Colar(IntPtr h, IList<string> l, string pasta, bool mover, Action fim) { bool mesma = !mover && l.Count > 0 && string.Equals(Path.GetDirectoryName(l[0]), pasta, StringComparison.OrdinalIgnoreCase); Operar(h, mover ? 1u : 2u, l, pasta, (ushort)(0x40 | 0x200 | (mesma ? 8 : 0)), fim); }
        // Vai para a Lixeira; "deVez" exclui de verdade e o Windows sempre pergunta antes
        public static void Excluir(IntPtr h, IList<string> l, bool deVez, Action fim) { Operar(h, 3, l, null, (ushort)(deVez ? 0 : 0x40), fim); }
        // Para a Lixeira sem perguntar; se nao couber nela, o Windows avisa antes de apagar
        public static void Guardar(IntPtr h, IList<string> l, Action fim) { List<string> q = new List<string>(); foreach (string p in l) if (File.Exists(p) || Directory.Exists(p)) q.Add(p); if (q.Count == 0) { fim(); return; } Operar(h, 3, q, null, 0x40 | 0x10 | 0x4000, fim); }
        public static void Renomear(IntPtr h, string de, string novo, Action fim) { Operar(h, 4, new[] { de }, Path.Combine(Path.GetDirectoryName(de), novo), 0x40, fim); }
        public static bool NomeValido(string n) { return !string.IsNullOrWhiteSpace(n) && n.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && n.Trim('.', ' ') != ""; }
        static string Livre(string pasta, string nome, string ext) { string p = Path.Combine(pasta, nome + ext); for (int i = 2; File.Exists(p) || Directory.Exists(p); i++) p = Path.Combine(pasta, nome + " (" + i + ")" + ext); return p; }
        public static string NovaPasta(string pasta) { try { string p = Livre(pasta, "Nova pasta", ""); Directory.CreateDirectory(p); return p; } catch (Exception e) { Registro.Erro("nova pasta", e); MessageBox.Show("Não consegui criar a pasta aqui.\n" + e.Message, "Nova pasta"); return null; } }
        public static string NovoTexto(string pasta) { try { string p = Livre(pasta, "Novo documento de texto", ".txt"); using (File.Create(p)) { } return p; } catch (Exception e) { Registro.Erro("novo texto", e); MessageBox.Show("Não consegui criar o arquivo aqui.\n" + e.Message, "Novo documento"); return null; } }
        public static void Terminal(string pasta)
        {
            foreach (string t in new[] { "wt.exe", "powershell.exe" }) try { string onde = t == "wt.exe" ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft\\WindowsApps\\wt.exe") : Sistema.Do(t); ProcessStartInfo i = new ProcessStartInfo(onde); i.WorkingDirectory = pasta; if (t == "wt.exe") i.Arguments = "-d \"" + pasta.TrimEnd('\\') + "\""; i.UseShellExecute = true; using (Process.Start(i)) { } return; } catch (Exception) { }
        }
        public static void Abrir(string p) { Apps.Fora(delegate { AbrirJa(p); }); }
        static void AbrirJa(string p) { try { ProcessStartInfo i = new ProcessStartInfo(p); i.UseShellExecute = true; i.WorkingDirectory = Path.GetDirectoryName(p); using (Process.Start(i)) { } } catch (System.ComponentModel.Win32Exception e) { if (e.NativeErrorCode == 1155) AbrirCom(p); else if (e.NativeErrorCode != 1223) MessageBox.Show(e.Message, Path.GetFileName(p)); } catch (Exception e) { Registro.Erro("abrir", e); } }
        public static void AbrirCom(string p) { try { using (Process.Start(new ProcessStartInfo(Sistema.Do("rundll32.exe"), "shell32.dll,OpenAs_RunDLL " + p) { UseShellExecute = false })) { } } catch (Exception e) { Registro.Erro("abrir com", e); } }
        public static void Propriedades(IntPtr h, string p) { SHObjectProperties(h, 2, p, null); }
        public static void NoOriginal(string p) { try { using (Process.Start(new ProcessStartInfo(Sistema.Do("explorer.exe"), "\"" + p + "\"") { UseShellExecute = false })) { } } catch (Exception e) { Registro.Erro("explorer", e); } }
        public static string Tamanho(long b) { string[] u = { "bytes", "KB", "MB", "GB", "TB" }; double v = b; int i = 0; while (v >= 1024 && i < 4) { v /= 1024; i++; } return v.ToString(i == 0 ? "0" : "0.#", CultureInfo.GetCultureInfo("pt-BR")) + " " + u[i]; }
        public static void Avisar() { SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); }
    }

    public class ItemArq { public string Nome, Caminho, Ext; public bool Pasta, Oculto, Sel; public long Tam; public DateTime Data; public BitmapSource Img; public bool Pediu; public string Origem, Grupo; public bool Fora; public int Ordem; } // Origem: a pasta de onde veio (busca, Lixeira). Fora: so o Windows sabe abrir

    // Miniaturas em segundo plano; o que esta visivel agora vem primeiro.
    public static class Miniaturas
    {
        static readonly LinkedList<Action> pilha = new LinkedList<Action>(); static readonly Dictionary<string, BitmapSource> porExt = new Dictionary<string, BitmapSource>(); static bool ligada;
        static readonly HashSet<string> proprias = new HashSet<string> { ".exe", ".lnk", ".ico", ".url", ".msi", ".cur", ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".tif", ".tiff", ".mp4", ".mkv", ".avi", ".mov", ".webm", ".wmv", ".pdf", ".psd", ".svg", ".heic", ".mp3", ".flac", ".uasset", ".blend" };
        public static void Pedir(ItemArq i, int t, Action pronto)
        {
            bool unica = i.Pasta || proprias.Contains(i.Ext); string k = i.Ext + t; if (!unica) lock (porExt) { BitmapSource b; if (porExt.TryGetValue(k, out b)) { i.Img = b; pronto(); return; } }
            lock (pilha)
            {
                pilha.AddFirst(delegate { BitmapSource b = Apps.Miniatura(i.Caminho, t, i.Pasta || !unica); if (b == null) return; i.Img = b; if (!unica) lock (porExt) porExt[k] = b; pronto(); }); while (pilha.Count > 400) pilha.RemoveLast();
                if (!ligada) { ligada = true; Thread th = new Thread(Rodar); th.IsBackground = true; th.Priority = ThreadPriority.Lowest; th.SetApartmentState(ApartmentState.STA); th.Start(); } Monitor.Pulse(pilha);
            }
        }
        static void Rodar() { while (true) { Action a; lock (pilha) { while (pilha.Count == 0) if (!Monitor.Wait(pilha, 20000) && pilha.Count == 0) { ligada = false; return; } a = pilha.First.Value; pilha.RemoveFirst(); } try { a(); } catch (Exception) { } } }
    }

    // Desenha so o que cabe na tela, entao pastas com milhares de arquivos continuam leves.
    public class Vitrine : ScrollViewer
    {
        class Peca { public Border B; public Image Img; public Border Vet; public TextBlock Nome, T1, T2, T3; public Border Cx; public ItemArq I; public int N = -1; }
        readonly Canvas chao = new Canvas(); readonly List<Peca> livres = new List<Peca>(); readonly Dictionary<int, Peca> usadas = new Dictionary<int, Peca>(); public List<ItemArq> Itens = new List<ItemArq>(); public bool Lista; int colunas = 1; double bw, bh;
        public Action<ItemArq> Abrir; public Action<Point, ItemArq> Menu; public Action Mudou; public Func<DataObject> Arrastar; int ancora = -1; Point desceu; ItemArq noMouse; bool soltarSel;
        // Uma faixa por grupo; sem grupos, uma faixa so
        class Faixa { public int De, Qt; public double Y, Cab, Alto; public string Titulo; public Border Cb; } List<Faixa> faixas = new List<Faixa>(); const double CAB = 38; readonly Border laco = new Border(); bool lacando; Point lacoDe; HashSet<ItemArq> lacoAntes; readonly DispatcherTimer lacoRola = new DispatcherTimer();
        Faixa Da(int n) { int a = 0, b = faixas.Count - 1; while (a < b) { int m = (a + b + 1) / 2; if (faixas[m].De <= n) a = m; else b = m - 1; } return faixas.Count == 0 ? null : faixas[a]; }
        double YDe(int n) { Faixa f = Da(n); return f == null ? 0 : f.Y + f.Cab + (n - f.De) / colunas * bh; }
        int ColDe(int n) { Faixa f = Da(n); return f == null ? 0 : (n - f.De) % colunas; }
        int NoY(double y) { foreach (Faixa f in faixas) if (y < f.Y + f.Alto) return Math.Min(f.De + f.Qt - 1, f.De + Math.Max(0, (int)((y - f.Y - f.Cab) / bh)) * colunas); return Math.Max(0, Itens.Count - 1); }
        // O vizinho de cima ou de baixo, contando os titulos dos grupos
        int Vizinho(int n, int p)
        {
            Faixa f = Da(n); if (f == null) return n; int c = (n - f.De) % colunas, lin = (n - f.De) / colunas, ult = (f.Qt - 1) / colunas, i = faixas.IndexOf(f); if (p > 0) { if (lin < ult) return Math.Min(n + colunas, f.De + f.Qt - 1); if (i + 1 >= faixas.Count) return n; f = faixas[i + 1]; return f.De + Math.Min(c, f.Qt - 1); }
            if (lin > 0) return n - colunas; if (i == 0) return n; f = faixas[i - 1]; return Math.Min(f.De + (f.Qt - 1) / colunas * colunas + c, f.De + f.Qt - 1);
        }
        // ---------- Selecionar arrastando um retangulo ----------
        public void Laco(Point p) { lacando = true; lacoDe = p; lacoAntes = new HashSet<ItemArq>((Keyboard.Modifiers & ModifierKeys.Control) != 0 ? Sel : new List<ItemArq>()); laco.Width = laco.Height = 0; laco.Background = Tema.B(Color.FromArgb(46, Tema.Ac.R, Tema.Ac.G, Tema.Ac.B)); laco.BorderBrush = Tema.B(Tema.Ac); laco.BorderThickness = new Thickness(1); laco.CornerRadius = new CornerRadius(4); laco.IsHitTestVisible = false; Panel.SetZIndex(laco, 9); if (!chao.Children.Contains(laco)) chao.Children.Add(laco); laco.Visibility = Visibility.Visible; CaptureMouse(); lacoRola.Start(); }
        public void Lacar(Point p)
        {
            Rect r = new Rect(lacoDe, new Point(Math.Max(0, Math.Min(chao.Width, p.X)), Math.Max(0, Math.Min(Math.Max(chao.Height, ViewportHeight), p.Y)))); Canvas.SetLeft(laco, r.X); Canvas.SetTop(laco, r.Y); laco.Width = r.Width; laco.Height = r.Height;
            foreach (Faixa f in faixas) { double y0 = f.Y + f.Cab; for (int n = f.De; n < f.De + f.Qt; n++) { double y = y0 + (n - f.De) / colunas * bh, x = (n - f.De) % colunas * bw; bool d = y < r.Bottom && y + bh > r.Top && x + (Lista ? 0 : 6) < r.Right && x + bw - (Lista ? 0 : 6) > r.Left; Itens[n].Sel = d ? !lacoAntes.Contains(Itens[n]) : lacoAntes.Contains(Itens[n]); } } Avisar();
        }
        public void Deslacar() { if (!lacando) return; lacando = false; lacoRola.Stop(); laco.Visibility = Visibility.Collapsed; ReleaseMouseCapture(); }
        public Vitrine()
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden; Focusable = true; FocusVisualStyle = null; Background = Brushes.Transparent; chao.Background = Brushes.Transparent; Content = chao; chao.HorizontalAlignment = HorizontalAlignment.Stretch; chao.VerticalAlignment = VerticalAlignment.Top;
            lacoRola.Interval = TimeSpan.FromMilliseconds(30); lacoRola.Tick += delegate { if (!lacando) { lacoRola.Stop(); return; } double y = Mouse.GetPosition(this).Y; if (y < 12) ScrollToVerticalOffset(VerticalOffset - 14); else if (y > ActualHeight - 12) ScrollToVerticalOffset(VerticalOffset + 14); else return; Lacar(Mouse.GetPosition(chao)); }; LostMouseCapture += delegate { Deslacar(); };
            ScrollChanged += delegate { Pintar(); }; SizeChanged += delegate { Arrumar(); }; PreviewMouseLeftButtonDown += Desce; PreviewMouseMove += Move; PreviewMouseLeftButtonUp += delegate { Deslacar(); if (soltarSel && noMouse != null) { foreach (ItemArq i in Itens) i.Sel = i == noMouse; Avisar(); } soltarSel = false; noMouse = null; };
            PreviewMouseRightButtonDown += delegate(object s, MouseButtonEventArgs e) { Focus(); int n = Em(e.GetPosition(chao)); if (n < 0) Todos(false); else if (!Itens[n].Sel) { Todos(false); Itens[n].Sel = true; ancora = n; } Avisar(); };
            PreviewMouseRightButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; int n = Em(e.GetPosition(chao)); if (Menu != null) Menu(PointToScreen(e.GetPosition(this)), n < 0 ? null : Itens[n]); };
        }
        void Todos(bool v) { foreach (ItemArq i in Itens) i.Sel = v; }
        public void SelTudo(bool v) { Todos(v); Avisar(); }
        public void Escolhidos() { Avisar(); }
        void Avisar() { foreach (Peca p in usadas.Values) Cor(p); if (Mudou != null) Mudou(); }
        public List<ItemArq> Sel { get { return Itens.FindAll(delegate(ItemArq i) { return i.Sel; }); } }
        int Em(Point p) { if (p.X < 0 || p.Y < 0 || bw <= 0 || bh <= 0) return -1; int c = (int)(p.X / bw); if (c >= colunas) return -1; foreach (Faixa f in faixas) { if (p.Y >= f.Y + f.Alto) continue; double y = p.Y - f.Y - f.Cab; if (y < 0) return -1; int n = (int)(y / bh) * colunas + c; return n < f.Qt ? f.De + n : -1; } return -1; }
        void Desce(object s, MouseButtonEventArgs e)
        {
            Focus(); int n = Em(e.GetPosition(chao)); desceu = e.GetPosition(this); soltarSel = false; bool c = (Keyboard.Modifiers & ModifierKeys.Control) != 0, sh = (Keyboard.Modifiers & ModifierKeys.Shift) != 0; if (n < 0) { if (!c) Todos(false); noMouse = null; Avisar(); if (e.GetPosition(this).X < ActualWidth - 4) Laco(e.GetPosition(chao)); return; } noMouse = Itens[n];
            if (Tema.C.ArqCaixas) { Point q = e.GetPosition(chao); if (q.X - ColDe(n) * bw < 34 && (Lista || q.Y - YDe(n) < 34)) { Itens[n].Sel = !Itens[n].Sel; ancora = atual = n; noMouse = null; Avisar(); return; } }
            if (Lista && !Itens[n].Sel && !c && !sh && e.ClickCount == 1 && e.GetPosition(chao).X > bw * .55) vazioNaLinha = true; else vazioNaLinha = false;
            if (e.ClickCount == 2) { noMouse = null; if (Abrir != null) Abrir(Itens[n]); return; }
            if (sh && ancora >= 0) { if (!c) Todos(false); for (int i = Math.Min(ancora, n); i <= Math.Max(ancora, n) && i < Itens.Count; i++) Itens[i].Sel = true; } else if (c) { Itens[n].Sel = !Itens[n].Sel; ancora = n; } else if (Itens[n].Sel) soltarSel = true; else { Todos(false); Itens[n].Sel = true; ancora = n; } if (!sh) ancora = n; Avisar();
        }
        bool vazioNaLinha;
        void Move(object s, MouseEventArgs e)
        {
            if (lacando) { Lacar(e.GetPosition(chao)); return; } if (vazioNaLinha && noMouse != null && e.LeftButton == MouseButtonState.Pressed) { Point z = e.GetPosition(this); if (Math.Abs(z.X - desceu.X) < 6 && Math.Abs(z.Y - desceu.Y) < 6) return; vazioNaLinha = soltarSel = false; noMouse = null; Laco(TranslatePoint(desceu, chao)); Lacar(e.GetPosition(chao)); return; }
            if (e.LeftButton != MouseButtonState.Pressed || noMouse == null || Arrastar == null) return; Point p = e.GetPosition(this); if (Math.Abs(p.X - desceu.X) < 6 && Math.Abs(p.Y - desceu.Y) < 6) return; noMouse = null; soltarSel = false; DataObject d = Arrastar(); if (d != null) try { DragDrop.DoDragDrop(this, d, DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link); } catch (COMException) { }
        }
        public ItemArq NoPonto(Point naVitrine) { int n = Em(TranslatePoint(naVitrine, chao)); return n < 0 ? null : Itens[n]; }
        public void Andar(Key k, bool sh)
        {
            if (Itens.Count == 0) return; int n = Itens.FindIndex(delegate(ItemArq i) { return i.Sel; }), at = atual >= 0 && atual < Itens.Count && Itens[atual].Sel ? atual : n; int linhas = Math.Max(1, (int)(ViewportHeight / bh)); int v = at < 0 ? 0 : at + (k == Key.Right ? 1 : k == Key.Left ? -1 : k == Key.Down ? Vizinho(at, 1) - at : k == Key.Up ? Vizinho(at, -1) - at : k == Key.PageDown ? colunas * linhas : k == Key.PageUp ? -colunas * linhas : k == Key.Home ? -at : Itens.Count);
            v = Math.Max(0, Math.Min(Itens.Count - 1, v)); if (sh) { if (ancora < 0) ancora = Math.Max(0, at); Todos(false); for (int i = Math.Min(ancora, v); i <= Math.Max(ancora, v); i++) Itens[i].Sel = true; } else { Todos(false); Itens[v].Sel = true; ancora = v; } atual = v; Ver(v); Avisar();
        }
        int atual = -1; public void Escolher(int n) { if (n < 0 || n >= Itens.Count) return; Todos(false); Itens[n].Sel = true; atual = ancora = n; Ver(n); Avisar(); }
        void Ver(int n) { Faixa f = Da(n); double y = YDe(n); if (y < VerticalOffset) ScrollToVerticalOffset(f != null && n - f.De < colunas ? f.Y : y); else if (y + bh > VerticalOffset + ViewportHeight) ScrollToVerticalOffset(y + bh - ViewportHeight); }

        public void Por(List<ItemArq> l, bool topo) { Itens = l; if (topo) { ScrollToTop(); ancora = atual = -1; } foreach (Peca p in usadas.Values) p.N = -1; Arrumar(); if (Mudou != null) Mudou(); }
        public void Refazer() { chao.Children.Clear(); usadas.Clear(); livres.Clear(); foreach (ItemArq i in Itens) { i.Img = null; i.Pediu = false; } Arrumar(); }
        // Outro tamanho: a linha de cima continua a mesma. As imagens so sao pedidas de novo quando o tamanho para de mudar
        public void Medir(bool imagens) { int n = bh > 0 ? NoY(VerticalOffset) : 0; chao.Children.Clear(); usadas.Clear(); livres.Clear(); if (imagens) foreach (ItemArq i in Itens) i.Pediu = false; Arrumar(); UpdateLayout(); ScrollToVerticalOffset(n < colunas ? 0 : YDe(n)); if (imagens) foreach (Peca p in new List<Peca>(usadas.Values)) if (p.I != null && !(p.I.Pasta && Tema.C.ArqPastaTema)) { p.I.Pediu = true; Trazer(p.I); } }
        void Arrumar() { double w = Math.Max(50, ActualWidth); if (Lista) { colunas = 1; bw = w; bh = Aj.N("arq.linha"); } else { double b = Aj.N("arq.bloco"); colunas = Math.Max(1, (int)(w / (b + 8))); bw = w / colunas; bh = b + 28; } chao.Width = w; foreach (Faixa f in faixas) if (f.Cb != null) chao.Children.Remove(f.Cb); faixas = new List<Faixa>(); double y = 0; for (int i = 0; i < Itens.Count; ) { int j = i; string g = Itens[i].Grupo; while (j < Itens.Count && Itens[j].Grupo == g) j++; Faixa f = new Faixa(); f.De = i; f.Qt = j - i; f.Titulo = g; f.Cab = g == null ? 0 : CAB; f.Y = y; f.Alto = f.Cab + Math.Ceiling(f.Qt / (double)colunas) * bh; y += f.Alto; faixas.Add(f); i = j; } chao.Height = y + 8; Pintar(); }
        void Cabeca(Faixa f, bool ve)
        {
            if (f.Titulo == null) return; if (!ve) { if (f.Cb != null) { chao.Children.Remove(f.Cb); f.Cb = null; } return; } if (f.Cb == null) { TextBlock t = Ui.Texto(f.Titulo + "  ·  " + f.Qt, 14, Tema.Ac, true); t.VerticalAlignment = VerticalAlignment.Bottom; t.Margin = new Thickness(10, 0, 0, 7); f.Cb = new Border(); f.Cb.Height = CAB; f.Cb.Child = t; f.Cb.IsHitTestVisible = false; Canvas.SetTop(f.Cb, f.Y); chao.Children.Add(f.Cb); }
        }
        void Pintar()
        {
            if (bh <= 0) return; double y0 = VerticalOffset - bh, y1 = VerticalOffset + Math.Max(ActualHeight, 100) + bh; int de = int.MaxValue, ate = 0; foreach (Faixa f in faixas) { bool ve = f.Y < y1 && f.Y + f.Alto > y0; Cabeca(f, ve); if (!ve) continue; de = Math.Min(de, f.De + Math.Min(f.Qt - 1, Math.Max(0, (int)((y0 - f.Y - f.Cab) / bh)) * colunas)); ate = Math.Max(ate, f.De + Math.Min(f.Qt, Math.Max(0, (int)Math.Ceiling((y1 - f.Y - f.Cab) / bh)) * colunas)); } if (de == int.MaxValue) de = ate = 0;
            foreach (int k in new List<int>(usadas.Keys)) if (k < de || k >= ate) { Peca p = usadas[k]; usadas.Remove(k); p.B.Visibility = Visibility.Hidden; p.I = null; p.N = -1; livres.Add(p); }
            for (int n = de; n < ate; n++) { Peca p; if (!usadas.TryGetValue(n, out p)) { if (livres.Count > 0) { p = livres[livres.Count - 1]; livres.RemoveAt(livres.Count - 1); } else p = Criar(); usadas[n] = p; p.N = -1; } if (p.N != n || p.I != Itens[n]) Encher(p, n); p.B.Width = bw - (Lista ? 0 : 8); p.B.Height = bh - (Lista ? 2 : 6); Canvas.SetLeft(p.B, ColDe(n) * bw + (Lista ? 0 : 4)); Canvas.SetTop(p.B, YDe(n) + (Lista ? 1 : 3)); p.B.Visibility = Visibility.Visible; }
        }
        double Lado { get { return Lista ? Math.Min(24, Aj.N("arq.linha") - 8) : Aj.N("arq.bloco") * .62; } }
        Peca Criar()
        {
            Peca p = new Peca(); p.B = new Border(); p.B.CornerRadius = new CornerRadius(Lista ? Math.Min(9, Aj.N("arq.raio")) : Aj.N("arq.raio")); p.B.Background = new SolidColorBrush(Vazia); p.Img = new Image(); p.Img.Stretch = Stretch.Uniform; RenderOptions.SetBitmapScalingMode(p.Img, BitmapScalingMode.LowQuality); double t = Lado; p.Img.Width = p.Img.Height = t; p.Vet = new Border(); p.Vet.Width = p.Vet.Height = t; Grid ic = new Grid(); ic.Children.Add(p.Vet); ic.Children.Add(p.Img); p.Nome = Ui.Texto("", 14, Tema.Tinta, false); p.Nome.TextTrimming = TextTrimming.CharacterEllipsis;
            if (Lista) { Grid g = new Grid(); g.Margin = new Thickness(10, 0, 12, 0); double extra = Tema.C.ArqCaixas ? 24 : 0; ic.Margin = new Thickness(extra, 0, 0, 0); foreach (double c in new[] { t + 12 + extra, -1, LARGS[0], LARGS[1], LARGS[2] }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = c < 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(c) }); p.T1 = Ui.Texto("", 13, Tema.Fraca, false); p.T2 = Ui.Texto("", 13, Tema.Fraca, false); p.T2.TextAlignment = TextAlignment.Right; p.T3 = Ui.Texto("", 13, Tema.Fraca, false); foreach (TextBlock x in new[] { p.T1, p.T2, p.T3 }) { x.TextWrapping = TextWrapping.NoWrap; x.TextTrimming = TextTrimming.CharacterEllipsis; } p.T3.Margin = new Thickness(0, 0, 10, 0); ic.HorizontalAlignment = HorizontalAlignment.Left; p.Nome.TextWrapping = TextWrapping.NoWrap; int i = 0; foreach (FrameworkElement e in new FrameworkElement[] { ic, p.Nome, p.T1, p.T3, p.T2 }) { e.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(e, i++); g.Children.Add(e); } p.B.Child = g; }
            else { StackPanel s = new StackPanel(); s.Margin = new Thickness(6, 8, 6, 2); ic.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(ic); p.Nome.HorizontalAlignment = HorizontalAlignment.Center; p.Nome.TextAlignment = TextAlignment.Center; p.Nome.Margin = new Thickness(0, 7, 0, 0); p.Nome.MaxHeight = 36; p.Nome.FontSize = 13; s.Children.Add(p.Nome); p.B.Child = s; }
            if (Tema.C.ArqCaixas) { UIElement dentro = p.B.Child; p.B.Child = null; Grid g = new Grid(); g.Children.Add(dentro); p.Cx = new Border(); p.Cx.Width = p.Cx.Height = 17; p.Cx.CornerRadius = new CornerRadius(5); p.Cx.BorderThickness = new Thickness(1.5); p.Cx.HorizontalAlignment = HorizontalAlignment.Left; p.Cx.VerticalAlignment = Lista ? VerticalAlignment.Center : VerticalAlignment.Top; p.Cx.Margin = new Thickness(8, Lista ? 0 : 8, 0, 0); g.Children.Add(p.Cx); p.B.Child = g; }
            p.B.MouseEnter += delegate { if (p.I != null && !p.I.Sel) Anim.Tom((SolidColorBrush)p.B.Background, Tema.Pilula); }; p.B.MouseLeave += delegate { Cor(p); }; chao.Children.Add(p.B); return p;
        }
        public static readonly double[] LARGS = { 134, 168, 88 }; // data, tipo, tamanho
        void Caixa(Peca p) { if (p.Cx == null || p.I == null) return; bool s = p.I.Sel; p.Cx.Background = s ? Tema.B(Tema.Ac) : Brushes.Transparent; p.Cx.BorderBrush = Tema.B(s ? Tema.Ac : Tema.Apagada); FrameworkElement v = s ? Icones.Traco("certo", 11) : null; if (v != null) System.Windows.Documents.TextElement.SetForeground(p.Cx, Tema.B(Tema.On)); p.Cx.Child = v; }
        static Color Vazia { get { return Color.FromArgb(0, Tema.Pilula.R, Tema.Pilula.G, Tema.Pilula.B); } }
        void Cor(Peca p) { if (p.I == null) return; Caixa(p); Anim.Tom((SolidColorBrush)p.B.Background, p.I.Sel ? Tema.Mix(Tema.Ac, 30, Tema.Fundo) : p.B.IsMouseOver ? Tema.Pilula : Vazia); }
        void Encher(Peca p, int n)
        {
            ItemArq i = Itens[n]; p.I = i; p.N = n; p.Nome.Text = !Tema.C.ArqExtensoes && !i.Pasta && i.Ext != "" ? System.IO.Path.GetFileNameWithoutExtension(i.Nome) : i.Nome; p.B.Opacity = i.Oculto ? .55 : 1; if (p.T1 != null) { p.T1.Text = i.Data == DateTime.MinValue ? "" : i.Data.ToString("dd/MM/yyyy HH:mm"); p.T2.Text = i.Pasta && i.Tam == 0 ? "" : Disco.Tamanho(i.Tam); p.T3.Text = i.Origem ?? (i.Fora ? "" : Casca.Tipo(i)); } Caixa(p); p.B.ToolTip = i.Caminho.Length > 3 ? i.Origem : null;
            SolidColorBrush b = (SolidColorBrush)p.B.Background; b.BeginAnimation(SolidColorBrush.ColorProperty, null); b.Color = i.Sel ? Tema.Mix(Tema.Ac, 30, Tema.Fundo) : Vazia; bool vet = i.Pasta && Tema.C.ArqPastaTema && i.Caminho.Length > 3 && !i.Fora; p.Vet.Child = vet ? Pastinha(Lado) : null; p.Img.Source = vet ? null : i.Img; if (vet || i.Img != null || i.Pediu) return;
            i.Pediu = true; Trazer(i);
        }
        void Trazer(ItemArq i) { Miniaturas.Pedir(i, (int)(Lado * Icones.Escala / 1.2 * 1.05) + 1, delegate { Dispatcher.BeginInvoke(new Action(delegate { foreach (Peca q in usadas.Values) if (q.I == i) { q.Img.Source = i.Img; if (Tema.Ms > 0) { q.Img.Opacity = 0; Anim.Para(q.Img, OpacityProperty, 1, .3, true, null); } } }), DispatcherPriority.Background); }); }
        // Pasta desenhada na cor do tema
        public static FrameworkElement Pastinha(double t)
        {
            Canvas c = new Canvas(); c.Width = c.Height = 48; System.Windows.Shapes.Path a = new System.Windows.Shapes.Path(), f = new System.Windows.Shapes.Path(); a.Data = Geometry.Parse("M4 14 a4 4 0 0 1 4 -4 h10 l5 5 h17 a4 4 0 0 1 4 4 v6 h-40 z"); a.Fill = Tema.B(Tema.Mix(Tema.Ac, 62, Tema.Sombra)); f.Data = Geometry.Parse("M4 22 a3 3 0 0 1 3 -3 h34 a3 3 0 0 1 3 3 v14 a4 4 0 0 1 -4 4 h-32 a4 4 0 0 1 -4 -4 z"); f.Fill = new LinearGradientBrush(Tema.Mix(Tema.Ac, 82, Colors.White), Tema.Ac, 90); c.Children.Add(a); c.Children.Add(f); Viewbox v = new Viewbox(); v.Width = v.Height = t; v.Child = c; return v;
        }
    }

    public partial class Arquivos : Window
    {
        public const string APP = "BarraLateral.Arquivos"; [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore s);
        class Aba { public string Pasta; public readonly List<string> Atras = new List<string>(), Frente = new List<string>(); }
        static readonly List<Arquivos> abertas = new List<Arquivos>(); public static bool Minha(IntPtr h) { lock (abertas) foreach (Arquivos a in abertas) if (a.hwnd == h) return true; return false; }
        readonly List<Aba> abas = new List<Aba>(); int qual; readonly Vitrine vit = new Vitrine(); IntPtr hwnd; StackPanel tiraAbas, lateral; Border caminho, camada; TextBox busca; TextBlock rodape, vazio; List<ItemArq> tudo = new List<ItemArq>(); FileSystemWatcher olho; readonly DispatcherTimer depois = new DispatcherTimer(), digitou = new DispatcherTimer(); int pedido; string escolher; Botao bAtras, bFrente, bCima, bVista; const string PC = "";

        // Opacidade: a do explorador novo ou, se ela nunca foi mexida, a mesma do original
        static int Opac { get { foreach (Opaco o in Tema.C.Opacos) if (o.Chave == APP) return o.Valor; return Opacidade.De(Opacidade.EXPLORADOR); } }
        // Quase opaca, a janela toda fica transparente de uma vez, pela placa de video: rola e redimensiona sem peso. Abaixo disso so o fundo fica, para o texto continuar legivel
        static bool Vidro { get { return Opac < 85; } }
        public static void Opacar()
        {
            foreach (Arquivos a in new List<Arquivos>(abertas)) if (a.AllowsTransparency || !Vidro) a.Vestir(); else // so uma janela nova pode ficar transparente: abre outra igual no mesmo lugar
                { Arquivos n = new Arquivos(PC); n.abas.Clear(); n.abas.AddRange(a.abas); n.qual = a.qual; n.WindowStartupLocation = WindowStartupLocation.Manual; Rect r = a.RestoreBounds; if (!r.IsEmpty) { n.Left = r.X; n.Top = r.Y; n.Width = r.Width; n.Height = r.Height; } n.WindowState = a.WindowState; n.ShowActivated = false; n.Montar(false); n.Show(); a.Close(); }
        }
        void Vestir()
        {
            if (raiz == null) return; if (!AllowsTransparency) Opacidade.Por(hwnd, Opac); bool t = AllowsTransparency, cheia = WindowState == WindowState.Maximized; Background = t ? Brushes.Transparent : Tema.B(Tema.Fundo); raiz.Background = t ? Tema.B(Tema.Vidrar(Tema.Fundo, Opac)) : Brushes.Transparent; raiz.CornerRadius = new CornerRadius(t && !cheia && Tema.C.CantosApps ? Aj.N("apps.raio") : 0);
        }
        Border raiz;
        // null abre em "Este computador"
        public static void Abrir(string pasta) { if (!Tema.C.ArqNovo) { string o = pasta ?? "shell:MyComputerFolder"; Apps.Fora(delegate { Disco.NoOriginal(o); }); return; } Arquivos a = new Arquivos(pasta ?? PC, pasta == null); a.Show(); a.Activate(); BarraLateral.Frente.Trazer(a.hwnd); }
        public static void Retemar() { foreach (Arquivos a in new List<Arquivos>(abertas)) if (a.camada.Visibility != Visibility.Visible && !(Keyboard.FocusedElement is TextBox)) a.Montar(true); }
        Aba A { get { return abas[qual]; } }

        Arquivos(string pasta, bool lembra = false)
        {
            Title = "Arquivos"; Width = 1040; Height = 660; MinWidth = 560; MinHeight = 380; WindowStartupLocation = WindowStartupLocation.CenterScreen; WindowStyle = WindowStyle.None; AllowsTransparency = Vidro; UseLayoutRounding = true; AllowDrop = true; WindowChrome w = new WindowChrome(); w.CaptionHeight = 46; w.ResizeBorderThickness = new Thickness(6); w.GlassFrameThickness = new Thickness(0, 0, 0, AllowsTransparency ? 0 : 1); w.CornerRadius = new CornerRadius(0); w.UseAeroCaptionButtons = false; WindowChrome.SetWindowChrome(this, w);
            hwnd = new WindowInteropHelper(this).EnsureHandle(); Fluidez.NaPlaca(this); Fluidez.Janela(hwnd); HwndSource.FromHwnd(hwnd).AddHook(Limite); lock (abertas) abertas.Add(this); Identificar(); abas.Add(new Aba { Pasta = pasta }); if (lembra) Relembrar(); vit.Abrir = AbrirItem; vit.Menu = MenuDe; vit.Mudou = Rodape; vit.Arrastar = delegate { List<string> l = Caminhos(); if (l.Count == 0 || A.Pasta == LIXO) return null; StringCollection c = new StringCollection(); c.AddRange(l.ToArray()); DataObject d = new DataObject(); d.SetFileDropList(c); return d; };
            depois.Interval = TimeSpan.FromMilliseconds(350); depois.Tick += delegate { depois.Stop(); Carregar(false); }; digitou.Interval = TimeSpan.FromMilliseconds(180); digitou.Tick += delegate { digitou.Stop(); if (buscando) { buscando = false; pedido++; Colunas(); Carregar(false); } else Filtrar(true); };
            DragOver += delegate(object s, DragEventArgs e) { string p = Alvo(e); e.Effects = p == null || !e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.None : Mover(e, p) ? DragDropEffects.Move : DragDropEffects.Copy; e.Handled = true; };
            Drop += delegate(object s, DragEventArgs e) { string p = Alvo(e); string[] l = e.Data.GetData(DataFormats.FileDrop) as string[]; if (p == null || l == null) return; Soltar(l, p, Mover(e, p)); };
            vit.PreviewMouseWheel += RodaZoom; PreviewKeyDown += Teclas; Closing += delegate { Lembrar(); }; Closed += delegate { vezPainel++; lock (abertas) abertas.Remove(this); Olhar(null); ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(1500); Medidor.Aliviar(); }); }; StateChanged += delegate { Vestir(); }; PreviewMouseDown += delegate(object s, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.XButton1) Historico(true); else if (e.ChangedButton == MouseButton.XButton2) Historico(false); }; Montar(false);
        }
        IntPtr Limite(IntPtr h, int m, IntPtr w, IntPtr l, ref bool ok) { if (m == 0x24) { HwndSource s = HwndSource.FromHwnd(h); double d = s == null || s.CompositionTarget == null ? 1 : s.CompositionTarget.TransformToDevice.M11; Janelas.Limitar(h, l, (int)(MinWidth * d), (int)(MinHeight * d)); ok = true; } return IntPtr.Zero; }
        // Da um nome proprio a janela, para a barra mostra-la como um aplicativo separado
        void Identificar() { IPropertyStore s = null; try { Guid iid = typeof(IPropertyStore).GUID; if (SHGetPropertyStoreForWindow(hwnd, ref iid, out s) != 0 || s == null) return; PROPERTYKEY k; k.fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"); k.pid = 5; PROPVARIANT v = new PROPVARIANT(); v.vt = 31; v.p = Marshal.StringToCoTaskMemUni(APP); s.SetValue(ref k, ref v); s.Commit(); NatJ.PropVariantClear(ref v); } catch (Exception) { } finally { if (s != null) Marshal.ReleaseComObject(s); } }
        string Alvo(DragEventArgs e) { ItemArq i = vit.NoPonto(e.GetPosition(vit)); if (i != null && i.Pasta && !i.Fora && A.Pasta != LIXO) return i.Caminho; return Real ? A.Pasta : null; }
        static bool Mover(DragEventArgs e, string para) { if ((e.KeyStates & DragDropKeyStates.ControlKey) != 0) return false; if ((e.KeyStates & DragDropKeyStates.ShiftKey) != 0) return true; string[] l = e.Data.GetData(DataFormats.FileDrop) as string[]; return l != null && l.Length > 0 && string.Equals(System.IO.Path.GetPathRoot(l[0]), System.IO.Path.GetPathRoot(para), StringComparison.OrdinalIgnoreCase); }
        List<string> Caminhos() { List<string> l = new List<string>(); foreach (ItemArq i in vit.Sel) if (!i.Fora) l.Add(i.Caminho); return l; }

        // ---------- Tela ----------
        static Botao Bt(string ic, string dica, Action a) { Botao b = new Botao(Icones.Traco(ic, 18), dica, a); b.Width = b.Height = 36; b.Margin = new Thickness(0, 0, 4, 0); return b; }
        void Montar(bool manter)
        {
            FontFamily = Tema.Fonte; BorderBrush = Brushes.Transparent; DependencyObject pai = vit.Parent; if (pai is Panel) ((Panel)pai).Children.Remove(vit); Grid g = new Grid(); g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) }); g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(50) }); g.RowDefinitions.Add(new RowDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Aj.N("arq.lateral")) }); g.ColumnDefinitions.Add(new ColumnDefinition()); colPainel = new ColumnDefinition(); g.ColumnDefinitions.Add(colPainel);
            DockPanel cab = new DockPanel(); cab.Margin = new Thickness(12, 8, 8, 0); Grid.SetColumnSpan(cab, 3); StackPanel jan = new StackPanel(); jan.Orientation = Orientation.Horizontal; Botao mi = Bt("menos", "Minimizar", delegate { WindowState = WindowState.Minimized; }), ma = Bt("quadro", "Maximizar", delegate { WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; }), fe = Bt("x", "Fechar", Close); foreach (Botao b in new[] { mi, ma, fe }) { WindowChrome.SetIsHitTestVisibleInChrome(b, true); jan.Children.Add(b); } DockPanel.SetDock(jan, Dock.Right); cab.Children.Add(jan);
            tiraAbas = new StackPanel(); tiraAbas.Orientation = Orientation.Horizontal; tiraAbas.HorizontalAlignment = HorizontalAlignment.Left; cab.Children.Add(tiraAbas); g.Children.Add(cab);
            DockPanel bar = new DockPanel(); bar.Margin = new Thickness(12, 8, 12, 4); Grid.SetRow(bar, 1); Grid.SetColumnSpan(bar, 3); StackPanel nav = new StackPanel(); nav.Orientation = Orientation.Horizontal; bAtras = Bt("volta", "Voltar", delegate { Historico(true); }); bFrente = Bt("vai", "Avançar", delegate { Historico(false); }); bCima = Bt("up", "Pasta acima", Acima); foreach (Botao b in new[] { bAtras, bFrente, bCima, Bt("redo", "Atualizar", delegate { Carregar(false); }) }) nav.Children.Add(b); bar.Children.Add(nav);
            StackPanel dir = new StackPanel(); dir.Orientation = Orientation.Horizontal; dir.Margin = new Thickness(8, 0, 0, 0); DockPanel.SetDock(dir, Dock.Right); Border cx = Ui.Busca("Buscar", out busca); cx.Width = 190; cx.Height = 36; cx.Margin = new Thickness(0, 0, 6, 0); busca.TextChanged += delegate { digitou.Stop(); digitou.Start(); }; busca.KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Enter) BuscarFundo(); }; dir.Children.Add(cx); dir.Children.Add(Bt("ordem", "Filtrar a busca", MenuFiltros)); bVista = Bt(Tema.C.ArqLista ? "dash" : "lista", "Lista ou blocos", delegate { Tema.C.ArqLista = !Tema.C.ArqLista; Tema.C.Salvar(); Vista(); }); dir.Children.Add(bVista); dir.Children.Add(Bt("gear", "Exibir, ordenar e agrupar", MenuVer)); dir.Children.Add(Bt("olho", "Painel de detalhes (Alt+P)", Painel)); dir.Children.Add(Bt("plus", "Novo", MenuNovo)); bar.Children.Add(dir);
            caminho = new Border(); caminho.CornerRadius = new CornerRadius(12); caminho.Background = Tema.B(Tema.Pilula); caminho.Padding = new Thickness(6, 0, 6, 0); caminho.Height = 36; caminho.ClipToBounds = true; caminho.Cursor = Cursors.IBeam; caminho.MouseLeftButtonUp += delegate { DigitarCaminho(); }; bar.Children.Add(caminho); g.Children.Add(bar);
            lateral = new StackPanel(); lateral.Margin = new Thickness(10, 6, 6, 10); ScrollViewer rl = new ScrollViewer(); rl.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden; rl.Focusable = false; rl.Content = lateral; Grid.SetRow(rl, 2); g.Children.Add(rl);
            Grid area = new Grid(); area.Margin = new Thickness(6, 6, 12, 10); area.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); area.RowDefinitions.Add(new RowDefinition()); area.RowDefinitions.Add(new RowDefinition { Height = new GridLength(26) }); colunas = new Border(); colunas.Margin = new Thickness(0, 0, 0, 4); area.Children.Add(colunas); Grid.SetRow(vit, 1); vit.Lista = Tema.C.ArqLista; area.Children.Add(vit); vazio = Ui.Texto("", 16, Tema.Fraca, false); vazio.HorizontalAlignment = HorizontalAlignment.Center; vazio.VerticalAlignment = VerticalAlignment.Center; vazio.IsHitTestVisible = false; Grid.SetRow(vazio, 1); area.Children.Add(vazio); rodape = Ui.Texto("", 13, Tema.Fraca, false); rodape.VerticalAlignment = VerticalAlignment.Bottom; rodape.Margin = new Thickness(8, 0, 0, 0); Grid.SetRow(rodape, 2); area.Children.Add(rodape); if (Tema.C.ArqZoom) area.Children.Add(BotoesZoom()); Grid.SetRow(area, 2); Grid.SetColumn(area, 1); g.Children.Add(area); painel = new Border(); painel.CornerRadius = new CornerRadius(16); painel.Background = Tema.B(Tema.Vidrar(Tema.Pilula, 70)); painel.Margin = new Thickness(0, 6, 12, 12); Grid.SetRow(painel, 2); Grid.SetColumn(painel, 2); g.Children.Add(painel);
            camada = new Border(); camada.Visibility = Visibility.Collapsed; camada.Background = Tema.B(Color.FromArgb(150, 0, 0, 0)); Grid.SetRowSpan(camada, 3); Grid.SetColumnSpan(camada, 3); g.Children.Add(camada); raiz = new Border(); raiz.Child = g; Content = raiz; Vestir(); vit.Refazer(); Lateral(); Abas(); Colunas(); Paineis(); if (manter) { Trilha(); Historicos(); Carregar(false); } else Carregar(true);
        }
        static string Nome(string p) { if (p == PC) return "Este computador"; string n = Casca.Nome(p); if (n != null) return n; if (Casca.Computador(p)) return p.Trim('\\'); n = System.IO.Path.GetFileName(p.TrimEnd('\\')); return n == "" ? p : n; }
        void Abas()
        {
            tiraAbas.Children.Clear(); for (int i = 0; i < abas.Count; i++)
            {
                int k = i; DockPanel d = new DockPanel(); d.Margin = new Thickness(12, 0, 6, 0); if (abas.Count > 1) { Botao x = Ui.Mini("x", null, delegate { FecharAba(k); }); x.Width = x.Height = 24; DockPanel.SetDock(x, Dock.Right); d.Children.Add(x); } TextBlock t = Ui.Rotulo(Nome(abas[i].Pasta), 14); t.MaxWidth = 150; t.Margin = new Thickness(0, 0, 8, 0); d.Children.Add(t);
                Botao b = new Botao(d, null, delegate { if (k < abas.Count) { qual = k; Abas(); Carregar(true); } }); b.Height = 34; b.Margin = new Thickness(0, 0, 6, 0); b.Fundo(i == qual ? Tema.Alto : Tema.Pilula); b.Tom(i == qual ? Tema.Ac : Tema.Fraca); b.Meio = delegate { FecharAba(k); }; Receber(b, abas[i].Pasta); WindowChrome.SetIsHitTestVisibleInChrome(b, true); tiraAbas.Children.Add(b);
            }
            Botao n = Bt("plus", "Nova aba", delegate { NovaAba(PC); }); n.Width = n.Height = 32; WindowChrome.SetIsHitTestVisibleInChrome(n, true); tiraAbas.Children.Add(n);
        }
        void NovaAba(string p) { abas.Add(new Aba { Pasta = p }); qual = abas.Count - 1; Abas(); Carregar(true); }
        void FecharAba(int k) { if (abas.Count < 2) { Close(); return; } if (k >= abas.Count) return; abas.RemoveAt(k); if (qual >= abas.Count || qual > k) qual--; Abas(); Carregar(true); }

        void Lateral()
        {
            lateral.Children.Clear(); Atalho("Este computador", "desk", PC, null); Atalho("Recentes", "redo", Casca.RECENTES, null); Environment.SpecialFolder[] f = { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyMusic, Environment.SpecialFolder.MyVideos }; string[] n = { "Área de trabalho", "Documentos", "Imagens", "Músicas", "Vídeos" }, ic = { "desk", "jornal", "img", "music", "tocar" };
            string baixados = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"); for (int i = 0; i < f.Length; i++) { string p = Environment.GetFolderPath(f[i]); if (p != "") Atalho(n[i], ic[i], p, null); if (i == 0 && Directory.Exists(baixados)) Atalho("Downloads", "baixar", baixados, null); }
            string nuvem = Environment.GetEnvironmentVariable("OneDrive"); if (!string.IsNullOrEmpty(nuvem) && Directory.Exists(nuvem)) Atalho("OneDrive", "nuvem", nuvem, null); Atalho("Lixeira", "lixo", LIXO, null); Atalho("Rede", "globe", Casca.REDE, null);
            if (Tema.C.ArqFavoritos.Count > 0) { Titulo("Favoritos"); foreach (string z in Tema.C.ArqFavoritos) { string p = z; Atalho(Nome(p), "estrela", p, delegate { Tema.C.ArqFavoritos.Remove(p); Tema.C.Salvar(); Lateral(); }); } }
            Titulo("Discos"); int t = pedido; StackPanel onde = new StackPanel(); lateral.Children.Add(onde); ThreadPool.QueueUserWorkItem(delegate { List<object[]> l = new List<object[]>(); foreach (DriveInfo d in DriveInfo.GetDrives()) try { if (d.IsReady) l.Add(new object[] { d.Name, d.VolumeLabel, d.TotalSize, d.AvailableFreeSpace }); } catch (Exception) { } Dispatcher.BeginInvoke(new Action(delegate { foreach (object[] o in l) Ramo(onde, (Botao)DiscoBt(o), (string)o[0], 0); })); });
        }
        void Titulo(string s) { TextBlock t = Ui.Texto(s, 13, Tema.Apagada, true); t.Margin = new Thickness(12, 14, 0, 4); lateral.Children.Add(t); }
        void Atalho(string nome, string ic, string p, Action tirar) { Botao b = Ui.Linha(Icones.Traco(ic, 17), nome, delegate { Ir(p); }); b.Height = 36; ((FrameworkElement)b.Child).Margin = new Thickness(12, 0, 28, 0); Clicado(b, p, tirar); Ramo(lateral, b, p, 0); }
        FrameworkElement DiscoBt(object[] o)
        {
            string p = (string)o[0], r = (string)o[1]; long tot = (long)o[2], liv = (long)o[3]; StackPanel s = new StackPanel(); s.Margin = new Thickness(12, 8, 12, 9); s.Children.Add(Ui.Rotulo((r == "" ? "Disco" : r) + " (" + p.TrimEnd('\\') + ")", 14)); Grid g = new Grid(); g.Height = 5; g.Margin = new Thickness(0, 7, 0, 5); double u = tot > 0 ? 1 - (double)liv / tot : 0; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(.001, u), GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(.001, 1 - u), GridUnitType.Star) }); Border f = new Border(), c = new Border(); f.CornerRadius = c.CornerRadius = new CornerRadius(2.5); f.Background = Tema.B(Tema.Alto); c.Background = Tema.B(u > .92 ? Tema.Perigo : Tema.Ac); Grid.SetColumnSpan(f, 2); g.Children.Add(f); g.Children.Add(c); s.Children.Add(g); s.Children.Add(Ui.Texto(Disco.Tamanho(liv) + " livres de " + Disco.Tamanho(tot), 13, Tema.Fraca, false)); Botao b = new Botao(s, null, delegate { Ir(p); }); Clicado(b, p, null); return b;
        }
        void Trilha()
        {
            caminho.Child = null; StackPanel s = new StackPanel(); s.Orientation = Orientation.Horizontal; s.HorizontalAlignment = HorizontalAlignment.Left; List<string> p = new List<string>(); string a = A.Pasta; if (Casca.Especial(a)) { p.Add(a); a = null; } while (!string.IsNullOrEmpty(a)) { p.Insert(0, a); a = System.IO.Path.GetDirectoryName(a); } p.Insert(0, PC); int de = Math.Max(0, p.Count - 5);
            for (int i = de; i < p.Count; i++) { string q = p[i]; if (i > de) { FrameworkElement v = Icones.Traco("vai", 11); v.VerticalAlignment = VerticalAlignment.Center; Border e = new Border(); System.Windows.Documents.TextElement.SetForeground(e, Tema.B(Tema.Apagada)); e.Child = v; s.Children.Add(e); } TextBlock t = Ui.Rotulo(Nome(q), 14); t.MaxWidth = 190; t.Margin = new Thickness(9, 0, 9, 0); Botao b = new Botao(t, null, delegate { Ir(q); }); b.Height = 28; b.CornerRadius = new CornerRadius(9); b.Tom(i == p.Count - 1 ? Tema.Tinta : Tema.Fraca); Receber(b, q); s.Children.Add(b); } caminho.Child = s;
        }
        void DigitarCaminho()
        {
            TextBox t; Border b = Ui.Busca("Digite uma pasta", out t); b.Height = 36; b.Margin = new Thickness(0); b.Background = Brushes.Transparent; caminho.Child = b; t.Text = A.Pasta.StartsWith("::") ? "" : A.Pasta; bool foi = false; t.KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) { foi = true; Trilha(); vit.Focus(); } if (e.Key != Key.Enter) return; foi = true; string p = Environment.ExpandEnvironmentVariables(t.Text.Trim().Trim('"')); string min = p.ToLowerInvariant(); if (p == "") Trilha(); else if (Casca.Computador(p) && p.Length > 2) Ir(p.TrimEnd('\\')); else if (Directory.Exists(p)) Ir(System.IO.Path.GetFullPath(p)); else if (min == "cmd" || min == "powershell" || min == "wt") { if (Real) Disco.Terminal(A.Pasta); Trilha(); } else if (min.StartsWith("http://") || min.StartsWith("https://") || min.StartsWith("ms-settings:")) { Apps.Uri(p); Trilha(); } else if (min.StartsWith("shell:")) { Disco.NoOriginal(p); Trilha(); } else if (File.Exists(p)) { Disco.Abrir(p); Trilha(); } else { rodape.Text = "Essa pasta não existe."; Trilha(); } }; t.LostKeyboardFocus += delegate { if (!foi) Trilha(); }; t.Loaded += delegate { t.Focus(); t.SelectAll(); };
        }

        // ---------- Navegacao ----------
        void Ir(string p) { if (p == A.Pasta) { Carregar(false); return; } A.Atras.Add(A.Pasta); A.Frente.Clear(); A.Pasta = p; Abas(); Carregar(true); }
        void Historico(bool atras) { List<string> de = atras ? A.Atras : A.Frente, para = atras ? A.Frente : A.Atras; if (de.Count == 0) return; para.Add(A.Pasta); escolher = A.Pasta; A.Pasta = de[de.Count - 1]; de.RemoveAt(de.Count - 1); Abas(); Carregar(true); }
        void Acima() { if (A.Pasta == PC) return; if (Casca.Especial(A.Pasta)) { Ir(A.Pasta.StartsWith("\\\\") ? Casca.REDE : PC); return; } escolher = A.Pasta; string p = System.IO.Path.GetDirectoryName(A.Pasta.TrimEnd('\\')); Ir(string.IsNullOrEmpty(p) ? PC : p); }
        void Atualizar() { Dispatcher.BeginInvoke(new Action(delegate { Carregar(false); })); }
        void Olhar(string p)
        {
            if (olho != null) { olho.Dispose(); olho = null; } if (string.IsNullOrEmpty(p) || Casca.Especial(p)) return; try { olho = new FileSystemWatcher(p); FileSystemEventHandler h = delegate { Dispatcher.BeginInvoke(new Action(delegate { depois.Stop(); depois.Start(); })); }; olho.Created += h; olho.Deleted += h; olho.Changed += h; olho.Renamed += delegate { h(null, null); }; olho.Error += delegate { h(null, null); }; olho.NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size; olho.EnableRaisingEvents = true; } catch (Exception) { olho = null; }
        }
        void Historicos() { bAtras.Tom(A.Atras.Count > 0 ? Tema.Tinta : Tema.Apagada); bFrente.Tom(A.Frente.Count > 0 ? Tema.Tinta : Tema.Apagada); bCima.Tom(A.Pasta != PC ? Tema.Tinta : Tema.Apagada); }
        void Carregar(bool nova)
        {
            int este = ++pedido; string p = A.Pasta; if (buscando && !nova && busca.Text.Trim() != "") { BuscarFundo(); return; } buscando = false; int grupo = p == PC ? 0 : Tema.C.ArqGrupo; if (nova) { busca.Text = ""; digitou.Stop(); Trilha(); Olhar(p); Title = Nome(p); Historicos(); Colunas(); } HashSet<string> sel = new HashSet<string>(Caminhos()); bool ocultos = Tema.C.ArqOcultos;
            Action<Action> onde = p == PC || Casca.Especial(p) ? (Action<Action>)Casca.Fio : delegate(Action x) { ThreadPool.QueueUserWorkItem(delegate { x(); }); }; onde(delegate
            {
                List<ItemArq> l = new List<ItemArq>(); string erro = null; try
                {
                    if (p == PC) { foreach (DriveInfo d in DriveInfo.GetDrives()) { ItemArq i = new ItemArq(); i.Caminho = d.Name; i.Pasta = true; i.Ext = ""; string r = ""; try { if (d.IsReady) { r = d.VolumeLabel; i.Tam = d.TotalSize; i.Origem = Disco.Tamanho(d.AvailableFreeSpace) + " livres"; } } catch (Exception) { } i.Nome = (r == "" ? "Disco" : r) + " (" + d.Name.TrimEnd('\\') + ")"; l.Add(i); } try { l.AddRange(Casca.Aparelhos()); } catch (Exception e) { Registro.Erro("aparelhos", e); } }
                    else if (Casca.Especial(p)) { l = Casca.Listar(p); foreach (ItemArq i in l) i.Sel = sel.Contains(i.Caminho); }
                    else foreach (FileSystemInfo f in new DirectoryInfo(p).EnumerateFileSystemInfos()) { ItemArq i = De(f); if (i.Oculto && !ocultos) continue; if ((f.Attributes & (FileAttributes.System | FileAttributes.Hidden)) == (FileAttributes.System | FileAttributes.Hidden)) continue; i.Sel = sel.Contains(i.Caminho); l.Add(i); if (l.Count % 500 == 0 && este != pedido) return; }
                }
                catch (UnauthorizedAccessException) { erro = "Você não tem permissão para ver esta pasta."; } catch (DirectoryNotFoundException) { erro = "Esta pasta não existe mais."; } catch (Exception e) { erro = "Não consegui abrir esta pasta."; Registro.Erro("abrir pasta", e); }
                if (p != PC && p != Casca.RECENTES) { Agrupar(l, grupo); Ordenar(l); } Dispatcher.BeginInvoke(new Action(delegate { if (este != pedido) return; Dictionary<string, ItemArq> antes = new Dictionary<string, ItemArq>(); if (!nova) foreach (ItemArq i in tudo) antes[i.Caminho] = i; foreach (ItemArq i in l) { ItemArq v; if (antes.TryGetValue(i.Caminho, out v) && v.Tam == i.Tam && v.Data == i.Data) i.Img = v.Img; } tudo = l; vazio.Text = erro ?? (l.Count == 0 ? (p == LIXO ? "A Lixeira está vazia" : p == Casca.REDE ? "Nenhum computador encontrado na rede" : p == Casca.RECENTES ? "Nada recente por aqui" : "Pasta vazia") : ""); Filtrar(nova); if (escolher != null) { string c = escolher; escolher = null; vit.Escolher(vit.Itens.FindIndex(delegate(ItemArq i) { return string.Equals(i.Caminho, c, StringComparison.OrdinalIgnoreCase); })); } if (nova && Tema.C.AnimCascata) { vit.Opacity = 0; TranslateTransform t = new TranslateTransform(0, 14); vit.RenderTransform = t; Anim.Para(vit, OpacityProperty, 1, .3, true, null); Anim.Para(t, TranslateTransform.YProperty, 0, .4, true, null); } if (nova && !busca.IsKeyboardFocused) vit.Focus(); }));
            });
        }
        static ItemArq De(FileSystemInfo f) { ItemArq i = new ItemArq(); i.Nome = f.Name; i.Caminho = f.FullName; i.Pasta = (f.Attributes & FileAttributes.Directory) != 0; i.Oculto = (f.Attributes & FileAttributes.Hidden) != 0; i.Ext = i.Pasta ? "" : f.Extension.ToLowerInvariant(); i.Data = f.LastWriteTime; FileInfo a = f as FileInfo; if (a != null) i.Tam = a.Length; return i; }
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int StrCmpLogicalW(string a, string b);
        static void Ordenar(List<ItemArq> l) { int o = Tema.C.ArqOrdem, s = Tema.C.ArqInverso ? -1 : 1; l.Sort(delegate(ItemArq a, ItemArq b) { if (a.Ordem != b.Ordem) return a.Ordem - b.Ordem; if (a.Grupo != b.Grupo) return string.Compare(a.Grupo, b.Grupo, StringComparison.CurrentCulture); if (a.Pasta != b.Pasta) return a.Pasta ? -1 : 1; int r = o == 1 ? b.Data.CompareTo(a.Data) : o == 2 ? b.Tam.CompareTo(a.Tam) : o == 3 ? string.CompareOrdinal(a.Ext, b.Ext) : 0; if (r == 0) r = StrCmpLogicalW(a.Nome, b.Nome); return r * s; }); }
        void Filtrar(bool topo) { if (buscando) return; Procura q = new Procura(busca.Text.Trim()); if (q.Vazia) { vit.Por(tudo, topo); if (tudo.Count > 0) vazio.Text = ""; return; } List<ItemArq> l = tudo.FindAll(delegate(ItemArq i) { return q.Serve(i.Nome, i.Pasta, i.Ext, i.Tam, i.Data); }); vazio.Text = l.Count == 0 ? "Nada aqui. Aperte Enter para buscar nas subpastas." : ""; vit.Por(l, topo); }
        bool buscando;
        // Enter na busca: procura tambem nas subpastas
        void BuscarFundo()
        {
            string t = busca.Text.Trim(), p = A.Pasta; Procura pr = new Procura(t); if (pr.Vazia || pr.Nome.Length == 1 && pr.Tipo == null || Casca.Especial(p)) return; string raiz = p == PC ? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) : p; buscando = true; digitou.Stop(); Colunas(); int este = ++pedido; vazio.Text = "Buscando..."; vit.Por(new List<ItemArq>(), true);
            ThreadPool.QueueUserWorkItem(delegate { List<ItemArq> l = new List<ItemArq>(); Queue<string> f = new Queue<string>(); f.Enqueue(raiz); DateTime mostra = DateTime.Now.AddMilliseconds(400); while (f.Count > 0 && l.Count < 3000 && este == pedido) { try { foreach (FileSystemInfo x in new DirectoryInfo(f.Dequeue()).EnumerateFileSystemInfos()) { bool d = (x.Attributes & FileAttributes.Directory) != 0; if (d && (x.Attributes & FileAttributes.ReparsePoint) == 0) f.Enqueue(x.FullName); FileInfo a = x as FileInfo; if (pr.Serve(x.Name, d, d ? "" : x.Extension.ToLowerInvariant(), a == null ? 0 : a.Length, x.LastWriteTime)) { ItemArq k = De(x); k.Origem = System.IO.Path.GetDirectoryName(x.FullName); l.Add(k); } } } catch (Exception) { } if (DateTime.Now > mostra) { mostra = DateTime.Now.AddMilliseconds(700); List<ItemArq> k = new List<ItemArq>(l); Dispatcher.BeginInvoke(new Action(delegate { if (este == pedido) { vazio.Text = ""; vit.Por(k, false); } })); } } Dispatcher.BeginInvoke(new Action(delegate { if (este != pedido) return; vazio.Text = l.Count == 0 ? "Nada encontrado nas subpastas." : ""; vit.Por(l, false); })); });
        }
        void Rodape() { if (rodape == null) return; List<ItemArq> s = vit.Sel; long t = 0; foreach (ItemArq i in s) t += i.Tam; rodape.Text = vit.Itens.Count + (vit.Itens.Count == 1 ? " item" : " itens") + (s.Count > 0 ? "  ·  " + s.Count + (s.Count == 1 ? " selecionado" : " selecionados") + (t > 0 ? ", " + Disco.Tamanho(t) : "") : ""); Detalhar(); }

        // ---------- Acoes ----------
        void AbrirItem(ItemArq i) { if (A.Pasta == LIXO) { Disco.Propriedades(hwnd, i.Caminho); return; } if (i.Fora) { Disco.NoOriginal(i.Caminho); return; } if (i.Pasta) Ir(i.Caminho); else if (Tema.C.ArqFotos && Foto(i)) VerFoto(i); else Disco.Abrir(i.Caminho); }
        void Copiar(bool cortar) { List<string> l = Caminhos(); if (l.Count == 0 || A.Pasta == PC || A.Pasta == LIXO) return; StringCollection c = new StringCollection(); c.AddRange(l.ToArray()); DataObject d = new DataObject(); d.SetFileDropList(c); d.SetData("Preferred DropEffect", new MemoryStream(BitConverter.GetBytes(cortar ? 2 : 5))); try { Clipboard.SetDataObject(d, true); rodape.Text = l.Count + (cortar ? " para mover" : " para copiar") + ". Cole na pasta de destino."; } catch (COMException) { rodape.Text = "A área de transferência está ocupada. Tente de novo."; } }
        void Colar() { if (!Real) return; try { if (!Clipboard.ContainsFileDropList()) { ColarConteudo(); return; } List<string> l = new List<string>(); foreach (string s in Clipboard.GetFileDropList()) l.Add(s); MemoryStream m = Clipboard.GetData("Preferred DropEffect") as MemoryStream; bool mover = m != null && m.Length > 0 && (m.ReadByte() & 2) != 0; Desfeitos.Colar(hwnd, l, A.Pasta, mover, Atualizar); if (mover) Clipboard.Clear(); } catch (COMException) { rodape.Text = "A área de transferência está ocupada. Tente de novo."; } }
        void Excluir(bool deVez) { List<string> l = Caminhos(); if (l.Count > 0 && A.Pasta != PC) Desfeitos.Excluir(hwnd, l, deVez || A.Pasta == LIXO, Atualizar); }
        // Uma imagem ou um texto copiado vira um arquivo
        void ColarConteudo()
        {
            string onde = A.Pasta, p = null; if (Clipboard.ContainsImage()) { BitmapSource b = Clipboard.GetImage(); if (b == null) return; p = Casca.Livre(onde, "Imagem colada", ".png"); PngBitmapEncoder e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); try { using (FileStream f = File.Create(p)) e.Save(f); } catch (Exception x) { rodape.Text = "Não consegui colar aqui: " + x.Message; return; } }
            else if (Clipboard.ContainsText()) { p = Casca.Livre(onde, "Texto colado", ".txt"); try { File.WriteAllText(p, Clipboard.GetText()); } catch (Exception x) { rodape.Text = "Não consegui colar aqui: " + x.Message; return; } } if (p == null) return; Desfeitos.Criou(hwnd, p); escolher = p; Carregar(false);
        }
        void Renomear() { List<ItemArq> s = vit.Sel; if (s.Count != 1 || A.Pasta == PC || A.Pasta == LIXO || s[0].Fora) return; ItemArq i = s[0]; Perguntar("Renomear", i.Nome, i.Pasta ? i.Nome.Length : System.IO.Path.GetFileNameWithoutExtension(i.Nome).Length, delegate(string n) { if (n == i.Nome) return; escolher = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(i.Caminho), n); Desfeitos.Renomear(hwnd, i.Caminho, n, Atualizar); }); }
        void CriarPasta() { if (!Real) return; string onde = A.Pasta; Perguntar("Nova pasta", "Nova pasta", 10, delegate(string n) { try { string p = System.IO.Path.Combine(onde, n); if (Directory.Exists(p) || File.Exists(p)) { rodape.Text = "Já existe um item com esse nome."; return; } Directory.CreateDirectory(p); Desfeitos.Criou(hwnd, p); escolher = p; Carregar(false); } catch (Exception e) { rodape.Text = "Não consegui criar a pasta: " + e.Message; } }); }
        void Perguntar(string titulo, string valor, int sel, Action<string> pronto, bool senha = false)
        {
            StackPanel s = new StackPanel(); s.Margin = new Thickness(20); s.Children.Add(Ui.Titulo(titulo, 0)); TextBox t; Border b = Ui.Busca("Nome", out t); t.Text = valor; PasswordBox pw = null; if (senha) { pw = new PasswordBox(); pw.Background = Brushes.Transparent; pw.BorderThickness = new Thickness(0); pw.Foreground = Tema.B(Tema.Tinta); pw.CaretBrush = Tema.B(Tema.Ac); pw.FontSize = 14; pw.VerticalContentAlignment = VerticalAlignment.Center; pw.Padding = new Thickness(14, 0, 14, 0); b.Child = pw; } Control campo = senha ? (Control)pw : t; s.Children.Add(b); TextBlock er = Ui.Nota(""); s.Children.Add(er); StackPanel f = new StackPanel(); f.Orientation = Orientation.Horizontal; f.HorizontalAlignment = HorizontalAlignment.Right; Action some = delegate { camada.Visibility = Visibility.Collapsed; camada.Child = null; vit.Focus(); }; Action ok = delegate { string n = senha ? pw.Password : t.Text.Trim(); if (senha && n == "") return; if (!senha && !Disco.NomeValido(n)) { er.Text = "Esse nome não pode ter \\ / : * ? \" < > |"; return; } some(); pronto(n); }; f.Children.Add(Ui.Ficha("Cancelar", false, some)); f.Children.Add(Ui.Ficha(senha ? "Extrair" : "Salvar", true, ok)); s.Children.Add(f);
            campo.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; ok(); } else if (e.Key == Key.Escape) { e.Handled = true; some(); } }; Border c = new Border(); c.Width = 400; c.CornerRadius = new CornerRadius(20); c.Background = Tema.B(Tema.Fundo); c.HorizontalAlignment = HorizontalAlignment.Center; c.VerticalAlignment = VerticalAlignment.Center; c.Child = s; camada.Child = c; camada.Visibility = Visibility.Visible; camada.Opacity = 0; Anim.Para(camada, OpacityProperty, 1, .25, true, null); campo.Loaded += delegate { campo.Focus(); if (!senha) t.Select(0, Math.Min(sel, t.Text.Length)); };
        }
        void Teclas(object s, KeyEventArgs e)
        {
            if (camada.Visibility == Visibility.Visible) { if (visor != null) visor(e); return; } bool c = (Keyboard.Modifiers & ModifierKeys.Control) != 0, sh = (Keyboard.Modifiers & ModifierKeys.Shift) != 0, alt = (Keyboard.Modifiers & ModifierKeys.Alt) != 0; Key k = e.Key == Key.System ? e.SystemKey : e.Key; bool texto = Keyboard.FocusedElement is TextBox; Action a = null; if (TeclaNova(k, c, sh, alt, texto)) { e.Handled = true; return; }
            if (alt && k == Key.Left) a = delegate { Historico(true); }; else if (alt && k == Key.Right) a = delegate { Historico(false); }; else if (alt && k == Key.Up) a = Acima; else if (c && k == Key.T) a = delegate { NovaAba(PC); }; else if (c && k == Key.W) a = delegate { FecharAba(qual); }; else if (c && k == Key.Tab) a = delegate { qual = (qual + 1) % abas.Count; Abas(); Carregar(true); }; else if (c && k == Key.L) a = DigitarCaminho; else if (c && k == Key.F) a = delegate { busca.Focus(); }; else if (c && Tema.C.ArqZoom && (k == Key.OemPlus || k == Key.Add)) a = delegate { Crescer(1); }; else if (c && Tema.C.ArqZoom && (k == Key.OemMinus || k == Key.Subtract)) a = delegate { Crescer(-1); }; else if (c && Tema.C.ArqZoom && (k == Key.D0 || k == Key.NumPad0)) a = delegate { Crescer(0); }; else if (k == Key.F5) a = delegate { Carregar(false); };
            else if (texto) { if (k == Key.Escape && busca.IsKeyboardFocused) a = delegate { busca.Text = ""; vit.Focus(); }; else if (k == Key.Down && busca.IsKeyboardFocused) a = delegate { vit.Focus(); vit.Escolher(0); }; }
            else if (c && sh && k == Key.N) a = CriarPasta; else if (c && k == Key.C) a = delegate { Copiar(false); }; else if (c && k == Key.X) a = delegate { Copiar(true); }; else if (c && k == Key.V) a = Colar; else if (c && k == Key.A) a = delegate { vit.SelTudo(true); }; else if (k == Key.Delete) a = delegate { Excluir(sh); }; else if (k == Key.F2) a = Renomear; else if (k == Key.Back) a = delegate { Historico(true); }; else if (k == Key.Enter) a = delegate { foreach (ItemArq i in vit.Sel) { AbrirItem(i); if (i.Pasta) break; } }; else if (k == Key.Left || k == Key.Right || k == Key.Up || k == Key.Down || k == Key.PageUp || k == Key.PageDown || k == Key.Home || k == Key.End) a = delegate { vit.Andar(k, sh); };
            if (a != null) { e.Handled = true; a(); }
        }
    }

    // Opcoes do Explorador original do Windows, guardadas no registro do usuario
    public static class Original
    {
        const string AV = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", EX = @"Software\Microsoft\Windows\CurrentVersion\Explorer", PE = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        // nome, chave, valor, ligado, desligado, padrao quando ausente
        public static readonly object[][] Opcoes = { new object[] { "Tema escuro nas janelas do Windows", PE, "AppsUseLightTheme", 0, 1, 1 }, new object[] { "Transparência do Windows", PE, "EnableTransparency", 1, 0, 1 }, new object[] { "Mostrar extensões dos arquivos", AV, "HideFileExt", 0, 1, 1 }, new object[] { "Mostrar itens ocultos", AV, "Hidden", 1, 2, 2 }, new object[] { "Abrir em Este Computador", AV, "LaunchTo", 1, 2, 2 }, new object[] { "Faixa de botões recolhida", EX + @"\Ribbon", "MinimizedStateTabletModeOff", 1, 0, 0 }, new object[] { "Arquivos recentes no Acesso rápido", EX, "ShowRecent", 1, 0, 1 }, new object[] { "Pastas frequentes no Acesso rápido", EX, "ShowFrequent", 1, 0, 1 }, new object[] { "Caixas de seleção nos itens", AV, "AutoCheckSelect", 1, 0, 0 }, new object[] { "Barra de status", AV, "ShowStatusBar", 1, 0, 1 }, new object[] { "Painel lateral acompanha a pasta aberta", AV, "NavPaneExpandToCurrentFolder", 1, 0, 0 }, new object[] { "Caminho completo no título", EX + @"\CabinetState", "FullPath", 1, 0, 0 } };
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, string l, uint f, uint ms, out IntPtr r);
        public static bool Ligada(object[] o) { try { using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey((string)o[1])) { object v = k == null ? null : k.GetValue((string)o[2]); return (v is int ? (int)v : (int)o[5]) == (int)o[3]; } } catch (Exception) { return false; } }
        public static void Mudar(object[] o, bool sim) { try { using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey((string)o[1])) k.SetValue((string)o[2], sim ? (int)o[3] : (int)o[4], Microsoft.Win32.RegistryValueKind.DWord); bool tema = (string)o[1] == PE; ThreadPool.QueueUserWorkItem(delegate { IntPtr r; SendMessageTimeout(new IntPtr(0xFFFF), 0x1A, IntPtr.Zero, tema ? "ImmersiveColorSet" : "ShellState", 2, 400, out r); if (!tema) Disco.Avisar(); }); } catch (Exception e) { Registro.Erro("opcao do explorador", e); } }
    }
}
