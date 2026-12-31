// Widgets de foto, video e GIF: um arquivo so, ou uma pasta inteira passando sozinha.
// Tudo o que le do disco roda fora da tela, e nada anda com a area de trabalho coberta.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BarraLateral
{
    // Os arquivos de uma pasta, lidos fora da tela
    public static class Album
    {
        public static readonly string[] FOTOS = { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff", ".webp", ".heic" }, FILMES = { ".gif", ".mp4", ".m4v", ".mov", ".wmv", ".avi", ".mkv", ".webm", ".mpg", ".mpeg" };
        const int MAXIMO = 5000;
        public static bool Do(string arq, string[] tipos) { return Array.IndexOf(tipos, Path.GetExtension(arq).ToLowerInvariant()) >= 0; }
        public static List<string> Ler(string pasta, bool subpastas, string[] tipos)
        {
            List<string> l = new List<string>(); if (string.IsNullOrEmpty(pasta)) return l; Queue<string> falta = new Queue<string>(); falta.Enqueue(pasta);
            while (falta.Count > 0 && l.Count < MAXIMO)
            {
                string p = falta.Dequeue();
                try
                {
                    foreach (string f in Directory.EnumerateFiles(p)) { if (Do(f, tipos) && (File.GetAttributes(f) & FileAttributes.Hidden) == 0) l.Add(f); if (l.Count >= MAXIMO) break; }
                    if (subpastas) foreach (string d in Directory.EnumerateDirectories(p)) if ((File.GetAttributes(d) & (FileAttributes.Hidden | FileAttributes.ReparsePoint)) == 0) falta.Enqueue(d);
                }
                catch (Exception) { } // sem permissao, ou a pasta sumiu no meio
            }
            l.Sort(StringComparer.CurrentCultureIgnoreCase); return l;
        }
        // O giro anotado pela camera, de 1 a 8, dentro de um .jpg. 1: ja esta em pe
        public static int Giro(byte[] b)
        {
            try
            {
                if (b.Length < 20 || b[0] != 0xFF || b[1] != 0xD8) return 1; int i = 2;
                while (i + 4 < b.Length && b[i] == 0xFF)
                {
                    int tipo = b[i + 1], tam = b[i + 2] << 8 | b[i + 3]; if (tipo == 0xDA) return 1; if (tipo != 0xE1 || b[i + 4] != 'E' || b[i + 5] != 'x') { i += 2 + tam; continue; }
                    int o = i + 10; bool intel = b[o] == 'I'; Func<int, int> dois = delegate(int p) { return intel ? b[p] | b[p + 1] << 8 : b[p] << 8 | b[p + 1]; }; int tabela = o + (intel ? dois(o + 4) | dois(o + 6) << 16 : dois(o + 4) << 16 | dois(o + 6)), n = dois(tabela);
                    for (int k = 0; k < n; k++) if (dois(tabela + 2 + k * 12) == 0x112) { int v = dois(tabela + 2 + k * 12 + 8); return v >= 1 && v <= 8 ? v : 1; } return 1;
                }
            }
            catch (IndexOutOfRangeException) { } return 1;
        }
        // Gira ponto a ponto: 90, 180 ou 270 graus para a direita
        static BitmapSource Virar(BitmapSource i, int g)
        {
            FormatConvertedBitmap f = new FormatConvertedBitmap(i, PixelFormats.Bgr32, null, 0); int w = f.PixelWidth, h = f.PixelHeight, nw = g == 180 ? w : h, nh = g == 180 ? h : w; int[] a = new int[w * h], z = new int[a.Length]; f.CopyPixels(a, w * 4, 0);
            for (int y = 0, o = 0; y < h; y++) for (int x = 0; x < w; x++, o++) z[g == 90 ? x * nw + (h - 1 - y) : g == 180 ? (h - 1 - y) * w + (w - 1 - x) : (w - 1 - x) * nw + y] = a[o]; BitmapSource r = BitmapSource.Create(nw, nh, 96, 96, PixelFormats.Bgr32, null, z, nw * 4); r.Freeze(); return r;
        }
        // Le a foto so no tamanho em que ela vai aparecer, ja virada para o lado certo. Fotos de celular guardam o giro dentro do arquivo
        public static BitmapSource Foto(string arq, double largura, double altura)
        {
            byte[] b; using (FileStream f = new FileStream(arq, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { if (f.Length > 120L * 1048576) return null; b = new byte[f.Length]; int n = 0, k; while (n < b.Length && (k = f.Read(b, n, b.Length - n)) > 0) n += k; }
            int giro = Giro(b); double w, h;
            using (MemoryStream m = new MemoryStream(b))
            {
                BitmapFrame q = BitmapDecoder.Create(m, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0]; w = q.PixelWidth; h = q.PixelHeight;
            }
            bool deitou = giro >= 5 && giro <= 8; double k1 = Math.Min(1, Math.Max(largura / (deitou ? h : w), altura / (deitou ? w : h)));
            using (MemoryStream m = new MemoryStream(b))
            {
                BitmapImage i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; if (k1 < .95) i.DecodePixelWidth = Math.Max(16, (int)Math.Ceiling(w * k1)); i.StreamSource = m; i.EndInit(); i.Freeze();
                double g = giro == 3 || giro == 4 ? 180 : giro == 5 || giro == 6 ? 90 : giro == 7 || giro == 8 ? 270 : 0; if (g == 0) return i;
                return Virar(i, (int)g);
            }
        }
    }

    // Le um GIF quadro a quadro. Guarda so o arquivo e a imagem atual, por maior que seja a animacao
    public sealed class LeitorGif
    {
        readonly byte[] b; int p; readonly int inicio; readonly int[] geral; public readonly int W, H; public int[] Mesa; int[] antes; int descarte, ax, ay, aw, ah, quadros; bool acabou; public int Espera;
        readonly short[] prefixo = new short[4096]; readonly byte[] sufixo = new byte[4096], pilha = new byte[4097]; byte[] indices = new byte[0];
        public bool Sozinho { get { return acabou && quadros < 2; } }
        public LeitorGif(byte[] dados)
        {
            b = dados; if (b.Length < 14 || b[0] != 'G' || b[1] != 'I' || b[2] != 'F') throw new InvalidDataException("nao e um GIF"); W = b[6] | b[7] << 8; H = b[8] | b[9] << 8; if (W < 1 || H < 1 || (long)W * H > 9000000) throw new InvalidDataException("tamanho do GIF"); p = 13; if ((b[10] & 0x80) != 0) geral = Cores(2 << (b[10] & 7)); inicio = p; Mesa = new int[W * H];
        }
        int[] Cores(int n) { int[] c = new int[256]; for (int i = 0; i < n; i++, p += 3) c[i] = unchecked((int)0xFF000000) | b[p] << 16 | b[p + 1] << 8 | b[p + 2]; return c; }
        void Pular() { while (p < b.Length && b[p] != 0) p += b[p] + 1; p++; }
        // Monta o proximo quadro em Mesa. No fim, volta ao comeco. false: nao ha nenhum quadro
        public bool Proximo()
        {
            int transparente = -1, espera = 100, jeito = 0; for (int voltas = 0; ; )
            {
                int tipo = p < b.Length ? b[p++] : 0x3B;
                if (tipo == 0x21) { int q = p < b.Length ? b[p++] : 0; if (q == 0xF9 && p + 5 < b.Length) { int f = b[p + 1]; jeito = f >> 2 & 7; espera = (b[p + 2] | b[p + 3] << 8) * 10; if (espera < 20) espera = 100; transparente = (f & 1) != 0 ? b[p + 4] : -1; } Pular(); continue; }
                if (tipo == 0x2C && p + 9 < b.Length) { try { Quadro(transparente, jeito); } catch (IndexOutOfRangeException) { p = b.Length; } Espera = espera; quadros++; if (!acabou) acabou = Ultimo(); return true; }
                if (tipo == 0) continue; acabou = true; if (quadros == 0 || ++voltas > 1) return false; p = inicio; descarte = 0; Array.Clear(Mesa, 0, Mesa.Length);
            }
        }
        // So interessa enquanto ha um quadro: um GIF parado nao precisa de fio
        bool Ultimo() { if (quadros > 1) return true; int era = p; try { while (p < b.Length) { int t = b[p++]; if (t == 0x21) { p++; Pular(); } else if (t == 0x2C) return false; else if (t == 0x3B) return true; } return true; } finally { p = era; } }
        void Quadro(int transparente, int jeito)
        {
            if (descarte == 2) for (int y = ay; y < ay + ah && y < H; y++) { if (ax < W) Array.Clear(Mesa, y * W + ax, Math.Min(aw, W - ax)); } else if (descarte == 3 && antes != null) Buffer.BlockCopy(antes, 0, Mesa, 0, Mesa.Length * 4);
            ax = b[p] | b[p + 1] << 8; ay = b[p + 2] | b[p + 3] << 8; aw = b[p + 4] | b[p + 5] << 8; ah = b[p + 6] | b[p + 7] << 8; int f = b[p + 8]; p += 9; int[] cores = (f & 0x80) != 0 ? Cores(2 << (f & 7)) : geral ?? new int[256]; bool pulado = (f & 0x40) != 0; descarte = jeito; if (jeito == 3) { if (antes == null) antes = new int[Mesa.Length]; Buffer.BlockCopy(Mesa, 0, antes, 0, Mesa.Length * 4); }
            if ((long)aw * ah > 9000000) throw new InvalidDataException("quadro do GIF"); int total = aw * ah; if (indices.Length < total) indices = new byte[total]; int feitos = Abrir(total); int linha = 0, passo = pulado ? 8 : 1, etapa = 0;
            for (int i = 0; i < ah; i++)
            {
                int y = ay + linha; if (y < H) for (int x = 0, o = i * aw, z = y * W + ax; x < aw && x + ax < W && o < feitos; x++, o++, z++) if (indices[o] != transparente) Mesa[z] = cores[indices[o]];
                linha += passo; if (pulado) while (linha >= ah && etapa < 3) { etapa++; linha = etapa == 1 ? 4 : etapa == 2 ? 2 : 1; passo = etapa == 1 ? 8 : etapa == 2 ? 4 : 2; }
            }
        }
        // LZW: devolve quantos pontos conseguiu ler
        int Abrir(int total)
        {
            int minimo = b[p++]; if (minimo < 1 || minimo > 11) throw new InvalidDataException("dados do GIF"); int limpa = 1 << minimo, fim = limpa + 1, livre = limpa + 2, tam = minimo + 1, mascara = (1 << tam) - 1, velho = -1, primeiro = 0, saco = 0, n = 0, bloco = 0, feitos = 0, alto = 0; for (int i = 0; i < limpa; i++) { prefixo[i] = 0; sufixo[i] = (byte)i; }
            while (feitos < total)
            {
                while (n < tam) { if (bloco == 0) { bloco = p < b.Length ? b[p++] : 0; if (bloco == 0) return feitos; } saco |= (p < b.Length ? b[p++] : 0) << n; n += 8; bloco--; }
                int c = saco & mascara; saco >>= tam; n -= tam; if (c == limpa) { tam = minimo + 1; mascara = (1 << tam) - 1; livre = limpa + 2; velho = -1; continue; } if (c == fim) break; if (c > livre || c == livre && velho < 0) break;
                if (velho < 0) { indices[feitos++] = sufixo[c]; velho = primeiro = c; continue; } int e = c; if (c == livre) { pilha[alto++] = (byte)primeiro; c = velho; } while (c > limpa) { pilha[alto++] = sufixo[c]; c = prefixo[c]; } primeiro = sufixo[c]; pilha[alto++] = (byte)primeiro;
                if (livre < 4096) { prefixo[livre] = (short)velho; sufixo[livre] = (byte)primeiro; livre++; if ((livre & mascara) == 0 && livre < 4096) { tam++; mascara = (1 << tam) - 1; } } velho = e; while (alto > 0 && feitos < total) indices[feitos++] = pilha[--alto]; alto = 0;
            }
            p += bloco; Pular(); return feitos;
        }
    }

    // Um GIF tocando num fio proprio: monta um quadro de cada vez, entao um GIF longo nao ocupa a memoria toda
    public sealed class GifVivo
    {
        readonly Dispatcher tela; readonly string arq; readonly Action<WriteableBitmap> comecou; readonly Action falhou; readonly AutoResetEvent anda = new AutoResetEvent(false); volatile bool fim, parado; WriteableBitmap imagem;
        public GifVivo(Dispatcher d, string a, Action<WriteableBitmap> c, Action f) { tela = d; arq = a; comecou = c; falhou = f; Thread t = new Thread(Rodar); t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.Name = "gif"; t.Start(); }
        public void Parar() { fim = true; anda.Set(); }
        public bool Parado { set { if (parado == value) return; parado = value; if (!value) anda.Set(); } }
        void Rodar()
        {
            try
            {
                byte[] b; using (FileStream f = new FileStream(arq, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { if (f.Length > 80L * 1048576) throw new InvalidDataException("GIF com mais de 80 MB"); b = new byte[f.Length]; int n = 0, k; while (n < b.Length && (k = f.Read(b, n, b.Length - n)) > 0) n += k; }
                LeitorGif g = new LeitorGif(b); System.Diagnostics.Stopwatch s = System.Diagnostics.Stopwatch.StartNew();
                while (!fim)
                {
                    while (parado && !fim) anda.WaitOne(1000); if (fim) break; double ini = s.Elapsed.TotalMilliseconds; if (!g.Proximo()) return;
                    tela.Invoke(new Action(delegate { if (!fim) Mostrar(g.Mesa, g.W, g.H); }), DispatcherPriority.Render); if (g.Sozinho) return; anda.WaitOne(Math.Max(8, (int)(g.Espera - (s.Elapsed.TotalMilliseconds - ini))));
                }
            }
            catch (Exception e) { if (fim) return; Registro.Erro("gif " + Path.GetFileName(arq), e); tela.BeginInvoke(new Action(delegate { if (!fim) falhou(); })); }
        }
        void Mostrar(int[] p, int w, int h) { bool nova = imagem == null; if (nova) imagem = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgra32, null); imagem.WritePixels(new Int32Rect(0, 0, w, h), p, w * 4, 0); if (nova) comecou(imagem); }
    }

    public partial class Widget
    {
        public static readonly string[] Trocas = { "Esmaecer", "Deslizar", "Subir", "Aproximar", "Afastar", "Cortina", "Virar", "Sem animação", "Sortida" };
        public static readonly string[] Encaixes = { "Do formato de cada um", "Preencher o quadro", "Inteiro dentro do quadro" };
        public static readonly string[] Quadros = { "Sem moldura", "Linha", "Polaroid", "Passe-partout", "Dupla" };
        bool DeMidia { get { return C.Tipo == "foto" || C.Tipo == "video"; } }
        static Color MinhaCor(string c, Color p) { Color k; return Aj.Cor(c, out k) ? k : p; }
        Action<int> avanca; Func<string> mostrando; Action pausa; // o que o menu do botao direito usa
        static readonly Dictionary<string, string> onde = new Dictionary<string, string>(); // trocar o tema refaz o widget, e ele continua do mesmo arquivo
        void AcoesDaMidia(List<Opcao> l)
        {
            if (!DeMidia || mostrando == null) return; string a = mostrando(); if (avanca != null) { l.Add(new Opcao("Próxima", "depois", delegate { if (avanca != null) avanca(1); })); l.Add(new Opcao("Anterior", "antes", delegate { if (avanca != null) avanca(-1); })); }
            if (avanca != null || C.Tipo == "video") l.Add(new Opcao(C.Pausado ? "Continuar" : "Pausar", C.Pausado ? "tocar" : "pausa", delegate { C.Pausado = !C.Pausado; Tema.C.Salvar(); if (pausa != null) pausa(); })); if (a != null) l.Add(new Opcao("Abrir o arquivo", "olho", delegate { Apps.Uri(a); })); if (l.Count > 0) l.Add(new Opcao(null, null, null));
        }

        // ---------- A moldura em volta: recebe o miolo e o nome do arquivo ----------
        Border Emoldurar(FrameworkElement miolo, out TextBlock nome)
        {
            Color cor = MinhaCor(C.BordaCor, C.Quadro == 2 || C.Quadro == 3 ? Color.FromRgb(250, 248, 244) : Tema.Ac), tinta1 = C.Quadro == 2 || C.Quadro == 3 ? (cor.R * 3 + cor.G * 6 + cor.B > 1300 ? Color.FromRgb(50, 48, 46) : Colors.White) : Tema.Tinta; double e = C.Quadro == 0 ? 0 : C.Borda > 0 ? C.Borda : C.Quadro == 1 ? 3 : C.Quadro == 4 ? 2 : 14;
            nome = Txt(14, tinta1, false); nome.HorizontalAlignment = HorizontalAlignment.Center; nome.Margin = new Thickness(6, 7, 6, C.Quadro >= 2 && C.Quadro < 4 ? 1 : 3); nome.Visibility = C.Legenda ? Visibility.Visible : Visibility.Collapsed;
            DockPanel d = new DockPanel(); DockPanel.SetDock(nome, Dock.Bottom); d.Children.Add(nome); d.Children.Add(miolo); Border b = new Border(); b.CornerRadius = new CornerRadius(C.Quadro == 0 ? 0 : C.Raio); b.Child = d;
            if (C.Quadro == 1) { b.BorderBrush = Tema.B(cor); b.BorderThickness = new Thickness(e); }
            else if (C.Quadro == 2) { b.Background = Tema.B(cor); b.Padding = new Thickness(e, e, e, C.Legenda ? e * .6 : e * 3.2); b.CornerRadius = new CornerRadius(Math.Min(C.Raio, 6)); }
            else if (C.Quadro == 3) { b.Background = Tema.B(cor); b.Padding = new Thickness(e); }
            else if (C.Quadro == 4) { b.BorderBrush = Tema.B(cor); b.BorderThickness = new Thickness(e); b.Padding = new Thickness(e * 2 + 3); }
            return b;
        }
        // A curva de dentro acompanha a de fora
        double RaioDentro { get { double e = C.Borda > 0 ? C.Borda : C.Quadro == 1 ? 3 : C.Quadro == 4 ? 2 : 14; return C.Quadro == 0 ? C.Raio : C.Quadro == 2 ? 2 : Math.Max(0, C.Raio - (C.Quadro == 4 ? e * 3 + 3 : e)); } }
        // O espaco que um arquivo destas medidas ocupa
        Size Caber(double w, double h) { if (C.Encaixe != 0 || w < 1 || h < 1) return new Size(C.Largura, C.Altura); double k = Math.Min((double)C.Largura / w, (double)C.Altura / h); return new Size(Math.Max(60, Math.Round(w * k)), Math.Max(45, Math.Round(h * k))); }
        static void Medir(FrameworkElement f, Size s, double raio) { f.Width = s.Width; f.Height = s.Height; f.Clip = raio > 0 ? new RectangleGeometry(new Rect(s), raio, raio) : new RectangleGeometry(new Rect(s)); }
        FrameworkElement Vazio(string t) { Border b = new Border(); b.Width = Math.Max(200, Math.Min(320, C.Largura)); b.Height = Math.Max(120, Math.Min(200, C.Altura)); b.Background = Tema.B(Tema.Vidrar(Tema.Fundo, C.Opac)); b.CornerRadius = new CornerRadius(C.Raio); TextBlock x = Ui.Texto(t, 15, Tema.Fraca, false); x.Margin = new Thickness(20); x.TextAlignment = TextAlignment.Center; x.VerticalAlignment = VerticalAlignment.Center; b.Child = x; return b; }
        bool Coberto() { IntPtr f = Nat.GetForegroundWindow(); return !IsVisible || f != IntPtr.Zero && IsZoomed(f); }

        // ---------- A fila de arquivos da pasta ----------
        class Fila
        {
            readonly string pasta; readonly bool sub, sorteia; readonly string[] tipos; List<string> l = new List<string>(); int i = -1; public int Quantos { get { return l.Count; } } static readonly Random dado = new Random();
            public Fila(string p, bool s, bool r, string[] t, string de) { pasta = p; sub = s; sorteia = r; tipos = t; Reler(); if (de != null) i = l.IndexOf(de) - 1; if (i < -1) i = -1; }
            void Reler() { l = Album.Ler(pasta, sub, tipos); if (sorteia) lock (dado) for (int k = l.Count - 1; k > 0; k--) { int j = dado.Next(k + 1); string x = l[k]; l[k] = l[j]; l[j] = x; } }
            // Ao dar a volta, a pasta e lida de novo: foto nova entra sozinha
            public string Passar(int p) { if (l.Count == 0 || p > 0 && i + p >= l.Count) { string era = i >= 0 && i < l.Count ? l[i] : null; Reler(); i = -1; if (l.Count > 1 && l[0] == era) i = 0; } if (l.Count == 0) return null; i = ((i + p) % l.Count + l.Count) % l.Count; return l[i]; }
        }

        // ---------- Foto, ou apresentacao de fotos ----------
        FrameworkElement Foto()
        {
            casca.Padding = new Thickness(0); casca.Background = Tema.B(Color.FromArgb(1, 0, 0, 0)); bool pasta = !string.IsNullOrEmpty(C.Pasta); if (!pasta && string.IsNullOrEmpty(C.Imagem)) return Vazio("Escolha uma foto ou uma pasta em Widgets, nas configurações.");
            Grid palco = new Grid(); TextBlock nome; Border fora = Emoldurar(palco, out nome); Border tudo = new Border(); tudo.Child = Vazio("Abrindo..."); Border atual = null; string aqui = null, id = C.Id ?? ""; bool limpo = false, lendo = false; Fila fila = null; int erros = 0; double escala = dpi * C.Tamanho / 100;
            DispatcherTimer t = new DispatcherTimer(DispatcherPriority.Background); t.Interval = TimeSpan.FromSeconds(C.Tempo); double op = Math.Max(.2, C.Opac / 100.0);
            Action<string, BitmapSource, int> mostra = delegate(string arq, BitmapSource b, int passo)
            {
                Size s = Caber(b.Width * b.DpiX / 96, b.Height * b.DpiY / 96); ImageBrush p = new ImageBrush(b); p.Stretch = C.Encaixe == 2 ? Stretch.Uniform : Stretch.UniformToFill; p.Opacity = op; RenderOptions.SetBitmapScalingMode(p, BitmapScalingMode.HighQuality); p.Freeze();
                Border nova = new Border(); nova.Background = p; Border velha = atual; atual = nova; if (C.Encaixe == 2) palco.Background = Tema.B(Tema.Vidrar(Tema.Fundo, C.Opac)); Medir(palco, s, RaioDentro); palco.Children.Add(nova); nome.MaxWidth = s.Width - 12; nome.Text = Path.GetFileNameWithoutExtension(arq); if (tudo.Child != fora) tudo.Child = fora; aqui = arq; onde[id] = arq;
                if (velha == null) return; Transicao(palco, velha, nova, s, passo);
            };
            Action<int> passa = null; passa = delegate(int passo)
            {
                if (lendo || limpo) return; lendo = true; string era; onde.TryGetValue(id, out era); double lw = C.Largura * escala, lh = C.Altura * escala; bool cheio = C.Encaixe == 1;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    string arq = null; BitmapSource b = null; bool vazia = false;
                    for (int n = 0; n < 6 && b == null && !vazia; n++) try
                        {
                            if (pasta) { if (fila == null) fila = new Fila(C.Pasta, C.Subpastas, C.Sortear, Album.FOTOS, era); arq = fila.Passar(passo == 0 ? 1 : passo); vazia = arq == null; if (vazia || arq == aqui && fila.Quantos == 1) break; } else arq = C.Imagem;
                            if (!vazia) b = Album.Foto(arq, cheio ? lw : lw, lh); if (!pasta) break;
                        }
                        catch (Exception e) { if (n == 0) Registro.Erro("foto do widget", e); if (!pasta) break; }
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        lendo = false; if (limpo || fim) return; if (b != null) { erros = 0; mostra(arq, b, passo); } else if (vazia || aqui == null) { erros++; aqui = null; atual = null; palco.Children.Clear(); tudo.Child = Vazio(pasta ? "Nenhuma foto nesta pasta." : "Não consegui abrir esta foto."); }
                        if (pasta && !C.Pausado) { t.Stop(); t.Interval = TimeSpan.FromSeconds(erros > 0 ? 30 : C.Tempo); t.Start(); }
                    }));
                });
            };
            t.Tick += delegate { if (Coberto()) { t.Interval = TimeSpan.FromSeconds(2); return; } passa(1); };
            mostrando = delegate { return aqui; }; if (pasta) { avanca = passa; pausa = delegate { if (C.Pausado) t.Stop(); else passa(1); }; } limpa = delegate { limpo = true; t.Stop(); palco.Children.Clear(); }; passa(0); return tudo;
        }
        static void Animar(IAnimatable o, DependencyProperty p, double de, double para, double ms, Action fim) { DoubleAnimation a = new DoubleAnimation(de, para, TimeSpan.FromMilliseconds(ms)); a.EasingFunction = Tema.Suave; if (fim != null) a.Completed += delegate { fim(); }; o.BeginAnimation(p, a); }
        static readonly Random sorte = new Random();
        void Transicao(Grid palco, Border velha, Border nova, Size s, int passo)
        {
            int k = C.Troca; if (k == Trocas.Length - 1) k = sorte.Next(Trocas.Length - 2); double ms = Math.Min(700, C.Tempo * 400.0), lado = passo < 0 ? -1 : 1; Action some = delegate { palco.Children.Remove(velha); }; if (k == 7 || !Tema.C.Animar) { some(); return; }
            if (k == 1 || k == 2)
            {
                TranslateTransform a = new TranslateTransform(), b = new TranslateTransform(); velha.RenderTransform = a; nova.RenderTransform = b; DependencyProperty eixo = k == 1 ? TranslateTransform.XProperty : TranslateTransform.YProperty; double d = (k == 1 ? s.Width : s.Height) * lado; Animar(a, eixo, 0, -d, ms, some); Animar(b, eixo, d, 0, ms, null); return;
            }
            if (k == 5) { RectangleGeometry g = new RectangleGeometry(); nova.Clip = g; RectAnimation r = new RectAnimation(new Rect(lado > 0 ? 0 : s.Width, 0, 0, s.Height), new Rect(0, 0, s.Width, s.Height), TimeSpan.FromMilliseconds(ms)); r.EasingFunction = Tema.Suave; r.Completed += delegate { nova.Clip = null; some(); }; g.BeginAnimation(RectangleGeometry.RectProperty, r); return; }
            ScaleTransform z = new ScaleTransform(1, 1);
            if (k == 6) { nova.RenderTransformOrigin = velha.RenderTransformOrigin = new Point(.5, .5); velha.RenderTransform = z; nova.Visibility = Visibility.Hidden; Animar(z, ScaleTransform.ScaleXProperty, 1, 0, ms / 2, delegate { some(); ScaleTransform y = new ScaleTransform(0, 1); nova.RenderTransform = y; nova.Visibility = Visibility.Visible; Animar(y, ScaleTransform.ScaleXProperty, 0, 1, ms / 2, null); }); return; }
            if (k == 3 || k == 4) { nova.RenderTransformOrigin = new Point(.5, .5); nova.RenderTransform = z; double de = k == 3 ? .8 : 1.25; Animar(z, ScaleTransform.ScaleXProperty, de, 1, ms, null); Animar(z, ScaleTransform.ScaleYProperty, de, 1, ms, null); }
            Animar(nova, UIElement.OpacityProperty, 0, 1, ms, null); Animar(velha, UIElement.OpacityProperty, 1, 0, ms, some);
        }

        // ---------- Video ou GIF ----------
        FrameworkElement Filme()
        {
            casca.Padding = new Thickness(0); casca.Background = Tema.B(Color.FromArgb(1, 0, 0, 0)); bool pasta = !string.IsNullOrEmpty(C.Pasta); if (!pasta && string.IsNullOrEmpty(C.Imagem)) return Vazio("Escolha um vídeo, um GIF ou uma pasta em Widgets, nas configurações.");
            Grid palco = new Grid(); if (C.Encaixe == 2) palco.Background = Tema.B(Tema.Vidrar(Tema.Fundo, C.Opac)); palco.Opacity = Math.Max(.2, C.Opac / 100.0); TextBlock nome; Border fora = Emoldurar(palco, out nome); Border tudo = new Border(); tudo.Child = Vazio("Abrindo..."); string aqui = null, id = C.Id ?? ""; bool limpo = false, parado = false, lendo = false; int erros = 0; Fila fila = null; GifVivo gif = null; MediaElement filme = null; DateTime desde = DateTime.Now;
            Stretch jeito = C.Encaixe == 2 ? Stretch.Uniform : Stretch.UniformToFill; Action solta = delegate { if (gif != null) gif.Parar(); gif = null; if (filme != null) { MediaElement m = filme; filme = null; m.Stop(); m.Close(); } palco.Children.Clear(); };
            Action<double, double> pronto = delegate(double w, double h) { Size s = Caber(w, h); Medir(palco, s, RaioDentro); nome.MaxWidth = s.Width - 12; nome.Text = Path.GetFileNameWithoutExtension(aqui); if (tudo.Child != fora) tudo.Child = fora; erros = 0; desde = DateTime.Now; };
            Action<int> passa = null; Action falha = delegate { solta(); if (pasta && fila != null && ++erros < Math.Min(5, fila.Quantos)) { passa(1); return; } tudo.Child = Vazio(aqui == null ? "Nenhum vídeo ou GIF nesta pasta." : "O Windows não conseguiu tocar " + Path.GetFileName(aqui) + ". Vídeos .mp4 e .wmv costumam funcionar."); };
            Action<string> toca = delegate(string arq)
            {
                solta(); aqui = arq; if (arq == null || !File.Exists(arq)) { falha(); return; } onde[id] = arq;
                if (Album.Do(arq, new[] { ".gif" })) { GifVivo g = null; g = gif = new GifVivo(Dispatcher, arq, delegate(WriteableBitmap b) { if (limpo || gif != g && gif != null) return; Image i = new Image(); i.Source = b; i.Stretch = jeito; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.LowQuality); palco.Children.Add(i); pronto(b.PixelWidth, b.PixelHeight); }, falha); g.Parado = parado; return; }
                MediaElement f = filme = new MediaElement(); f.LoadedBehavior = f.UnloadedBehavior = MediaState.Manual; f.Stretch = jeito; f.IsMuted = C.Som <= 0; f.Volume = C.Som / 100.0; f.MediaOpened += delegate { if (filme == f) pronto(f.NaturalVideoWidth, f.NaturalVideoHeight); }; f.MediaFailed += delegate(object o, ExceptionRoutedEventArgs e) { if (filme != f) return; Registro.Erro("video do widget", e.ErrorException); falha(); };
                f.MediaEnded += delegate { if (filme != f) return; if (pasta && fila != null && fila.Quantos > 1) passa(1); else { f.Position = TimeSpan.Zero; f.Play(); } }; palco.Children.Add(f); if (tudo.Child != fora) { Medir(palco, Caber(16, 9), RaioDentro); tudo.Child = fora; } f.Source = new Uri(arq); if (!parado) f.Play(); else f.Pause();
            };
            passa = delegate(int p)
            {
                if (limpo || lendo) return; if (!pasta) { toca(C.Imagem); return; } lendo = true; string era; onde.TryGetValue(id, out era); if (fila == null && era != null) p = 1;
                ThreadPool.QueueUserWorkItem(delegate { string a = null; try { if (fila == null) fila = new Fila(C.Pasta, C.Subpastas, C.Sortear, Album.FILMES, era); a = fila.Passar(p == 0 ? 1 : p); } catch (Exception e) { Registro.Erro("pasta de videos", e); } Dispatcher.BeginInvoke(new Action(delegate { lendo = false; if (!limpo && !fim) toca(a); })); });
            };
            // Coberto por um programa, em tela cheia ou pausado: nao gasta nada
            Action ver = delegate { bool p = C.Pausado || Coberto(); if (p != parado) { parado = p; if (gif != null) gif.Parado = p; if (filme != null) { if (p) filme.Pause(); else filme.Play(); } } if (!p && pasta && gif != null && fila != null && fila.Quantos > 1 && (DateTime.Now - desde).TotalSeconds > C.Tempo) passa(1); };
            DispatcherTimer t = new DispatcherTimer(DispatcherPriority.Background); t.Interval = TimeSpan.FromMilliseconds(500); t.Tick += delegate { ver(); }; t.Start(); pausa = ver; mostrando = delegate { return aqui; }; if (pasta) avanca = passa; limpa = delegate { limpo = true; t.Stop(); solta(); }; parado = C.Pausado; passa(0); return tudo;
        }
    }
}
