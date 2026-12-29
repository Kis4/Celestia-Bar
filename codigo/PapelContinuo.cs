// O papel animado de outro programa continua a vista quando esse programa nao esta desenhando: ao desligar, ao ligar e na tela de login.
// O Wallpaper Engine desenha por cima do papel de parede do Windows. Ao desligar ele fecha antes da area de trabalho, e ao ligar abre depois dela;
// nesses momentos aparecia a imagem comum que estava por baixo. Aqui a barra guarda um quadro da animacao e o deixa no lugar dessa imagem.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BarraLateral
{
    public static class PapelContinuo
    {
        const string NOME = "papel-animado-"; static Timer relogio; static int ocupado, semEle; static readonly object trava = new object(); static byte[] marca; static DateTime trocou = DateTime.MinValue; static readonly DateTime nasceu = DateTime.Now;
        static string Pasta { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BarraLateral"); } }
        public static bool Nosso(string p) { return !string.IsNullOrEmpty(p) && Path.GetFileName(p).StartsWith(NOME, StringComparison.OrdinalIgnoreCase); }
        // O quadro mais novo, ou null
        public static string Quadro { get { string a = Path.Combine(Pasta, NOME + "a.jpg"), b = Path.Combine(Pasta, NOME + "b.jpg"); bool ta = File.Exists(a), tb = File.Exists(b); return ta && tb ? (File.GetLastWriteTimeUtc(a) >= File.GetLastWriteTimeUtc(b) ? a : b) : ta ? a : tb ? b : null; } }
        // Logo depois de ligar, o papel da barra espera pelo outro programa em vez de aparecer no lugar dele
        public static bool Esperando { get { return Tema.C.PapelContinua && (DateTime.Now - nasceu).TotalSeconds < 90 && Nosso(Sistema.PapelCru()); } }
        static bool ParaLogin { get { return Tema.C.Login.Ligada && Tema.C.Login.ImagemTipo == 3; } }

        public static void Ligar() { if (relogio == null) relogio = new Timer(delegate { Passar(false); }, null, 20000, 60000); }
        public static void Desligar() { Timer t = relogio; relogio = null; if (t != null) t.Dispose(); }
        public static void Agora() { ThreadPool.QueueUserWorkItem(delegate { Passar(true); }); }

        static void Passar(bool ja)
        {
            if (Interlocked.Exchange(ref ocupado, 1) == 1) return;
            try
            {
                Config c = Tema.C; if (!c.PapelContinua && !ParaLogin && !c.PapelBloqueio || TelaLogin.Trancada) return;
                if (FundoTela.Animado)
                {
                    semEle = 0; if (Cheia.Agora && !ja) return; byte[] m; string arq = Guardar(out m, ja); if (arq == null) arq = Quadro; if (arq == null) return; bool nosso = Nosso(Sistema.PapelCru()), nova = m != null;
                    if (c.PapelContinua && (!nosso || nova && (ja || (DateTime.Now - trocou).TotalMinutes > 10))) Por(arq, true);
                    if (c.PapelBloqueio && (nova || ja)) Bloquear(arq);
                }
                // A pessoa fechou o programa de papel animado: a imagem dela volta
                else if (c.PapelContinua && Nosso(Sistema.PapelCru()) && !FundoTela.Rodando && (DateTime.Now - nasceu).TotalMinutes > 4 && ++semEle >= 3) Devolver();
            }
            catch (Exception e) { Registro.Erro("quadro do papel animado", e); } finally { ocupado = 0; }
        }
        // O Windows esta encerrando a sessao: o ultimo quadro entra no lugar da imagem comum antes de o outro programa sumir
        public static void Encerrando()
        {
            if (!Tema.C.PapelContinua && !ParaLogin) return; Thread t = new Thread(delegate() { lock (trava) try { byte[] m; string a = FundoTela.JanelaDoOutro() != IntPtr.Zero ? Guardar(out m, true) : null; if (a == null) a = Quadro; if (a != null && Tema.C.PapelContinua && (Nosso(Sistema.PapelCru()) || FundoTela.Rodando)) Por(a, false); } catch (Exception e) { Registro.Erro("papel ao desligar", e); } });
            t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start(); t.Join(2500);
        }
        public static void Mudar(bool sim) { Tema.C.PapelContinua = sim; Tema.C.Salvar(); if (sim) Agora(); else if (Nosso(Sistema.PapelCru())) Apps.Fora(Devolver); }

        // Fotografa todos os monitores. null: nada desenhado, ou quase igual ao quadro que ja esta guardado
        static string Guardar(out byte[] m, bool sempre)
        {
            m = null; int w, h; RECT v = Toda(); w = v.Right - v.Left; h = v.Bottom - v.Top; if (w < 64 || h < 64 || w > 12000 || h > 8000) return null; bool tem = false;
            using (Tela t = new Tela(w, h))
            {
                if (t.Bits == IntPtr.Zero) return null;
                foreach (RECT r in TelaLogin.Monitores())
                {
                    IntPtr j = FundoTela.JanelaEm(r); if (j == IntPtr.Zero) continue; RECT o = r;
                    tem |= PapelVivo.Pecas(j, delegate(RECT q, IntPtr bits, int larg, int alt)
                    {
                        int a = Math.Max(o.Left, q.Left), b = Math.Min(o.Right, q.Right), n = b - a; if (n < 1) return; int[] linha = new int[n];
                        for (int y = Math.Max(o.Top, q.Top); y < Math.Min(o.Bottom, q.Bottom); y++) { Marshal.Copy(new IntPtr(bits.ToInt64() + ((long)(y - q.Top) * larg + a - q.Left) * 4), linha, 0, n); Marshal.Copy(linha, 0, new IntPtr(t.Bits.ToInt64() + ((long)(y - v.Top) * w + a - v.Left) * 4), n); }
                    });
                }
                if (!tem) return null; byte[] z = Resumo(t); if (!sempre && marca != null && Quadro != null && Parecido(z, marca)) return null;
                BitmapSource s = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, t.Bits, w * h * 4, w * 4); JpegBitmapEncoder e = new JpegBitmapEncoder(); e.QualityLevel = 95; e.Frames.Add(BitmapFrame.Create(s));
                // Dois nomes, um de cada vez: com o nome repetido o Windows pode continuar mostrando a copia antiga
                string atual = Sistema.PapelCru(), p = Path.Combine(Pasta, NOME + (atual.EndsWith(NOME + "a.jpg", StringComparison.OrdinalIgnoreCase) ? "b.jpg" : "a.jpg")), novo = p + ".novo"; Directory.CreateDirectory(Pasta); using (FileStream f = File.Create(novo)) e.Save(f); if (File.Exists(p)) File.Delete(p); File.Move(novo, p); marca = m = z; return p;
            }
        }
        static RECT Toda() { RECT v = new RECT(); bool um = false; foreach (RECT r in TelaLogin.Monitores()) { if (!um) { v = r; um = true; continue; } v.Left = Math.Min(v.Left, r.Left); v.Top = Math.Min(v.Top, r.Top); v.Right = Math.Max(v.Right, r.Right); v.Bottom = Math.Max(v.Bottom, r.Bottom); } return v; }
        // Um resumo de 16 x 9 pontos: serve para notar que o papel de parede foi trocado, e nao que a animacao andou
        static byte[] Resumo(Tela t)
        {
            byte[] r = new byte[16 * 9 * 3]; for (int y = 0; y < 9; y++) for (int x = 0; x < 16; x++) { int a = 0, b = 0, c = 0; for (int k = 0; k < 64; k++) { int p = Marshal.ReadInt32(new IntPtr(t.Bits.ToInt64() + ((long)((y * 8 + k / 8) * t.H / 72) * t.W + (x * 8 + k % 8) * t.W / 128) * 4)); a += p >> 16 & 255; b += p >> 8 & 255; c += p & 255; } int i = (y * 16 + x) * 3; r[i] = (byte)(a / 64); r[i + 1] = (byte)(b / 64); r[i + 2] = (byte)(c / 64); } return r;
        }
        static bool Parecido(byte[] a, byte[] b) { int d = 0; for (int i = 0; i < a.Length; i++) d += Math.Abs(a[i] - b[i]); return d / a.Length < 14; }

        // Guarda a imagem da pessoa antes de por o quadro; se ela trocar o papel de parede do Windows no meio, a escolha nova e que fica guardada
        static void Por(string arq, bool avisa)
        {
            string antes = Sistema.PapelCru(); if (!Nosso(antes)) { Tema.C.PapelAntes = antes; Tema.C.PapelAntesAjuste = Sistema.AjustePapel(); Tema.C.Salvar(); Registro.Nota("papel.txt", "o quadro da animacao ficou no lugar de: " + antes); }
            trocou = DateTime.Now; Sistema.PorPapel(arq, TelaLogin.Monitores().Count > 1 ? "22/0" : "10/0", avisa);
        }
        public static void Tirar() { Tema.C.PapelContinua = false; if (Nosso(Sistema.PapelCru())) Devolver(); }
        static void Devolver() { Config c = Tema.C; semEle = 0; if (!Nosso(Sistema.PapelCru())) return; string p = c.PapelAntes ?? ""; if (p != "" && !File.Exists(p)) { Registro.Nota("papel.txt", "a imagem de antes nao existe mais: " + p); return; } Sistema.PorPapel(p, c.PapelAntesAjuste ?? "10/0", true); Registro.Nota("papel.txt", "a imagem de antes voltou: " + p); }

        // ---------- Tela de bloqueio do Windows ----------
        public static void Bloquear(string arq)
        {
            LoginConf l = Tema.C.Login; if (string.IsNullOrEmpty(l.BloqueioAntes)) { l.BloqueioAntes = Central.GuardarAtual(Pasta); Tema.C.Salvar(); }
            string p = Path.Combine(Pasta, "login-" + DateTime.Now.Ticks + ".jpg"); File.Copy(arq, p, true); Central.Aplicar(p); foreach (string v in Directory.GetFiles(Pasta, "login-*.jpg")) if (v != p) try { File.Delete(v); } catch (Exception) { }
        }
        public static void MudarBloqueio(bool sim, Action<string> fim)
        {
            Tema.C.PapelBloqueio = sim; Tema.C.Salvar(); ThreadPool.QueueUserWorkItem(delegate
            {
                string r; try { if (sim) { byte[] m; string a = Guardar(out m, true) ?? Quadro; if (a == null) r = "Abra o Wallpaper Engine para a barra guardar a imagem dele."; else { Bloquear(a); r = "Pronto. Aperte Win+L para ver."; } } else { string v = Tema.C.Login.BloqueioAntes; if (!string.IsNullOrEmpty(v) && File.Exists(v)) { Central.Aplicar(v); Tema.C.Login.BloqueioAntes = null; Tema.C.Salvar(); r = "A imagem anterior voltou."; } else r = "Desligado. A imagem atual fica até você escolher outra no Windows."; } }
                catch (Exception e) { while (e.InnerException != null) e = e.InnerException; Registro.Erro("bloqueio com o papel animado", e); r = "O Windows não aceitou: " + e.Message.Trim(); } fim(r);
            });
        }
    }
}
