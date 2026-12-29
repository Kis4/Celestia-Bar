// As ferramentas que mexem no Windows e pedem administrador. Ficam em texto na pasta ferramentas e sao abertas daqui, pelos botoes das configuracoes.
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;

namespace BarraLateral
{
    public static class Ferramentas
    {
        public const string TAREFA = "BarraLateral"; static int rodando;
        public static int Cedo = -1; // 1: a barra abre no primeiro instante, por uma tarefa do Windows; -1: ainda nao se sabe
        static string Sistema32(string n) { return Path.Combine(Environment.SystemDirectory, n); }
        static string Conta { get { return Environment.UserDomainName + "\\" + Environment.UserName; } }
        static string Programa { get { return System.Reflection.Assembly.GetExecutingAssembly().Location; } }
        public static bool Tem(string pasta, string nome) { return Organizacao.Ferramenta(pasta, nome) != null; }
        public static bool Otimizado { get { return Organizacao.Ferramenta(Organizacao.OTIMIZA, "copia.json") != null; } }

        // O fim recebe o codigo de saida, no fio da tela. Sem a permissao do Windows, nada roda e o fim nao e chamado
        static void Rodar(string pasta, string nome, string com, Action<int> fim)
        {
            string a = Organizacao.Ferramenta(pasta, nome); if (a == null || Interlocked.Exchange(ref rodando, 1) == 1) return;
            Thread t = new Thread(delegate()
            {
                try
                {
                    ProcessStartInfo i = new ProcessStartInfo(Sistema32(@"WindowsPowerShell\v1.0\powershell.exe"), "-NoProfile -ExecutionPolicy Bypass -File \"" + a + "\" " + com); i.UseShellExecute = true; i.Verb = "runas"; i.WorkingDirectory = Environment.SystemDirectory;
                    int c; using (Process p = Process.Start(i)) { p.WaitForExit(); c = p.ExitCode; } Application ap = Application.Current; if (ap != null) ap.Dispatcher.BeginInvoke(new Action(delegate { fim(c); }));
                }
                catch (Win32Exception e) { if (e.NativeErrorCode != 1223) Registro.Erro("ferramenta " + nome, e); } catch (Exception e) { Registro.Erro("ferramenta " + nome, e); } finally { rodando = 0; }
            }); t.IsBackground = true; t.Start();
        }
        static string Quem { get { return "-Usuario \"" + Conta + "\""; } }
        public static void Login(bool ligar) { Rodar(Organizacao.LOGIN, "login.ps1", (ligar ? "-Exe \"" + Programa + "\" " : "-Tirar ") + Quem, delegate(int c) { if (c == 0) TelaLogin.AoIniciar(Tema.C, ligar); Central.Redesenhar(); }); }
        public static void Otimizar(bool sim) { Rodar(Organizacao.OTIMIZA, "otimizar.ps1", sim ? "" : "-Desfazer", delegate { Central.Redesenhar(); }); }
        public static void AbrirCedo(bool sim) { Rodar(Organizacao.BARRA, "inicio.ps1", sim ? "-Exe \"" + Programa + "\" " + Quem : "-Tirar", delegate { VerCedo(Central.Redesenhar); }); }
        public static void VerCedo(Action mudou)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    ProcessStartInfo i = new ProcessStartInfo(Sistema32("schtasks.exe"), "/query /tn " + TAREFA); i.UseShellExecute = false; i.CreateNoWindow = true; int c; using (Process p = Process.Start(i)) { p.WaitForExit(); c = p.ExitCode == 0 ? 1 : 0; }
                    bool outro = c != Cedo; Cedo = c; Application ap = Application.Current; if (outro && ap != null) ap.Dispatcher.BeginInvoke(mudou);
                }
                catch (Exception e) { Registro.Erro("ver a tarefa de inicio", e); }
            });
        }
    }
}
