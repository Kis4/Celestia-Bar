// Paineis que saem de dentro da barra: menu, calendario, volume, bateria, energia e personalizacao.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;

namespace BarraLateral
{
    // Uma unica janela, criada uma vez e reaproveitada.
    public class Painel : Window
    {
        public readonly Barra Barra; readonly double dpi; double centro; readonly Border casca; readonly ScrollViewer rolo; readonly Cortina cortina; bool segura; IntPtr hwnd; System.Windows.Shapes.Path e1, e2;
        public bool Aberto; public StackPanel Corpo; public Action AoFechar, Atualizar;
        static double Larg { get { return Aj.N("painel.largura"); } }

        public Painel(Barra b, double d)
        {
            Barra = b; dpi = d; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; Topmost = true; WindowStartupLocation = WindowStartupLocation.Manual; UseLayoutRounding = true; Title = "Painel da barra"; Width = Larg; Height = 200; Left = 0; Top = 0;
            rolo = new ScrollViewer(); rolo.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden; rolo.Focusable = false; rolo.Padding = new Thickness(16); casca = new Border(); casca.Child = rolo; Grid tudo = new Grid(); tudo.Children.Add(casca); Content = tudo; cortina = new Cortina(casca); cortina.Passo = delegate(double k) { if (e1 != null) { Encaixe.Crescer(e1, k * Larg); Encaixe.Crescer(e2, k * Larg); } };
            hwnd = new WindowInteropHelper(this).EnsureHandle(); Fluidez.Janela(hwnd); Nat.Estilo(hwnd, Nat.TOOLWINDOW); cortina.Ligar("painel", this, hwnd, false, delegate { return rolo; });
            Deactivated += delegate { if (!segura && Aberto) Fechar(); };
            PreviewKeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) { e.Handled = true; Fechar(); } };
        }

        public void Abrir(double onde, Action<Painel> m)
        {
            if (TelaLogin.Fechada) return; Fluidez.Erguer(hwnd); Medidor.Pediu("painel"); centro = onde; bool ja = Aberto; Aberto = Moldura.Quieta = true; Medidor.Paineis++; cortina.Parar(); FontFamily = Tema.Fonte; Vestir();
            if (!ja) cortina.Por(IsVisible ? cortina.K : 0); Medidor.Obra("montar painel", delegate { Trocar(m); }); if (!IsVisible) Show(); Activate(); Frente.Trazer(hwnd); Barra.NaFrente(); cortina.Ir(1, Tema.Ms * Aj.N("mov.painel") / 100, Tema.Curva, null); if (Tema.C.AnimCascata && !cortina.Voa) Anim.Cascata(Corpo, Tema.C.Lado == 2 ? 26 : -26);
        }
        public void Aquecer() { if (Aberto || IsVisible) return; Vestir(); cortina.Por(0); segura = true; ShowActivated = false; Trocar(Paineis.Menu); Left = -4000; Show(); Hide(); ShowActivated = true; segura = false; rolo.Content = null; Corpo = null; }
        // Solta o conteudo guardado do ultimo painel; ele e montado de novo quando abrir
        public void Esvaziar() { if (Aberto) return; rolo.Content = null; Corpo = null; }
        void Vestir()
        {
            // o fundo continua por baixo da barra, para a curva poder passar um pouco do ponto sem abrir fresta
            double w = Larg, r = Aj.N("painel.raio"), R = Encaixe.R; int l = Tema.C.Lado; bool dt = Tema.C.Deitada, solta = Tema.C.Destacada; double g = solta ? 0 : 60; casca.Background = Tema.B(Tema.Vidrar(Tema.Fundo, Tema.C.OpacPaineis));
            casca.CornerRadius = solta ? new CornerRadius(r) : l == 2 ? new CornerRadius(r, 0, 0, r) : l == 0 ? new CornerRadius(0, r, r, 0) : l == 1 ? new CornerRadius(0, 0, r, r) : new CornerRadius(r, r, 0, 0); Width = dt ? w + R * 2 : w; casca.Width = dt ? w : w + g;
            casca.HorizontalAlignment = dt ? HorizontalAlignment.Center : l == 2 ? HorizontalAlignment.Right : HorizontalAlignment.Left; casca.Margin = l == 2 ? new Thickness(0, R, -g, R) : l == 0 ? new Thickness(-g, R, 0, R) : l == 1 ? new Thickness(0, -g, 0, 0) : new Thickness(0, 0, 0, -g);
            Grid tudo = (Grid)Content; if (e1 != null) { tudo.Children.Remove(e1); tudo.Children.Remove(e2); } e1 = e2 = null;
            if (!solta)
            {
                e1 = dt ? Encaixe.Novo(true, l == 3) : Encaixe.Novo(l == 2, true); e2 = dt ? Encaixe.Novo(false, l == 3) : Encaixe.Novo(l == 2, false); e1.Fill = e2.Fill = casca.Background;
                if (dt) { e2.HorizontalAlignment = HorizontalAlignment.Right; e1.VerticalAlignment = e2.VerticalAlignment = l == 3 ? VerticalAlignment.Bottom : VerticalAlignment.Top; } else { e1.HorizontalAlignment = e2.HorizontalAlignment = l == 2 ? HorizontalAlignment.Right : HorizontalAlignment.Left; e2.VerticalAlignment = VerticalAlignment.Bottom; }
                tudo.Children.Add(e1); tudo.Children.Add(e2);
            }
            cortina.Por(cortina.K); rolo.Width = w; rolo.Height = double.NaN; rolo.HorizontalAlignment = l == 2 ? HorizontalAlignment.Left : l == 0 ? HorizontalAlignment.Right : HorizontalAlignment.Center; rolo.VerticalAlignment = dt ? (l == 1 ? VerticalAlignment.Bottom : VerticalAlignment.Top) : VerticalAlignment.Stretch; cortina.Dx = l == 2 ? w + 4 : l == 0 ? -w - 4 : 0; cortina.Dy = 0;
        }
        // Troca o conteudo sem fechar (ex.: outro mes do calendario)
        public void Trocar(Action<Painel> outro) { Corpo = new StackPanel(); Atualizar = null; outro(this); Personalizado.AoMontarPainel(Corpo); rolo.Content = Corpo; Medir(); rolo.ScrollToTop(); }
        public void Medir()
        {
            Rect a = SystemParameters.WorkArea; double w = Larg; Corpo.Measure(new Size(w - 32, double.PositiveInfinity)); double h = Math.Min(a.Height - 28, Math.Ceiling(Corpo.DesiredSize.Height) + 34);
int l = Tema.C.Lado; if (Tema.C.Deitada)
            {
                rolo.Height = h; Height = h; Left = Math.Max(a.Left + 14, Math.Min(a.Right - w - 14, centro - w / 2)) - Encaixe.R; Top = l == 1 ? Barra.Top + Barra.Height : Barra.Top - h; cortina.Dy = l == 1 ? -h - 4 : h + 4; return;
            }
            Height = h + Encaixe.R * 2; Top = Math.Max(a.Top + 14, Math.Min(a.Bottom - h - 14, centro - h / 2)) - Encaixe.R; Left = l == 2 ? Barra.Left - w : Barra.Left + Barra.Width;
        }
        public void Opacar() { Vestir(); }
        public void Avisar() { if (Aberto && Atualizar != null) Atualizar(); }
        public bool NaTela { get { return Aberto && IsVisible && !NatJ.IsIconic(hwnd); } }
        int fechados;
        public void Fechar()
        {
            if (!Aberto) return; Aberto = Moldura.Quieta = false; if (++fechados % 8 == 0) ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(4000); Medidor.Aliviar(); }); if (AoFechar != null) AoFechar(); cortina.Ir(0, Tema.Ms * Aj.N("mov.fechar") / 100, Tema.Suave, delegate { Hide(); rolo.Content = null; Corpo = null; Atualizar = null; });
        }
        public string Escolher(string titulo, string filtro)
        {
            segura = true;
            try { OpenFileDialog d = new OpenFileDialog(); d.Title = titulo; d.Filter = filtro; return d.ShowDialog(this) == true ? d.FileName : null; }
            finally { Activate(); segura = false; }
        }
    }

    public static class Paineis
    {
        public const string IMG = "Imagens|*.ico;*.png;*.jpg;*.jpeg;*.bmp";

        // ---------- Menu ----------
        public static void Menu(Painel p)
        {
            p.Corpo.Children.Add(Ui.Titulo("Aplicativos", 0));
            Buscador(p, delegate(AppInfo a) { p.Fechar(); Apps.Abrir(a.Id, a.Arquivo); });
            p.Corpo.Children.Add(Ui.Linha(Icones.Traco("gear", 19), "Configurações da barra", delegate { p.Fechar(); Central.Abrir(p.Barra); }));
        }

        static void Buscador(Painel p, Action<AppInfo> escolher)
        {
            TextBox q; p.Corpo.Children.Add(Ui.Busca("Buscar aplicativo", out q));
            StackPanel l = new StackPanel(); ScrollViewer r = new ScrollViewer(); r.Height = Math.Min(460, SystemParameters.WorkArea.Height - 260); r.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden; r.Focusable = false; r.Content = l; p.Corpo.Children.Add(r);
            r.PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e) { r.ScrollToVerticalOffset(r.VerticalOffset - e.Delta * .8); e.Handled = true; };
            AppInfo primeiro = null; int pedido = 0;
            Action encher = delegate
            {
                l.Children.Clear(); primeiro = null; int este = ++pedido; Queue<AppInfo> falta = new Queue<AppInfo>(); string t = q.Text.Trim(); CompareInfo ci = CultureInfo.CurrentCulture.CompareInfo;
                foreach (AppInfo a in Apps.Lista)
                {
                    if (t.Length > 0 && ci.IndexOf(a.Nome, t, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) < 0) continue;
                    if (primeiro == null) primeiro = a;
                    falta.Enqueue(a);
                }
                // os primeiros ja; o resto aos poucos, para nao engasgar a animacao
                Action<int> por = delegate(int n) { while (n-- > 0 && falta.Count > 0) { AppInfo k = falta.Dequeue(); l.Children.Add(Ui.Linha(Icones.App(k.Nome, k.Id, k.Arquivo, null, 24), k.Nome, delegate { escolher(k); })); } };
                por(12);
                if (falta.Count > 0)
                {
                    DispatcherTimer t2 = new DispatcherTimer(DispatcherPriority.Background); t2.Interval = TimeSpan.FromMilliseconds(30); bool espera = true;
                    t2.Tick += delegate { if (este != pedido || falta.Count == 0) { t2.Stop(); return; } if (espera) { espera = false; t2.Interval = TimeSpan.FromMilliseconds(16); } por(5); };
                    if (l.IsLoaded) t2.Start(); else { t2.Interval = TimeSpan.FromMilliseconds(Tema.Ms * Aj.N("mov.painel") / 100 + 40); t2.Start(); }
                }
                if (l.Children.Count == 0) l.Children.Add(Ui.Nota(Apps.Lista.Count == 0 ? "Carregando a lista. Abra de novo em alguns segundos." : "Nenhum aplicativo com esse nome."));
                r.ScrollToTop();
            };
            q.TextChanged += delegate { encher(); };
            q.KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Enter && primeiro != null) escolher(primeiro); };
            encher(); Focar(q);
        }
        static void Focar(TextBox q) { q.Loaded += delegate { q.Dispatcher.BeginInvoke(new Action(delegate { q.Focus(); Keyboard.Focus(q); }), DispatcherPriority.Input); }; }

        // ---------- Calendario ----------
        public static void Calendario(Painel p) { Mes(p, new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1)); }
        static void Mes(Painel p, DateTime m)
        {
            CultureInfo pt = CultureInfo.GetCultureInfo("pt-BR"); DateTime hoje = DateTime.Today;
            DockPanel c = new DockPanel(); c.Margin = new Thickness(0, 0, 0, 8);
            Botao prox = Ui.Mini("up", "Próximo mês", delegate { p.Trocar(delegate(Painel z) { Mes(z, m.AddMonths(1)); }); }); ((FrameworkElement)prox.Child).LayoutTransform = new RotateTransform(90);
            Botao ant = Ui.Mini("up", "Mês anterior", delegate { p.Trocar(delegate(Painel z) { Mes(z, m.AddMonths(-1)); }); }); ((FrameworkElement)ant.Child).LayoutTransform = new RotateTransform(-90);
            DockPanel.SetDock(prox, Dock.Right); DockPanel.SetDock(ant, Dock.Right); c.Children.Add(prox); c.Children.Add(ant);
            TextBlock t = Ui.Texto(m.ToString("MMMM 'de' yyyy", pt), 17, Tema.Tinta, true); t.VerticalAlignment = VerticalAlignment.Center; c.Children.Add(t); p.Corpo.Children.Add(c);
            UniformGrid g = new UniformGrid(); g.Columns = 7;
            foreach (char d in "DSTQQSS") g.Children.Add(Dia(d.ToString(), Tema.Fraca, false));
            for (int i = 0; i < (int)m.DayOfWeek; i++) g.Children.Add(new Border());
            for (int i = 1; i <= DateTime.DaysInMonth(m.Year, m.Month); i++) { bool h = m.AddDays(i - 1) == hoje; g.Children.Add(Dia(i.ToString(), h ? Tema.On : Tema.Tinta, h)); }
            p.Corpo.Children.Add(g);
        }
        static Border Dia(string s, Color c, bool hoje)
        {
            Border b = new Border(); b.Width = b.Height = 32; b.CornerRadius = new CornerRadius(16); if (hoje) b.Background = Tema.B(Tema.Ac);
            TextBlock t = Ui.Texto(s, 14, c, hoje); t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; b.Child = t; return b;
        }

        // ---------- Volume, bateria, energia ----------
        public static void Volume(Painel p)
        {
            Barra b = p.Barra; TextBlock t = Ui.Titulo("", 0); p.Corpo.Children.Add(t);
            Regua r = new Regua(b.Est.Vol, delegate(double v) { b.MudarVolume(v); }); r.ComRoda(); p.Corpo.Children.Add(r);
            p.Corpo.Children.Add(Ui.Linha(Icones.Traco("mute", 19), "Ligar ou desligar o som", b.AlternarMudo));
            StackPanel apps = new StackPanel(), eu = p.Corpo; p.Corpo.Children.Add(apps); Mesa(p, eu, apps);
            p.Corpo.Children.Add(Ui.Linha(Icones.Traco("engrenagem", 19), "Configurações de som", delegate { p.Fechar(); Apps.Uri("ms-settings:sound"); }));
            p.Atualizar = delegate { t.Text = b.Est.Mudo ? "Volume: mudo" : "Volume: " + Math.Round(b.Est.Vol * 100) + "%"; if (!r.Arrastando) r.Valor = b.Est.Vol; }; p.Atualizar();
        }
        static List<SomApp> ultimos;
        class Canal { public Regua R; public TextBlock T; public Botao M; public SomApp A; public DateTime Mexeu; }
        // Um controle para cada programa que esta tocando; a lista se atualiza enquanto o painel esta aberto
        static void Mesa(Painel p, StackPanel eu, StackPanel s)
        {
            Dictionary<string, Canal> canais = new Dictionary<string, Canal>(); TextBlock tit = Ui.Texto("Programas tocando", 13, Tema.Apagada, true); tit.Margin = new Thickness(4, 10, 0, 6); s.Children.Add(tit); TextBlock nada = Ui.Nota("Nenhum programa tocando agora."); nada.Margin = new Thickness(4, 0, 0, 6); s.Children.Add(nada); bool lendo = false;
            Action<List<SomApp>> por = delegate(List<SomApp> l)
            {
                if (p.Corpo != eu) return; bool mudou = false; foreach (SomApp z in l)
                {
                    SomApp a = z; Canal c; if (!canais.TryGetValue(a.Chave, out c)) { if (!a.Toca) continue; c = canais[a.Chave] = Faixa(a); s.Children.Add((UIElement)c.R.Tag); mudou = true; }
                    if (c.R.Arrastando || (DateTime.Now - c.Mexeu).TotalMilliseconds < 900) continue; c.A.Mudo = a.Mudo; c.R.Valor = a.Vol; Rotular(c, a.Vol);
                }
                foreach (string k in new List<string>(canais.Keys)) if (!l.Exists(delegate(SomApp a) { return a.Chave == k; })) { s.Children.Remove((UIElement)canais[k].R.Tag); canais.Remove(k); mudou = true; } nada.Visibility = canais.Count == 0 ? Visibility.Visible : Visibility.Collapsed; if (mudou && p.Aberto) { eu.InvalidateMeasure(); eu.UpdateLayout(); p.Medir(); }
            };
            if (ultimos != null) por(ultimos); // abre ja com a ultima lista, para o painel nao mudar de tamanho
            Action ler = delegate { if (lendo) return; lendo = true; System.Threading.ThreadPool.QueueUserWorkItem(delegate { List<SomApp> l = Mixer.Ler(); p.Dispatcher.BeginInvoke(new Action(delegate { lendo = false; ultimos = l; por(l); })); }); };
            DispatcherTimer t = new DispatcherTimer(); t.Interval = TimeSpan.FromMilliseconds(1200); t.Tick += delegate { if (!p.Aberto || p.Corpo != eu) t.Stop(); else ler(); }; t.Start(); ler();
        }
        static void Rotular(Canal c, double v) { c.T.Text = c.A.Mudo ? "mudo" : Math.Round(v * 100) + "%"; c.M.Child = Icones.Traco(c.A.Mudo ? "mute" : "vol", 17); c.M.Tom(c.A.Mudo ? Tema.Perigo : Tema.Fraca); c.R.Opacity = c.A.Mudo ? .45 : 1; }
        static Canal Faixa(SomApp a)
        {
            Canal c = new Canal(); c.A = a; DockPanel d = new DockPanel(); d.Margin = new Thickness(4, 0, 0, 8); FrameworkElement ic = a.Exe == "" ? Icones.Traco("desk", 22) : Icones.App(a.Nome, a.Exe, true, null, 26); System.Windows.Documents.TextElement.SetForeground(d, Tema.B(Tema.Fraca)); ic.Margin = new Thickness(0, 0, 12, 0); ic.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(ic, Dock.Left); d.Children.Add(ic);
            c.M = Ui.Mini("vol", "Silenciar este programa", null); c.M.Clique = delegate { bool n = !a.Mudo; a.Mudo = n; c.Mexeu = DateTime.Now; Rotular(c, c.R.Valor); System.Threading.ThreadPool.QueueUserWorkItem(delegate { Mixer.Mudo(a.Chave, n); }); }; c.M.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(c.M, Dock.Right); d.Children.Add(c.M);
            StackPanel m = new StackPanel(); DockPanel cab = new DockPanel(); c.T = Ui.Texto("", 12.5, Tema.Fraca, false); c.T.Margin = new Thickness(8, 0, 6, 0); DockPanel.SetDock(c.T, Dock.Right); cab.Children.Add(c.T); TextBlock n2 = Ui.Rotulo(a.Nome, 14); n2.Foreground = Tema.B(Tema.Tinta); cab.Children.Add(n2); m.Children.Add(cab);
            double alvo = a.Vol; bool indo = false; Action enviar = null; enviar = delegate { if (indo) return; indo = true; double v = alvo; System.Threading.ThreadPool.QueueUserWorkItem(delegate { Mixer.Volume(a.Chave, v); d.Dispatcher.BeginInvoke(new Action(delegate { indo = false; if (Math.Abs(alvo - v) > .001) enviar(); })); }); }; // manda so o ultimo valor, sem acumular
            c.R = new Regua(a.Vol, delegate(double v) { alvo = v; a.Mudo = a.Mudo && v <= 0; c.Mexeu = DateTime.Now; Rotular(c, v); enviar(); }); c.R.Height = 26; c.R.ComRoda(); c.R.Tag = d; m.Children.Add(c.R); d.Children.Add(m); Rotular(c, a.Vol); return c;
        }
        public static void Bateria(Painel p)
        {
            TextBlock t = Ui.Titulo("", 0), n = Ui.Nota(""); p.Corpo.Children.Add(t); p.Corpo.Children.Add(n);
            p.Corpo.Children.Add(Ui.Linha(Icones.Traco("bat", 19), "Configurações de bateria", delegate { p.Fechar(); Apps.Uri("ms-settings:batterysaver"); }));
            p.Atualizar = delegate { t.Text = "Bateria: " + p.Barra.Est.Bateria + "%"; n.Text = p.Barra.Est.Carregando ? "Ligada na tomada" : "Usando a bateria"; }; p.Atualizar();
        }
        public static void Energia(Painel p)
        {
            p.Corpo.Children.Add(Ui.Titulo("Energia", 0));
            p.Corpo.Children.Add(Ui.Linha(Icones.Traco("lock", 19), "Bloquear", delegate { p.Fechar(); TelaLogin.Trancar(); }));
            Confirmar(p, "moon", "Suspender", delegate { Nat.SetSuspendState(false, false, false); });
            Confirmar(p, "redo", "Reiniciar", delegate { Desligar("/r /t 0"); });
            Confirmar(p, "power", "Desligar", delegate { Desligar("/s /t 0"); });
            p.Corpo.Children.Add(Ui.Linha(Icones.Traco("x", 19), "Fechar esta barra", delegate { p.Barra.Close(); }));
        }
        public static void Desligar(string a) { ProcessStartInfo i = new ProcessStartInfo("shutdown.exe", a); i.CreateNoWindow = true; i.UseShellExecute = false; Process.Start(i); }
        static void Confirmar(Painel p, string icone, string nome, Action a)
        {
            bool certeza = false; Botao b = Ui.Linha(Icones.Traco(icone, 19), nome, null); TextBlock t = (TextBlock)((DockPanel)b.Child).Children[1];
            b.Clique = delegate { if (certeza) { p.Fechar(); a(); } else { certeza = true; t.Text = "Clique de novo para confirmar"; b.Tom(Tema.Ac); } };
            b.MouseLeave += delegate { certeza = false; t.Text = nome; b.Tom(Tema.Tinta); }; p.Corpo.Children.Add(b);
        }

        // ---------- Aplicativo (botao direito) ----------
        public static void Aplicativo(Painel p, ItemApp i)
        {
            Barra b = p.Barra; Config c = Tema.C; UIElementCollection f = p.Corpo.Children; f.Add(Ui.Titulo(i.Nome, 0));
            foreach (Janela z in i.J)
            {
                Janela j = z; DockPanel d = new DockPanel(); Botao x = Ui.Mini("x", "Fechar janela", delegate { p.Fechar(); Janelas.Fechar(j.H); }); DockPanel.SetDock(x, Dock.Right); d.Children.Add(x);
                d.Children.Add(Ui.Linha(null, j.Titulo, delegate { p.Fechar(); Janelas.Ativar(j.H); })); f.Add(d);
            }
            f.Add(Ui.Linha(Icones.Traco("plus", 19), i.J.Count > 0 ? "Abrir nova janela" : "Abrir", delegate { b.Nova(i); }));
            if (i.Pin != null) { f.Add(Ui.Linha(Icones.Traco("menos", 19), "Separador antes deste", delegate { p.Fechar(); b.Separar(i.Pin, false); })); f.Add(Ui.Linha(Icones.Traco("menos", 19), "Separador depois deste", delegate { p.Fechar(); b.Separar(i.Pin, true); })); }
            if (i.Pin != null) f.Add(Ui.Linha(Icones.Traco("x", 19), "Desafixar", delegate { p.Fechar(); c.Fixados.Remove(i.Pin); c.Salvar(); b.Fixados(); Central.Redesenhar(); }));
            else
            {
                bool lista = Apps.Lista.Exists(delegate(AppInfo a) { return a.Id == i.Modelo.AppId; });
                if (lista || i.Modelo.Exe != null) f.Add(Ui.Linha(Icones.Traco("up", 19), "Fixar na barra", delegate { p.Fechar(); b.Fixar(i.Nome, lista ? i.Modelo.AppId : i.Modelo.Exe, !lista); Central.Redesenhar(); }));
            }
            if (i.J.Count > 0 && i.J[0].AppId != Arquivos.APP)
            {
Botao k = Ui.Linha(Icones.Traco("power", 19), "Encerrar à força", delegate { Janelas.Matar(i.J); p.Fechar(); }); k.Tom(Tema.Perigo); k.Dica("Fecha na hora, mesmo travado ou salvando. O que não foi salvo se perde."); f.Add(k);
            }
            if (i.J.Count > 0)
            {
                string ch = i.J[0].Chave; TextBlock ot = Ui.Texto("", 15, Tema.Tinta, false); ot.Margin = new Thickness(12, 8, 0, 0); Action<int> diz = delegate(int v) { ot.Text = "Opacidade: " + v + "%"; }; diz(Opacidade.De(ch)); f.Add(ot);
                Regua or = new Regua((Opacidade.De(ch) - 30) / 70.0, delegate(double v) { int q = 30 + (int)Math.Round(v * 70); diz(q); Opacidade.Mudar(ch, i.Nome, q); }); or.Margin = new Thickness(12, 0, 12, 4); or.MouseLeftButtonUp += delegate { c.Salvar(); Central.Redesenhar(); }; f.Add(or);
            }
            if (i.J.Count > 0 && i.J[0].Exe != null)
            {
                string exe = Path.GetFileName(i.J[0].Exe).ToLowerInvariant();
                f.Add(Ui.Chave("Participa do mosaico", !c.MosaicoFora.Contains(exe), delegate(bool v) { List<string> l = new List<string>(c.MosaicoFora); l.Remove(exe); if (!v) l.Add(exe); c.MosaicoFora = l; c.Salvar(); Central.Redesenhar(); }));
            }
        }

        // ---------- Fixar um aplicativo ----------
        public static void Adicionar(Painel p)
        {
            p.Corpo.Children.Add(Ui.Titulo("Escolha o que fixar", 0));
            p.Corpo.Children.Add(Ui.Linha(Icones.Traco("menos", 19), "Separador", delegate { p.Fechar(); p.Barra.Separar(null, true); }));
            p.Corpo.Children.Add(Ui.Linha(Icones.Traco("folder", 19), "Procurar um arquivo .exe ou atalho", delegate
            {
                string a = p.Escolher("Escolha o programa", "Programas e atalhos|*.exe;*.lnk;*.bat;*.url|Todos os arquivos|*.*");
                if (a != null) { p.Fechar(); p.Barra.Fixar(Path.GetFileNameWithoutExtension(a), a, true); Central.Redesenhar(); }
            }));
            Buscador(p, delegate(AppInfo a) { p.Fechar(); p.Barra.Fixar(a.Nome, a.Id, a.Arquivo); Central.Redesenhar(); });
        }
    }
}
