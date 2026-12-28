// O papel de parede animado de outro programa, como o Wallpaper Engine, dentro da tela de login.
// So copia o que ele ja desenha: nada nele e mudado, e a tela de login continua opaca e fechada.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BarraLateral
{
    public sealed class PapelVivo
    {
        [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref CABECA b, uint uso, out IntPtr bits, IntPtr sec, uint off);
        [DllImport("gdi32.dll")] static extern bool GdiFlush();
        [StructLayout(LayoutKind.Sequential)] struct CABECA { public int Size, W, H; public short Planos, Bits; public int Comp, Img, X, Y, Usadas, Imp, Cores; }

        // Um desenho da janela dele, guardado em memoria comum
        sealed class Copia : IDisposable
        {
            public readonly int W, H; public readonly int[] P; readonly IntPtr dc, bmp, antes, bits;
            public Copia(int w, int h)
            {
                W = w; H = h; P = new int[w * h]; dc = CreateCompatibleDC(IntPtr.Zero); CABECA c = new CABECA(); c.Size = 40; c.W = w; c.H = -h; c.Planos = 1; c.Bits = 32; bmp = CreateDIBSection(dc, ref c, 0, out bits, IntPtr.Zero, 0); if (bmp == IntPtr.Zero) { DeleteDC(dc); dc = IntPtr.Zero; throw new OutOfMemoryException("copia do papel animado"); } antes = SelectObject(dc, bmp);
            }
            public bool Tirar(IntPtr j) { if (!PrintWindow(j, dc, 2)) return false; GdiFlush(); Marshal.Copy(bits, P, 0, P.Length); for (int i = W / 7; i < P.Length; i += P.Length / 997 + 1) if ((P[i] & 0xFFFFFF) != 0) return true; return false; } // toda preta: o programa ainda nao desenhou nada
            public void Dispose() { if (dc == IntPtr.Zero) return; SelectObject(dc, antes); DeleteObject(bmp); DeleteDC(dc); }
        }
        [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
        // Um quadro usado direto da memoria do Windows e solto em seguida, sem copia
        public static bool Pecas(IntPtr j, Action<RECT, IntPtr, int, int> usa)
        {
            RECT r; int w, h; if (!Medida(j, out w, out h) || IsHungAppWindow(j) || !NatJ.GetWindowRect(j, out r)) return false;
            try { using (Tela t = new Tela(w, h)) { if (t.Bits == IntPtr.Zero || !PrintWindow(j, t.Dc, 2)) return false; GdiFlush(); bool tem = false; for (long i = w / 7; i < (long)w * h && !tem; i += (long)w * h / 997 + 1) tem = (Marshal.ReadInt32(new IntPtr(t.Bits.ToInt64() + i * 4)) & 0xFFFFFF) != 0; if (tem) usa(r, t.Bits, w, h); return tem; } } catch (Exception e) { Registro.Erro("canto do papel animado", e); return false; }
        }
        static bool Medida(IntPtr j, out int w, out int h) { RECT r; w = h = 0; if (j == IntPtr.Zero || !NatJ.GetWindowRect(j, out r)) return false; w = r.Right - r.Left; h = r.Bottom - r.Top; return w >= 64 && h >= 64 && w <= 8192 && h <= 8192; }

        // Um quadro so, no tamanho pedido: para a previa, e para a tela ja nascer com a imagem certa
        public static int[] Quadro(int w, int h)
        {
            try
            {
                IntPtr j = FundoTela.JanelaDoOutro(); int jw, jh; if (!Medida(j, out jw, out jh)) return null;
                using (Copia c = new Copia(jw, jh))
                {
                    if (!c.Tirar(j)) return null; if (jw == w && jh == h) return c.P; double k = Math.Min((double)jw / w, (double)jh / h), x0 = (jw - w * k) / 2, y0 = (jh - h * k) / 2; int n = Math.Max(1, (int)Math.Round(k)); int[] p = new int[w * h];
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                        {
                            int r = 0, g = 0, b = 0, q = 0, sx = (int)(x0 + x * k), sy = (int)(y0 + y * k); for (int v = 0; v < n && sy + v < jh; v++) for (int u = 0; u < n && sx + u < jw; u++) { int z = c.P[(sy + v) * jw + sx + u]; r += z >> 16 & 255; g += z >> 8 & 255; b += z & 255; q++; }
                            if (q > 0) p[y * w + x] = r / q << 16 | g / q << 8 | b / q;
                        }
                    return p;
                }
            }
            catch (Exception e) { Registro.Erro("quadro do papel animado", e); return null; }
        }

        // ---------- Ao vivo ----------
        readonly Dispatcher tela; readonly Action<BitmapSource, BitmapSource> chegou; volatile bool fim; readonly AutoResetEvent anda = new AutoResetEvent(false); WriteableBitmap nitida, borrada; public int Quadros; const int FATOR = 8;
        public PapelVivo(Dispatcher d, Action<BitmapSource, BitmapSource> a) { tela = d; chegou = a; Thread t = new Thread(Rodar); t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.Name = "papel animado"; t.Start(); }
        public void Parar() { fim = true; anda.Set(); }
        void Rodar()
        {
            Copia c = null; try
            {
                int visto = 0; int[] a = null, z = null; int luz = (int)((100 - Aj.N("login.brilho")) * 2.56); double raio = Aj.N("login.borrao"); Stopwatch s = new Stopwatch();
                while (!fim)
                {
                    IntPtr j = FundoTela.JanelaDoOutro(); int w, h; if (!Medida(j, out w, out h)) { anda.WaitOne(1000); continue; } // ainda abrindo, ou trocando de papel: a ultima imagem fica
                    if (c == null || c.W != w || c.H != h) { if (c != null) c.Dispose(); c = null; c = new Copia(w, h); a = new int[(w / FATOR) * (h / FATOR)]; z = new int[a.Length]; visto = 0; }
                    for (int volta = 0; volta < 60 && !fim; volta++)
                    {
                        s.Restart(); if (!c.Tirar(j)) { anda.WaitOne(500); break; } int marca = 17; for (int i = 0; i < c.P.Length; i += 251) marca = unchecked(marca * 31 + c.P[i]);
                        if (marca != visto)
                        {
                            visto = marca; if (luz < 256) for (int i = 0; i < c.P.Length; i++) { uint k = (uint)c.P[i]; c.P[i] = (int)(((k & 0xFF00FF) * (uint)luz >> 8 & 0xFF00FF) | ((k & 0xFF00) * (uint)luz >> 8 & 0xFF00)); }
                            FundoLogin.Desfocar(c.P, w, h, FATOR, raio * h / 1080, a, z); Copia deste = c; int[] b = a; if (fim) break; tela.Invoke(new Action(delegate { if (!fim) Mostrar(deste, b); }), DispatcherPriority.Render);
                        }
                        // descansa pelo menos o dobro do que gastou: num PC fraco a animacao perde quadros, e a senha continua leve de digitar
                        int gasto = (int)s.ElapsedMilliseconds; anda.WaitOne(Math.Max(marca == visto ? 50 - gasto : 0, Math.Min(400, gasto)));
                    }
                }
            }
            catch (Exception e) { if (!fim) Registro.Erro("papel animado no login", e); } finally { if (c != null) c.Dispose(); }
        }
        void Mostrar(Copia c, int[] b)
        {
            int bw = c.W / FATOR, bh = c.H / FATOR; bool nova = nitida == null || nitida.PixelWidth != c.W || nitida.PixelHeight != c.H;
            if (nova) { nitida = new WriteableBitmap(c.W, c.H, 96, 96, PixelFormats.Bgr32, null); borrada = new WriteableBitmap(bw, bh, 96, 96, PixelFormats.Bgr32, null); }
            nitida.WritePixels(new Int32Rect(0, 0, c.W, c.H), c.P, c.W * 4, 0); borrada.WritePixels(new Int32Rect(0, 0, bw, bh), b, bw * 4, 0); Quadros++; if (nova) chegou(nitida, borrada);
        }
        public void Repetir() { if (nitida != null) chegou(nitida, borrada); }
    }
}
