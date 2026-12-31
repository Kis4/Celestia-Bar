// Papel de parede que troca sozinho: uma pasta de imagens, uma de cada vez. E os efeitos por cima dele.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BarraLateral
{
    // Nao ha relogio proprio: a hora diz qual e a imagem da vez, e quem cuida do papel de parede percebe que ela mudou
    public static class PapelDaPasta
    {
        static readonly string[] TIPOS = { ".jpg", ".jpeg", ".png", ".bmp" }; static readonly object trava = new object(); static List<string> lista; static string pasta; static DateTime leu; static int pulo; public static Action Mudou;
        static long Vez { get { return DateTime.Now.Ticks / TimeSpan.TicksPerMinute / Math.Max(1, Tema.C.FundoTempo) + pulo; } }
        public static string Atual()
        {
            lock (trava)
            {
                string p = Tema.C.FundoPasta; if (string.IsNullOrEmpty(p)) return null; if (lista == null || pasta != p || (DateTime.Now - leu).TotalMinutes > 10) { pasta = p; leu = DateTime.Now; lista = Album.Ler(p, false, TIPOS); } int n = lista.Count; if (n == 0) return null; long v = Vez; if (!Tema.C.FundoSortear) return lista[(int)(v % n)];
                // cada volta tem uma ordem propria, sempre a mesma para a mesma volta: nenhuma se repete antes de todas passarem
                int volta = (int)(v / n % int.MaxValue); int[] o = new int[n]; for (int i = 0; i < n; i++) o[i] = i; Random r = new Random(volta); for (int i = n - 1; i > 0; i--) { int j = r.Next(i + 1), x = o[i]; o[i] = o[j]; o[j] = x; } return lista[o[(int)(v % n)]];
            }
        }
        public static int Quantas { get { Atual(); lock (trava) return lista == null ? 0 : lista.Count; } }
        public static void Esquecer() { lock (trava) lista = null; }
        public static void Proximo() { lock (trava) pulo++; Action a = Mudou; if (a != null) a(); }
        // Com o tema tirado do papel de parede, as cores acompanham a imagem nova
        public static void Trocou() { if (Tema.C.FundoCores && Tema.C.Tema == 0 && !Cheia.Agora) { Action a = Mudou; if (a != null) a(); } }
    }

    public static class Efeitos
    {
        // Escurece e puxa para a cor de destaque, direto nos pontos da imagem
        public static void Tingir(Tela t, int escuro, int tinta, Color c)
        {
            if (escuro <= 0 && tinta <= 0) return; int[] l = new int[t.W]; int[] r = new int[256], g = new int[256], b = new int[256]; for (int i = 0; i < 256; i++) { double k = 1 - escuro / 100.0, q = tinta / 100.0; r[i] = (int)((i * (1 - q) + c.R * q) * k); g[i] = (int)((i * (1 - q) + c.G * q) * k); b[i] = (int)((i * (1 - q) + c.B * q) * k); }
            for (int y = 0; y < t.H; y++) { IntPtr p = new IntPtr(t.Bits.ToInt64() + (long)y * t.W * 4); Marshal.Copy(p, l, 0, t.W); for (int x = 0; x < t.W; x++) { int v = l[x]; l[x] = unchecked((int)0xFF000000) | r[v >> 16 & 255] << 16 | g[v >> 8 & 255] << 8 | b[v & 255]; } Marshal.Copy(l, 0, p, t.W); }
        }
        // Le a imagem pequena e a desfoca ali: esticada de volta, fica igual e custa pouco
        public static BitmapSource Borrar(string arq, int w, int h, int forca)
        {
            BitmapSource f; try { f = Album.Foto(arq, w / 4, h / 4); } catch (Exception e) { Registro.Erro("desfoque do papel de parede", e); return null; } if (f == null) return null; FormatConvertedBitmap c = new FormatConvertedBitmap(f, PixelFormats.Bgr32, null, 0); int cw = c.PixelWidth, ch = c.PixelHeight; int[] a = new int[cw * ch], z = new int[a.Length]; c.CopyPixels(a, cw * 4, 0);
            int raio = Math.Max(1, forca / 4); for (int i = 0; i < 3; i++) { Passar(a, z, cw, ch, raio); Passar(z, a, ch, cw, raio); } BitmapSource s = BitmapSource.Create(cw, ch, 96, 96, PixelFormats.Bgr32, null, a, cw * 4); s.Freeze(); return s;
        }
        // Media corrida de uma linha, escrita deitada: duas passadas desfocam nos dois sentidos
        static void Passar(int[] de, int[] para, int w, int h, int r)
        {
            int n = r * 2 + 1; for (int y = 0; y < h; y++)
            {
                int R = 0, G = 0, B = 0, o = y * w; for (int i = -r; i <= r; i++) { int v = de[o + Math.Max(0, Math.Min(w - 1, i))]; R += v >> 16 & 255; G += v >> 8 & 255; B += v & 255; }
                for (int x = 0; x < w; x++) { para[x * h + y] = R / n << 16 | G / n << 8 | B / n; int s = de[o + Math.Max(0, x - r)], e = de[o + Math.Min(w - 1, x + r + 1)]; R += (e >> 16 & 255) - (s >> 16 & 255); G += (e >> 8 & 255) - (s >> 8 & 255); B += (e & 255) - (s & 255); }
            }
        }
    }
}
