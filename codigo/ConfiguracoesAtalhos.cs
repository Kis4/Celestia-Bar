// Configuracoes: a pagina de atalhos de teclado. Lista, criacao e mudanca de cada um.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace BarraLateral
{
    public partial class Central
    {
        public const int ATALHOS = 31; static Atalho rascunho; static int grupoAtalho; static string recado;

        // As teclas desenhadas como no teclado
        static FrameworkElement Teclinhas(int m, int t, double tam)
        {
            WrapPanel w = new WrapPanel(); w.VerticalAlignment = VerticalAlignment.Center; foreach (string p in Atalhos.Partes(m, t)) { Border b = new Border(); b.CornerRadius = new CornerRadius(6); b.Background = Tema.B(Tema.Alto); b.BorderBrush = Tema.B(Tema.Apagada); b.BorderThickness = new Thickness(1, 1, 1, 2.5); b.Padding = new Thickness(tam * .55, tam * .1, tam * .55, tam * .15); b.Margin = new Thickness(0, 2, 5, 2); b.MinWidth = tam * 1.8; TextBlock x = Ui.Texto(p, tam, Tema.Tinta, false); x.TextWrapping = TextWrapping.NoWrap; x.HorizontalAlignment = HorizontalAlignment.Center; b.Child = x; w.Children.Add(b); } return w;
        }
        void SalvarAtalhos() { Atalhos.Salvar(barra); Montar(true); }

        void PaginaAtalhos()
        {
            Config c = Tema.C; StackPanel s; Closed -= SoltarCaptura; Closed += SoltarCaptura; Deactivated -= SoltarCaptura; Deactivated += SoltarCaptura;
            if (rascunho != null) EditorDeAtalho(); else { s = Cartao(null); Acao(s, "plus", "Criar um atalho", delegate { rascunho = new Atalho(); rascunho.Ligado = true; grupoAtalho = 0; rascunho.Acao = "programa"; recado = null; Montar(false); }); }
            s = Cartao("Atalhos da barra"); foreach (string id in Atalhos.FIXOS) LinhaAtalho(s, Atalhos.De(id));
            Nota(s, "Desligado, o atalho volta a ser o do Windows. O lápis muda as teclas e o que ele faz, e a seta devolve o original. O Win + E da barra só entra em ação com o explorador novo ligado."); if (!c.NoLugar && Atalhos.De("explorador").Acao == "explorador" && Atalhos.De("explorador").Mod == 8 && Atalhos.De("explorador").Tecla == 0x45) Aviso(s, "O Win + E está abrindo o explorador do Windows, porque o explorador novo está desligado.");
            List<Atalho> meus = c.Atalhos.FindAll(delegate(Atalho a) { return !Atalhos.Fixo(a.Id); }); s = Cartao("Meus atalhos"); if (meus.Count == 0) Aviso(s, "Você ainda não criou nenhum. Um atalho pode abrir um programa ou site, controlar a música, mexer nas janelas ou escrever um texto."); foreach (Atalho a in meus) LinhaAtalho(s, a);
            s = Cartao("Tecla Windows sozinha"); Opcoes(s, new[] { "Abre o menu da barra", "Abre o painel rápido", "Abre o Iniciar do Windows" }, c.TeclaWin, delegate(int i) { c.TeclaWin = i; c.Salvar(); barra.Teclas(); Montar(true); });
            Nota(s, "Vale para apertar e soltar só a tecla Windows, sem nenhuma outra junto.");
        }
        void LinhaAtalho(Panel s, Atalho a)
        {
            DockPanel d = new DockPanel(); d.Margin = new Thickness(4, 5, 0, 5); bool fixo = Atalhos.Fixo(a.Id); Atalho pd = fixo ? Atalhos.Padrao(a.Id) : null; bool mudado = fixo && (!pd.Igual(a) || pd.Acao != a.Acao || !string.IsNullOrEmpty(a.Nome) || a.SoJanela);
            FrameworkElement ch = Ui.Chave("", a.Ligado, delegate(bool v) { if (v) { string e = Atalhos.Impede(a); if (e != null) { MessageBox.Show(this, e, Title); Montar(true); return; } } a.Ligado = v; Atalhos.Salvar(barra); }); ch.Width = 56; ch.VerticalAlignment = VerticalAlignment.Center; System.Windows.Automation.AutomationProperties.SetName(ch, "Ligar " + Atalhos.Titulo(a)); DockPanel.SetDock(ch, Dock.Right); d.Children.Add(ch);
            if (!fixo || mudado) { Botao x = Ui.Mini(fixo ? "redo" : "x", fixo ? "Voltar ao original" : "Apagar", delegate { List<Atalho> l = Tema.C.Atalhos; int i = l.IndexOf(a); if (i < 0) return; if (fixo) { Atalho o = Atalhos.Padrao(a.Id); string e = Atalhos.Impede(o); if (e != null) { MessageBox.Show(this, e, Title); return; } l[i] = o; } else l.RemoveAt(i); if (rascunho != null && rascunho.Id == a.Id) rascunho = null; SalvarAtalhos(); }); DockPanel.SetDock(x, Dock.Right); d.Children.Add(x); }
            Botao ed = Ui.Mini("pincel", "Mudar", delegate { rascunho = a.Copia(); Atalhos.Coisa q = Atalhos.Que(a.Acao); grupoAtalho = q == null ? 0 : q.Grupo; recado = null; Montar(false); }); DockPanel.SetDock(ed, Dock.Right); d.Children.Add(ed);
            Atalhos.Coisa k = Atalhos.Que(a.Acao); FrameworkElement ic = Icones.Traco(k == null ? "ponto" : k.Icone, 20); ic.Margin = new Thickness(0, 0, 14, 0); ic.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(ic, Dock.Left); d.Children.Add(ic);
            StackPanel t = new StackPanel(); t.VerticalAlignment = VerticalAlignment.Center; TextBlock n = Ui.Texto(Atalhos.Titulo(a), 15, Tema.Tinta, false); n.TextWrapping = TextWrapping.NoWrap; n.TextTrimming = TextTrimming.CharacterEllipsis; t.Children.Add(n); t.Children.Add(Teclinhas(a.Mod, a.Tecla, 12.5)); d.Children.Add(t);
            System.Windows.Documents.TextElement.SetForeground(d, Tema.B(Tema.Fraca)); s.Children.Add(d);
        }

        // ---------- Escolher as teclas ----------
        static void SoltarCaptura(object s, EventArgs e) { if (parar != null) parar(); }
        static Action parar;
        // Um campo que espera a pessoa apertar a combinacao. Esc desiste
        FrameworkElement CampoTeclas(int m, int t, Action<int, int> escolheu)
        {
            Border f = new Border(); f.CornerRadius = new CornerRadius(12); f.Background = Tema.B(Tema.Fundo); f.BorderBrush = Tema.B(Tema.Apagada); f.BorderThickness = new Thickness(1.5); f.Padding = new Thickness(14, 8, 10, 8); f.MinHeight = 54; Action<int, int, string> mostra = delegate(int a, int b, string dica) { if (a == 0 && b == 0) { TextBlock x = Ui.Texto(dica, 15, Tema.Fraca, false); x.VerticalAlignment = VerticalAlignment.Center; f.Child = x; } else f.Child = Teclinhas(a, b, 16); }; mostra(m, t, "Clique aqui e aperte as teclas");
            Botao q = new Botao(f, null, null); q.CornerRadius = new CornerRadius(12); q.Margin = new Thickness(0, 4, 0, 6); System.Windows.Automation.AutomationProperties.SetName(q, "Escolher as teclas"); q.Clique = delegate
            {
                if (parar != null) { parar(); return; } f.BorderBrush = Tema.B(Tema.Ac); mostra(0, 0, "Aperte as teclas agora. Esc cancela."); DispatcherTimer z = new DispatcherTimer(); z.Interval = TimeSpan.FromSeconds(12);
                Action fim = null; fim = delegate { if (parar != fim) return; parar = null; z.Stop(); Teclado.Captar = null; Teclado.Ligar(); f.BorderBrush = Tema.B(Tema.Apagada); mostra(m, t, "Clique aqui e aperte as teclas"); }; parar = fim; z.Tick += delegate { fim(); }; z.Start();
                Teclado.Captar = delegate(int a, int b) { Dispatcher.BeginInvoke(new Action(delegate { if (parar != fim) return; if (b == 0) { mostra(a, 0, "Aperte as teclas agora. Esc cancela."); return; } fim(); if (b == 0x1B && a == 0) return; escolheu(a, b); })); }; Teclado.Ligar();
            }; return q;
        }

        void EditorDeAtalho()
        {
            Atalho r = rascunho; bool fixo = Atalhos.Fixo(r.Id); StackPanel s = Cartao(r.Id == null ? "Novo atalho" : "Mudar atalho"); Titulo(s, "Teclas");
            s.Children.Add(CampoTeclas(r.Mod, r.Tecla, delegate(int m, int t) { r.Mod = m; r.Tecla = t; Atalho x = r.Copia(); x.Acao = "nada"; x.Valor = null; recado = Atalhos.Impede(x) ?? Atalhos.Avisa(r); Montar(true); })); // aqui so interessam as teclas
            if (recado != null) { TextBlock e = Ui.Texto(recado, 14, Tema.Perigo, false); e.Margin = new Thickness(4, 0, 4, 6); s.Children.Add(e); }
            Titulo(s, "O que ele faz"); WrapPanel g = new WrapPanel(); g.Margin = new Thickness(4, 2, 0, 0); for (int i = 0; i < Atalhos.GRUPOS.Length; i++) { int k = i; g.Children.Add(Ui.Ficha(Atalhos.GRUPOS[i], grupoAtalho == i, delegate { grupoAtalho = k; Montar(true); })); } s.Children.Add(g); Border risco = new Border(); risco.Height = 1; risco.Background = Tema.B(Tema.Alto); risco.Margin = new Thickness(4, 2, 4, 8); s.Children.Add(risco);
            System.Windows.Controls.Primitives.UniformGrid u = new System.Windows.Controls.Primitives.UniformGrid(); u.Columns = 2; foreach (Atalhos.Coisa z in Atalhos.Coisas) if (z.Grupo == grupoAtalho) { Atalhos.Coisa k = z; Botao b = Ui.Linha(Icones.Traco(k.Icone, 18), k.Nome, delegate { if (r.Acao != k.Id) r.Valor = null; r.Acao = k.Id; Montar(true); }); b.Height = 40; b.Margin = new Thickness(2); b.Ativo = r.Acao == k.Id; u.Children.Add(b); } s.Children.Add(u);
            if (r.Acao == "programa") CampoPrograma(s, r); else if (r.Acao == "texto")
            {
                TextBox x; Border f = Ui.Busca("O texto que ele escreve", out x); f.Background = Tema.B(Tema.Alto); f.Margin = new Thickness(0, 8, 0, 4); x.AcceptsReturn = true; x.TextWrapping = TextWrapping.Wrap; f.Height = 84; x.VerticalContentAlignment = VerticalAlignment.Top; x.Margin = new Thickness(11, 10, 11, 8); x.Text = r.Valor ?? ""; x.TextChanged += delegate { r.Valor = x.Text; }; s.Children.Add(f); Aviso(s, "Bom para e-mail, endereço ou respostas prontas. Não guarde senhas aqui: o texto fica salvo sem proteção no arquivo de configurações.");
            }
            else if (r.Acao == "teclas") { int m, t; Atalhos.Ler(r.Valor, out m, out t); Titulo(s, "Teclas que ele aperta"); s.Children.Add(CampoTeclas(m, t, delegate(int a, int b) { r.Valor = a + "," + b; Montar(true); })); }
            else if (r.Acao == "alternar") Aviso(s, "Enquanto você segura a primeira tecla, a segunda anda pelas janelas. Ao soltar, a janela escolhida abre.");
            TextBox nm; Border nf = Ui.Busca("Nome (se quiser)", out nm); nf.Background = Tema.B(Tema.Alto); nf.Margin = new Thickness(0, 8, 0, 4); nm.Text = r.Nome ?? ""; nm.TextChanged += delegate { r.Nome = nm.Text; }; s.Children.Add(nf);
            if (r.Acao != "busca") Chave(s, "Não usar com jogo ou vídeo em tela cheia", r.SoJanela, delegate(bool v) { r.SoJanela = v; }); else Aviso(s, "O que a busca faz em tela cheia é escolhido na página Busca.");
            WrapPanel fim = new WrapPanel(); fim.Margin = new Thickness(4, 10, 0, 0); fim.Children.Add(Ui.Ficha("Salvar", true, delegate
            {
                string e = Atalhos.Impede(r); if (e != null) { recado = e; Montar(false); return; } List<Atalho> l = Tema.C.Atalhos; int i = r.Id == null ? -1 : l.FindIndex(delegate(Atalho x) { return x.Id == r.Id; }); r.Ligado = true; if (r.Nome != null && r.Nome.Trim() == "") r.Nome = null; if (i >= 0) l[i] = r; else { if (r.Id == null) r.Id = Guid.NewGuid().ToString("N").Substring(0, 8); l.Add(r); } rascunho = null; recado = null; SalvarAtalhos();
            }));
            if (r.Acao != "alternar" && r.Acao != "nada") fim.Children.Add(Ui.Ficha("Testar", false, delegate { if (r.Acao == "programa" && string.IsNullOrWhiteSpace(r.Valor)) return; Atalhos.Fazer(r.Acao, r.Valor, barra); })); fim.Children.Add(Ui.Ficha("Cancelar", false, delegate { rascunho = null; recado = null; Montar(false); })); s.Children.Add(fim);
        }
        // Digitar procura entre os aplicativos instalados; endereco, pasta ou comando tambem valem
        void CampoPrograma(Panel s, Atalho r)
        {
            string v = r.Valor ?? ""; if (v.StartsWith("app:")) { AppInfo i = Apps.Lista.Find(delegate(AppInfo z) { return z.Id == v.Substring(4); }); StackPanel h = Fila(); h.Margin = new Thickness(4, 8, 0, 4); FrameworkElement ic = Icones.App(i == null ? "" : i.Nome, v.Substring(4), false, null, null, 26); ic.Margin = new Thickness(0, 0, 10, 0); h.Children.Add(ic); h.Children.Add(Ui.Texto(i == null ? "Aplicativo" : i.Nome, 15, Tema.Tinta, true)); Botao x = Ui.Mini("x", "Escolher outro", delegate { r.Valor = null; Montar(true); }); h.Children.Add(x); s.Children.Add(h); return; }
            TextBox t; Border f = Ui.Busca("Nome do programa, site, pasta ou comando", out t); f.Background = Tema.B(Tema.Alto); f.Margin = new Thickness(0, 8, 0, 4); s.Children.Add(f); StackPanel lista = new StackPanel(); s.Children.Add(lista);
            t.Text = v; t.TextChanged += delegate
            {
                r.Valor = t.Text; lista.Children.Clear(); string q = t.Text.Trim(); if (q.Length < 2 || q.Contains("\\") || q.Contains("://")) return; int n = 0; List<AppInfo> l = Apps.Lista.FindAll(delegate(AppInfo a) { return !a.Arquivo && Tem(a.Nome, q); }); l.Sort(delegate(AppInfo a, AppInfo b) { int x = Comeca(a.Nome, q) ? 0 : 1, y = Comeca(b.Nome, q) ? 0 : 1; return x != y ? x - y : string.Compare(a.Nome, b.Nome, StringComparison.CurrentCultureIgnoreCase); });
                foreach (AppInfo z in l) { if (n++ > 5) break; AppInfo a = z; lista.Children.Add(Ui.Linha(Icones.App(a.Nome, a.Id, false, null, null, 22), a.Nome, delegate { r.Valor = "app:" + a.Id; Montar(true); })); }
            };
            Acao(s, "folder", "Escolher um arquivo", delegate { Microsoft.Win32.OpenFileDialog d = new Microsoft.Win32.OpenFileDialog(); if (d.ShowDialog(this) == true) { r.Valor = "\"" + d.FileName + "\""; Montar(true); } });
        }

        // ---------- Bandeja ao vivo ----------
        readonly object ouveBandeja = new object();
        void CartaoVivos()
        {
            Config c = Tema.C; StackPanel s = Cartao("Programas abertos na bandeja"); if (!SegundoPlano.Legivel) { Aviso(s, "Este Windows não deixa outros programas lerem os ícones da bandeja. Aqui eles continuam abrindo só pela setinha."); return; }
            List<IconeFundo> l = SegundoPlano.Ultima; if (l == null || l.Count == 0) { Aviso(s, l == null ? "Procurando..." : "Nenhum programa na bandeja agora."); if (l == null) SegundoPlano.Ouvir(ouveBandeja, delegate { SegundoPlano.Parar(ouveBandeja); Dispatcher.BeginInvoke(new Action(delegate { if (pagina == 20) Montar(true); })); }); }
            else foreach (IconeFundo z in l)
            {
                IconeFundo x = z; bool sim = c.Vivos.Exists(delegate(Vivo v) { return v.Chave == x.Chave; }); DockPanel d = new DockPanel(); Image i = new Image(); i.Source = x.Imagem; i.Width = i.Height = 22; i.Margin = new Thickness(6, 0, 4, 0); RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); DockPanel.SetDock(i, Dock.Left); d.Children.Add(i); string n = x.Nome.Split('\n')[0]; Chave(d, n.Length > 50 ? n.Substring(0, 48) + "..." : n, sim, delegate(bool v) { if (v) barra.PorVivo(x.Chave, x.Nome, null); else barra.TirarVivo(x.Chave); }); s.Children.Add(d);
            }
            Nota(s, "Ligado, o ícone fica à vista na barra e muda junto com o programa: o do Discord acende quando você fala e mostra os avisos. Clique, clique duplo e botão direito funcionam como na barra do Windows. Para tirar, arraste para longe.");
            Chave(s, "Dar um pulinho quando o ícone mudar", c.VivosPulo, delegate(bool v) { c.VivosPulo = v; c.Salvar(); });
            Acao(s, "vai", BarraWindows.Escondida ? "Mostrar a barra do Windows para arrastar ícones" : "Arraste ícones da barra do Windows direto para esta", delegate { if (BarraWindows.Escondida) BarraWindows.Espiar(); }); Nota(s, "Puxe um ícone da barra do Windows, da bandeja ou da parte dos programas, e solte em cima da Celestia Bar. O da bandeja vira um ícone vivo e o de um programa fica fixado.");
        }
    }
}
