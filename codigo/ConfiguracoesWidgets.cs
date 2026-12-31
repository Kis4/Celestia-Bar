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
            if (c.Widgets.Count > 0) s = Cartao("Seus widgets"); foreach (WidgetConf x in c.Widgets) UmWidget(s, x);
            s = Cartao("Adicionar"); foreach (string[] g in Widgets.Grupos) { Titulo(s, g[0]); WrapPanel w = new WrapPanel(); w.Margin = new Thickness(4, 0, 0, 0); for (int i = 1; i < g.Length; i++) { string k = g[i]; w.Children.Add(Ui.Ficha("+ " + Widgets.Tipo(k)[1], false, delegate { aberto = Widgets.Novo(k).Id; Montar(false); })); } s.Children.Add(w); }
        }
        void UmWidget(Panel s, WidgetConf x)
        {
            string[] t = Widgets.Tipo(x.Tipo); if (t == null) return; Action muda = delegate { Tema.C.Salvar(); Widgets.Refazer(x); }; DockPanel d = new DockPanel(); Botao tira = Ui.Mini("x", "Remover", delegate { Widgets.Tirar(x); Montar(true); }); DockPanel.SetDock(tira, Dock.Right); d.Children.Add(tira);
            d.Children.Add(Ui.Linha(Icones.Traco(t[2], 19), t[1] + (string.IsNullOrEmpty(x.Texto) || x.Tipo == "tarefas" || x.Tipo == "mascote" || x.Tipo == "video" || x.Tipo == "foto" ? "" : ": " + Curto(x.Texto)), delegate { aberto = aberto == x.Id ? null : x.Id; Montar(true); })); s.Children.Add(d); if (aberto != x.Id) return;
            StackPanel p = new StackPanel(); p.Margin = new Thickness(38, 0, 0, 14); s.Children.Add(p); Medida(p, "Tamanho", 50, 220, 5, x.Tamanho, "%", delegate(double v) { x.Tamanho = (int)v; Logo(delegate { Widgets.Refazer(x); }); }, muda);
            bool midia = x.Tipo == "foto" || x.Tipo == "video"; if (midia) DaMidia(p, x, muda); else { Chave(p, "Fundo", !x.SemFundo, delegate(bool v) { x.SemFundo = !v; muda(); Montar(true); }); if (!x.SemFundo) Chave(p, "Fundo na cor de destaque", x.Destaque, delegate(bool v) { x.Destaque = v; muda(); }); }
            if (!x.SemFundo || midia) Medida(p, midia ? "Opacidade" : "Opacidade do fundo", 10, 100, 1, x.Opac, "%", delegate(double v) { x.Opac = (int)v; Logo(delegate { Widgets.Refazer(x); }); }, muda);
            Jeito(p, x, midia, muda);
            if (x.Tipo == "texto") { TextBox o; Border f = Ui.Busca("O que escrever", out o); f.Background = Tema.B(Tema.Alto); f.Height = 90; o.AcceptsReturn = true; o.TextWrapping = TextWrapping.Wrap; o.VerticalContentAlignment = VerticalAlignment.Top; o.Margin = new Thickness(11, 9, 11, 9); o.Text = x.Texto ?? ""; o.MaxLength = 400; o.TextChanged += delegate { x.Texto = o.Text; Logo(muda); }; p.Children.Add(f); }
            if (x.Tipo == "habito") { TextBox o; Border f = Ui.Busca("Nome do hábito", out o); f.Background = Tema.B(Tema.Alto); o.Text = x.Texto ?? ""; o.MaxLength = 30; o.TextChanged += delegate { x.Texto = o.Text.Trim(); Logo(muda); }; p.Children.Add(f); }
            if (x.Tipo == "agua") Medida(p, "Meta de copos por dia", 1, 20, 1, x.Meta, "", delegate(double v) { x.Meta = (int)v; }, muda);
            if ((x.Tipo == "temperatura" || x.Tipo == "sol" || x.Tipo == "clima") && !Clima.TemCidade) Acao(p, "nuvem", "Escolher a cidade", delegate { AbrirEm(barra, CONTEUDO); });
            if (x.Tipo == "mascote") { WrapPanel w = new WrapPanel(); w.Margin = new Thickness(4, 8, 0, 0); w.Children.Add(Ui.Ficha("O mesmo do painel", string.IsNullOrEmpty(x.Texto), delegate { x.Texto = null; muda(); Montar(true); })); foreach (string[] z in Mascotes.Todos) { string k = z[0]; w.Children.Add(Ui.Ficha(z[1], x.Texto == k, delegate { x.Texto = k; muda(); Montar(true); })); } p.Children.Add(w); }
            if (x.Tipo == "mundo") { WrapPanel w = new WrapPanel(); w.Margin = new Thickness(4, 8, 0, 0); List<string> l = Widget.Escolhidas(x); foreach (string[] z in Widget.Cidades) { string k = z[0]; w.Children.Add(Ui.Ficha(k, l.Contains(k), delegate { if (!l.Remove(k)) l.Add(k); if (l.Count == 0) return; if (l.Count > 6) l.RemoveAt(0); x.Texto = string.Join(",", l.ToArray()); muda(); Montar(true); })); } p.Children.Add(w); }
            if (x.Tipo == "ola") { TextBox o; Border f = Ui.Busca("Como quer ser chamado", out o); f.Background = Tema.B(Tema.Alto); o.Text = x.Texto ?? ""; o.MaxLength = 30; o.TextChanged += delegate { x.Texto = o.Text.Trim(); Logo(muda); }; p.Children.Add(f); }
            if (x.Tipo != "conta") return; TextBox n; Border b = Ui.Busca("Nome do evento", out n); b.Background = Tema.B(Tema.Alto); n.Text = x.Texto ?? ""; n.TextChanged += delegate { x.Texto = n.Text; Logo(muda); }; p.Children.Add(b);
            TextBox q; Border e = Ui.Busca("Data: dia/mês/ano", out q); e.Margin = new Thickness(0, 6, 0, 0); e.Background = Tema.B(Tema.Alto); q.Text = x.Data.ToString("dd/MM/yyyy"); q.TextChanged += delegate { DateTime k; bool ok = DateTime.TryParseExact(q.Text.Trim(), new[] { "d/M/yyyy", "d/M/yy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out k); q.Foreground = Tema.B(ok ? Tema.Tinta : Tema.Perigo); if (ok) { x.Data = k; Logo(muda); } }; p.Children.Add(e);
        }
        // Pasta: a janela de abrir arquivo do Windows, com um nome qualquer ja escrito, serve para escolher uma pasta e e mais facil que a antiga
        string Pasta(string titulo) { Microsoft.Win32.OpenFileDialog d = new Microsoft.Win32.OpenFileDialog(); d.Title = titulo + ": entre nela e clique em Abrir"; d.CheckFileExists = d.CheckPathExists = false; d.ValidateNames = false; d.FileName = "Usar esta pasta"; d.Filter = "Pastas|*.nenhum"; if (d.ShowDialog(this) != true) return null; string p = d.FileName; return System.IO.Directory.Exists(p) ? p : System.IO.Path.GetDirectoryName(p); }
        // Uma cor deste widget. Vazio: a do tema
        void CorDoWidget(Panel p, string nome, string chave, string agora, Color padrao, Action<string> muda)
        {
            Color at; bool propria = Aj.Cor(agora, out at); if (!propria) at = padrao; DockPanel d = new DockPanel(); d.Height = 42; d.Margin = new Thickness(4, 0, 0, 0); Border am = new Border(); am.Width = am.Height = 26; am.CornerRadius = new CornerRadius(13); SolidColorBrush b = Tema.B(at); am.Background = b; am.BorderBrush = Tema.B(Tema.Apagada); am.BorderThickness = new Thickness(1);
            Botao ab = new Botao(am, "Ajustar", delegate { corAberta = corAberta == chave ? null : chave; Montar(true); }); ab.Width = ab.Height = 36; DockPanel.SetDock(ab, Dock.Left); d.Children.Add(ab); Botao x = Ui.Mini("x", "Voltar à cor do tema", delegate { muda(null); Montar(true); }); x.Visibility = propria ? Visibility.Visible : Visibility.Hidden; DockPanel.SetDock(x, Dock.Right); d.Children.Add(x); TextBlock n = Ui.Rotulo(nome, 15); n.Foreground = Tema.B(Tema.Tinta); n.Margin = new Thickness(10, 0, 0, 0); d.Children.Add(n); p.Children.Add(d);
            if (corAberta != chave) return; Quadro q = new Quadro(at); q.Margin = new Thickness(46, 2, 0, 12); q.Mudou = delegate(Color c) { b.Color = c; }; q.Soltou = delegate(Color c) { muda(Hex(c)); x.Visibility = Visibility.Visible; }; p.Children.Add(q);
        }
        // Aparencia que todo widget tem
        void Jeito(Panel p, WidgetConf x, bool midia, Action muda)
        {
            if (!midia) CorDoWidget(p, "Cor deste widget", x.Id + "cor", x.Cor, Tema.Ac, delegate(string v) { x.Cor = v; muda(); });
            if (midia || !x.SemFundo) { Medida(p, "Curva dos cantos", 0, 80, 1, x.Raio, " px", delegate(double v) { x.Raio = (int)v; Logo(delegate { Widgets.Refazer(x); }); }, muda); if (!midia || x.Quadro > 0) { Medida(p, midia ? "Espessura da borda" : "Contorno", 0, midia ? 40 : 10, 1, x.Borda, " px", delegate(double v) { x.Borda = (int)v; Logo(delegate { Widgets.Refazer(x); }); }, muda); CorDoWidget(p, "Cor da borda", x.Id + "borda", x.BordaCor, midia && (x.Quadro == 2 || x.Quadro == 3) ? Color.FromRgb(250, 248, 244) : Tema.Ac, delegate(string v) { x.BordaCor = v; muda(); }); } }
            Medida(p, "Girar", -30, 30, 1, x.Girar, "°", delegate(double v) { x.Girar = (int)v; Logo(delegate { Widgets.Refazer(x); }); }, muda);
        }
        // Foto, apresentacao, video e GIF
        void DaMidia(Panel p, WidgetConf x, Action muda)
        {
            bool foto = x.Tipo == "foto", pasta = !string.IsNullOrEmpty(x.Pasta); Aviso(p, pasta ? "Pasta: " + x.Pasta : string.IsNullOrEmpty(x.Imagem) ? "Nada escolhido ainda." : "Arquivo: " + System.IO.Path.GetFileName(x.Imagem));
            Acao(p, "folder", foto ? "Escolher uma pasta e passar as fotos" : "Escolher uma pasta de vídeos e GIFs", delegate { string a = Pasta(foto ? "Pasta de fotos" : "Pasta de vídeos e GIFs"); if (a != null) { x.Pasta = a; muda(); Montar(true); } });
            Acao(p, foto ? "img" : "tocar", foto ? "Escolher só uma foto" : "Escolher um vídeo ou GIF", delegate { string a = null; if (foto) a = Arquivo("Foto do widget"); else { Microsoft.Win32.OpenFileDialog d = new Microsoft.Win32.OpenFileDialog(); d.Title = "Vídeo ou GIF do widget"; d.Filter = "Vídeos e GIFs|*" + string.Join(";*", Album.FILMES) + "|Todos|*.*"; if (d.ShowDialog(this) == true) a = d.FileName; } if (a != null) { x.Imagem = a; x.Pasta = null; muda(); Montar(true); } });
            if (pasta)
            {
                Medida(p, foto ? "Tempo de cada foto" : "Tempo de cada GIF", 2, 120, 1, Math.Min(120, x.Tempo), " s", delegate(double v) { x.Tempo = (int)v; }, muda); if (foto) Opcoes(p, new[] { "5 min", "15 min", "1 hora", "1 dia" }, Array.IndexOf(new[] { 300, 900, 3600, 86400 }, x.Tempo), delegate(int i) { x.Tempo = new[] { 300, 900, 3600, 86400 }[i]; muda(); Montar(true); }); else Aviso(p, "Um vídeo toca até o fim antes de passar para o próximo.");
                if (foto) { Titulo(p, "Troca de uma foto para a outra"); Opcoes(p, Widget.Trocas, x.Troca, delegate(int i) { x.Troca = i; muda(); Montar(true); }); } Chave(p, "Ordem sorteada", x.Sortear, delegate(bool v) { x.Sortear = v; muda(); }); Chave(p, "Incluir as pastas de dentro", x.Subpastas, delegate(bool v) { x.Subpastas = v; muda(); }); Chave(p, "Pausar a troca", x.Pausado, delegate(bool v) { x.Pausado = v; muda(); });
            }
            Titulo(p, "Formato"); Opcoes(p, Widget.Encaixes, x.Encaixe, delegate(int i) { x.Encaixe = i; muda(); Montar(true); }); Medida(p, x.Encaixe == 0 ? "Largura máxima" : "Largura do quadro", 80, 1600, 10, x.Largura, " px", delegate(double v) { x.Largura = (int)v; Logo(delegate { Widgets.Refazer(x); }); }, muda); Medida(p, x.Encaixe == 0 ? "Altura máxima" : "Altura do quadro", 60, 1200, 10, x.Altura, " px", delegate(double v) { x.Altura = (int)v; Logo(delegate { Widgets.Refazer(x); }); }, muda);
            Titulo(p, "Moldura"); Opcoes(p, Widget.Quadros, x.Quadro, delegate(int i) { x.Quadro = i; x.Borda = 0; muda(); Montar(true); }); Chave(p, "Mostrar o nome do arquivo", x.Legenda, delegate(bool v) { x.Legenda = v; muda(); });
            if (!foto) { Medida(p, "Volume do vídeo", 0, 100, 5, x.Som, "%", delegate(double v) { x.Som = (int)v; }, muda); Aviso(p, "Em 0% ele toca sem som. O vídeo para sozinho quando um programa cobre a tela. Quanto maior o vídeo, mais o PC trabalha."); }
        }
        static string Curto(string t) { t = t.Replace("\r", "").Split('\n')[0]; return t.Length > 28 ? t.Substring(0, 28) + "..." : t; }
    }
}
