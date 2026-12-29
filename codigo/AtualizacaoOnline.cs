// Versoes novas publicadas no GitHub: descobre, baixa so o que mudou, confere cada arquivo e deixa pronto para montar.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace BarraLateral
{
    [DataContract] public class ArquivoNovo { [DataMember] public string caminho, sha256; }
    [DataContract] public class VersaoNova { [DataMember] public string versao, marca, novidades, data; [DataMember] public ArquivoNovo[] arquivos; }

    public static class Nova
    {
        const string BASE = "https://raw.githubusercontent.com/Kis4/Celestia-Bar/";
        static VersaoNova achada; static Timer relogio; static Action avisar; static int indo; static DateTime tentou; public static string Erro; public static DateTime Vista;
        public static string Versao { get { VersaoNova v = achada; return v == null ? null : v.versao; } }
        public static string Novidades { get { VersaoNova v = achada; return v == null ? null : v.novidades; } }

        public static string Data { get { VersaoNova v = achada; return v == null ? null : v.data; } }

        public static void Ligar(Action a) { avisar = a; relogio = new Timer(delegate { if (Tema.C.Novidades) Procurar(); }, null, 45000, 6 * 3600000); }
        // Ao abrir as configuracoes, para o aviso nao esperar a proxima conferencia
        public static void Espiar() { if (!Tema.C.Novidades || (DateTime.Now - tentou).TotalMinutes < 15) return; tentou = DateTime.Now; ThreadPool.QueueUserWorkItem(delegate { Procurar(); }); }
        public static void Desligar() { avisar = null; Timer t = relogio; relogio = null; if (t != null) t.Dispose(); }

        static Version Numero(string s) { Version v; return s != null && Version.TryParse(s, out v) ? new Version(v.Major, v.Minor, Math.Max(0, v.Build)) : null; }
        static Version Minha { get { Version v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version; return new Version(v.Major, v.Minor, Math.Max(0, v.Build)); } }
        static readonly bool Oficial = Sistema.Nome.StartsWith("Celestia", StringComparison.OrdinalIgnoreCase); // a copia com outro nome recebe so o programa: os atalhos dela apontam para o nome dela
        public static void Procurar()
        {
            if (Interlocked.Exchange(ref indo, 1) == 1) return; tentou = DateTime.Now; try
            {
                Consultar();
            }
            catch (Exception e) { Erro = e is System.Net.WebException ? Motivo(e) : "Não consegui ler a resposta do GitHub. Tente de novo daqui a pouco."; } finally { indo = 0; } Action a = avisar; if (a != null) a();
        }
        public static string Motivo(Exception e) { return Web.Motivo(e, "a atualização").Replace("Tento de novo na próxima vez que o painel abrir.", "Tente de novo daqui a pouco."); }
        static void Consultar()
        {
            VersaoNova v = Web.Json<VersaoNova>(Web.Baixar(BASE + "main/versao.json?" + DateTime.UtcNow.Ticks / 600000000)); Version n = Numero(v.versao); Vista = DateTime.Now; Erro = null;
            achada = n != null && n > Minha && v.arquivos != null && v.arquivos.Length > 0 && Marca(v.marca) ? v : null;
        }
        // Logo antes de baixar: a versao achada horas atras pode ter sido corrigida ou retirada. Sem resposta, vale a que ja se conhecia
        static void Renovar() { try { Consultar(); } catch (Exception e) { Registro.Erro("conferir a versao antes de baixar", e); } }
        static bool Marca(string m) { if (string.IsNullOrEmpty(m) || m.Length > 40) return false; foreach (char c in m) if (!char.IsLetterOrDigit(c) && c != '.' && c != '-') return false; return true; }

        // So entra na pasta do programa, e nunca por cima do que e da pessoa
        static bool Pode(string c)
        {
            if (string.IsNullOrEmpty(c) || c.Contains("..") || c.Contains(":") || c.Contains("\\") || c.StartsWith("/")) return false; string b = c.ToLowerInvariant(); foreach (string k in b.Split('/')) if (k.Length == 0 || k.Length > 100 || k.EndsWith(".") || k.EndsWith(" ") || k.StartsWith(" ") || k.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || System.Text.RegularExpressions.Regex.IsMatch(k, @"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)")) return false; if (b == "codigo/personalizado.cs" || b.EndsWith(".exe") || b.EndsWith(".json") || b.EndsWith(".dll") || b.EndsWith(".config") || b.EndsWith(".com") || b.EndsWith(".scr") || b.EndsWith(".lnk")) return false;
            if (!Oficial && !b.StartsWith("codigo/") && !b.StartsWith("recursos/") && !b.StartsWith("fontes/")) return false; int i = b.IndexOf('/'); return i < 0 || Array.IndexOf(new[] { "codigo", "recursos", "fontes", "barra do windows", "tela de login", "otimizacao", "ferramentas", "imagens" }, b.Substring(0, i)) >= 0;
        }
        static string Resumo(byte[] b) { using (SHA256 h = SHA256.Create()) { StringBuilder s = new StringBuilder(); foreach (byte x in h.ComputeHash(b)) s.Append(x.ToString("x2")); return s.ToString(); } }
        static string Endereco(string marca, string c) { string[] p = c.Split('/'); for (int i = 0; i < p.Length; i++) p[i] = Uri.EscapeDataString(p[i]); return BASE + marca + "/" + string.Join("/", p); }

        // Baixa e confere tudo antes de trocar o primeiro arquivo. Devolve onde ficou guardado o que foi trocado
        public static Dictionary<string, string> Baixar(string pasta)
        {
            Renovar(); VersaoNova v = achada; if (v == null) throw new InvalidOperationException("Essa versão foi retirada, e você já tem a mais nova."); Dictionary<string, byte[]> novos = new Dictionary<string, byte[]>(); HashSet<string> fica = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "personalizado.cs" };
            foreach (ArquivoNovo a in v.arquivos)
            {
                if (a.caminho != null && a.caminho.StartsWith("codigo/")) fica.Add(a.caminho.Substring(7)); if (!Pode(a.caminho)) continue; string aqui = Path.Combine(pasta, a.caminho.Replace('/', '\\')); if (!Oficial && File.Exists(aqui) && a.caminho.StartsWith("recursos/paisagem", StringComparison.OrdinalIgnoreCase)) continue; if (File.Exists(aqui) && Resumo(File.ReadAllBytes(aqui)) == a.sha256) continue;
                byte[] b = null; for (int i = 0; b == null; i++) try { b = Web.Baixar(Endereco(v.marca, a.caminho)); if (i < 2 && Resumo(b) != a.sha256) { b = null; Thread.Sleep(1500); } } catch (Exception e) { if (i >= 2 || !(e is System.Net.WebException || e is IOException)) throw; Thread.Sleep(1500); } // a internet pode cair no meio
                if (Resumo(b) != a.sha256) throw new InvalidDataException("O arquivo " + a.caminho + " chegou diferente do publicado. Nada foi mudado; tente de novo mais tarde."); novos[a.caminho] = b;
            }
            string guarda = Path.Combine(Registro.Diario, "antes-da-atualizacao"); if (Directory.Exists(guarda)) { foreach (string f in Directory.GetFiles(guarda)) Soltar(f); Directory.Delete(guarda, true); } Directory.CreateDirectory(guarda); Dictionary<string, string> r = new Dictionary<string, string>(); int k = 0;
            try
            {
                foreach (KeyValuePair<string, byte[]> n in novos) { string aqui = Path.Combine(pasta, n.Key.Replace('/', '\\')), la = null; Directory.CreateDirectory(Path.GetDirectoryName(aqui)); if (File.Exists(aqui)) { la = Path.Combine(guarda, k++ + ".antes"); File.Copy(aqui, la); Soltar(la); } r[aqui] = la; Soltar(aqui); File.WriteAllBytes(aqui, n.Value); }
                foreach (string f in Directory.GetFiles(Path.Combine(pasta, "codigo"), "*.cs")) if (!fica.Contains(Path.GetFileName(f))) { string la = Path.Combine(guarda, k++ + ".antes"); File.Copy(f, la); Soltar(la); r[f] = la; Soltar(f); File.Delete(f); } // um arquivo que saiu do programa atrapalharia a montagem
            }
            catch (Exception) { try { Desfazer(pasta, r); } catch (Exception x) { Registro.Erro("desfazer atualizacao", x); } throw; }
            return r;
        }
        public static void Desfazer(string pasta, Dictionary<string, string> r) { Exception falhou = null; foreach (KeyValuePair<string, string> x in r) try { if (x.Value == null) File.Delete(x.Key); else { Soltar(x.Key); File.Copy(x.Value, x.Key, true); } } catch (Exception e) { falhou = e; } if (falhou != null) throw falhou; } // um arquivo preso nao impede de devolver os outros
        static void Soltar(string f) { if (File.Exists(f) && (File.GetAttributes(f) & FileAttributes.ReadOnly) != 0) File.SetAttributes(f, FileAttributes.Normal); }
    }
}
