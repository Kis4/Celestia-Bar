// Diz se o som que sai do navegador e musica, ouvindo alguns segundos dele. Serve para videos em que nem o titulo nem o YouTube dizem que e musica.
// Nada e gravado nem enviado: o som vira uns poucos numeros na memoria e e descartado em seguida.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace BarraLateral
{
    [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioClient
    {
        [PreserveSig] int Initialize(int modo, int opcoes, long duracao, long periodo, IntPtr formato, IntPtr sessao); [PreserveSig] int GetBufferSize(out uint n); [PreserveSig] int GetStreamLatency(out long l); [PreserveSig] int GetCurrentPadding(out uint n); [PreserveSig] int IsFormatSupported(int modo, IntPtr f, out IntPtr perto); [PreserveSig] int GetMixFormat(out IntPtr f); [PreserveSig] int GetDevicePeriod(out long a, out long b);
        [PreserveSig] int Start(); [PreserveSig] int Stop(); [PreserveSig] int Reset(); [PreserveSig] int SetEventHandle(IntPtr h); [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    }
    [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioCaptureClient { [PreserveSig] int GetBuffer(out IntPtr dados, out uint quadros, out int marcas, out long pos, out long hora); [PreserveSig] int ReleaseBuffer(uint quadros); [PreserveSig] int GetNextPacketSize(out uint quadros); }

    // O que um trecho de som mostra. Tom: notas que se sustentam; Batida: ritmo que se repete; Vales: pausas tipicas de fala
    public struct Escuta
    {
        public bool Ouviu; public double Tom, Batida, Vales, Pontos;
        public override string ToString() { return !Ouviu ? "sem som" : string.Format(System.Globalization.CultureInfo.InvariantCulture, "tom {0:0.00} batida {1:0.00} vales {2:0.00} pontos {3:0.00}", Tom, Batida, Vales, Pontos); }
    }

    public static class Ouvido
    {
        const int N = 1024, PASSO = 512; const double MUSICA = .27, CERTEZA = .9, JANELA = 8;

        // ---------- Decisao, por video ----------
        class Fala { public int Nota, Vezes; public bool Sim; public DateTime Proxima, Usada; public string Ultima = ""; }
        static readonly Dictionary<string, Fala> falas = new Dictionary<string, Fala>(); static int ouvindo;
        // Programas que so repassam ou enfeitam o som dos outros
        static readonly HashSet<string> repassam = new HashSet<string> { "fxsound.exe", "voicemeeter.exe", "voicemeeterpro.exe", "voicemeeter8.exe", "voicemeeter8x64.exe", "steelseriessonar.exe", "nahimicsvc64.exe", "audiodg.exe", "wavelink.exe", "peace.exe" };
        public static string Relato(string titulo) { lock (falas) { Fala f; return falas.TryGetValue(titulo, out f) ? "som: " + f.Ultima + " nota " + f.Nota : ""; } }
        // Resposta na hora, com o que ja foi ouvido. Se ainda falta ouvir e so este video esta com som, escuta mais um trecho em segundo plano.
        // rigor: quantos pontos sao precisos. Um trecho com musica clara vale 2, um com musica vale 1, e fala tira pontos
        public static bool Musica(string titulo, string exe, bool tocando, int rigor)
        {
            Fala f; DateTime n = DateTime.UtcNow; lock (falas)
            {
                if (!falas.TryGetValue(titulo, out f)) { if (!tocando) return false; if (falas.Count >= 24) { string velha = null; DateTime d = DateTime.MaxValue; foreach (KeyValuePair<string, Fala> x in falas) if (x.Value.Usada < d) { d = x.Value.Usada; velha = x.Key; } falas.Remove(velha); } falas[titulo] = f = new Fala(); } f.Usada = n;
                if (!tocando || n < f.Proxima) return f.Sim;
            }
            if (Interlocked.CompareExchange(ref ouvindo, 1, 0) == 0) { Thread t = new Thread(delegate() { try { Trecho(f, exe, rigor); } catch (Exception e) { Registro.Erro("ouvir a musica", e); f.Proxima = DateTime.UtcNow.AddMinutes(1); } finally { ouvindo = 0; } }); t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.SetApartmentState(ApartmentState.MTA); t.Start(); }
            return f.Sim;
        }
        static bool So(string exe) { bool ele = false; foreach (string s in Sessoes.Soando()) { if (s == exe) ele = true; else if (!repassam.Contains(s)) return false; } return ele; }
        static void Trecho(Fala f, string exe, int rigor)
        {
            if (!So(exe)) { f.Ultima = "outro programa com som"; f.Proxima = DateTime.UtcNow.AddSeconds(6); return; } int n, taxa; float[] x = Ouvir(JANELA, out n, out taxa); if (x == null) { f.Ultima = "nao deu para ouvir"; f.Proxima = DateTime.UtcNow.AddMinutes(1); return; }
            Escuta e = Analisar(x, n, taxa); if (!e.Ouviu || !So(exe)) { f.Ultima = "trecho sem som ou misturado"; f.Proxima = DateTime.UtcNow.AddSeconds(4); return; } lock (falas) { Somar(f, e, rigor); f.Ultima = e.ToString(); }
        }
        static void Somar(Fala f, Escuta e, int rigor)
        {
            f.Vezes++; f.Nota += e.Pontos >= CERTEZA ? 2 : e.Pontos >= MUSICA ? 1 : e.Pontos < 0 ? -2 : -1; f.Nota = Math.Max(0, Math.Min(rigor + 3, f.Nota)); if (f.Nota >= rigor) f.Sim = true; else if (f.Nota == 0) f.Sim = false;
            f.Proxima = DateTime.UtcNow.AddSeconds(f.Sim ? 15 : f.Nota > 0 || f.Vezes < 4 ? 1 : f.Vezes < 12 ? 15 : 45);
        }
        // Para conferir: a mesma decisao, com uma lista de trechos. Devolve em qual deles virou musica (0: nunca) e se terminou como musica
        public static int Simular(IEnumerable<Escuta> l, int rigor, out bool fim) { Fala f = new Fala(); int i = 0, r = 0; foreach (Escuta e in l) { i++; Somar(f, e, rigor); if (f.Sim && r == 0) r = i; } fim = f.Sim; return r; }


        // ---------- Captura ----------
        [DllImport("ole32.dll")] static extern void CoTaskMemFree(IntPtr p);
        // Ouve o que sai pela saida de som padrao (nunca o microfone). Devolve em mono, perto de 12 mil amostras por segundo; nulo se nao deu
        public static float[] Ouvir(double segundos, out int n, out int taxa)
        {
            n = taxa = 0; object en = null, o = null, c = null; IMMDevice d = null; IntPtr fmt = IntPtr.Zero; IAudioClient cli = null; bool andando = false;
            try
            {
                en = new MMDeviceEnumerator(); if (((IMMDeviceEnumerator)en).GetDefaultAudioEndpoint(0, 1, out d) != 0 || d == null) return null; Guid g = typeof(IAudioClient).GUID; if (d.Activate(ref g, 23, IntPtr.Zero, out o) != 0) return null; cli = (IAudioClient)o; if (cli.GetMixFormat(out fmt) != 0) return null;
                int tipo = (ushort)Marshal.ReadInt16(fmt, 0), canais = Marshal.ReadInt16(fmt, 2), hz = Marshal.ReadInt32(fmt, 4), bits = Marshal.ReadInt16(fmt, 14); if (tipo == 0xFFFE) tipo = Marshal.ReadInt32(fmt, 24); if (tipo != 3 || bits != 32 || canais < 1 || hz < 8000) return null;
                if (cli.Initialize(0, 0x20000, 10000000, 0, fmt, IntPtr.Zero) != 0) return null; Guid gc = typeof(IAudioCaptureClient).GUID; if (cli.GetService(ref gc, out c) != 0) return null; IAudioCaptureClient cap = (IAudioCaptureClient)c;
                int junta = Math.Max(1, (int)Math.Round(hz / 12000.0)), tem = 0; taxa = hz / junta; float[] r = new float[(int)(segundos * taxa)], lido = new float[0]; double soma = 0; if (cli.Start() != 0) return null; andando = true; DateTime fim = DateTime.UtcNow.AddSeconds(segundos + 1.5);
                while (n < r.Length && DateTime.UtcNow < fim)
                {
                    Thread.Sleep(60); uint q; while (cap.GetNextPacketSize(out q) == 0 && q > 0)
                    {
                        IntPtr p; int marcas; long a, b; if (cap.GetBuffer(out p, out q, out marcas, out a, out b) != 0) return null; int t = (int)q * canais; if (lido.Length < t) lido = new float[t]; if ((marcas & 2) != 0) Array.Clear(lido, 0, t); else Marshal.Copy(p, lido, 0, t); cap.ReleaseBuffer(q);
                        for (int i = 0; i < t && n < r.Length; i += canais) { for (int k = 0; k < canais; k++) soma += lido[i + k]; if (++tem == junta) { r[n++] = (float)(soma / (junta * canais)); soma = 0; tem = 0; } }
                    }
                }
                return r;
            }
            catch (Exception e) { Registro.Erro("ouvir o som", e); return null; }
            finally { if (andando) cli.Stop(); if (fmt != IntPtr.Zero) CoTaskMemFree(fmt); foreach (object x in new[] { c, o, d, en }) if (x != null) Marshal.ReleaseComObject(x); }
        }

        // ---------- Analise ----------
        public static Escuta Analisar(float[] x, int n, int taxa)
        {
            Escuta r = new Escuta(); int q = (n - N) / PASSO + 1; if (q < 100) return r; int teto = Math.Min(N / 2 - 1, (int)(4500.0 * N / taxa)), chao = Math.Max(3, (int)(110.0 * N / taxa));
            double[] forca = new double[q], ataque = new double[q]; bool[,] linha = new bool[q, teto + 1]; double[] re = new double[N], im = new double[N], jan = new double[N], mag = new double[N / 2], antes = new double[N / 2]; for (int i = 0; i < N; i++) jan[i] = .5 - .5 * Math.Cos(2 * Math.PI * i / (N - 1));
            double soma = 0; for (int f = 0; f < q; f++)
            {
                double e = 0; for (int i = 0; i < N; i++) { double v = x[f * PASSO + i]; e += v * v; re[i] = v * jan[i]; im[i] = 0; } forca[f] = Math.Sqrt(e / N); soma += forca[f]; Fft(re, im);
                for (int k = 1; k < N / 2; k++) mag[k] = Math.Log(Math.Sqrt(re[k] * re[k] + im[k] * im[k]) + 1e-7);
                double sobe = 0; for (int k = 2; k <= teto; k++) { double d = mag[k] - antes[k]; if (d > 0 && f > 0) sobe += Math.Min(d, 3); antes[k] = mag[k]; } ataque[f] = sobe / teto;
                // so interessa o que se destaca dos vizinhos: uma nota, e nao um chiado
                double media = 0; int larg = 10, conta = 0; for (int k = chao - larg; k <= chao + larg; k++) if (k > 0) { media += mag[k]; conta++; }
                for (int k = chao; k <= teto; k++) { linha[f, k] = mag[k] - media / conta > .9 && mag[k] >= mag[k - 1] - .15 && mag[k] >= mag[k + 1] - .15; int sai = k - larg, entra = k + larg + 1; if (sai > 0) { media -= mag[sai]; conta--; } if (entra < N / 2) { media += mag[entra]; conta++; } }
            }
            soma /= q; if (soma < 2e-6) return r; r.Ouviu = true;

            // Vales: em cada segundo, quantos instantes ficam bem abaixo da media dele
            int seg = Math.Max(4, taxa / PASSO), vales = 0; for (int f = 0; f < q; f++) { int a = Math.Max(0, f - seg / 2), b = Math.Min(q, a + seg); double m = 0; for (int i = a; i < b; i++) m += forca[i]; m /= b - a; if (forca[f] < m * .5 || forca[f] < soma * .25) vales++; } r.Vales = (double)vales / q;

            // Tom: a mesma frequencia acesa por quase meio segundo. A voz falada desliza o tempo todo e quase nunca faz isso
            int longa = Math.Max(5, (int)(.42 * taxa / PASSO)); double tons = 0; for (int f = 0; f + longa <= q; f += longa / 2) { int achou = 0; for (int k = chao; k <= teto; k++) { int c = 0; for (int i = 0; i < longa; i++) if (linha[f + i, k]) c++; if (c >= longa * .88) { achou++; k += 2; } } tons += Math.Min(1, achou / 6.0); } r.Tom = tons / Math.Max(1, (q - longa) / (longa / 2) + 1);

            // Batida: o desenho dos ataques se repete de tempos em tempos
            double ma = 0; for (int f = 0; f < q; f++) ma += ataque[f]; ma /= q; double z = 0; for (int f = 0; f < q; f++) { ataque[f] -= ma; z += ataque[f] * ataque[f]; } if (z > 0) for (int d = (int)(.28 * taxa / PASSO); d <= (int)(1.3 * taxa / PASSO); d++) { double s = Correr(ataque, d) / z, s2 = Correr(ataque, d * 2) / z, s2b = Correr(ataque, d * 2 + 1) / z; r.Batida = Math.Max(r.Batida, (s + Math.Max(s2, s2b)) / 2); }

            r.Pontos = Pontuar(r); return r;
        }
        static double Correr(double[] a, int d) { double s = 0; for (int i = d; i < a.Length; i++) s += a[i] * a[i - d]; return s * a.Length / Math.Max(1, a.Length - d); }
        static double Pontuar(Escuta r) { return r.Tom * 1.6 + r.Batida * 1.6 - r.Vales * 1.6; }
        static void Fft(double[] re, double[] im)
        {
            int n = re.Length; for (int i = 1, j = 0; i < n; i++) { int b = n >> 1; for (; (j & b) != 0; b >>= 1) j ^= b; j ^= b; if (i < j) { double t = re[i]; re[i] = re[j]; re[j] = t; t = im[i]; im[i] = im[j]; im[j] = t; } }
            for (int l = 2; l <= n; l <<= 1) { double a = -2 * Math.PI / l, cr = Math.Cos(a), ci = Math.Sin(a); for (int i = 0; i < n; i += l) { double wr = 1, wi = 0; for (int k = 0; k < l / 2; k++) { int u = i + k, v = u + l / 2; double xr = re[v] * wr - im[v] * wi, xi = re[v] * wi + im[v] * wr; re[v] = re[u] - xr; im[v] = im[u] - xi; re[u] += xr; im[u] += xi; double t = wr * cr - wi * ci; wi = wr * ci + wi * cr; wr = t; } } }
        }
    }
}
