// Os sons das notificacoes: feitos aqui mesmo, na hora, sem nenhum arquivo de audio. Tambem toca o do Windows e um .wav da pessoa, sempre no volume escolhido.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace BarraLateral
{
    public static class SonsDeAviso
    {
        [DllImport("winmm.dll", EntryPoint = "PlaySoundW", SetLastError = true)] static extern bool PlaySound(IntPtr som, IntPtr mod, uint f);
        const int HZ = 32000; public const int WINDOWS = 0, MEU = 1000;
        // Uma nota: frequencia, inicio, duracao, volume, timbre, frequencia final (0: a mesma)
        struct N { public double F, I, D, V, G; public int T; }
        static N n(double f, double i, double d, double v, int t, double g) { N x; x.F = f; x.I = i; x.D = d; x.V = v; x.T = t; x.G = g; return x; }
        static N n(double f, double i, double d, double v, int t) { return n(f, i, d, v, t, 0); }
        // timbres: 0 seno, 2 marimba, 7 piano eletrico. O numero de cada som fica salvo na configuracao: nao mudar
        public static readonly string[] Nomes = { "Do Windows", "Piano", "Bolha", "Marimba", "Suave", "Passarinho" }; public static readonly int[] Ids = { WINDOWS, 7, 4, 5, 13, 15 };
        public static bool Existe(int som) { return som == MEU || Array.IndexOf(Ids, som) >= 0; }
        static N[] Receita(int i)
        {
            switch (i)
            {
                case 4: return new[] { n(260, 0, .09, .8, 0, 620), n(340, .11, .09, .7, 0, 820), n(460, .21, .12, .6, 0, 1100) };
                case 5: return new[] { n(523.3, 0, .5, .8, 2), n(659.3, .11, .5, .75, 2), n(784, .22, .7, .7, 2) };
                case 7: return new[] { n(440, 0, .9, .6, 7), n(659.3, .14, 1.1, .6, 7) };
                case 13: return new[] { n(349.2, 0, 1.1, .5, 0), n(440, .05, 1.1, .4, 0), n(523.3, .1, 1.2, .4, 0) };
                case 15: return new[] { n(2400, 0, .07, .35, 0, 3500), n(3100, .1, .06, .35, 0, 2300), n(2500, .19, .1, .35, 0, 3800) };
            }
            return null;
        }
        static short[] Compor(int i)
        {
            N[] r = Receita(i); if (r == null) return null; double fim = 0; foreach (N x in r) fim = Math.Max(fim, x.I + x.D); double[] s = new double[(int)((fim + .05) * HZ)];
            foreach (N x in r)
            {
                int a = (int)(x.I * HZ), q = (int)(x.D * HZ); double fase = 0;
                for (int k = 0; k < q; k++)
                {
                    double t = k / (double)HZ, p = k / (double)q, f = x.G > 0 ? x.F * Math.Pow(x.G / x.F, p) : x.F; fase += 2 * Math.PI * f / HZ; double v, env = Math.Min(1, t / .004) * Math.Min(1, (1 - p) / .08);
                    switch (x.T)
                    {
                        case 2: v = Math.Sin(fase) * Math.Exp(-9 * t) + .35 * Math.Sin(fase * 4) * Math.Exp(-26 * t); break;
                        case 7: v = (Math.Sin(fase) + .3 * Math.Sin(fase * 2) * Math.Exp(-5 * t) + .12 * Math.Sin(fase * 7) * Math.Exp(-18 * t)) * Math.Exp(-3.2 * t) * .8; break;
                        default: v = Math.Sin(fase) * Math.Exp(-2.2 * p); break;
                    }
                    if (a + k < s.Length) s[a + k] += v * env * x.V;
                }
            }
            double pico = .001; foreach (double v in s) pico = Math.Max(pico, Math.Abs(v)); short[] o = new short[s.Length]; for (int k = 0; k < o.Length; k++) o[k] = (short)(s[k] / pico * 26000); return o;
        }

        static readonly object trava = new object(); static GCHandle preso;
        // volume de 0 a 100. A escuta humana nao e linear: metade da barrinha soa como metade
        public static void Tocar(int som, string meu, int volume) { if (volume <= 0) return; ThreadPool.QueueUserWorkItem(delegate { try { Toca(Preparar(som, meu, volume)); } catch (Exception e) { Registro.Erro("som de aviso", e); } }); }
        public static byte[] Preparar(int som, string meu, int volume)
        {
            double g = Math.Pow(Math.Min(100, volume) / 100.0, 1.7); if (som != MEU && som != WINDOWS && Existe(som)) return Montar(Compor(som), 1, HZ, g);
            string a = som == MEU ? meu : DoWindows(); if (string.IsNullOrEmpty(a) || !File.Exists(a)) return som == MEU ? Montar(Compor(4), 1, HZ, g) : null; if (new FileInfo(a).Length > 12000000) return null; return Ler(File.ReadAllBytes(a), g);
        }
        static void Toca(byte[] b)
        {
            if (b == null) return; lock (trava) { PlaySound(IntPtr.Zero, IntPtr.Zero, 0); if (preso.IsAllocated) preso.Free(); preso = GCHandle.Alloc(b, GCHandleType.Pinned); PlaySound(preso.AddrOfPinnedObject(), IntPtr.Zero, 0x4 | 0x1 | 0x2); }
        }
        public static void Parar() { lock (trava) { PlaySound(IntPtr.Zero, IntPtr.Zero, 0); if (preso.IsAllocated) preso.Free(); } }
        static byte[] Montar(short[] s, int canais, int hz, double g)
        {
            MemoryStream m = new MemoryStream(44 + s.Length * 2); BinaryWriter w = new BinaryWriter(m); w.Write(0x46464952); w.Write(36 + s.Length * 2); w.Write(0x45564157); w.Write(0x20746d66); w.Write(16); w.Write((short)1); w.Write((short)canais); w.Write(hz); w.Write(hz * canais * 2); w.Write((short)(canais * 2)); w.Write((short)16); w.Write(0x61746164); w.Write(s.Length * 2); foreach (short x in s) w.Write((short)(x * g)); w.Flush(); return m.ToArray();
        }
        // Le um .wav comum (8, 16, 24 ou 32 bits) e devolve o mesmo som no volume pedido. null: um formato que nao da para ajustar
        public static byte[] Ler(byte[] b, double g)
        {
            if (b.Length < 44 || BitConverter.ToInt32(b, 0) != 0x46464952 || BitConverter.ToInt32(b, 8) != 0x45564157) return null; int p = 12, tipo = 0, canais = 0, hz = 0, bits = 0;
            while (p + 8 <= b.Length)
            {
                int id = BitConverter.ToInt32(b, p), t = BitConverter.ToInt32(b, p + 4); p += 8; if (t < 0 || t > b.Length - p) t = b.Length - p;
                if (id == 0x20746d66 && t >= 16) { tipo = BitConverter.ToUInt16(b, p); canais = BitConverter.ToInt16(b, p + 2); hz = BitConverter.ToInt32(b, p + 4); bits = BitConverter.ToInt16(b, p + 14); if (tipo == 0xFFFE && t >= 26) tipo = BitConverter.ToUInt16(b, p + 24); }
                else if (id == 0x61746164)
                {
                    int c = bits / 8; if (canais < 1 || canais > 8 || hz < 4000 || !(tipo == 1 && c >= 1 && c <= 4 || tipo == 3 && c == 4)) return null; int q = Math.Min(t / c, hz * canais * 15); short[] s = new short[q];
                    for (int i = 0; i < q; i++) { int k = p + i * c; double v = tipo == 3 ? Math.Max(-1, Math.Min(1, BitConverter.ToSingle(b, k))) * 32767 : c == 1 ? (b[k] - 128) * 256 : c == 2 ? BitConverter.ToInt16(b, k) : c == 3 ? (short)(b[k + 1] | b[k + 2] << 8) : BitConverter.ToInt32(b, k) >> 16; s[i] = (short)v; }
                    return Montar(s, canais, hz, g);
                }
                p += t + (t & 1);
            }
            return null;
        }
        // O som que esta escolhido no Windows para as notificacoes
        public static string DoWindows()
        {
            foreach (string k in new[] { "Notification.Default", "SystemNotification", ".Default" }) try { using (RegistryKey r = Registry.CurrentUser.OpenSubKey(@"AppEvents\Schemes\Apps\.Default\" + k + @"\.Current")) { string v = r == null ? null : r.GetValue(null) as string; if (!string.IsNullOrEmpty(v)) { v = Environment.ExpandEnvironmentVariables(v); if (File.Exists(v)) return v; } } } catch (Exception) { }
            string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Media\Windows Notify System Generic.wav"); return File.Exists(p) ? p : null;
        }
    }
}
