// Mais recursos do explorador novo: colunas, grupos, filtros, painel de detalhes, arvore de pastas, Lixeira, renomear varios e os menus.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BarraLateral
{
    public partial class Arquivos
    {
        const string LIXO = Casca.LIXO; Border colunas, painel; ColumnDefinition colPainel; int vezPainel; string ditoPainel; static readonly CultureInfo BR = CultureInfo.GetCultureInfo("pt-BR");
        // Uma pasta de verdade, onde da para criar, colar e renomear
        bool Real { get { return A.Pasta != PC && !Casca.Especial(A.Pasta); } }

        // ---------- Colunas da lista ----------
        void Colunas()
        {
            if (colunas == null) return; bool ve = Tema.C.ArqLista && A.Pasta != PC; colunas.Visibility = ve ? Visibility.Visible : Visibility.Collapsed; if (!ve) return; Grid g = new Grid(); g.Margin = new Thickness(10, 0, 12, 0); foreach (double c in new[] { -1, Vitrine.LARGS[0], Vitrine.LARGS[1], Vitrine.LARGS[2] }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = c < 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(c) });
            string[] n = { "Nome", A.Pasta == LIXO ? "Excluído em" : "Data", A.Pasta == LIXO || A.Pasta == Casca.RECENTES || buscando ? "Pasta" : "Tipo", "Tamanho" }; int[] o = { 0, 1, 3, 2 }; for (int i = 0; i < 4; i++) { int k = o[i]; bool eu = Tema.C.ArqOrdem == k; TextBlock t = Ui.Rotulo(n[i] + (eu ? (Tema.C.ArqInverso ? "  ↓" : "  ↑") : ""), 13); t.HorizontalAlignment = i == 3 ? HorizontalAlignment.Right : HorizontalAlignment.Left; t.Margin = new Thickness(i == 0 ? 6 : 0, 0, 0, 0); Botao b = new Botao(t, null, delegate { Ordem(k); }); b.Height = 26; b.CornerRadius = new CornerRadius(8); b.Tom(eu ? Tema.Ac : Tema.Fraca); Grid.SetColumn(b, i); g.Children.Add(b); } colunas.Child = g;
        }
        void Ordem(int k) { Config c = Tema.C; if (c.ArqOrdem == k) c.ArqInverso = !c.ArqInverso; else { c.ArqOrdem = k; c.ArqInverso = false; } c.Salvar(); Colunas(); Carregar(false); }

        // ---------- Grupos ----------
        static readonly string[] GRUPOS = { "Sem grupos", "Tipo", "Data", "Tamanho", "Primeira letra" };
        static void Agrupar(List<ItemArq> l, int modo)
        {
            DateTime hoje = DateTime.Today; foreach (ItemArq i in l)
            {
                i.Grupo = null; i.Ordem = 0; if (modo == 0) continue; if (modo != 2 && modo != 4 && i.Pasta) { i.Grupo = "Pastas"; i.Ordem = -1; continue; }
                if (modo == 1) i.Grupo = Casca.Tipo(i); else if (modo == 2) { double d = (hoje - i.Data.Date).TotalDays; string[] n = { "Hoje", "Ontem", "Esta semana", "Este mês", "Este ano", "Mais antigos" }; i.Ordem = d <= 0 ? 0 : d <= 1 ? 1 : d < 7 ? 2 : i.Data.Year == hoje.Year && i.Data.Month == hoje.Month ? 3 : i.Data.Year == hoje.Year ? 4 : 5; i.Grupo = n[i.Ordem]; }
                else if (modo == 3) { string[] n = { "Mais de 1 GB", "De 100 MB a 1 GB", "De 10 a 100 MB", "De 1 a 10 MB", "Menos de 1 MB", "Vazios" }; long t = i.Tam; i.Ordem = t >= 1L << 30 ? 0 : t >= 100L << 20 ? 1 : t >= 10L << 20 ? 2 : t >= 1L << 20 ? 3 : t > 0 ? 4 : 5; i.Grupo = n[i.Ordem]; }
                else { string s = i.Nome.Length == 0 ? "#" : i.Nome.Substring(0, 1).Normalize(NormalizationForm.FormD).Substring(0, 1).ToUpperInvariant(); i.Grupo = char.IsLetter(s[0]) ? s : "#"; }
            }
        }

        // ---------- Busca com filtros ----------
        static readonly Dictionary<string, string[]> TIPOS = new Dictionary<string, string[]> {
            { "imagem", new[] { ".jpg", ".jpeg", ".jfif", ".png", ".bmp", ".gif", ".tif", ".tiff", ".webp", ".heic", ".ico", ".svg", ".psd", ".raw", ".avif" } }, { "video", new[] { ".mp4", ".mkv", ".avi", ".mov", ".webm", ".wmv", ".m4v", ".mpg", ".mpeg", ".flv", ".3gp", ".ts" } }, { "musica", new[] { ".mp3", ".flac", ".wav", ".ogg", ".m4a", ".aac", ".wma", ".opus", ".mid" } },
            { "documento", new[] { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".rtf", ".odt", ".ods", ".csv", ".md", ".epub" } }, { "programa", new[] { ".exe", ".msi", ".bat", ".cmd", ".ps1", ".lnk", ".appx", ".msix" } }, { "compactado", new[] { ".zip", ".rar", ".7z", ".tar", ".gz", ".iso", ".cab" } } };
        // "foto tipo:imagem data:semana tamanho:grande". O que nao for filtro e procurado no nome
        class Procura
        {
            public string Nome = "", Tipo; public DateTime Desde = DateTime.MinValue; public long Min = -1, Max = -1; public bool Pastas;
            public bool Vazia { get { return Nome == "" && Tipo == null && !Pastas && Min < 0 && Max < 0 && Desde == DateTime.MinValue; } }
            public Procura(string s)
            {
                List<string> n = new List<string>(); foreach (string p in s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int i = p.IndexOf(':'); string k = i < 0 ? "" : Simples(p.Substring(0, i)), v = i < 0 ? "" : Simples(p.Substring(i + 1)); if (v == "") { n.Add(p); continue; }
                    if (k == "tipo") { if (v.StartsWith("pasta")) Pastas = true; else Tipo = TIPOS.ContainsKey(v) ? v : TIPOS.ContainsKey(v.TrimEnd('s')) ? v.TrimEnd('s') : v == "imagens" ? "imagem" : v.StartsWith("foto") ? "imagem" : "." + v.TrimStart('.'); }
                    else if (k == "data") { DateTime h = DateTime.Today; int a; Desde = v == "hoje" ? h : v == "ontem" ? h.AddDays(-1) : v == "semana" ? h.AddDays(-7) : v == "mes" ? h.AddMonths(-1) : v == "ano" ? h.AddYears(-1) : int.TryParse(v, out a) && a > 1970 && a < 2200 ? new DateTime(a, 1, 1) : DateTime.MinValue; }
                    else if (k == "tamanho") { if (v == "grande") Min = 100L << 20; else if (v == "medio") { Min = 1L << 20; Max = 100L << 20; } else if (v == "pequeno") Max = 1L << 20; else { long b = Bytes(v.TrimStart('>', '<')); if (v[0] == '<') Max = b; else Min = b; } } else n.Add(p);
                }
                Nome = string.Join(" ", n.ToArray());
            }
            static long Bytes(string v) { long m = 1; foreach (KeyValuePair<string, int> u in new Dictionary<string, int> { { "kb", 10 }, { "mb", 20 }, { "gb", 30 } }) if (v.EndsWith(u.Key)) { m = 1L << u.Value; v = v.Substring(0, v.Length - 2); } double d; return double.TryParse(v.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out d) ? (long)(d * m) : 0; }
            static string Simples(string s) { StringBuilder b = new StringBuilder(); foreach (char c in s.ToLowerInvariant().Normalize(NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(c); return b.ToString(); }
            public bool Serve(string nome, bool pasta, string ext, long tam, DateTime data)
            {
                if (Pastas && !pasta) return false; if (Tipo != null && (pasta || (Tipo[0] == '.' ? ext != Tipo : Array.IndexOf(TIPOS[Tipo], ext) < 0))) return false; if ((Min >= 0 || Max >= 0) && pasta || Min >= 0 && tam < Min || Max >= 0 && tam > Max) return false; if (data < Desde) return false;
                return Nome == "" || BR.CompareInfo.IndexOf(nome, Nome, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
            }
        }
        void MenuFiltros()
        {
            POINT q; NatJ.GetCursorPos(out q); Func<string, string, string, Opcao> f = delegate(string nome, string chave, string valor) { bool tem = busca.Text.IndexOf(chave + valor, StringComparison.OrdinalIgnoreCase) >= 0; return new Opcao(nome, tem ? "certo" : null, delegate { List<string> p = new List<string>(busca.Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)); p.RemoveAll(delegate(string x) { return x.StartsWith(chave, StringComparison.OrdinalIgnoreCase); }); if (!tem) p.Add(chave + valor); busca.Text = string.Join(" ", p.ToArray()); busca.Focus(); busca.CaretIndex = busca.Text.Length; }); };
            MenuModerno.Mostrar(q.X, q.Y, new List<Opcao> { new Opcao("Tipo", "folder", null) { Filhos = new List<Opcao> { f("Imagens", "tipo:", "imagem"), f("Vídeos", "tipo:", "video"), f("Músicas", "tipo:", "musica"), f("Documentos", "tipo:", "documento"), f("Programas", "tipo:", "programa"), f("Compactados", "tipo:", "compactado"), f("Só pastas", "tipo:", "pasta") } }, new Opcao("Quando mudou", "cal", null) { Filhos = new List<Opcao> { f("Hoje", "data:", "hoje"), f("Última semana", "data:", "semana"), f("Último mês", "data:", "mês"), f("Último ano", "data:", "ano") } }, new Opcao("Tamanho", "disco", null) { Filhos = new List<Opcao> { f("Grandes, mais de 100 MB", "tamanho:", "grande"), f("Médios", "tamanho:", "médio"), f("Pequenos, menos de 1 MB", "tamanho:", "pequeno") } }, new Opcao(null, null, null), new Opcao("Buscar nas subpastas", "lupa", BuscarFundo) { Tecla = "Enter" }, new Opcao("Limpar a busca", "x", delegate { busca.Text = ""; }) });
        }

        // ---------- Painel de detalhes ----------
        void Painel() { Tema.C.ArqPainel = !Tema.C.ArqPainel; Tema.C.Salvar(); Paineis(); }
        void Paineis() { bool v = Tema.C.ArqPainel; colPainel.Width = new GridLength(v ? 270 : 0); painel.Visibility = v ? Visibility.Visible : Visibility.Collapsed; ditoPainel = null; Detalhar(); }
        void Detalhar()
        {
            if (painel == null || !Tema.C.ArqPainel) { vezPainel++; return; } List<ItemArq> s = vit.Sel; string marca = string.Join("|", s.ConvertAll(delegate(ItemArq x) { return x.Caminho + x.Tam; }).ToArray()) + A.Pasta + (s.Count == 0 ? "|" + vit.Itens.Count : ""); if (marca == ditoPainel) return; ditoPainel = marca; int eu = ++vezPainel; StackPanel p = new StackPanel(); p.Margin = new Thickness(16);
            ScrollViewer r = new ScrollViewer(); r.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden; r.Focusable = false; r.Content = p; painel.Child = r; if (s.Count != 1)
            {
                TextBlock t = Ui.Texto(s.Count == 0 ? Nome(A.Pasta) : s.Count + " itens selecionados", 17, Tema.Tinta, true); p.Children.Add(t); if (s.Count == 0) { p.Children.Add(Ui.Nota(vit.Itens.Count + (vit.Itens.Count == 1 ? " item. " : " itens. ") + "Escolha um arquivo para ver os detalhes dele aqui.")); return; } List<string> l = Caminhos(); Somar(p, l, eu); return;
            }
            ItemArq i = s[0]; Image im = new Image(); im.MaxHeight = 210; im.Stretch = Stretch.Uniform; im.StretchDirection = StretchDirection.DownOnly; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); im.Source = i.Img; im.Margin = new Thickness(0, 0, 0, 14); p.Children.Add(im); p.Children.Add(Ui.Texto(i.Nome, 16, Tema.Tinta, true)); p.Children.Add(Ui.Nota(i.Fora ? "Aberto pelo Windows" : Casca.Tipo(i))); if (i.Fora) return; TextBlock mais = Ui.Texto("", 14, Tema.Fraca, false); mais.LineHeight = 23; p.Children.Add(mais); bool lixo = A.Pasta == LIXO; string arq = i.Caminho;
            if (i.Pasta) { if (arq.Length > 3) Somar(p, new List<string> { arq }, eu); }
            Border tx = new Border(); tx.Visibility = Visibility.Collapsed; tx.CornerRadius = new CornerRadius(10); tx.Background = Tema.B(Tema.Pilula); tx.Padding = new Thickness(10); tx.Margin = new Thickness(0, 12, 0, 0); TextBlock txt = Ui.Texto("", 12.5, Tema.Tinta, false); txt.FontFamily = new FontFamily("Consolas"); txt.MaxHeight = 330; tx.Child = txt; p.Children.Add(tx);
            Thread th = new Thread(delegate()
            {
                Thread.Sleep(90); if (eu != vezPainel) return; StringBuilder d = new StringBuilder(); string corpo = null; BitmapSource b = null; try
                {
                    FileSystemInfo f = i.Pasta ? (FileSystemInfo)new DirectoryInfo(arq) : new FileInfo(arq); if (!i.Pasta) d.AppendLine("Tamanho: " + Disco.Tamanho(((FileInfo)f).Length)); if (arq.Length > 3) { d.AppendLine((lixo ? "Excluído: " + i.Data.ToString("dd/MM/yyyy HH:mm") : "Modificado: " + f.LastWriteTime.ToString("dd/MM/yyyy HH:mm"))); d.AppendLine("Criado: " + f.CreationTime.ToString("dd/MM/yyyy HH:mm")); } else { DriveInfo u = new DriveInfo(arq); if (u.IsReady) { d.AppendLine("Livre: " + Disco.Tamanho(u.AvailableFreeSpace)); d.AppendLine("Total: " + Disco.Tamanho(u.TotalSize)); d.AppendLine("Formato: " + u.DriveFormat); } }
                    if (i.Origem != null) d.AppendLine("Estava em: " + i.Origem); if (!i.Pasta) { if (FOTOS.Contains(i.Ext)) try { using (FileStream q = new FileStream(arq, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { BitmapFrame z = BitmapDecoder.Create(q, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0]; d.AppendLine("Dimensões: " + z.PixelWidth + " x " + z.PixelHeight); } } catch (Exception) { } corpo = Trecho(arq, i.Ext); }
                    b = Apps.Miniatura(arq, 256, i.Pasta);
                }
                catch (Exception) { }
                Dispatcher.BeginInvoke(new Action(delegate { if (eu != vezPainel) return; mais.Text = d.ToString().TrimEnd(); if (b != null) im.Source = b; if (corpo != null) { txt.Text = corpo; tx.Visibility = Visibility.Visible; } }));
            }); th.SetApartmentState(ApartmentState.STA); th.IsBackground = true; th.Priority = ThreadPriority.BelowNormal; th.Start();
            if (!i.Pasta) { Botao h = Ui.Linha(Icones.Traco("certo", 17), "Calcular o SHA-256", null); h.Margin = new Thickness(0, 12, 0, 0); h.Clique = delegate { h.Clique = null; TextBlock v = Ui.Nota("Calculando..."); p.Children.Insert(p.Children.IndexOf(h) + 1, v); Apps.Fora(delegate { string x; try { using (FileStream f = new FileStream(arq, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) using (SHA256 a = SHA256.Create()) x = BitConverter.ToString(a.ComputeHash(f)).Replace("-", "").ToLowerInvariant(); } catch (Exception e) { x = null; Registro.Erro("sha", e); } Dispatcher.BeginInvoke(new Action(delegate { v.Text = x == null ? "Não consegui ler o arquivo." : x + "\nCopiado."; if (x != null) try { Clipboard.SetText(x); } catch (COMException) { } })); }); }; p.Children.Add(h); }
        }
        static readonly HashSet<string> TEXTOS = new HashSet<string> { ".txt", ".md", ".log", ".ini", ".cfg", ".json", ".xml", ".csv", ".html", ".htm", ".css", ".js", ".ts", ".cs", ".py", ".bat", ".cmd", ".ps1", ".sh", ".yml", ".yaml", ".c", ".cpp", ".h", ".java", ".lua", ".sql", ".srt", ".reg", ".toml", ".url" };
        static string Trecho(string arq, string ext) { if (!TEXTOS.Contains(ext)) return null; using (FileStream f = new FileStream(arq, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { byte[] b = new byte[4096]; int n = f.Read(b, 0, b.Length); if (n == 0) return "(vazio)"; string s; try { using (StreamReader r = new StreamReader(new MemoryStream(b, 0, n), new UTF8Encoding(false, n < b.Length), true)) s = r.ReadToEnd(); } catch (DecoderFallbackException) { s = Encoding.Default.GetString(b, 0, n); } return s.Replace("\t", "  ").Replace('\0', ' '); } }
        // Soma pastas inteiras em segundo plano, e para assim que a selecao muda
        void Somar(StackPanel p, List<string> l, int eu)
        {
            TextBlock t = Ui.Nota("Somando..."); p.Children.Add(t); Thread th = new Thread(delegate()
            {
                long tam = 0; int arqs = 0, pastas = 0; DateTime mostra = DateTime.Now.AddMilliseconds(300); Stack<string> f = new Stack<string>(); foreach (string x in l) if (Directory.Exists(x)) f.Push(x); else try { tam += new FileInfo(x).Length; arqs++; } catch (Exception) { }
                Action<bool> diz = delegate(bool fim) { long a = tam; int b = arqs, c = pastas; Dispatcher.BeginInvoke(new Action(delegate { if (eu == vezPainel) t.Text = Disco.Tamanho(a) + (fim ? "" : "...") + "\n" + b.ToString("N0", BR) + (b == 1 ? " arquivo" : " arquivos") + (c > 0 ? " em " + c.ToString("N0", BR) + (c == 1 ? " pasta" : " pastas") : ""); })); };
                while (f.Count > 0) { if (eu != vezPainel) return; try { foreach (FileSystemInfo x in new DirectoryInfo(f.Pop()).EnumerateFileSystemInfos()) { FileInfo a = x as FileInfo; if (a != null) { arqs++; tam += a.Length; } else if ((x.Attributes & FileAttributes.ReparsePoint) == 0) { pastas++; f.Push(x.FullName); } } } catch (Exception) { } if (DateTime.Now > mostra) { mostra = DateTime.Now.AddMilliseconds(300); diz(false); } } diz(true);
            }); th.IsBackground = true; th.Priority = ThreadPriority.Lowest; th.Start();
        }

        // ---------- Lateral: arvore e soltar arquivos ----------
        void Receber(FrameworkElement b, string p)
        {
            bool lixo = p == LIXO; if (p == PC || Casca.Especial(p) && !lixo) return; b.AllowDrop = true; Border f = b as Border; Brush antes = null;
            b.DragOver += delegate(object s, DragEventArgs e) { e.Handled = true; e.Effects = !e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.None : lixo || Mover(e, p) ? DragDropEffects.Move : DragDropEffects.Copy; if (f != null && antes == null) { antes = f.Background; f.Background = Tema.B(Tema.Mix(Tema.Ac, 30, Tema.Fundo)); } }; Action solta = delegate { if (f != null && antes != null) { f.Background = antes; antes = null; } }; b.DragLeave += delegate { solta(); };
            b.Drop += delegate(object s, DragEventArgs e) { e.Handled = true; solta(); string[] l = e.Data.GetData(DataFormats.FileDrop) as string[]; if (l == null) return; if (lixo) Desfeitos.Excluir(hwnd, l, false, Atualizar); else Soltar(l, p, Mover(e, p)); };
        }
        void Soltar(string[] l, string p, bool m) { if (m && Array.TrueForAll(l, delegate(string x) { return string.Equals(System.IO.Path.GetDirectoryName(x.TrimEnd('\\')), p.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) || string.Equals(x.TrimEnd('\\'), p.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); })) return; Desfeitos.Colar(hwnd, l, p, m, Atualizar); }
        static readonly HashSet<string> abertos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // A setinha que mostra as subpastas ali mesmo
        void Ramo(Panel onde, Botao b, string p, int nivel)
        {
            if (p == PC || Casca.Especial(p)) { onde.Children.Add(b); return; } StackPanel sub = new StackPanel(); Grid g = new Grid(); g.Children.Add(b); FrameworkElement s = Icones.Traco("vai", 11); RotateTransform gira = new RotateTransform(0); s.RenderTransformOrigin = new Point(.5, .5); s.RenderTransform = gira; Botao q = null; Action<bool> abre = null; bool ab = false;
            abre = delegate(bool sim) { ab = sim; gira.Angle = sim ? 90 : 0; if (!sim) { abertos.Remove(p); sub.Children.Clear(); return; } abertos.Add(p); ThreadPool.QueueUserWorkItem(delegate { List<string> l = new List<string>(); try { foreach (DirectoryInfo d in new DirectoryInfo(p).EnumerateDirectories()) { if ((d.Attributes & FileAttributes.Hidden) != 0 && !Tema.C.ArqOcultos || (d.Attributes & (FileAttributes.System | FileAttributes.Hidden)) == (FileAttributes.System | FileAttributes.Hidden)) continue; l.Add(d.FullName); if (l.Count >= 300) break; } } catch (Exception) { } l.Sort(StrCmpLogicalW); Dispatcher.BeginInvoke(new Action(delegate { if (!ab) return; sub.Children.Clear(); foreach (string x in l) { string z = x; Botao f = Ui.Linha(Icones.Traco("folder", 14), Nome(z), delegate { Ir(z); }); f.Height = 30; ((FrameworkElement)f.Child).Margin = new Thickness(18 + nivel * 12, 0, 26, 0); Clicado(f, z, null); Ramo(sub, f, z, nivel + 1); } if (l.Count == 0) { TextBlock n = Ui.Texto("Sem subpastas", 12.5, Tema.Apagada, false); n.Margin = new Thickness(30 + nivel * 12, 2, 0, 4); sub.Children.Add(n); } })); }); };
            q = new Botao(s, null, delegate { abre(!ab); }); q.Width = q.Height = 22; q.HorizontalAlignment = HorizontalAlignment.Right; bool raiz = p.Length <= 3; q.VerticalAlignment = raiz ? VerticalAlignment.Top : VerticalAlignment.Center; q.Margin = new Thickness(0, raiz ? 5 : 0, 4, 0); q.Tom(Tema.Apagada); System.Windows.Automation.AutomationProperties.SetName(q, "Mostrar subpastas"); g.Children.Add(q); onde.Children.Add(g); onde.Children.Add(sub); if (nivel < 6 && abertos.Contains(p)) abre(true);
        }
        void Clicado(Botao b, string p, Action tirar)
        {
            Receber(b, p); b.Meio = delegate { NovaAba(p); }; b.Direito = delegate
            {
                POINT q; NatJ.GetCursorPos(out q); List<Opcao> l = new List<Opcao> { new Opcao("Abrir em nova aba", "plus", delegate { NovaAba(p); }), new Opcao("Abrir em outra janela", "janela", delegate { Outra(p, false); }) }; if (p == LIXO) l.Add(new Opcao("Esvaziar a Lixeira", "lixo", Esvaziar) { Perigo = true }); if (p == Casca.REDE) l.Add(new Opcao("Conectar uma pasta da rede", "plus", MapearRede));
                bool disco = p.Length == 3 && p[1] == ':'; if (disco) try { if (new DriveInfo(p).DriveType == DriveType.Removable) l.Add(new Opcao("Ejetar", "up", delegate { Casca.Ejetar(p); })); } catch (Exception) { } if (tirar != null) l.Add(new Opcao("Tirar dos favoritos", "x", tirar)); if (p != PC && !Casca.Especial(p)) { l.Add(new Opcao("Propriedades", "gear", delegate { Disco.Propriedades(hwnd, p); })); l.Add(new Opcao("Mais opções", "mais", delegate { MenuCompleto(q.X, q.Y, System.IO.Path.GetDirectoryName(p) ?? p, new List<string> { p }); })); } MenuModerno.Mostrar(q.X, q.Y, l);
            };
        }
        static void MapearRede() { Apps.Fora(delegate { try { using (System.Diagnostics.Process.Start(Sistema.Do("rundll32.exe"), "shell32.dll,SHHelpShortcuts_RunDLL Connect")) { } } catch (Exception e) { Registro.Erro("conectar rede", e); } }); }
        void Esvaziar() { Casca.Esvaziar(hwnd, delegate { Atualizar(); }); }

        // ---------- Janelas e abas ----------
        static Arquivos Outra(string p, bool ladoALado, Arquivos eu = null)
        {
            Arquivos n = new Arquivos(p); if (ladoALado && eu != null) { Rect a = SystemParameters.WorkArea; eu.WindowState = WindowState.Normal; n.WindowStartupLocation = WindowStartupLocation.Manual; eu.Left = a.Left; eu.Top = n.Top = a.Top; eu.Width = n.Width = Math.Max(eu.MinWidth, a.Width / 2); eu.Height = n.Height = a.Height; n.Left = a.Right - n.Width; } n.Show(); n.Activate(); return n;
        }
        void Lembrar() { if (!Tema.C.ArqLembrar) return; Tema.C.ArqAbas = abas.ConvertAll(delegate(Aba a) { return a.Pasta; }); Tema.C.Salvar(); }
        void Relembrar() { List<string> l = Tema.C.ArqAbas; if (!Tema.C.ArqLembrar || l == null) return; l = l.FindAll(delegate(string p) { return p == PC || p == LIXO || p == Casca.RECENTES || p != null && !p.StartsWith("\\\\") && Directory.Exists(p); }); if (l.Count == 0) return; abas.Clear(); foreach (string p in l) abas.Add(new Aba { Pasta = p }); qual = 0; }

        // ---------- Acoes novas ----------
        void Desfazer(bool volta) { string n = Desfeitos.Nome(volta); if (n == null) { Avisar(volta ? "Nada para desfazer." : "Nada para refazer."); return; } if (Desfeitos.Fazer(volta, delegate { Dispatcher.BeginInvoke(new Action(delegate { Carregar(false); Avisar((volta ? "Desfeito: " : "Refeito: ") + n + "."); })); })) rodape.Text = (volta ? "Desfazendo: " : "Refazendo: ") + n + "..."; }
        void RenomearVarios()
        {
            List<ItemArq> s = vit.Sel; if (s.Count < 2) return; string b = System.IO.Path.GetFileNameWithoutExtension(s[0].Nome); Perguntar("Renomear " + s.Count + " itens", b, b.Length, delegate(string n)
            {
                List<string[]> l = new List<string[]>(); HashSet<string> meus = new HashSet<string>(StringComparer.OrdinalIgnoreCase), usados = new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach (ItemArq i in s) meus.Add(i.Caminho); int k = 1; foreach (ItemArq i in s) { string p; do p = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(i.Caminho), n + " (" + k++ + ")" + (i.Pasta ? "" : System.IO.Path.GetExtension(i.Nome))); while (!usados.Add(p) || (File.Exists(p) || Directory.Exists(p)) && !meus.Contains(p)); l.Add(new[] { i.Caminho, p }); }
                rodape.Text = "Renomeando..."; Desfeitos.Varios(l, delegate(int feitos) { Dispatcher.BeginInvoke(new Action(delegate { Carregar(false); Avisar(feitos == l.Count ? feitos + " itens renomeados. Ctrl+Z desfaz." : feitos + " de " + l.Count + " renomeados. Os outros podem estar em uso."); })); });
            });
        }
        void Compactar()
        {
            List<string> l = Caminhos(); if (l.Count == 0 || !Real) return; string onde = A.Pasta, z = Casca.Livre(onde, l.Count == 1 ? (Directory.Exists(l[0]) ? System.IO.Path.GetFileName(l[0]) : System.IO.Path.GetFileNameWithoutExtension(l[0])) : Nome(onde).Replace(":", "").Replace("\\", ""), ".zip"); rodape.Text = "Compactando...";
            Casca.Zipar(l, z, delegate(int v) { Dispatcher.BeginInvoke(new Action(delegate { rodape.Text = "Compactando: " + v + "%"; })); }, delegate(string e) { Dispatcher.BeginInvoke(new Action(delegate { if (e == null) { Desfeitos.Criou(hwnd, z); if (A.Pasta == onde) { escolher = z; Carregar(false); } } Avisar(e == null ? "Pronto: " + System.IO.Path.GetFileName(z) : "Não consegui compactar. " + e); })); });
        }
        void CopiarPara(bool mover) { List<string> l = Caminhos(); if (l.Count == 0) return; Escolher(mover ? "Mover para" : "Copiar para", delegate(string p) { Desfeitos.Colar(hwnd, l, p, mover, Atualizar); }); }
        // Escolhe uma pasta ali mesmo, sem abrir outra janela
        void Escolher(string titulo, Action<string> pronto)
        {
            StackPanel s = new StackPanel(); s.Margin = new Thickness(20); TextBlock tt = Ui.Titulo(titulo, 0); s.Children.Add(tt); TextBlock em = Ui.Nota(""); em.TextTrimming = TextTrimming.CharacterEllipsis; s.Children.Add(em); StackPanel l = new StackPanel(); ScrollViewer r = new ScrollViewer(); r.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden; r.Height = 290; r.Content = l; s.Children.Add(r); string at = Real ? A.Pasta : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); Action some = delegate { visor = null; camada.Visibility = Visibility.Collapsed; camada.Child = null; vit.Focus(); }; Action mostra = null;
            mostra = delegate { l.Children.Clear(); em.Text = at == PC ? "Este computador" : at; r.ScrollToTop(); if (at != PC) { string pai = System.IO.Path.GetDirectoryName(at) ?? PC; Botao b = Ui.Linha(Icones.Traco("up", 16), "Pasta acima", delegate { at = pai; mostra(); }); b.Height = 34; l.Children.Add(b); } List<string> f = new List<string>(); try { if (at == PC) foreach (DriveInfo d in DriveInfo.GetDrives()) { if (d.IsReady) f.Add(d.Name); } else foreach (DirectoryInfo d in new DirectoryInfo(at).EnumerateDirectories()) if ((d.Attributes & FileAttributes.Hidden) == 0) f.Add(d.FullName); } catch (Exception) { } f.Sort(StrCmpLogicalW); if (f.Count > 400) f.RemoveRange(400, f.Count - 400); foreach (string x in f) { string z = x; Botao b = Ui.Linha(Icones.Traco("folder", 16), Nome(z), delegate { at = z; mostra(); }); b.Height = 34; l.Children.Add(b); } };
            StackPanel q = new StackPanel(); q.Orientation = Orientation.Horizontal; q.HorizontalAlignment = HorizontalAlignment.Right; q.Margin = new Thickness(0, 12, 0, 0); q.Children.Add(Ui.Ficha("Cancelar", false, some)); q.Children.Add(Ui.Ficha(titulo.Replace(" para", " aqui"), true, delegate { if (at == PC) return; string p = at; some(); pronto(p); })); s.Children.Add(q); visor = delegate(KeyEventArgs e) { if (e.Key == Key.Escape) { e.Handled = true; some(); } };
            Border c = new Border(); c.Width = 430; c.CornerRadius = new CornerRadius(20); c.Background = Tema.B(Tema.Fundo); c.HorizontalAlignment = HorizontalAlignment.Center; c.VerticalAlignment = VerticalAlignment.Center; c.Child = s; camada.Child = c; camada.Visibility = Visibility.Visible; camada.Opacity = 0; Anim.Para(camada, OpacityProperty, 1, .25, true, null); mostra();
        }
        void Atalho(string alvo, string onde) { Casca.Fio(delegate { string p = Casca.Livre(onde, Nome(alvo).Replace(":", "").Replace("\\", "") + " - Atalho", ".lnk"); Casca.Atalho(p, alvo); Dispatcher.BeginInvoke(new Action(delegate { Desfeitos.Criou(hwnd, p); if (A.Pasta == onde) escolher = p; Carregar(false); Avisar("Atalho criado" + (A.Pasta == onde ? "." : " na área de trabalho.")); })); }); }
        void Criar(Casca.Modelo m) { string onde = A.Pasta; try { string p = Casca.Criar(m, onde); Desfeitos.Criou(hwnd, p); escolher = p; Carregar(false); } catch (Exception e) { rodape.Text = "Não consegui criar o arquivo aqui: " + e.Message; } }
        void Restaurar() { List<string> l = Caminhos(); if (l.Count == 0) return; rodape.Text = "Restaurando..."; Casca.Fio(delegate { int n = 0; try { n = Casca.Restaurar(l, false); } finally { Dispatcher.BeginInvoke(new Action(delegate { Carregar(false); Avisar(n == 1 ? "1 item voltou para o lugar." : n + " itens voltaram para o lugar."); })); } }); }
        void Girar(string arq, int graus)
        {
            Apps.Fora(delegate
            {
                string tmp = arq + ".girando", er = null; try
                {
                    BitmapSource b; string e = System.IO.Path.GetExtension(arq).ToLowerInvariant(); using (FileStream f = File.OpenRead(arq)) { BitmapFrame q = BitmapDecoder.Create(f, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0]; b = q; } b = Ler2(arq, b); BitmapEncoder c = e == ".png" ? new PngBitmapEncoder() : e == ".bmp" ? (BitmapEncoder)new BmpBitmapEncoder() : new JpegBitmapEncoder { QualityLevel = 96 }; c.Frames.Add(BitmapFrame.Create(new TransformedBitmap(b, new RotateTransform(graus)))); using (FileStream f = File.Create(tmp)) c.Save(f); File.Replace(tmp, arq, null);
                }
                catch (Exception e) { er = e.Message; try { File.Delete(tmp); } catch (Exception) { } } Dispatcher.BeginInvoke(new Action(delegate { foreach (ItemArq i in tudo) if (i.Caminho == arq) { i.Img = null; i.Pediu = false; } Carregar(false); if (er != null) Avisar("Não consegui girar: " + er); }));
            });
        }
        static BitmapSource Ler2(string arq, BitmapSource b) { return Ler(arq, Math.Max(b.PixelWidth, b.PixelHeight)); }
        // O menu inteiro do Windows, com o que os outros programas acrescentaram
        void MenuCompleto(int x, int y, string pasta, List<string> l)
        {
            if (l.Count > 1) { string pai = System.IO.Path.GetDirectoryName(l[0]); l = l.FindAll(delegate(string p) { return System.IO.Path.GetDirectoryName(p) == pai; }); } Casca.Menu(x, y, pasta, l, delegate(int c) { Dispatcher.BeginInvoke(new Action(delegate { Activate(); if (c == 7) { if (vit.Sel.Count > 1) RenomearVarios(); else Renomear(); } else Carregar(false); })); });
        }

        // ---------- Menus ----------
        void MenuVer()
        {
            Config c = Tema.C; POINT q; NatJ.GetCursorPos(out q); List<Opcao> l = new List<Opcao>(), o = new List<Opcao>(), g = new List<Opcao>(), t = new List<Opcao>(); string[] n = { "Nome", "Data", "Tamanho", "Tipo" }; for (int i = 0; i < 4; i++) { int k = i; o.Add(new Opcao(n[i], c.ArqOrdem == i ? "certo" : null, delegate { Ordem(k); })); } o.Add(new Opcao("Inverter a ordem", c.ArqInverso ? "certo" : null, delegate { c.ArqInverso = !c.ArqInverso; c.Salvar(); Colunas(); Carregar(false); }));
            for (int i = 0; i < GRUPOS.Length; i++) { int k = i; g.Add(new Opcao(GRUPOS[i], c.ArqGrupo == i ? "certo" : null, delegate { c.ArqGrupo = k; c.Salvar(); Carregar(false); })); } Action<string, bool, double> tam = delegate(string nome, bool lista, double v) { t.Add(new Opcao(nome, null, delegate { c.ArqLista = lista; Aj.Mudar(lista ? "arq.linha" : "arq.bloco", v); c.Salvar(); Vista(); })); }; tam("Ícones enormes", false, 240); tam("Ícones grandes", false, 168); tam("Ícones médios", false, 112); tam("Ícones pequenos", false, 84); tam("Detalhes", true, 34); tam("Detalhes compactos", true, 26);
            l.Add(new Opcao("Modo de exibição", "dash", null) { Filhos = t }); l.Add(new Opcao("Ordenar por", "ordem", null) { Filhos = o }); l.Add(new Opcao("Agrupar por", "lista", null) { Filhos = g }); l.Add(new Opcao(null, null, null)); l.Add(new Opcao("Painel de detalhes", c.ArqPainel ? "certo" : null, Painel) { Tecla = "Alt+P" }); l.Add(new Opcao("Caixas de seleção", c.ArqCaixas ? "certo" : null, delegate { c.ArqCaixas = !c.ArqCaixas; c.Salvar(); vit.Refazer(); }));
            l.Add(new Opcao("Itens ocultos", c.ArqOcultos ? "certo" : null, delegate { c.ArqOcultos = !c.ArqOcultos; c.Salvar(); Carregar(false); })); l.Add(new Opcao("Extensões", c.ArqExtensoes ? "certo" : null, delegate { c.ArqExtensoes = !c.ArqExtensoes; c.Salvar(); vit.Refazer(); })); l.Add(new Opcao("Pastas na cor do tema", c.ArqPastaTema ? "certo" : null, delegate { c.ArqPastaTema = !c.ArqPastaTema; c.Salvar(); vit.Refazer(); }));
            l.Add(new Opcao(null, null, null)); l.Add(new Opcao("Outra janela ao lado", "janela", delegate { Outra(A.Pasta, true, this); })); l.Add(new Opcao("Personalizar o explorador", "gear", delegate { Barra b = Application.Current.MainWindow as Barra; if (b != null) Central.AbrirEm(b, 8); })); MenuModerno.Mostrar(q.X, q.Y, l);
        }
        void Vista() { bVista.Child = Icones.Traco(Tema.C.ArqLista ? "dash" : "lista", 18); vit.Lista = Tema.C.ArqLista; Colunas(); vit.Refazer(); }
        void MenuNovo() { POINT q; NatJ.GetCursorPos(out q); if (Real) MenuModerno.Mostrar(q.X, q.Y, Novos()); }
        List<Opcao> Novos() { List<Opcao> n = new List<Opcao> { new Opcao("Pasta", "pastanova", CriarPasta) { Tecla = "Ctrl+Shift+N" } }; foreach (Casca.Modelo m in Casca.Modelos()) { Casca.Modelo x = m; n.Add(new Opcao(x.Nome, "jornal", delegate { Criar(x); })); } return n; }
        void MenuDe(Point tela, ItemArq i)
        {
            List<Opcao> l = new List<Opcao>(); string p = A.Pasta; int x = (int)tela.X, y = (int)tela.Y; bool real = Real, um = vit.Sel.Count == 1; Opcao risca = new Opcao(null, null, null);
            if (p == LIXO) { if (i != null) { l.Add(new Opcao("Restaurar", "redo", Restaurar)); l.Add(new Opcao("Excluir de vez", "lixo", delegate { Excluir(true); }) { Perigo = true }); l.Add(risca); } l.Add(new Opcao("Esvaziar a Lixeira", "lixo", Esvaziar) { Perigo = true }); l.Add(new Opcao("Atualizar", "redo", delegate { Carregar(false); }) { Tecla = "F5" }); MenuModerno.Mostrar(x, y, l); return; }
            if (i != null && i.Fora) { l.Add(new Opcao("Abrir", "tocar", delegate { AbrirItem(i); })); MenuModerno.Mostrar(x, y, l); return; }
            if (i != null)
            {
                bool disco = i.Pasta && i.Caminho.Length <= 3, foto = Foto(i), solto = !disco && !Casca.Especial(i.Caminho); if (solto) { l.Add(new Opcao("Cortar", "recorte", delegate { Copiar(true); }) { Rapida = true }); l.Add(new Opcao("Copiar", "copiar", delegate { Copiar(false); }) { Rapida = true }); l.Add(new Opcao(um ? "Renomear" : "Renomear todos", "pincel", delegate { if (um) Renomear(); else RenomearVarios(); }) { Rapida = true }); if (real) l.Add(new Opcao("Compactar em .zip", "colar", Compactar) { Rapida = true }); l.Add(new Opcao("Excluir", "lixo", delegate { Excluir(false); }) { Rapida = true, Perigo = true }); }
                l.Add(new Opcao("Abrir", i.Pasta ? "folder" : "tocar", delegate { AbrirItem(i); }) { Tecla = "Enter" }); if (!i.Pasta) l.Add(new Opcao("Abrir com...", "mais", delegate { Disco.AbrirCom(i.Caminho); })); if (!real && !disco || i.Origem != null) l.Add(new Opcao("Abrir o local do arquivo", "folder", delegate { escolher = i.Caminho; Ir(System.IO.Path.GetDirectoryName(i.Caminho)); }));
                if (i.Pasta) l.Add(new Opcao("Abrir em", "janela", null) { Filhos = new List<Opcao> { new Opcao("Nova aba", "plus", delegate { NovaAba(i.Caminho); }), new Opcao("Outra janela", "janela", delegate { Outra(i.Caminho, false); }), new Opcao("Janela ao lado", "quadro", delegate { Outra(i.Caminho, true, this); }), new Opcao("Terminal", "term", delegate { Disco.Terminal(i.Caminho); }), new Opcao("Explorador original", "desk", delegate { Disco.NoOriginal(i.Caminho); }) } });
                if (disco) try { if (new DriveInfo(i.Caminho).DriveType == DriveType.Removable) l.Add(new Opcao("Ejetar", "up", delegate { Casca.Ejetar(i.Caminho); })); } catch (Exception) { }
                if (um && !i.Pasta) { if (Array.IndexOf(new[] { ".exe", ".bat", ".cmd", ".msi", ".lnk" }, i.Ext) >= 0) l.Add(new Opcao("Executar como administrador", "lock", delegate { Casca.Verbo(i.Caminho, "runas"); })); if (Casca.Tem(i.Ext, "print")) l.Add(new Opcao("Imprimir", "jornal", delegate { Casca.Verbo(i.Caminho, "print"); })); }
                if (um && Tema.C.ArqExtrair && Compactado.Serve(i)) l.Add(new Opcao("Extrair", "baixar", null) { Filhos = new List<Opcao> { new Opcao("Aqui", "baixar", delegate { Extrair(i, false); }), new Opcao("Em uma pasta nova", "pastanova", delegate { Extrair(i, true); }) } });
                if (um && foto) { List<Opcao> f = new List<Opcao>(); if (Tema.C.ArqFotos) f.Add(new Opcao("Abrir no programa padrão", "tocar", delegate { Disco.Abrir(i.Caminho); })); if (Array.IndexOf(new[] { ".jpg", ".jpeg", ".png", ".bmp" }, i.Ext) >= 0) { f.Add(new Opcao("Usar como papel de parede", "desk", delegate { Sistema.PorPapel(i.Caminho, "10/0", true); Avisar("Papel de parede do Windows trocado."); })); f.Add(new Opcao("Girar para a direita", "redo", delegate { Girar(i.Caminho, 90); })); f.Add(new Opcao("Girar para a esquerda", "volta", delegate { Girar(i.Caminho, 270); })); } if (f.Count > 0) l.Add(new Opcao("Imagem", "img", null) { Filhos = f }); }
                if (solto) { List<Opcao> e = new List<Opcao> { new Opcao("Copiar para...", "copiar", delegate { CopiarPara(false); }), new Opcao("Mover para...", "recorte", delegate { CopiarPara(true); }) }; if (um) { if (real) e.Add(new Opcao("Criar um atalho aqui", "plus", delegate { Atalho(i.Caminho, p); })); e.Add(new Opcao("Atalho na área de trabalho", "desk", delegate { Atalho(i.Caminho, Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)); })); } l.Add(new Opcao("Enviar para", "vai", null) { Filhos = e }); }
                if (i.Pasta && !Tema.C.ArqFavoritos.Contains(i.Caminho)) l.Add(new Opcao("Adicionar aos favoritos", "estrela", delegate { Tema.C.ArqFavoritos.Add(i.Caminho); Tema.C.Salvar(); Lateral(); })); l.Add(new Opcao("Copiar o caminho", "copiar", CopiarCaminho) { Tecla = "Ctrl+Shift+C" }); l.Add(risca); l.Add(new Opcao("Propriedades", "gear", delegate { Disco.Propriedades(hwnd, i.Caminho); }) { Tecla = "Alt+Enter" }); l.Add(new Opcao("Mais opções", "mais", delegate { MenuCompleto(x, y, real ? p : System.IO.Path.GetDirectoryName(i.Caminho) ?? i.Caminho, Caminhos()); }) { Tecla = "Shift+F10" });
            }
            else
            {
                if (real) { l.Add(new Opcao("Nova pasta", "pastanova", CriarPasta) { Rapida = true }); l.Add(new Opcao("Colar", "colar", Colar) { Rapida = true }); l.Add(new Opcao("Desfazer", "volta", delegate { Desfazer(true); }) { Rapida = true }); l.Add(new Opcao("Terminal aqui", "term", delegate { Disco.Terminal(p); }) { Rapida = true }); l.Add(new Opcao("Novo", "plus", null) { Filhos = Novos() }); }
                l.Add(new Opcao("Exibir, ordenar e agrupar", "ordem", MenuVer)); l.Add(new Opcao("Atualizar", "redo", delegate { Carregar(false); }) { Tecla = "F5" }); l.Add(new Opcao("Selecionar tudo", "certo", delegate { vit.SelTudo(true); }) { Tecla = "Ctrl+A" }); l.Add(new Opcao("Inverter a seleção", "redo", Inverter)); if (p == PC || p == Casca.REDE) l.Add(new Opcao("Conectar uma pasta da rede", "plus", MapearRede)); if (real || p == PC) l.Add(new Opcao("Abrir no explorador original", "desk", delegate { Disco.NoOriginal(p == PC ? "shell:MyComputerFolder" : p); })); if (real) { l.Add(risca); l.Add(new Opcao("Propriedades", "gear", delegate { Disco.Propriedades(hwnd, p); })); l.Add(new Opcao("Mais opções", "mais", delegate { MenuCompleto(x, y, p, new List<string>()); })); }
            }
            MenuModerno.Mostrar(x, y, l);
        }
        void CopiarCaminho() { List<string> l = Caminhos(); if (l.Count == 0 && Real) l.Add(A.Pasta); if (l.Count > 0) try { Clipboard.SetText(string.Join("\r\n", l.ToArray())); Avisar("Caminho copiado."); } catch (COMException) { } }
        void Inverter() { foreach (ItemArq i in vit.Itens) i.Sel = !i.Sel; vit.Escolhidos(); }

        // Letras seguidas procuram pelo comeco do nome, como no Windows
        string digitado = ""; DateTime quando;
        void Digitar(string s) { DateTime n = DateTime.Now; if ((n - quando).TotalSeconds > .9) digitado = ""; quando = n; bool repete = digitado.Length == 1 && digitado == s; if (!repete) digitado += s; int de = vit.Itens.FindIndex(delegate(ItemArq i) { return i.Sel; }); if (digitado.Length > 1) de--; for (int k = 1; k <= vit.Itens.Count; k++) { int j = (de + k + vit.Itens.Count) % vit.Itens.Count; if (BR.CompareInfo.IsPrefix(vit.Itens[j].Nome, digitado, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace)) { vit.Escolher(j); return; } } }
        protected override void OnTextInput(TextCompositionEventArgs e) { base.OnTextInput(e); if (!e.Handled && camada.Visibility != Visibility.Visible && !(Keyboard.FocusedElement is TextBox) && e.Text.Length == 1 && !char.IsControl(e.Text[0]) && (e.Text != " " || digitado != "" && (DateTime.Now - quando).TotalSeconds < .9)) { e.Handled = true; Digitar(e.Text); } }
        bool TeclaNova(Key k, bool c, bool sh, bool alt, bool texto)
        {
            Action a = null; if (alt && k == Key.P) a = Painel; else if (alt && k == Key.D || k == Key.F4 && !alt) a = DigitarCaminho; else if (k == Key.F3) a = delegate { busca.Focus(); }; else if (k == Key.F11) a = delegate { WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; }; else if (c && !sh && k == Key.N) a = delegate { Outra(A.Pasta, false); }; else if (c && sh && k == Key.Tab) a = delegate { qual = (qual + abas.Count - 1) % abas.Count; Abas(); Carregar(true); }; else if (c && k >= Key.D1 && k <= Key.D9 && k - Key.D1 < abas.Count) a = delegate { qual = k - Key.D1; Abas(); Carregar(true); };
            else if (texto) return false; else if (c && k == Key.Z) a = delegate { Desfazer(true); }; else if (c && k == Key.Y) a = delegate { Desfazer(false); }; else if (c && sh && k == Key.C) a = CopiarCaminho; else if (c && k == Key.D) a = delegate { Excluir(false); }; else if (c && k == Key.I) a = Inverter; else if (alt && k == Key.Enter) a = delegate { List<string> l = Caminhos(); if (l.Count > 0) Disco.Propriedades(hwnd, l[0]); else if (Real) Disco.Propriedades(hwnd, A.Pasta); }; else if (k == Key.F2 && vit.Sel.Count > 1 && Real) a = RenomearVarios; else if (k == Key.Escape) a = delegate { vit.SelTudo(false); };
            else if (k == Key.Space && !c && digitado == "" && vit.Sel.Count == 1 && Foto(vit.Sel[0]) && Tema.C.ArqFotos) a = delegate { VerFoto(vit.Sel[0]); }; else if (k == Key.Apps || sh && k == Key.F10) a = delegate { POINT q; NatJ.GetCursorPos(out q); List<ItemArq> s = vit.Sel; if (sh && A.Pasta != LIXO && A.Pasta != PC && (s.Count > 0 || Real)) MenuCompleto(q.X, q.Y, Real ? A.Pasta : System.IO.Path.GetDirectoryName(s[0].Caminho), Caminhos()); else MenuDe(new Point(q.X, q.Y), s.Count == 0 ? null : s[0]); };
            if (a == null) return false; a(); return true;
        }
    }
}
