// Configuracoes: tela de login, com a previa sempre a vista no alto da pagina.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BarraLateral
{
    public partial class Central
    {
        Border quadroLogin; Viewbox vistaLogin; string estadoBloqueio;
        static readonly string[] SAUDACOES = { "ようこそ", "Bem-vindo", "Olá, {nome}", "Boas-vindas de volta", "" }, NOMES_SAUDACAO = { "ようこそ", "Bem-vindo", "Olá, {nome}", "Boas-vindas de volta", "Nenhuma" };

        // Fica fora da parte que rola: da para ver o resultado enquanto se mexe em qualquer opcao
        FrameworkElement TopoLogin()
        {
            StackPanel s = new StackPanel(); s.Margin = new Thickness(8, 6, 16, 10); s.MaxWidth = 640; DockPanel d = new DockPanel(); d.Margin = new Thickness(4, 0, 0, 10); Botao v = Ui.Ficha("Ver em tela cheia", true, TelaLogin.Previa); v.Margin = new Thickness(0); DockPanel.SetDock(v, Dock.Right); d.Children.Add(v); d.Children.Add(Ui.Texto(NOMES[LOGIN], 28, Tema.Tinta, true)); s.Children.Add(d);
            quadroLogin = new Border(); quadroLogin.CornerRadius = new CornerRadius(16); quadroLogin.Background = Tema.B(Tema.Pilula); quadroLogin.Padding = new Thickness(8); quadroLogin.HorizontalAlignment = HorizontalAlignment.Center; vistaLogin = new Viewbox(); vistaLogin.Stretch = Stretch.Uniform; vistaLogin.Height = 246; quadroLogin.Child = vistaLogin; quadroLogin.Cursor = Cursors.Hand; quadroLogin.ToolTip = "Ver em tela cheia"; quadroLogin.MouseLeftButtonUp += delegate { TelaLogin.Previa(); }; s.Children.Add(quadroLogin); VerLogin(); return s;
        }
        void VerLogin()
        {
            if (vistaLogin == null) return; double w = SystemParameters.PrimaryScreenWidth, h = SystemParameters.PrimaryScreenHeight; int ph = 330, pw = (int)Math.Round(ph * w / h);
            try { BitmapSource a, b; FundoLogin.Preparar(pw, ph, true, Tema.Fundo, Tema.Ac, out a, out b); CenaLogin c = new CenaLogin(w, h, a, b, false, true); c.Raiz.IsHitTestVisible = false; vistaLogin.Child = c.Raiz; } catch (Exception e) { Registro.Erro("previa do login", e); }
        }
        void MudouLogin(bool refaz) { Tema.C.Salvar(); if (refaz) Montar(true); else VerLogin(); }
        void ReguaLogin(Panel s, params string[] ks) { foreach (string k in ks) foreach (Medida1 x in Aj.Todas) if (x.K == k) { Medida1 m = x; Medida(s, m.Nome, m.Min, m.Max, m.Passo, Aj.N(m.K), m.Un, delegate(double v) { Aj.Mudar(m.K, v); Logo(VerLogin); }, VerLogin); } }
        void Escrever(Panel s, string dica, string v, int max, Action<string> a) { TextBox t; Border b = Ui.Busca(dica, out t); b.Background = Tema.B(Tema.Alto); b.Margin = new Thickness(4, 4, 4, 6); t.MaxLength = max; t.Text = v ?? ""; t.TextChanged += delegate { a(t.Text); Logo(delegate { Tema.C.Salvar(); VerLogin(); }); }; s.Children.Add(b); }

        void PaginaLogin()
        {
            Config c = Tema.C; LoginConf l = c.Login; StackPanel s = Cartao("Quando aparece");
            Chave(s, "Usar esta tela ao bloquear pela barra", l.Ligada, delegate(bool v) { l.Ligada = v; TelaLogin.Ocio(); MudouLogin(true); }); Nota(s, "Vale para o Bloquear do botão de energia, da bandeja e da busca (Ctrl+Espaço). O Win+L continua abrindo a tela do Windows.");
            if (l.Ligada)
            {
                bool pula = TelaLogin.WindowsPula; Titulo(s, "Ao ligar o PC"); Aviso(s, l.AoLigar && pula ? "Ligado: o Windows entra sozinho e quem pede a senha é esta tela." : "Hoje quem pede a senha é a tela do Windows. O botão abaixo abre um script que explica o que muda antes de fazer qualquer coisa.");
                if (!(l.AoLigar && pula)) Acao(s, "lock", "Pôr esta tela no lugar da do Windows", delegate { Roteiro("Ativar ao ligar o PC.bat"); }); if (pula) Acao(s, "redo", "Voltar para a tela do Windows", delegate { Roteiro("Desativar.bat"); });
                if (l.AoLigar && pula) { int bv = Entrada.BemVindo(); if (bv == 1) Acao(s, "power", "Tirar a tela Bem-vindo do Windows", delegate { Roteiro("Ativar ao ligar o PC.bat"); }); else if (bv == 0) Nota(s, "A tela Bem-vindo, com a foto do perfil, ainda aparece por um instante: a Microsoft só deixa tirar nas edições Enterprise, Education e IoT."); }
                if (l.AoLigar && pula && l.Confere == 3) Aviso(s, "Atenção: com Sem senha, qualquer pessoa que ligar o PC entra na sua conta.");
                Chave(s, "Também cobrir depois da entrada do Windows", l.AoLigar, delegate(bool v) { l.AoLigar = v; MudouLogin(true); });
                if (l.AoLigar && pula && l.ImagemTipo == 3) Chave(s, "Animar o fundo antes da senha", l.VivoCedo, delegate(bool v) { l.VivoCedo = v; MudouLogin(false); });
                Titulo(s, "Bloquear sozinha sem uso"); int[] ms = { 0, 1, 3, 5, 10, 15, 30 }; string[] ns = { "Nunca", "1 min", "3 min", "5 min", "10 min", "15 min", "30 min" }; Opcoes(s, ns, Array.IndexOf(ms, l.Ociosa), delegate(int i) { l.Ociosa = ms[i]; TelaLogin.Ocio(); MudouLogin(true); }); Nota(s, "Vídeo tocando e jogo em tela cheia contam como uso.");
            }
            s = Cartao("Como desbloquear"); Opcoes(s, new[] { "Senha do Windows", "PIN da barra", "Pelo Windows", "Sem senha" }, l.Confere, delegate(int i) { l.Confere = i; MudouLogin(true); });
            Aviso(s, l.Confere == 0 ? "É a senha da conta, conferida pelo próprio Windows e nunca guardada. Se você entra com PIN, digital ou rosto e não lembra a senha, use uma das outras opções. Teste antes em Ver em tela cheia." : l.Confere == 1 ? "Um PIN só desta tela, separado do PIN do Windows. Se esquecer, use Entrar pelo Windows e crie outro aqui." : l.Confere == 2 ? "O botão Entrar abre a tela do Windows, que aceita PIN, digital e rosto. É a opção mais protegida." : "Só visual: qualquer pessoa entra com um clique.");
            if (l.Confere == 1) Pin(s);
            if (l.Confere < 3) Nota(s, "Se a barra fechar com a tela trancada, ou alguém abrir o Gerenciador de Tarefas, o Windows tranca de verdade.");

            s = Cartao("Modelo"); Opcoes(s, new[] { "Painel lateral", "Cartão", "Tela desfocada" }, l.Modelo, delegate(int i) { l.Modelo = i; MudouLogin(true); }); Opcoes(s, new[] { "Esquerda", "Meio", "Direita" }, l.Lado, delegate(int i) { l.Lado = i; MudouLogin(true); });
            if (l.Modelo == 0) ReguaLogin(s, "login.largura"); if (l.Modelo == 1) ReguaLogin(s, "login.cartao"); ReguaLogin(s, "login.borrao", "login.escuro", "login.vao");
            s = Cartao("Imagem"); Opcoes(s, new[] { "Papel de parede", "Minha imagem", "Cores do tema", "Wallpaper Engine" }, l.ImagemTipo, delegate(int i) { if (i == 1 && (string.IsNullOrEmpty(l.Imagem) || !File.Exists(l.Imagem))) { string a = Arquivo("Imagem da tela de login"); if (a == null) return; l.Imagem = a; } l.ImagemTipo = i; MudouLogin(true); });
            if (l.ImagemTipo == 1) Acao(s, "img", "Trocar a imagem: " + Path.GetFileName(l.Imagem ?? ""), delegate { string a = Arquivo("Imagem da tela de login"); if (a != null) { l.Imagem = a; MudouLogin(true); } }); if (l.ImagemTipo == 3) Nota(s, FundoTela.JanelaDoOutro() != IntPtr.Zero ? "O papel animado que está na área de trabalho aparece aqui, em movimento. Também vale para outros programas que animam o papel de parede. A prévia pequena mostra só um quadro." : "O Wallpaper Engine não está com um papel de parede aberto agora. Até ele abrir, aparece o papel de parede do Windows."); if (l.ImagemTipo == 3) Nota(s, "Se a imagem ficar parada, é o próprio Wallpaper Engine que pausou. Nele, em Configurações, Reprodução, mude Outro aplicativo em tela cheia e Outro aplicativo maximizado para continuar rodando."); ReguaLogin(s, "login.brilho");

            s = Cartao("Saudação e relógio"); Opcoes(s, NOMES_SAUDACAO, Array.IndexOf(SAUDACOES, l.Saudacao ?? ""), delegate(int i) { l.Saudacao = SAUDACOES[i]; MudouLogin(true); }); Escrever(s, "Ou escreva a sua. {nome} vira o seu nome", l.Saudacao, 60, delegate(string v) { l.Saudacao = v; }); if (!string.IsNullOrEmpty(l.Saudacao)) ReguaLogin(s, "login.saudacao"); ReguaLogin(s, "login.relogio");
            Chave(s, "Formato de 12 horas (AM e PM)", l.Hora12, delegate(bool v) { l.Hora12 = v; MudouLogin(false); }); Chave(s, "Segundos", l.Segundos, delegate(bool v) { l.Segundos = v; MudouLogin(false); }); Chave(s, "Data", l.Data, delegate(bool v) { l.Data = v; MudouLogin(false); });
            Chave(s, "Mostrar só o relógio até eu apertar algo", l.RelogioAntes, delegate(bool v) { l.RelogioAntes = v; MudouLogin(false); }); Nota(s, "A prévia pequena mostra sempre tudo. Para ver este efeito, use Ver em tela cheia.");
            s = Cartao("Campos e botão"); Opcoes(s, new[] { "Contorno", "Preenchido", "Linha" }, l.Campo, delegate(int i) { l.Campo = i; MudouLogin(true); }); ReguaLogin(s, "login.forma", "login.campo", "login.raio");
            Chave(s, "Foto da conta", l.Foto, delegate(bool v) { l.Foto = v; MudouLogin(false); }); Chave(s, "Mostrar senha", l.Mostrar, delegate(bool v) { l.Mostrar = v; MudouLogin(false); }); Chave(s, "Suspender, reiniciar e desligar", l.Energia, delegate(bool v) { l.Energia = v; MudouLogin(false); });
            Titulo(s, "Nome mostrado"); Escrever(s, Environment.UserName, l.Nome, 40, delegate(string v) { l.Nome = v; }); Titulo(s, "Texto embaixo do botão"); Escrever(s, "Vazio: nada", l.Rodape, 60, delegate(string v) { l.Rodape = v; });
            s = Cartao("Cores e saída"); Opcoes(s, new[] { "Letras brancas", "Cores da barra", "Minha cor" }, l.Cor, delegate(int i) { l.Cor = i; MudouLogin(true); }); if (l.Cor == 2) Escolhedor(s, "login", l.CorMinha, delegate(string v) { l.CorMinha = v; }); Nota(s, "O botão Entrar usa a cor de destaque da barra quando há algo digitado."); Titulo(s, "Ao desbloquear"); Opcoes(s, new[] { "Esmaecer", "Subir" }, l.Saida, delegate(int i) { l.Saida = i; MudouLogin(true); });

            s = Cartao("Tela do próprio Windows"); Nota(s, "O Win+L e o Ctrl+Alt+Del são desenhados pelo Windows, e nenhum programa pode trocar os campos dele. A imagem de fundo pode ser a mesma daqui.");
            Acao(s, "img", "Usar a minha imagem na tela do Windows", delegate { Bloqueio(true); }); if (!string.IsNullOrEmpty(l.BloqueioAntes)) Acao(s, "redo", "Voltar à imagem que estava antes", delegate { Bloqueio(false); }); if (estadoBloqueio != null) Nota(s, estadoBloqueio);
            Acao(Cartao(null), "redo", "Voltar a tela de login ao padrão", delegate { string antes = l.BloqueioAntes; c.Login = new LoginConf(); c.Login.BloqueioAntes = antes; foreach (Medida1 m in Aj.Todas) if (m.Grupo == "Login") Aj.Mudar(m.K, m.Padrao); TelaLogin.Ocio(); MudouLogin(true); });
        }

        void Roteiro(string arq)
        {
            string a = Organizacao.Ferramenta(Organizacao.LOGIN, arq); if (a == null) { estadoBloqueio = "Não encontrei o arquivo " + arq + " na pasta ferramentas, em Tela de login."; Montar(true); return; }
            try { System.Diagnostics.ProcessStartInfo i = new System.Diagnostics.ProcessStartInfo(a); i.UseShellExecute = true; i.WorkingDirectory = Path.GetDirectoryName(a); System.Diagnostics.Process.Start(i); } catch (Exception e) { Registro.Erro("roteiro do login", e); }
        }
        void Pin(Panel s)
        {
            PasswordBox[] q = new PasswordBox[2]; TextBlock diz = Ui.Nota(Chaveiro.TemPin ? "PIN criado. Para trocar, digite um novo." : "Ainda não há PIN. Até criar um, vale a senha do Windows."); diz.Margin = new Thickness(4, 2, 4, 4);
            for (int i = 0; i < 2; i++)
            {
                Border f = new Border(); f.CornerRadius = new CornerRadius(12); f.Background = Tema.B(Tema.Alto); f.Height = 42; f.Margin = new Thickness(4, 4, 4, 4); Grid g = new Grid(); TextBlock d = Ui.Texto(i == 0 ? "Novo PIN, com 4 ou mais caracteres" : "Repita o PIN", 15, Tema.Apagada, false); d.VerticalAlignment = VerticalAlignment.Center; d.Margin = new Thickness(14, 0, 0, 0); d.IsHitTestVisible = false;
                PasswordBox p = new PasswordBox(); p.Background = Brushes.Transparent; p.BorderThickness = new Thickness(0); p.Foreground = Tema.B(Tema.Tinta); p.CaretBrush = Tema.B(Tema.Ac); p.FontSize = 15; p.MaxLength = 64; p.VerticalContentAlignment = VerticalAlignment.Center; p.Margin = new Thickness(11, 0, 11, 0); p.FocusVisualStyle = null; p.PasswordChanged += delegate { d.Visibility = p.SecurePassword.Length == 0 ? Visibility.Visible : Visibility.Hidden; }; g.Children.Add(p); g.Children.Add(d); f.Child = g; s.Children.Add(f); q[i] = p;
            }
            Action guarda = delegate
            {
                if (q[0].SecurePassword.Length < 4) { diz.Text = "Use pelo menos 4 caracteres."; diz.Foreground = Tema.B(Tema.Perigo); q[0].Focus(); return; } if (q[0].Password != q[1].Password) { diz.Text = "Os dois não são iguais."; diz.Foreground = Tema.B(Tema.Perigo); q[1].Clear(); q[1].Focus(); return; }
                using (SecureString z = q[0].SecurePassword.Copy()) { bool ok = Chaveiro.GuardarPin(z); diz.Text = ok ? "PIN guardado. Teste em Ver em tela cheia." : "Não consegui guardar o PIN."; diz.Foreground = Tema.B(ok ? Tema.Ac : Tema.Perigo); } q[0].Clear(); q[1].Clear();
            };
            foreach (PasswordBox p in q) p.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Enter) guarda(); }; Acao(s, "certo", "Guardar o PIN", guarda); s.Children.Add(diz);
        }

        // ---------- Imagem de bloqueio do Windows, pelo caminho oficial dele ----------
        void Bloqueio(bool minha)
        {
            LoginConf l = Tema.C.Login; Color f = Tema.Fundo, ac = Tema.Ac; int w = (int)(SystemParameters.PrimaryScreenWidth * Tema.Escala(this)), h = (int)(SystemParameters.PrimaryScreenHeight * Tema.Escala(this)); string volta = l.BloqueioAntes; estadoBloqueio = "Um instante..."; Montar(true);
            ThreadPool.QueueUserWorkItem(delegate
            {
                string r, antes = null; try
                {
                    string pasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BarraLateral"); Directory.CreateDirectory(pasta); string arq = volta;
                    if (minha)
                    {
                        if (string.IsNullOrEmpty(volta)) antes = GuardarAtual(pasta); foreach (string v in Directory.GetFiles(pasta, "login-*.jpg")) try { File.Delete(v); } catch (Exception) { }
                        BitmapSource a, b; FundoLogin.Preparar(w, h, false, f, ac, out a, out b); arq = Path.Combine(pasta, "login-" + DateTime.Now.Ticks + ".jpg"); JpegBitmapEncoder e = new JpegBitmapEncoder(); e.QualityLevel = 94; e.Frames.Add(BitmapFrame.Create(a)); using (FileStream x = File.Create(arq)) e.Save(x);
                    }
                    Aplicar(arq); r = minha ? "Pronto. Aperte Win+L para ver. O Windows pode desfocar a imagem quando os campos aparecem." : "A imagem anterior voltou.";
                }
                catch (Exception e) { Exception x = e; while (x.InnerException != null) x = x.InnerException; Registro.Erro("imagem de bloqueio", x); r = "O Windows não aceitou: " + x.Message.Trim(); antes = null; minha = true; }
                Dispatcher.BeginInvoke(new Action(delegate { if (antes != null) l.BloqueioAntes = antes; else if (!minha) l.BloqueioAntes = null; Tema.C.Salvar(); estadoBloqueio = r; if (pagina == LOGIN) Montar(true); }));
            });
        }
        static Type Win(string nome, string onde) { Type t = Type.GetType(nome + ", " + onde + ", ContentType=WindowsRuntime", false); if (t == null) throw new InvalidOperationException("esta edição do Windows não tem essa função"); return t; }
        static object Esperar(object op, Type resultado)
        {
            Type ex = Assembly.Load("System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089").GetType("System.WindowsRuntimeSystemExtensions");
            foreach (MethodInfo m in ex.GetMethods()) { if (m.Name != "AsTask" || m.GetParameters().Length != 1) continue; string p = m.GetParameters()[0].ParameterType.Name; if (resultado == null ? p != "IAsyncAction" : p != "IAsyncOperation`1") continue; Task t = (Task)(resultado == null ? m : m.MakeGenericMethod(resultado)).Invoke(null, new[] { op }); if (!t.Wait(15000)) throw new TimeoutException("o Windows não respondeu"); return resultado == null ? null : t.GetType().GetProperty("Result").GetValue(t, null); }
            throw new MissingMethodException("AsTask");
        }
        internal static void Aplicar(string arq)
        {
            Type sf = Win("Windows.Storage.StorageFile", "Windows.Storage"), ls = Win("Windows.System.UserProfile.LockScreen", "Windows.System.UserProfile"); object x = Esperar(sf.GetMethod("GetFileFromPathAsync").Invoke(null, new object[] { arq }), sf); Esperar(ls.GetMethod("SetImageFileAsync").Invoke(null, new[] { x }), null);
        }
        internal static string GuardarAtual(string pasta)
        {
            try { Uri u = Win("Windows.System.UserProfile.LockScreen", "Windows.System.UserProfile").GetProperty("OriginalImageFile").GetValue(null, null) as Uri; if (u == null || !u.IsFile || !File.Exists(u.LocalPath)) return null; string z = Path.Combine(pasta, "bloqueio-antes" + (Path.GetExtension(u.LocalPath) == "" ? ".jpg" : Path.GetExtension(u.LocalPath))); File.Copy(u.LocalPath, z, true); return z; }
            catch (Exception e) { Registro.Erro("imagem de bloqueio atual", e); return null; }
        }
    }
}
