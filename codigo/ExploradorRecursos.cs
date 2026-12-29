// Recursos opcionais do explorador novo: extrair compactados, tamanho das pastas e o visualizador de fotos.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace BarraLateral
{
    // A marca "veio da internet" que o navegador poe num arquivo baixado
    public static class Internet
    {
        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)] static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string n, uint a, uint s, IntPtr g, uint c, uint f, IntPtr m);
        static string Nome(string p) { return (p.StartsWith("\\\\") ? p : "\\\\?\\" + p) + ":Zone.Identifier"; }
        public static string Ler(string p) { try { using (Microsoft.Win32.SafeHandles.SafeFileHandle h = CreateFile(Nome(p), 0x80000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero)) { if (h.IsInvalid) return null; using (FileStream f = new FileStream(h, FileAccess.Read)) { byte[] b = new byte[4096]; int n = f.Read(b, 0, b.Length); string s = Encoding.UTF8.GetString(b, 0, n); return Regex.IsMatch(s, @"ZoneId\s*=\s*[34]") ? s : null; } } } catch (Exception) { return null; } }
        public static void Por(string p, string marca) { try { using (Microsoft.Win32.SafeHandles.SafeFileHandle h = CreateFile(Nome(p), 0x40000000, 0, IntPtr.Zero, 2, 0, IntPtr.Zero)) { if (h.IsInvalid) return; using (FileStream f = new FileStream(h, FileAccess.Write)) { byte[] b = Encoding.UTF8.GetBytes(marca); f.Write(b, 0, b.Length); } } } catch (Exception) { } }
    }

    // Usa o WinRAR ou o 7-Zip do PC, sem mostrar as janelas deles. Um .zip comum abre ate sem nenhum dos dois
    public static class Compactado
    {
        static readonly HashSet<string> TIPOS = new HashSet<string> { ".rar", ".zip", ".7z", ".tar", ".gz", ".tgz", ".bz2", ".xz", ".cab", ".iso" };
        public static bool Serve(ItemArq i) { return !i.Pasta && TIPOS.Contains(i.Ext.ToLowerInvariant()); }
        static string Achar(string pasta, string exe, string chave, string valor)
        {
            foreach (RegistryView v in new[] { RegistryView.Registry64, RegistryView.Registry32 }) try { using (RegistryKey r = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, v)) using (RegistryKey k = r.OpenSubKey(chave)) { string p = k == null ? null : k.GetValue(valor) as string; if (p != null) { p = Path.Combine(p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? Path.GetDirectoryName(p) : p, exe); if (File.Exists(p)) return p; } } } catch (Exception) { }
            foreach (string b in new[] { "ProgramW6432", "ProgramFiles(x86)" }) { string p = Environment.GetEnvironmentVariable(b); if (p != null && File.Exists(p = Path.Combine(p, pasta, exe))) return p; } return null;
        }
        static string Rar(string exe) { return Achar("WinRAR", exe, @"SOFTWARE\WinRAR", "exe64") ?? Achar("WinRAR", exe, @"SOFTWARE\WinRAR", "exe32"); }
        // Cada argumento entre aspas, com as barras do fim dobradas para nao engolirem a aspa
        static string Aspas(string s) { StringBuilder r = new StringBuilder("\""); int b = 0; foreach (char c in s) { if (c == '\\') { b++; continue; } r.Append('\\', c == '"' ? b * 2 + 1 : b); b = 0; r.Append(c); } return r.Append('\\', b * 2).Append('"').ToString(); }

        // fim: null se deu certo; "senha" se precisa de uma; senao, o motivo. Chega num fio de fundo
        public static void Extrair(string arq, string destino, string senha, Action<int> andou, Action<string> fim)
        {
            Thread t = new Thread(delegate()
            {
                bool nova = false; string e; try { nova = !Directory.Exists(destino); Directory.CreateDirectory(destino); string marca = Internet.Ler(arq); e = marca == null ? Fazer(arq, destino, senha, andou) : Marcado(arq, destino, senha, andou, marca); } catch (Exception x) { Registro.Erro("extrair", x); e = x.Message; }
                if (e != null && nova) try { Directory.Delete(destino); } catch (Exception) { } // so apaga se ficou vazia
                fim(e);
            }); t.IsBackground = true; t.Start();
        }
        // O arquivo veio da internet: o que sai dele leva o mesmo aviso, senao um programa baixado abriria sem o Windows perguntar nada.
        // Sai primeiro numa pasta escondida ao lado, recebe a marca e so entao vai para o lugar
        static string Marcado(string arq, string destino, string senha, Action<int> andou, string marca)
        {
            string meio = Path.Combine(destino, ".extraindo-" + Guid.NewGuid().ToString("N").Substring(0, 8)); DirectoryInfo d = Directory.CreateDirectory(meio); try { d.Attributes |= FileAttributes.Hidden; } catch (Exception) { }
            try { string e = Fazer(arq, meio, senha, andou); if (e != null && e != FALTA) return e; Juntar(d, destino, marca, 0); return e; }
            finally { try { Apagar(d); } catch (Exception x) { Registro.Erro("limpar a extracao", x); } }
        }
        static void Juntar(DirectoryInfo de, string para, string marca, int fundo)
        {
            if (fundo > 200) throw new IOException("Pastas demais, uma dentro da outra.");
            foreach (FileInfo f in de.GetFiles())
            {
                if ((f.Attributes & FileAttributes.ReparsePoint) != 0) continue; bool so = f.IsReadOnly; if (so) f.IsReadOnly = false; Internet.Por(f.FullName, marca); string livre = Path.Combine(para, f.Name); for (int k = 1; File.Exists(livre) || Directory.Exists(livre); k++) livre = Path.Combine(para, Path.GetFileNameWithoutExtension(f.Name) + "_" + k + f.Extension); File.Move(f.FullName, livre); if (so) File.SetAttributes(livre, File.GetAttributes(livre) | FileAttributes.ReadOnly);
            }
            foreach (DirectoryInfo s in de.GetDirectories())
            {
                if ((s.Attributes & FileAttributes.ReparsePoint) != 0) continue; string alvo = Path.Combine(para, s.Name); for (int k = 1; File.Exists(alvo); k++) alvo = Path.Combine(para, s.Name + "_" + k); if (Directory.Exists(alvo) && (File.GetAttributes(alvo) & FileAttributes.ReparsePoint) != 0) throw new IOException("A pasta " + s.Name + " é um atalho para outro lugar, então parei por segurança."); Directory.CreateDirectory(alvo); Juntar(s, alvo, marca, fundo + 1);
            }
        }
        // Um atalho de pasta e apagado sem entrar nele: o que esta do outro lado nao e nosso
        static void Apagar(DirectoryInfo d)
        {
            foreach (FileInfo f in d.GetFiles()) { if (f.IsReadOnly) f.IsReadOnly = false; f.Delete(); } foreach (DirectoryInfo s in d.GetDirectories()) if ((s.Attributes & FileAttributes.ReparsePoint) != 0) s.Delete(); else Apagar(s); d.Attributes = FileAttributes.Directory; d.Delete();
        }
        static string Fazer(string arq, string destino, string senha, Action<int> andou)
        {
            string ext = Path.GetExtension(arq).ToLowerInvariant(), sete = Achar("7-Zip", "7z.exe", @"SOFTWARE\7-Zip", "Path"), un = ext == ".rar" ? Rar("UnRAR.exe") : null; destino = destino.TrimEnd('\\'); string saida; int c;
            if (un != null) { c = Rodar(un, "x -y -or -idc -p" + (senha == null ? "-" : Aspas(senha)) + " -- " + Aspas(arq) + " " + Aspas(destino + "\\"), andou, out saida); return c == 0 ? null : c == 1 ? FALTA : c == 11 || Senha(saida) ? "senha" : c == 3 ? "O arquivo está corrompido ou incompleto." : c == 5 ? "Não consegui gravar nesta pasta. Confira o espaço e a permissão." : "O WinRAR não conseguiu extrair (código " + c + ")."; }
            if (sete != null) { c = Rodar(sete, "x -y -aou -bsp1 -p" + Aspas(senha ?? "") + " -o" + Aspas(destino) + " -- " + Aspas(arq), andou, out saida); return c == 0 ? null : c == 1 ? FALTA : Senha(saida) ? "senha" : "O 7-Zip não conseguiu extrair este arquivo (código " + c + ")."; }
            bool fechado = ext == ".zip" && Cifrado(arq); if (fechado && senha == null) return "senha"; if (ext == ".zip" && !fechado) { string z = Zip(arq, destino, andou); if (z != "outro") return z; }
            string win = Rar("WinRAR.exe"); if (win != null) { c = Rodar(win, "x -ibck -y -or -p" + (senha == null ? "-" : Aspas(senha)) + " -- " + Aspas(arq) + " " + Aspas(destino + "\\"), andou, out saida); return c == 0 ? null : c == 11 || fechado && c < 4 ? "senha" : c == 1 ? FALTA : c == 255 ? "A extração foi cancelada." : "O WinRAR não conseguiu extrair (código " + c + ")."; }
            string tar = Path.Combine(Environment.SystemDirectory, "tar.exe"); if (File.Exists(tar)) { c = Rodar(tar, "-x -k -f " + Aspas(arq) + " -C " + Aspas(destino), andou, out saida); if (c == 0) return null; }
            return "Para abrir este tipo de arquivo, instale o 7-Zip ou o WinRAR.";
        }
        const string FALTA = "Saiu só uma parte: o arquivo está incompleto ou tem erros.";
        static bool Senha(string s) { return s.IndexOf("password", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("senha", StringComparison.OrdinalIgnoreCase) >= 0; }
        static int Rodar(string exe, string args, Action<int> andou, out string saida)
        {
            ProcessStartInfo i = new ProcessStartInfo(exe, args); i.UseShellExecute = false; i.CreateNoWindow = true; i.RedirectStandardOutput = i.RedirectStandardError = i.RedirectStandardInput = true; StringBuilder s = new StringBuilder(), er = new StringBuilder();
            using (Process p = Process.Start(i))
            {
                p.StandardInput.Close(); p.ErrorDataReceived += delegate(object o, DataReceivedEventArgs e) { if (e.Data != null) lock (er) if (er.Length < 8000) er.AppendLine(e.Data); }; p.BeginErrorReadLine(); char[] b = new char[512]; int n, ult = -1; string resto = "";
                while ((n = p.StandardOutput.Read(b, 0, b.Length)) > 0) { string x = new string(b, 0, n); if (s.Length < 8000) s.Append(x); Match m = Regex.Match(resto + x, @"(\d{1,3})%", RegexOptions.RightToLeft); int v; if (m.Success && int.TryParse(m.Groups[1].Value, out v) && v != ult && v <= 100) andou(ult = v); resto = x.Length > 4 ? x.Substring(x.Length - 4) : x; }
                p.WaitForExit(); lock (er) saida = s.ToString() + er; return p.ExitCode;
            }
        }
        // O leitor de .zip do proprio .NET. "outro": tem senha ou um formato que ele nao conhece
        // O primeiro cabecalho do .zip diz se o conteudo esta trancado com senha
        static bool Cifrado(string arq) { try { using (FileStream f = new FileStream(arq, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { byte[] b = new byte[30]; while (f.Read(b, 0, 30) == 30 && b[0] == 0x50 && b[1] == 0x4B && b[2] == 3 && b[3] == 4) { if ((b[6] & 1) != 0) return true; long t = BitConverter.ToUInt32(b, 18); if (t > 0 || (b[6] & 8) != 0) return false; f.Position += BitConverter.ToUInt16(b, 26) + BitConverter.ToUInt16(b, 28); } } } catch (Exception) { } return false; }
        static string Zip(string arq, string destino, Action<int> andou)
        {
            try
            {
                Assembly a = Assembly.Load("System.IO.Compression.FileSystem, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089"); object z = a.GetType("System.IO.Compression.ZipFile").GetMethod("Open", new[] { typeof(string), Assembly.Load("System.IO.Compression, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089").GetType("System.IO.Compression.ZipArchiveMode"), typeof(Encoding) }).Invoke(null, new object[] { arq, 0, Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage) });
                using ((IDisposable)z)
                {
                    System.Collections.ICollection l = (System.Collections.ICollection)z.GetType().GetProperty("Entries").GetValue(z, null); string raiz = Path.GetFullPath(destino).TrimEnd('\\') + "\\"; int n = 0, ult = -1; decimal tudo = 0; foreach (object e in l) tudo += (long)e.GetType().GetProperty("Length").GetValue(e, null); try { DriveInfo dr = new DriveInfo(Path.GetPathRoot(raiz)); if (tudo > dr.AvailableFreeSpace) return "Aberto, este .zip ocupa " + Disco.Tamanho((long)Math.Min(tudo, long.MaxValue)) + ", e não cabe no espaço livre."; } catch (ArgumentException) { }
                    foreach (object e in l)
                    {
                        string nome = (string)e.GetType().GetProperty("FullName").GetValue(e, null), p = Path.GetFullPath(Path.Combine(raiz, nome.Replace('/', '\\'))); if (!p.StartsWith(raiz, StringComparison.OrdinalIgnoreCase)) return "Este .zip tenta gravar fora da pasta escolhida, então parei por segurança."; n++;
                        if (nome.EndsWith("/") || nome.EndsWith("\\")) { Directory.CreateDirectory(p); continue; } Directory.CreateDirectory(Path.GetDirectoryName(p)); string livre = p; for (int k = 1; File.Exists(livre); k++) livre = Path.Combine(Path.GetDirectoryName(p), Path.GetFileNameWithoutExtension(p) + "_" + k + Path.GetExtension(p));
                        try { using (Stream de = (Stream)e.GetType().GetMethod("Open").Invoke(e, null)) using (FileStream para = File.Create(livre)) de.CopyTo(para); } catch (Exception) { try { File.Delete(livre); } catch (Exception) { } throw; }
                        DateTimeOffset q = (DateTimeOffset)e.GetType().GetProperty("LastWriteTime").GetValue(e, null); try { File.SetLastWriteTime(livre, q.LocalDateTime); } catch (Exception) { } int v = n * 100 / l.Count; if (v != ult) andou(ult = v);
                    }
                } return null;
            }
            catch (IOException e) { if (!(e is FileNotFoundException) && !(e is FileLoadException)) return e.Message; return "outro"; } catch (UnauthorizedAccessException e) { return e.Message; } catch (Exception e) { Registro.Erro("zip", e); return "outro"; }
        }
    }

    public partial class Arquivos
    {
        // ---------- Extrair ----------
        void Extrair(ItemArq i, bool pasta) { string onde = System.IO.Path.GetDirectoryName(i.Caminho); if (pasta) { string n = System.IO.Path.GetFileNameWithoutExtension(i.Nome); if (n.EndsWith(".tar", StringComparison.OrdinalIgnoreCase)) n = n.Substring(0, n.Length - 4); n = n.TrimEnd('.', ' '); string b = System.IO.Path.Combine(onde, n); onde = b; for (int k = 2; Directory.Exists(onde) || File.Exists(onde); k++) onde = b + " (" + k + ")"; } Extrair(i, onde, pasta, null); }
        void Extrair(ItemArq i, string onde, bool pasta, string senha)
        {
            rodape.Text = "Extraindo " + i.Nome + "..."; string aqui = A.Pasta;
            Compactado.Extrair(i.Caminho, onde, senha, delegate(int v) { Dispatcher.BeginInvoke(new Action(delegate { rodape.Text = "Extraindo " + i.Nome + ": " + v + "%"; })); }, delegate(string e) { Dispatcher.BeginInvoke(new Action(delegate
            {
                if (e == "senha") { rodape.Text = senha == null ? "Este arquivo tem senha." : "Senha errada."; Perguntar(senha == null ? "Este arquivo tem senha" : "Senha errada. Tente de novo", "", 0, delegate(string s) { Extrair(i, onde, pasta, s); }, true); return; }
                if (e == null && pasta && A.Pasta == aqui) escolher = onde; if (A.Pasta == aqui) Carregar(false); string t = e == null ? "Pronto: " + i.Nome + " foi extraído" + (pasta ? " em " + System.IO.Path.GetFileName(onde) + "." : ".") : "Não extraí " + i.Nome + ". " + e; Avisar(t);
            })); });
        }
        // A lista recarrega logo depois e trocaria a frase do rodape: ela volta por alguns segundos
        DispatcherTimer avisando; void Avisar(string t) { if (avisando != null) avisando.Stop(); DispatcherTimer r = avisando = new DispatcherTimer(); int n = 0; rodape.Text = t; r.Interval = TimeSpan.FromMilliseconds(400); r.Tick += delegate { if (++n > 12) { r.Stop(); Rodape(); } else if (vit.Sel.Count == 0 || n < 4) rodape.Text = t; else r.Stop(); }; r.Start(); }

        // ---------- Tamanho das pastas ----------
        DispatcherTimer cresceu;
        void Crescer(int p)
        {
            if (!Tema.C.ArqZoom) return; string k = Tema.C.ArqLista ? "arq.linha" : "arq.bloco"; Medida1 m = Array.Find(Aj.Todas, delegate(Medida1 x) { return x.K == k; }); double v = p == 0 ? m.Padrao : Math.Max(m.Min, Math.Min(m.Max, Aj.N(k) + p * (Tema.C.ArqLista ? 4 : 16))); if (Math.Abs(v - Aj.N(k)) < .01) return; Aj.Mudar(k, v); vit.Medir(false);
            if (cresceu == null) { cresceu = new DispatcherTimer(); cresceu.Interval = TimeSpan.FromMilliseconds(350); cresceu.Tick += delegate { cresceu.Stop(); Tema.C.Salvar(); vit.Medir(true); }; } cresceu.Stop(); cresceu.Start();
        }
        void RodaZoom(object s, MouseWheelEventArgs e) { if (!Tema.C.ArqZoom || (Keyboard.Modifiers & ModifierKeys.Control) == 0) return; e.Handled = true; Crescer(Math.Sign(e.Delta)); }
        FrameworkElement BotoesZoom() { StackPanel s = new StackPanel(); s.Orientation = Orientation.Horizontal; s.HorizontalAlignment = HorizontalAlignment.Right; s.VerticalAlignment = VerticalAlignment.Bottom; Botao a = Ui.Mini("menos", "Diminuir (Ctrl e roda do mouse)", delegate { Crescer(-1); }), b = Ui.Mini("plus", "Aumentar (Ctrl e roda do mouse)", delegate { Crescer(1); }); foreach (Botao x in new[] { a, b }) { x.Width = 30; x.Height = 24; s.Children.Add(x); } Grid.SetRow(s, 2); return s; }

        // ---------- Fotos ----------
        static readonly HashSet<string> FOTOS = new HashSet<string> { ".jpg", ".jpeg", ".jfif", ".png", ".bmp", ".gif", ".tif", ".tiff", ".webp", ".heic", ".ico", ".jxr" }; Action<KeyEventArgs> visor;
        static bool Foto(ItemArq i) { return !i.Pasta && FOTOS.Contains(i.Ext.ToLowerInvariant()); }
        // Le ja no tamanho da tela, e na posicao certa das fotos de celular
        static BitmapSource Ler(string arq, int max)
        {
            using (FileStream f = new FileStream(arq, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                BitmapFrame q = BitmapDecoder.Create(f, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0]; int w = q.PixelWidth, h = q.PixelHeight, giro = 0; try { BitmapMetadata m = q.Metadata as BitmapMetadata; object o = m == null ? null : m.GetQuery("System.Photo.Orientation"); int n = o == null ? 1 : Convert.ToInt32(o); giro = n == 3 ? 180 : n == 6 ? 90 : n == 8 ? 270 : 0; } catch (Exception) { }
                f.Position = 0; BitmapImage b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; if (w >= h && w > max) b.DecodePixelWidth = max; else if (h > w && h > max) b.DecodePixelHeight = max; b.StreamSource = f; b.EndInit(); b.Freeze();
                if (giro == 0) return b; TransformedBitmap t = new TransformedBitmap(b, new RotateTransform(giro)); t.Freeze(); return t;
            }
        }
        void VerFoto(ItemArq primeira)
        {
            List<ItemArq> l = vit.Itens.FindAll(Foto); int n = l.IndexOf(primeira), vez = 0; double z = 1, dx = 0, dy = 0; int giro = 0; if (n < 0) return;
            Grid g = new Grid(); g.Background = Tema.B(Color.FromArgb(235, 0, 0, 0)); g.ClipToBounds = true; Image im = new Image(); im.Stretch = Stretch.Uniform; im.StretchDirection = StretchDirection.DownOnly; im.Margin = new Thickness(16, 56, 16, 56); RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); ScaleTransform es = new ScaleTransform(); RotateTransform ro = new RotateTransform(); TranslateTransform mv = new TranslateTransform(); TransformGroup tg = new TransformGroup(); tg.Children.Add(ro); tg.Children.Add(es); tg.Children.Add(mv); im.RenderTransform = tg; im.RenderTransformOrigin = new Point(.5, .5); g.Children.Add(im);
            TextBlock aviso = Ui.Texto("", 16, Colors.White, false); aviso.HorizontalAlignment = HorizontalAlignment.Center; aviso.VerticalAlignment = VerticalAlignment.Center; aviso.TextAlignment = TextAlignment.Center; g.Children.Add(aviso); TextBlock nome = Ui.Rotulo("", 14); nome.Foreground = Brushes.White; nome.Margin = new Thickness(18, 16, 280, 0); nome.VerticalAlignment = VerticalAlignment.Top; nome.HorizontalAlignment = HorizontalAlignment.Left; g.Children.Add(nome);
            Action por = delegate { es.ScaleX = es.ScaleY = z; mv.X = dx; mv.Y = dy; ro.Angle = giro; }; Action zera = delegate { z = 1; dx = dy = 0; giro = 0; por(); }; Action fecha = delegate { vez = -1; im.Source = null; visor = null; camada.Child = null; camada.Visibility = Visibility.Collapsed; camada.Background = Tema.B(Color.FromArgb(150, 0, 0, 0)); int k = vit.Itens.IndexOf(l[n]); vit.Focus(); vit.Escolher(k); ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(800); Medidor.Aliviar(); }); };
            Action abre = delegate
            {
                int meu = ++vez; ItemArq i = l[n]; zera(); im.Source = null; aviso.Text = "Abrindo..."; nome.Text = i.Nome + "   " + (n + 1) + " de " + l.Count; int max = (int)Math.Min(3000, Math.Max(SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight) * Icones.Escala);
                Thread t = new Thread(delegate() { BitmapSource b = null; string er = null; try { b = Ler(i.Caminho, max); } catch (Exception e) { er = e is NotSupportedException || e is FileFormatException ? "O Windows deste PC não sabe abrir este tipo de imagem aqui dentro." : "Não consegui abrir: " + e.Message; } Dispatcher.BeginInvoke(new Action(delegate { if (meu != vez) return; aviso.Text = er == null ? "" : er + "\nAperte Enter para usar outro programa."; im.Source = b; })); }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
            };
            Action<int> anda = delegate(int p) { if (l.Count < 2) return; n = (n + p + l.Count) % l.Count; abre(); }; Action<double, Point> perto = delegate(double f, Point c) { double novo = Math.Max(1, Math.Min(12, z * f)), k = novo / z; dx = (dx - c.X) * k + c.X; dy = (dy - c.Y) * k + c.Y; z = novo; if (z <= 1.001) dx = dy = 0; por(); }; Action fora = delegate { string c = l[n].Caminho; fecha(); Disco.Abrir(c); };
            StackPanel bt = new StackPanel(); bt.Orientation = Orientation.Horizontal; bt.HorizontalAlignment = HorizontalAlignment.Right; bt.VerticalAlignment = VerticalAlignment.Top; bt.Margin = new Thickness(0, 8, 10, 0); foreach (Botao b in new[] { Bt("menos", "Diminuir", delegate { perto(1 / 1.35, new Point()); }), Bt("plus", "Aumentar", delegate { perto(1.35, new Point()); }), Bt("redo", "Girar", delegate { giro = (giro + 90) % 360; por(); }), Bt("img", "Abrir no programa padrão", fora), Bt("x", "Fechar", fecha) }) { b.Tom(Colors.White); System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(b, true); bt.Children.Add(b); } g.Children.Add(bt);
            if (l.Count > 1) foreach (int q in new[] { -1, 1 }) { int p = q; Botao b = Bt(p < 0 ? "volta" : "vai", p < 0 ? "Anterior" : "Próxima", delegate { anda(p); }); b.Tom(Colors.White); b.HorizontalAlignment = p < 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right; b.VerticalAlignment = VerticalAlignment.Center; b.Margin = new Thickness(10); g.Children.Add(b); }
            g.MouseWheel += delegate(object s, MouseWheelEventArgs e) { e.Handled = true; Point c = e.GetPosition(g); perto(e.Delta > 0 ? 1.2 : 1 / 1.2, new Point(c.X - g.ActualWidth / 2, c.Y - g.ActualHeight / 2)); }; Point de = new Point(); bool puxa = false;
            g.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; if (e.ClickCount == 2) { if (z > 1.01) zera(); else { Point c = e.GetPosition(g); perto(2.5, new Point(c.X - g.ActualWidth / 2, c.Y - g.ActualHeight / 2)); } return; } if (z > 1.01) { de = e.GetPosition(g); puxa = g.CaptureMouse(); } }; g.MouseMove += delegate(object s, MouseEventArgs e) { if (!puxa) return; Point c = e.GetPosition(g); dx += c.X - de.X; dy += c.Y - de.Y; de = c; por(); }; g.MouseLeftButtonUp += delegate { g.ReleaseMouseCapture(); }; g.LostMouseCapture += delegate { puxa = false; };
            visor = delegate(KeyEventArgs e) { Key k = e.Key; if (k == Key.Escape || k == Key.Back) fecha(); else if (k == Key.Left || k == Key.PageUp) anda(-1); else if (k == Key.Right || k == Key.PageDown || k == Key.Space) anda(1); else if (k == Key.OemPlus || k == Key.Add) perto(1.35, new Point()); else if (k == Key.OemMinus || k == Key.Subtract) perto(1 / 1.35, new Point()); else if (k == Key.R) { giro = (giro + 90) % 360; por(); } else if (k == Key.Enter) fora(); else return; e.Handled = true; };
            camada.Background = Brushes.Transparent; camada.Child = g; camada.Visibility = Visibility.Visible; camada.Opacity = 0; Anim.Para(camada, OpacityProperty, 1, .25, true, null); abre();
        }
    }
}
