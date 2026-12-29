// Configuracoes: widgets da area de trabalho.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace BarraLateral
{
    public partial class Central
    {
        string aberto; // widget com as opcoes a mostra
        void PaginaWidgets()
        {
            Config c = Tema.C; StackPanel s = Cartao(null); Chave(s, "Mostrar widgets na área de trabalho", c.WidgetsLigados, delegate(bool v) { c.WidgetsLigados = v; c.Salvar(); Widgets.Refazer(); }); Chave(s, "Prender no lugar", c.WidgetsPresos, delegate(bool v) { c.WidgetsPresos = v; c.Salvar(); Widgets.Refazer(); }); Chave(s, "Deixar passar por cima da barra", c.WidgetsLivres, Widgets.Soltar); Nota(s, "Arraste um widget até a barra e ele fica na frente dela. Quando um programa ocupa o mesmo lugar, o widget volta para trás dele.");
            Nota(s, "Arraste um widget para mudar de lugar; ele lembra a posição. O botão direito nele mostra mais opções. Eles ficam atrás dos programas e descansam quando algo cobre a tela.");
            s = Cartao("Adicionar"); WrapPanel w = new WrapPanel(); w.Margin = new Thickness(4, 0, 0, 0); foreach (string[] t in Widgets.Tipos) { string k = t[0]; w.Children.Add(Ui.Ficha("+ " + t[1], false, delegate { aberto = Widgets.Novo(k).Id; Montar(true); })); } s.Children.Add(w);
            if (c.Widgets.Count > 0) s = Cartao("Seus widgets"); foreach (WidgetConf x in c.Widgets) UmWidget(s, x);
        }
        void UmWidget(Panel s, WidgetConf x)
        {
            string[] t = Widgets.Tipo(x.Tipo); if (t == null) return; Action muda = delegate { Tema.C.Salvar(); Widgets.Refazer(x); }; DockPanel d = new DockPanel(); Botao tira = Ui.Mini("x", "Remover", delegate { Widgets.Tirar(x); Montar(true); }); DockPanel.SetDock(tira, Dock.Right); d.Children.Add(tira);
            d.Children.Add(Ui.Linha(Icones.Traco(t[2], 19), t[1] + (string.IsNullOrEmpty(x.Texto) || x.Tipo == "tarefas" || x.Tipo == "mascote" ? "" : ": " + Curto(x.Texto)), delegate { aberto = aberto == x.Id ? null : x.Id; Montar(true); })); s.Children.Add(d); if (aberto != x.Id) return;
            StackPanel p = new StackPanel(); p.Margin = new Thickness(38, 0, 0, 14); s.Children.Add(p); Medida(p, "Tamanho", 50, 220, 5, x.Tamanho, "%", delegate(double v) { x.Tamanho = (int)v; Logo(delegate { Widgets.Refazer(x); }); }, muda);
            if (x.Tipo == "foto") Acao(p, "img", "Escolher a foto", delegate { string a = Arquivo("Foto do widget"); if (a != null) { x.Imagem = a; muda(); Montar(true); } }); else { Chave(p, "Fundo", !x.SemFundo, delegate(bool v) { x.SemFundo = !v; muda(); Montar(true); }); if (!x.SemFundo) Chave(p, "Fundo na cor de destaque", x.Destaque, delegate(bool v) { x.Destaque = v; muda(); }); }
            if (!x.SemFundo || x.Tipo == "foto") Medida(p, "Opacidade do fundo", 10, 100, 1, x.Opac, "%", delegate(double v) { x.Opac = (int)v; Logo(delegate { Widgets.Refazer(x); }); }, muda);
            if (x.Tipo == "clima" && !Clima.TemCidade) Acao(p, "nuvem", "Escolher a cidade", delegate { AbrirEm(barra, CONTEUDO); });
            if (x.Tipo == "mascote") { WrapPanel w = new WrapPanel(); w.Margin = new Thickness(4, 8, 0, 0); w.Children.Add(Ui.Ficha("O mesmo do painel", string.IsNullOrEmpty(x.Texto), delegate { x.Texto = null; muda(); Montar(true); })); foreach (string[] z in Mascotes.Todos) { string k = z[0]; w.Children.Add(Ui.Ficha(z[1], x.Texto == k, delegate { x.Texto = k; muda(); Montar(true); })); } p.Children.Add(w); }
            if (x.Tipo == "mundo") { WrapPanel w = new WrapPanel(); w.Margin = new Thickness(4, 8, 0, 0); List<string> l = Widget.Escolhidas(x); foreach (string[] z in Widget.Cidades) { string k = z[0]; w.Children.Add(Ui.Ficha(k, l.Contains(k), delegate { if (!l.Remove(k)) l.Add(k); if (l.Count == 0) return; if (l.Count > 6) l.RemoveAt(0); x.Texto = string.Join(",", l.ToArray()); muda(); Montar(true); })); } p.Children.Add(w); }
            if (x.Tipo == "ola") { TextBox o; Border f = Ui.Busca("Como quer ser chamado", out o); f.Background = Tema.B(Tema.Alto); o.Text = x.Texto ?? ""; o.MaxLength = 30; o.TextChanged += delegate { x.Texto = o.Text.Trim(); Logo(muda); }; p.Children.Add(f); }
            if (x.Tipo != "conta") return; TextBox n; Border b = Ui.Busca("Nome do evento", out n); b.Background = Tema.B(Tema.Alto); n.Text = x.Texto ?? ""; n.TextChanged += delegate { x.Texto = n.Text; Logo(muda); }; p.Children.Add(b);
            TextBox q; Border e = Ui.Busca("Data: dia/mês/ano", out q); e.Margin = new Thickness(0, 6, 0, 0); e.Background = Tema.B(Tema.Alto); q.Text = x.Data.ToString("dd/MM/yyyy"); q.TextChanged += delegate { DateTime k; bool ok = DateTime.TryParseExact(q.Text.Trim(), new[] { "d/M/yyyy", "d/M/yy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out k); q.Foreground = Tema.B(ok ? Tema.Tinta : Tema.Perigo); if (ok) { x.Data = k; Logo(muda); } }; p.Children.Add(e);
        }
        static string Curto(string t) { t = t.Replace("\r", "").Split('\n')[0]; return t.Length > 28 ? t.Substring(0, 28) + "..." : t; }
    }
}
