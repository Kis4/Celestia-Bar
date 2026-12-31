// Configuracoes: a pesquisa. O indice e tirado das proprias paginas, entao toda opcao nova ja pode ser encontrada.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace BarraLateral
{
    public partial class Central
    {
        class Achado { public int Pagina, Cartao, Item; public string Nome, Grupo, Resto; }
        Border vaga; FrameworkElement normal; TextBox procura; int base1; List<Achado> indice; static readonly CompareInfo comparar = CultureInfo.GetCultureInfo("pt-BR").CompareInfo;
        // Outros nomes que as pessoas usam para a mesma coisa
        static readonly string[][] SINONIMOS = { new[] { "slide", "pasta" }, new[] { "slideshow", "pasta" }, new[] { "gif", "video" }, new[] { "polaroid", "moldura" }, new[] { "wallpaper", "papel de parede" }, new[] { "taskbar", "barra do windows" }, new[] { "jogo", "tela cheia" }, new[] { "game", "tela cheia" }, new[] { "atalho", "tecla" }, new[] { "hotkey", "atalho" }, new[] { "discord", "bandeja" }, new[] { "transparencia", "opacidade" }, new[] { "transparente", "opacidade" }, new[] { "senha", "login" }, new[] { "bloqueio", "login" }, new[] { "velocidade", "duracao" }, new[] { "lento", "duracao" }, new[] { "miniatura", "previa" }, new[] { "preview", "previa" }, new[] { "iniciar", "abrir" }, new[] { "letra", "fonte" }, new[] { "relogio", "hora" }, new[] { "monitor", "tela" }, new[] { "arredondado", "cantos" }, new[] { "atualizacao", "versao" }, new[] { "musica", "midia" }, new[] { "novidade", "notas" }, new[] { "mudou", "notas" }, new[] { "changelog", "notas" }, new[] { "ram", "memoria" }, new[] { "transparente", "transparencia" }, new[] { "opacidade", "transparencia" }, new[] { "animado", "papel de parede" } };

        FrameworkElement CampoProcura()
        {
            Border b = Ui.Busca("Pesquisar opção", out procura); b.Margin = new Thickness(4, 10, 12, 6); b.Height = 38; procura.ToolTip = "Ctrl+F"; System.Windows.Automation.AutomationProperties.SetName(procura, "Pesquisar opção");
            DispatcherTimer t = new DispatcherTimer(); t.Interval = TimeSpan.FromMilliseconds(90); t.Tick += delegate { t.Stop(); Procurar(); }; procura.TextChanged += delegate { t.Stop(); t.Start(); };
            procura.PreviewKeyDown += delegate(object o, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) { e.Handled = true; if (procura.Text.Length > 0) procura.Clear(); else Keyboard.ClearFocus(); }
                else if (e.Key == Key.Enter) { e.Handled = true; t.Stop(); Procurar(); if (achados.Count > 0) Ir(achados[Math.Max(0, Math.Min(escolhido, achados.Count - 1))]); }
                else if ((e.Key == Key.Down || e.Key == Key.Up) && linhas.Count > 0) { e.Handled = true; Escolher(escolhido + (e.Key == Key.Down ? 1 : -1)); }
            }; return b;
        }
        protected override void OnPreviewKeyDown(KeyEventArgs e) { if (e.Key == Key.F && (Keyboard.Modifiers & ModifierKeys.Control) != 0 && procura != null) { e.Handled = true; procura.Focus(); procura.SelectAll(); } base.OnPreviewKeyDown(e); }

        // ---------- Indice ----------
        void Indexar()
        {
            indice = new List<Achado>(); StackPanel antes = corpo; Viewbox v = vistaLogin; Border ql = quadroLogin; vistaLogin = null; Action[] ps = Desenhos();
            for (int p = 0; p < ps.Length; p++)
            {
                corpo = new StackPanel(); try { ps[p](); } catch (Exception e) { Registro.Erro("indice da pesquisa " + NOMES[p], e); } indice.Add(new Achado { Pagina = p, Cartao = -1, Item = -1, Nome = NOMES[p], Grupo = "", Resto = "" }); int c = 0;
                foreach (UIElement x in corpo.Children)
                {
                    Border b = x as Border; Panel s = b == null ? null : b.Child as Panel; int este = c++; if (s == null) continue; string grupo = "", sub = ""; Achado ultimo = null; Achado doCartao = null;
                    for (int i = 0; i < s.Children.Count; i++)
                    {
                        TextBlock t = s.Children[i] as TextBlock;
                        if (t != null && t.FontWeight == FontWeights.SemiBold) { if (grupo == "") { grupo = t.Text; indice.Add(doCartao = new Achado { Pagina = p, Cartao = este, Item = i, Nome = grupo, Grupo = "", Resto = "" }); } else sub = t.Text; ultimo = null; continue; }
                        if (t != null && t.FontSize < 14.5) { Achado a = ultimo ?? doCartao; if (a != null) a.Resto += " " + t.Text; continue; } // uma explicacao ajuda a achar a opcao de cima
                        List<string> l = new List<string>(); Textos(s.Children[i], l); if (l.Count == 0) continue; bool varias = s.Children[i] is WrapPanel; string n = varias ? (sub != "" ? sub : grupo) : l[0]; int dois = t == null ? -1 : n.IndexOf(": "); if (dois > 0) n = n.Substring(0, dois); if (n.Length < 2) continue;
                        if (varias && ultimo == null && doCartao != null && sub == "") { doCartao.Resto += " " + string.Join(" ", l.ToArray()); continue; }
                        indice.Add(ultimo = new Achado { Pagina = p, Cartao = este, Item = i, Nome = n, Grupo = n == grupo ? "" : grupo, Resto = string.Join(" ", l.ToArray()) });
                    }
                }
            }
            corpo = antes; vistaLogin = v; quadroLogin = ql;
        }
        static void Textos(DependencyObject o, List<string> l)
        {
            TextBlock t = o as TextBlock; if (t != null) { if (!string.IsNullOrWhiteSpace(t.Text)) l.Add(t.Text.Trim()); return; } if (o is TextBox) return; FrameworkElement f = o as FrameworkElement; string d = f == null ? null : f.ToolTip as string;
            foreach (object x in LogicalTreeHelper.GetChildren(o)) { DependencyObject k = x as DependencyObject; if (k != null) Textos(k, l); } if (l.Count == 0 && !string.IsNullOrEmpty(d)) l.Add(d);
        }

        // ---------- Resultado ----------
        List<Achado> achados = new List<Achado>(); readonly List<Botao> linhas = new List<Botao>(); int escolhido;
        static bool Tem(string onde, string o) { return comparar.IndexOf(onde, o, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0; }
        static bool Comeca(string onde, string o) { return comparar.IsPrefix(onde, o, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) || Tem(onde, " " + o); }
        static int Nota1(Achado a, string p)
        {
            if (Comeca(a.Nome, p)) return a.Cartao < 0 ? 12 : 10; if (Tem(a.Nome, p)) return 7; if (Tem(a.Grupo, p)) return 5; if (Comeca(NOMES[a.Pagina], p)) return 3; return p.Length > 2 && Comeca(a.Resto, p) ? 2 : 0;
        }
        static int Pontos(Achado a, string[] ps)
        {
            int soma = 0; foreach (string p in ps) { int n = Nota1(a, p); if (p.Length > 2) foreach (string[] z in SINONIMOS) if (Comeca(z[0], p) && Tem(a.Nome, z[1])) n = Math.Max(n, 6); if (n <= 0) return 0; soma += n; } return soma;
        }
        void Procurar()
        {
            string t = procura.Text.Trim(); achados = new List<Achado>(); linhas.Clear(); escolhido = 0; if (t == "") { vaga.Child = normal; indice = null; return; } if (indice == null) Indexar();
            string[] ps = t.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); List<KeyValuePair<int, Achado>> r = new List<KeyValuePair<int, Achado>>(); HashSet<string> ja = new HashSet<string>();
            foreach (Achado a in indice) { int n = Pontos(a, ps); if (n > 0 && comparar.IsPrefix(a.Nome, t, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace)) n += a.Nome.Length == t.Length ? 20 : 8; if (n > 0 && ja.Add(a.Pagina + "|" + a.Cartao + "|" + a.Nome)) r.Add(new KeyValuePair<int, Achado>(n * 1000 - r.Count, a)); } r.Sort(delegate(KeyValuePair<int, Achado> x, KeyValuePair<int, Achado> y) { return y.Key.CompareTo(x.Key); });
            StackPanel s = new StackPanel(); s.Margin = new Thickness(8, 6, 16, 24); s.MaxWidth = 640; TextBlock ti = Ui.Texto(r.Count == 0 ? "Nada encontrado" : r.Count == 1 ? "1 resultado" : r.Count > 30 ? "Mais de 30 resultados" : r.Count + " resultados", 28, Tema.Tinta, true); ti.Margin = new Thickness(4, 0, 0, 14); s.Children.Add(ti);
            if (r.Count == 0) { TextBlock n = Ui.Nota("Tente outra palavra, como tela cheia, cores, prévia ou senha."); n.Margin = new Thickness(4, 0, 0, 0); s.Children.Add(n); }
            for (int i = 0; i < Math.Min(30, r.Count); i++) { achados.Add(r[i].Value); Botao b = Linha1(r[i].Value); linhas.Add(b); s.Children.Add(b); }
            ScrollViewer v = new ScrollViewer(); v.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden; v.Focusable = false; v.Content = s; vaga.Child = v; Escolher(0);
        }
        Botao Linha1(Achado a)
        {
            DockPanel d = new DockPanel(); d.Margin = new Thickness(14, 0, 14, 0); FrameworkElement ic = Icones.Traco(ICONES[a.Pagina], 19); ic.VerticalAlignment = VerticalAlignment.Center; ic.Margin = new Thickness(0, 0, 14, 0); DockPanel.SetDock(ic, Dock.Left); d.Children.Add(ic);
            StackPanel s = new StackPanel(); s.VerticalAlignment = VerticalAlignment.Center; s.Children.Add(Ui.Rotulo(a.Nome, 15)); TextBlock onde = Ui.Rotulo(a.Cartao < 0 ? "Página" : (ORDEM[Secao(a.Pagina)].Length > 1 ? SECOES[Secao(a.Pagina)] + "  ›  " : "") + NOMES[a.Pagina] + (a.Grupo == "" ? "" : "  ›  " + a.Grupo), 13); onde.Opacity = .7; onde.Margin = new Thickness(0, 2, 0, 0); s.Children.Add(onde); d.Children.Add(s);
            Botao b = new Botao(d, null, delegate { Ir(a); }); b.Height = 56; b.CornerRadius = new CornerRadius(14); b.Margin = new Thickness(0, 0, 0, 6); b.Fundo(Tema.Pilula); return b;
        }
        void Escolher(int i) { if (linhas.Count == 0) return; escolhido = Math.Max(0, Math.Min(linhas.Count - 1, i)); for (int k = 0; k < linhas.Count; k++) linhas[k].Ativo = k == escolhido; linhas[escolhido].BringIntoView(); }

        // Abre a pagina, rola ate a opcao e a contorna por um instante
        void Ir(Achado a)
        {
            pagina = a.Pagina; Montar(false); if (a.Cartao < 0) { Entrar(); return; }
            Dispatcher.BeginInvoke(new Action(delegate
            {
                int k = base1 + a.Cartao; if (k >= corpo.Children.Count) return; Border c = corpo.Children[k] as Border; if (c == null) return; Panel s = c.Child as Panel; FrameworkElement alvo = s != null && a.Item >= 0 && a.Item < s.Children.Count ? s.Children[a.Item] as FrameworkElement : null; if (alvo == null || alvo.Visibility != Visibility.Visible) alvo = c;
                try { double y = alvo.TransformToAncestor(corpo).Transform(new Point(0, 0)).Y; rolo.ScrollToVerticalOffset(Math.Max(0, y - 90)); } catch (InvalidOperationException) { } bool todo = a.Grupo == "" || alvo == c;
                AdornerLayer1(todo ? c : alvo, todo ? 18 : 12);
            }), DispatcherPriority.Loaded);
        }
        void AdornerLayer1(FrameworkElement e, double raio)
        {
            System.Windows.Documents.AdornerLayer l = System.Windows.Documents.AdornerLayer.GetAdornerLayer(e); if (l == null) return; Contorno c = new Contorno(e, raio); l.Add(c); DispatcherTimer t = new DispatcherTimer(); t.Interval = TimeSpan.FromMilliseconds(1700); t.Tick += delegate { t.Stop(); l.Remove(c); }; t.Start();
        }
        class Contorno : System.Windows.Documents.Adorner
        {
            readonly double raio; readonly Pen p; public Contorno(UIElement e, double r) : base(e) { raio = r; IsHitTestVisible = false; p = new Pen(Tema.B(Tema.Ac), 2); p.Freeze(); }
            protected override void OnRender(DrawingContext d) { Rect r = new Rect(AdornedElement.RenderSize); d.DrawRoundedRectangle(null, p, r, raio, raio); }
        }
    }
}
