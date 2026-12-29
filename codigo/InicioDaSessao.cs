// Ao ligar o PC: a tela de login vem antes da area de trabalho, que so comeca a carregar depois da senha.
// Quem inicia a barra nesse momento e o proprio Windows, no lugar do explorer.exe, so para esta conta e so por uma vez:
// o ajuste e escrito quando a sessao termina e apagado no primeiro instante da seguinte. Se algo falhar, o proximo inicio e o normal.
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace BarraLateral
{
    public static class Entrada
    {
        const string CHAVE = @"Software\Microsoft\Windows NT\CurrentVersion\Winlogon", ARG = "/entrada", TELA = "BarraLateral_LoginNaTela";
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string c, string t);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr OpenEvent(int acesso, bool herda, string nome);
        [DllImport("kernel32.dll")] static extern bool SetEvent(IntPtr h);
        public static bool TemMesa { get { return FindWindow("Shell_TrayWnd", null) != IntPtr.Zero && FindWindow("Progman", null) != IntPtr.Zero; } }
        public static bool Edicao10 { get { return Environment.OSVersion.Version.Major >= 10 || Onze.Compilacao >= 10240; } }
        static EventWaitHandle tela; static DateTime pediu;
        // O guarda precisa saber que a tela de login chegou a aparecer
        public static void NaTela() { if (tela == null) tela = new EventWaitHandle(false, EventResetMode.ManualReset, TELA); tela.Set(); }

        // Chamado quando o Windows esta encerrando a sessao
        public static void Armar()
        {
            try
            {
                LoginConf l = Tema.C.Login; if (!l.Ligada || !l.AoLigar || !TelaLogin.WindowsPula || Sistema.Programa.Contains(",") || !Padrao()) return; // virgula separa programas nesse valor
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(CHAVE)) { string s = k.GetValue("Shell") as string; if (string.IsNullOrEmpty(s) || Nosso(s)) { k.SetValue("Shell", "\"" + Sistema.Programa + "\" " + ARG); k.Flush(); TelaLogin.Anotar("sessao terminando: a tela de login abre antes da area de trabalho na proxima entrada"); } }
            }
            catch (Exception e) { Registro.Erro("preparar a entrada", e); }
        }
        static bool Nosso(string s) { return s.EndsWith(ARG, StringComparison.OrdinalIgnoreCase) && s.IndexOf(Sistema.Nome, StringComparison.OrdinalIgnoreCase) >= 0; }
        // Quem ja usa outra area de trabalho no lugar da do Windows nao e mexido
        static bool Padrao() { using (RegistryKey k = Registry.LocalMachine.OpenSubKey(CHAVE)) { string s = k == null ? null : k.GetValue("Shell") as string; return string.IsNullOrEmpty(s) || s.Trim().EndsWith("explorer.exe", StringComparison.OrdinalIgnoreCase); } }
        public static void Desarmar()
        {
            try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(CHAVE, true)) { string s = k == null ? null : k.GetValue("Shell") as string; if (s != null && Nosso(s)) k.DeleteValue("Shell", false); } }
            catch (Exception e) { Registro.Erro("desfazer a entrada", e); }
        }
        // O Windows deixa a tela "Bem-vindo" ate a area de trabalho avisar que esta pronta; aqui quem avisa e a tela de login
        public static void Avisar() { IntPtr h = OpenEvent(2, false, "ShellDesktopSwitchEvent"); if (h == IntPtr.Zero) return; SetEvent(h); Nat.CloseHandle(h); }

        // Abre a area de trabalho. O explorer so vira area de trabalho se for ele o registrado, por isso desarma antes.
        public static void Mesa()
        {
            if (TemMesa || (DateTime.Now - pediu).TotalSeconds < 10) return; pediu = DateTime.Now; Desarmar(); TelaLogin.Anotar("abrindo a area de trabalho");
            try { ProcessStartInfo i = new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe")); i.UseShellExecute = false; using (Process.Start(i)) { } } catch (Exception e) { Registro.Erro("abrir a area de trabalho", e); }
        }
        // 0 esta edicao do Windows nao deixa tirar a tela "Bem-vindo", 1 deixa, 2 ja foi tirada
        public static int BemVindo()
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows Embedded\EmbeddedLogon")) if (k != null && Convert.ToString(k.GetValue("HideAutoLogonUI")) == "1") return 2;
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) { string s = k == null ? "" : Convert.ToString(k.GetValue("EditionID")); return s.StartsWith("Enterprise") || s.StartsWith("Education") || s.StartsWith("IoTEnterprise") ? 1 : 0; }
            }
            catch (Exception) { return 0; }
        }
        public static void Vigiar() { try { ProcessStartInfo i = new ProcessStartInfo(Sistema.Programa, "/guardaentrada"); i.UseShellExecute = false; i.CreateNoWindow = true; using (Process.Start(i)) { } } catch (Exception e) { Registro.Erro("guarda da entrada", e); } }

        // Segundo processo, vivo so ate a area de trabalho aparecer: sem ele, uma falha da barra deixaria a tela preta
        public static void Guardar(string unica, string aberto)
        {
            Desarmar(); bool livre = false; try { livre = Config.Ler().Login.Confere == 3; } catch (Exception) { }
            using (Mutex m = new Mutex(false, unica)) using (EventWaitHandle viu = new EventWaitHandle(false, EventResetMode.ManualReset, TELA), solta = new EventWaitHandle(false, EventResetMode.ManualReset, aberto))
            {
                Stopwatch t = Stopwatch.StartNew(), s = new Stopwatch(); int morta = 0;
                while (true)
                {
                    Thread.Sleep(200); if (TemMesa) return;
                    bool minha; try { minha = m.WaitOne(0); } catch (AbandonedMutexException) { minha = true; } if (minha) m.ReleaseMutex(); morta = minha ? morta + 1 : 0; bool entrou = solta.WaitOne(0); if (entrou && !s.IsRunning) s.Start();
                    string por = morta >= 3 ? "a barra fechou" : !entrou && t.Elapsed.TotalSeconds > 30 && !viu.WaitOne(0) ? "a tela de login nao abriu" : s.Elapsed.TotalSeconds > 12 ? "a area de trabalho demorou" : null; if (por == null) continue;
                    TelaLogin.Anotar("guarda da entrada: " + por); if (!entrou && !livre) Nat.LockWorkStation(); Mesa(); return; // sem senha conferida, quem tranca e o Windows
                }
            }
        }
    }
}
