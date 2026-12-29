// Atualizacao: percebe quando o codigo mudou depois de compilado, avisa ate ser aplicada e troca de versao sozinha.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace BarraLateral
{
    public static class Atualiza
    {
        static readonly string pasta = Registro.Pasta, codigo = Path.Combine(pasta, "codigo"), marca = Path.Combine(pasta, "versao.txt"), exe = Path.Combine(pasta, Sistema.Nome + ".exe"), nova = Path.Combine(pasta, "nova.exe"), anterior = Path.Combine(pasta, Sistema.Nome + ".anterior.exe"), manifesto = Path.Combine(pasta, "recursos", "programa.manifest");
        static FileSystemWatcher olho; static Timer calma; static int ocupado; static string conferido = "";
        public static volatile bool Pendente, Trabalhando, Chegou; public static string Falha; public static Action Mudou; // Mudou chega de outro fio
        public static string Versao { get { Version v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version; return v.Major + "." + v.Minor; } }
        public static DateTime Compilada { get { try { return File.GetLastWriteTime(exe); } catch (Exception) { return DateTime.MinValue; } } }

        static string Resumo(Action<HashAlgorithm> f) { using (SHA1 h = SHA1.Create()) { f(h); h.TransformFinalBlock(new byte[0], 0, 0); StringBuilder b = new StringBuilder(); foreach (byte x in h.Hash) b.Append(x.ToString("x2")); return b.ToString(); } }
        static void Somar(HashAlgorithm h, byte[] b) { h.TransformBlock(b, 0, b.Length, null, 0); }
        // Uma assinatura de todo o codigo: muda com qualquer letra trocada, e nao com a data do arquivo
        static string DoCodigo() { string[] l = Directory.GetFiles(codigo, "*.cs"); Array.Sort(l, StringComparer.OrdinalIgnoreCase); return Resumo(delegate(HashAlgorithm h) { foreach (string f in l) { Somar(h, Encoding.UTF8.GetBytes(Path.GetFileName(f).ToLowerInvariant())); Somar(h, Ler(f)); } }); }
        static string DoArquivo(string f) { return Resumo(delegate(HashAlgorithm h) { Somar(h, Ler(f)); }); }
        static byte[] Ler(string f) { for (int i = 0; ; i++) try { using (FileStream s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { byte[] b = new byte[s.Length]; int n = 0, k; while (n < b.Length && (k = s.Read(b, n, b.Length - n)) > 0) n += k; return b; } } catch (IOException) { if (i > 5) throw; Thread.Sleep(120); } }

        // Guarda de que codigo saiu este programa. Chamado logo depois de compilar
        public static void Assinar(string programa, string fonte) { File.WriteAllText(marca, (fonte ?? DoCodigo()) + "\r\n" + DoArquivo(programa) + "\r\n" + System.Reflection.AssemblyName.GetAssemblyName(programa).Version + "\r\n"); }

        static bool Conferir()
        {
            if (!Directory.Exists(codigo)) return false; string agora = DoCodigo(); conferido = agora;
            try { string[] l = File.ReadAllLines(marca); if (l.Length > 1 && l[1] == DoArquivo(exe)) return l[0] != agora; } catch (IOException) { }
            DateTime e = File.GetLastWriteTimeUtc(exe); foreach (string f in Directory.GetFiles(codigo, "*.cs")) if (File.GetLastWriteTimeUtc(f) > e.AddSeconds(2)) return true; return false; // compilado sem assinatura: vale a data
        }
        public static void Verificar()
        {
            if (Interlocked.Exchange(ref ocupado, 1) == 1) return; try { bool p = Conferir() || Nova.Versao != null; if (p != Pendente) { bool antes = Pendente; Pendente = p; if (!p && antes) Falha = null; } if (Mudou != null) Mudou(); } catch (Exception e) { Registro.Erro("verificar atualizacao", e); } finally { ocupado = 0; }
        }
        public static void Ligar(Action mudou)
        {
            Mudou = mudou; ThreadPool.QueueUserWorkItem(delegate
            {
                try { if (File.Exists(recado)) { Falha = File.ReadAllText(recado); Chegou = false; File.Delete(recado); } } catch (Exception) { } Verificar(); Nova.Ligar(Verificar); try
                {
                    if (!Directory.Exists(codigo)) return; calma = new Timer(delegate { if (!Trabalhando) Verificar(); }); FileSystemEventHandler ev = delegate { calma.Change(1200, -1); };
                    olho = new FileSystemWatcher(codigo, "*.cs"); olho.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size; olho.Changed += ev; olho.Created += ev; olho.Deleted += ev; olho.Renamed += delegate { calma.Change(1200, -1); }; olho.Error += delegate { calma.Change(1200, -1); }; olho.EnableRaisingEvents = true;
                }
                catch (Exception e) { Registro.Erro("vigiar o codigo", e); }
            });
        }
        public static void Desligar() { Mudou = null; Nova.Desligar(); if (olho != null) olho.Dispose(); olho = null; }

        const string REFS = "/r:System.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Runtime.Serialization.dll /r:System.Xaml.dll /r:WindowsBase.dll /r:PresentationCore.dll /r:PresentationFramework.dll";
        // Compila escondido, troca o programa e abre a versao nova. A barra atual so fecha se tudo deu certo
        public static void Aplicar(Action fechar)
        {
            if (Trabalhando) return; Trabalhando = true; bool denovo = Falha != null; Falha = null; if (Mudou != null) Mudou(); ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = false; Dictionary<string, string> guardados = null; try
                {
                    File.WriteAllText(diario, ""); Anotar("pedido na versao " + Versao); if (denovo && Nova.Versao == null) Nova.Procurar(); /* depois de uma falha, pode ja haver uma publicacao corrigida */ if (Nova.Versao != null) { Anotar("baixando a versao " + Nova.Versao); guardados = Nova.Baixar(pasta); Anotar(guardados.Count + " arquivos trocados"); }
                    string net = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Microsoft.NET\Framework64\v4.0.30319"), csc = Path.Combine(net, "csc.exe"); if (!File.Exists(csc)) throw new FileNotFoundException("O compilador do Windows não foi encontrado em " + net + ".");
                    if (File.Exists(nova)) File.Delete(nova); string fonte = DoCodigo(); ProcessStartInfo p = new ProcessStartInfo(csc, "/nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /nowarn:1701,1702 /win32icon:recursos\\icone.ico" + (File.Exists(manifesto) ? " /win32manifest:recursos\\programa.manifest" : "") + " /out:nova.exe /lib:\"" + Path.Combine(net, "WPF") + "\" " + REFS + " codigo\\*.cs");
                    p.WorkingDirectory = pasta; p.UseShellExecute = false; p.CreateNoWindow = true; p.RedirectStandardOutput = true; p.StandardOutputEncoding = Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage); string saida; int cod; using (Process c = Process.Start(p)) { saida = c.StandardOutput.ReadToEnd(); c.WaitForExit(); cod = c.ExitCode; } File.WriteAllText(Path.Combine(Registro.Diario, "compilacao.txt"), saida);
                    if (cod != 0 || !File.Exists(nova)) throw new InvalidOperationException(Primeiro(saida)); Anotar("compilada");
                    // o Windows deixa trocar o nome de um programa aberto: a versao em uso continua guardada como "anterior"
                    if (File.Exists(anterior)) File.Delete(anterior); File.Move(exe, anterior); try { File.Move(nova, exe); } catch (Exception) { File.Move(anterior, exe); throw; }
                    Assinar(exe, fonte); sinal = new EventWaitHandle(false, EventResetMode.ManualReset, PRONTA); sinal.Reset(); int pid = Abrir(exe, "/trocar"), eu; using (Process x = Process.GetCurrentProcess()) eu = x.Id; Abrir(anterior, "/vigiar " + pid + " " + eu); ok = true;
                }
                catch (Exception e) { Falha = e is System.Net.WebException ? Nova.Motivo(e) : e.Message; Anotar("nao deu: " + e.Message); if (guardados != null) try { Nova.Desfazer(pasta, guardados); Anotar("arquivos anteriores devolvidos"); } catch (Exception x) { Registro.Erro("desfazer atualizacao", x); } Registro.Erro("atualizar", e); }
                if (ok) { Anotar("versao nova aberta; esta vai fechar"); fechar(); } else { Trabalhando = false; if (Nova.Versao == null) Verificar(); else if (Mudou != null) Mudou(); }
            });
        }
        const string PRONTA = "BarraLateral_Pronta"; static EventWaitHandle sinal; static readonly string recado = Path.Combine(Registro.Diario, "voltou.txt"), diario = Path.Combine(Registro.Diario, "atualizacao.txt");
        public static void Anotar(string s) { try { File.AppendAllText(diario, DateTime.Now.ToString("HH:mm:ss.f") + "  " + s + "\r\n"); } catch (Exception) { } }
        // Do mesmo jeito que um clique duplo no arquivo, para a versao nova nao herdar nada desta
        static int Abrir(string arquivo, string com) { ProcessStartInfo n = new ProcessStartInfo(arquivo, com); n.WorkingDirectory = pasta; n.UseShellExecute = true; using (Process x = Process.Start(n)) return x == null ? 0 : x.Id; }
        // A versao nova ja montou a barra e esta respondendo
        public static void Avisar() { try { using (EventWaitHandle e = EventWaitHandle.OpenExisting(PRONTA)) e.Set(); Anotar("versao " + Versao + " no ar"); } catch (WaitHandleCannotBeOpenedException) { } catch (Exception e) { Registro.Erro("avisar que abriu", e); } }

        // Roda na versao anterior e so termina quando ha uma barra no ar: fecha a velha se ela travar, tenta de novo, e em ultimo caso devolve a que funcionava
        public static void Vigiar(int nova1, int velha)
        {
            try
            {
                using (EventWaitHandle pronta = new EventWaitHandle(false, EventResetMode.ManualReset, PRONTA))
                {
                    if (velha > 0) try { using (Process v = Process.GetProcessById(velha)) if (v.ProcessName.StartsWith(Sistema.Nome) && !v.WaitForExit(9000)) { Anotar("a versao antiga nao fechou sozinha e foi encerrada"); v.Kill(); } } catch (ArgumentException) { } catch (Exception e) { Anotar("ao fechar a antiga: " + e.Message); }
                    for (int vez = 0; vez < 2; vez++)
                    {
                        if (Esperar(pronta, nova1)) return; Anotar(vez == 0 ? "a versao nova nao apareceu; abrindo de novo" : "a versao nova nao abriu"); Encerrar(nova1); if (vez == 0) nova1 = Abrir(exe, "/trocar");
                    }
                }
                File.Copy(anterior, exe, true); File.WriteAllText(recado, "A versão nova não abriu, e a anterior voltou. O detalhe está na pasta registros."); Abrir(exe, "/trocar"); Anotar("versao anterior devolvida");
            }
            catch (Exception e) { Anotar("vigia: " + e.Message); Registro.Erro("vigiar versao nova", e); }
        }
        static bool Esperar(EventWaitHandle pronta, int pid) { for (int i = 0; i < 100; i++) { if (pronta.WaitOne(300)) return true; try { using (Process p = Process.GetProcessById(pid)) if (p.HasExited) return pronta.WaitOne(0); } catch (ArgumentException) { return pronta.WaitOne(0); } catch (Exception) { } } return false; }
        static void Encerrar(int pid) { try { using (Process p = Process.GetProcessById(pid)) if (p.ProcessName.StartsWith(Sistema.Nome)) { p.Kill(); p.WaitForExit(3000); } } catch (Exception) { } }
        static string Primeiro(string s) { foreach (string l in s.Split('\n')) if (l.Contains("error")) return l.Trim(); return "A compilação falhou. O detalhe está em registros, no arquivo compilacao.txt."; }
    }
}
