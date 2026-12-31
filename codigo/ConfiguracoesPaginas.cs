// Configuracoes: bordas, explorador e a customizacao profunda.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace BarraLateral
{
    public partial class Central
    {
        // Aplica enquanto a pessoa arrasta, mas no maximo algumas vezes por segundo
        static DispatcherTimer adia; static Action adiada;
        static void Logo(Action a) { adiada = a; if (adia == null) { adia = new DispatcherTimer(DispatcherPriority.Background); adia.Interval = TimeSpan.FromMilliseconds(140); adia.Tick += delegate { adia.Stop(); Action f = adiada; adiada = null; if (f != null) f(); }; } if (!adia.IsEnabled) adia.Start(); }

        void Ajustes(Panel s, string grupo) { foreach (Medida1 m in Aj.Todas) if (m.Grupo == grupo) Ajuste(s, m); }
        void Ajuste(Panel s, Medida1 m) { Medida(s, m.Nome, m.Min, m.Max, m.Passo, Aj.N(m.K), m.Un, delegate(double v) { Aj.Mudar(m.K, v); Logo(delegate { Aplicar(m); }); }, delegate { Aplicar(m); }); }
        void Aplicar(Medida1 m)
        {
            if (m.Grupo == "Marca" || m.Grupo == "Separador") barra.Montar(); else if (m.Grupo == "Fundo da barra") { barra.Montar(); barra.Opacar(); } else if (m.Grupo == "Barra" || m.Grupo == "Barra solta") { barra.Montar(); barra.Encostar(); } else if (m.K == "topo.escala") barra.AjustarTopo(true); else if (m.Grupo == "Bordas") barra.Encostar(); else if (m.Grupo == "Explorador") Arquivos.Retemar(); else if (m.Grupo == "Programas") { barra.Cantear(); Opacar(); Arquivos.Opacar(); }
        }
        void Padroes(Panel s, string grupo) { Acao(s, "redo", "Voltar ao padrão", delegate { foreach (Medida1 m in Aj.Todas) if (m.Grupo == grupo) { Aj.Mudar(m.K, m.Padrao); } Tema.C.Salvar(); foreach (Medida1 m in Aj.Todas) if (m.Grupo == grupo) { Aplicar(m); if (m.Grupo != "Painéis") break; } Montar(true); }); }

        void CartaoVersao()
        {
            StackPanel s = Cartao(Atualiza.Pendente ? "Atualização pendente" : "Versão e atualização"); Aviso(s, "Versão " + Atualiza.Versao + ", montada em " + Atualiza.Compilada.ToString("dd/MM/yyyy 'às' HH:mm") + ".");
            if (Atualiza.Trabalhando) { Aviso(s, "Atualizando... A barra fecha e volta sozinha em alguns segundos."); return; }
            if (Atualiza.Falha != null) { Aviso(s, "A última tentativa não deu certo e a versão atual continua valendo. Motivo: " + Atualiza.Falha); }
            if (Atualiza.Pendente) { Aviso(s, Nova.Versao != null ? "A versão " + Nova.Versao + " está disponível" + (string.IsNullOrEmpty(Nova.Data) ? "" : ", publicada em " + Nova.Data) + ". Suas configurações são mantidas." : "O programa foi modificado e as mudanças ainda não estão valendo."); if (!string.IsNullOrEmpty(Nova.Novidades)) Aviso(s, Nova.Novidades); Botao b = Ui.Linha(Icones.Traco("baixar", 19), "Atualizar agora", barra.Atualizar); b.Ativo = true; s.Children.Add(b); }
            else if (procurando) Aviso(s, "Procurando...");
            else { Aviso(s, Nova.Erro != null ? Nova.Erro : Nova.Vista != DateTime.MinValue ? "Você tem a versão mais nova." : "Tudo em dia."); Acao(s, "redo", "Procurar atualização", delegate { procurando = true; Montar(true); System.Threading.ThreadPool.QueueUserWorkItem(delegate { Nova.Procurar(); Atualiza.Verificar(); Dispatcher.BeginInvoke(new Action(delegate { procurando = false; if (unica == this && procura.Text == "") Montar(true); })); }); }); }
            Chave(s, "Avisar quando sair uma versão nova", Tema.C.Novidades, delegate(bool v) { Tema.C.Novidades = v; Tema.C.Salvar(); });
        }
        // So a versao atual, em poucas linhas. O resto dela e as versoes antigas ficam atras de um clique
        static bool procurando; string notaAberta; bool antigas; const int RESUMIDA = 4;
        void CartaoNotas()
        {
            NotaVersao nova = NotaVersao.Todas[0]; StackPanel s = Cartao("Novidades da " + nova.Versao); LinhasDaNota(s, nova, notaAberta == nova.Versao);
            WrapPanel w = new WrapPanel(); w.Margin = new Thickness(0, 8, 0, 0); s.Children.Add(w);
            if (nova.Mudancas.Length > RESUMIDA) w.Children.Add(Fichinha(notaAberta == nova.Versao ? "Mostrar menos" : "Ver tudo", delegate { notaAberta = notaAberta == nova.Versao ? null : nova.Versao; Montar(true); }));
            w.Children.Add(Fichinha(antigas ? "Esconder versões antigas" : "Versões antigas", delegate { antigas = !antigas; notaAberta = null; Montar(true); })); if (!antigas) return;
            WrapPanel v = new WrapPanel(); v.Margin = new Thickness(0, 6, 0, 0); s.Children.Add(v); foreach (NotaVersao z in NotaVersao.Todas) { NotaVersao n = z; if (n == nova) continue; Botao b = Fichinha(n.Versao, delegate { notaAberta = notaAberta == n.Versao ? null : n.Versao; Montar(true); }); b.Ativo = notaAberta == n.Versao; v.Children.Add(b); }
            foreach (NotaVersao z in NotaVersao.Todas) if (z != nova && z.Versao == notaAberta) LinhasDaNota(s, z, true);
        }
        static Botao Fichinha(string t, Action a) { Botao b = Ui.Ficha(t, false, a); b.Height = 28; b.Margin = new Thickness(0, 0, 8, 6); return b; }
        void LinhasDaNota(StackPanel s, NotaVersao n, bool toda)
        {
            TextBlock r = Ui.Texto(n.Quando + ". " + n.Resumo, 13, Tema.Fraca, false); r.Margin = new Thickness(0, 2, 0, 6); s.Children.Add(r); int k = 0;
            foreach (BarraLateral.Nota x in n.Mudancas)
            {
                if (!toda && k++ >= RESUMIDA) break; BarraLateral.Nota q = x; DockPanel d = new DockPanel(); TextBlock tp = Ui.Texto(BarraLateral.Nota.Tipos[q.Tipo], 12, q.Tipo == 2 ? Tema.Fraca : Tema.Ac, true); tp.Width = 70; tp.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(tp, Dock.Left); d.Children.Add(tp); TextBlock tx = Ui.Texto(q.Texto, 13.5, Tema.Tinta, false); tx.VerticalAlignment = VerticalAlignment.Center; d.Children.Add(tx);
                if (q.Pagina > 0) { Botao b = new Botao(d, null, delegate { Pagina(q.Pagina); }); b.CornerRadius = new CornerRadius(8); b.Padding = new Thickness(8, 3, 8, 3); b.Margin = new Thickness(-8, 0, -8, 0); s.Children.Add(b); } else { d.Margin = new Thickness(0, 3, 0, 3); s.Children.Add(d); }
                if (q.Mascotes) s.Children.Add(BarraLateral.Nota.Turma());
            }
        }
        void AparenciaBarra()
        {
            Config c = Tema.C; StackPanel s = Cartao("Posição da barra"); Opcoes(s, LADOS, c.Lado, delegate(int i) { barra.Mover(i); Montar(true); });
            foreach (Medida1 x in Aj.Todas) if (x.Grupo == "Lugar") { Medida1 m = x; bool era = Aj.N(m.K) > 0; Medida(s, m.Nome, m.Min, m.Max, m.Passo, Aj.N(m.K), m.Un, delegate(double v) { Aj.Mudar(m.K, v); Logo(delegate { barra.Deslocar(); }); }, delegate { bool so = Aj.N(m.K) > 0 == era; if (so) barra.Encostar(); else barra.Refazer(true); Montar(true); }); }
            Nota(s, "A distância leva a barra para longe da borda, em direção ao centro da tela. O recuo encurta as duas pontas, e ela fica centralizada.");
            Chave(s, "As janelas passam por baixo da barra", c.BarraLivre, delegate(bool v) { c.BarraLivre = v; c.Salvar(); barra.Encostar(); }); Nota(s, c.BarraLivre ? "Janelas maximizadas ocupam a tela toda e a barra flutua por cima delas." : "Janelas maximizadas param antes da barra. Com ela longe da borda, ligar isto evita perder espaço.");
            s = Cartao("Aparência da barra"); Action refaz = delegate { barra.Refazer(true); Montar(true); };
            Chave(s, "Barra solta, com espaço em volta", c.BarraSolta, delegate(bool v) { c.BarraSolta = v; refaz(); }); if (c.Solta) Ajustes(s, "Barra solta");
            Chave(s, "Fundo da barra", c.BarraFundo, delegate(bool v) { c.BarraFundo = v; refaz(); }); if (!c.BarraFundo) Nota(s, "Só as pílulas e os ícones aparecem, direto sobre o papel de parede.");
            else Medida(s, "Opacidade da barra", 30, 100, 1, c.OpacBarra, "%", delegate(double v) { c.OpacBarra = (int)v; barra.Opacar(); }, null);
            Chave(s, "Mostrar a palavra Desktop", c.BarraRotulo, delegate(bool v) { c.BarraRotulo = v; barra.Refazer(false); });
            s = Cartao("Fundo e pílulas"); if (c.BarraFundo) { Titulo(s, "Pintura do fundo"); Opcoes(s, Barra.Degrades, c.BarraDegrade, delegate(int i) { c.BarraDegrade = i; c.Salvar(); barra.Opacar(); Montar(true); }); }
            Titulo(s, "Pílulas"); Opcoes(s, Barra.Pilulas, c.BarraPilula, delegate(int i) { c.BarraPilula = i; barra.Refazer(false); Montar(true); }); foreach (Medida1 x in Aj.Todas) if (x.Grupo == "Fundo da barra" && (x.K != "bar.contorno" || c.BarraFundo) && (x.K != "bar.pilopac" || c.BarraPilula == 0 || c.BarraPilula == 3) && (x.K != "bar.pilborda" || c.BarraPilula != 2)) Ajuste(s, x);
            if (c.BarraFundo) { LinhaCor(s, "FundoBarra", "Cor do fundo"); LinhaCor(s, "Contorno", "Cor do contorno"); } LinhaCor(s, "PilulaLinha", "Cor do contorno das pílulas");
            s = Cartao("Relógio da barra"); Opcoes(s, new[] { "Data e hora", "Só a hora", "Só a data" }, c.BarraRelogio, delegate(int i) { c.BarraRelogio = i; barra.Refazer(false); Montar(true); });
            if (c.BarraRelogio != 2) { Chave(s, "Hora de 12 em 12", c.Barra12, delegate(bool v) { c.Barra12 = v; barra.Refazer(false); }); Chave(s, "Mostrar os segundos", c.BarraSegundos, delegate(bool v) { c.BarraSegundos = v; barra.Refazer(false); }); }
            s = Cartao("Medidas"); Ajustes(s, "Barra"); Padroes(s, "Barra");
        }
        void PaginaMarcas()
        {
            Config c = Tema.C; StackPanel s = Cartao("Marca do aplicativo aberto"); Opcoes(s, Barra.Marcas, c.BarraMarca, delegate(int i) { c.BarraMarca = i; barra.Refazer(false); Montar(true); }); bool inteira = c.BarraMarca == 2 || c.BarraMarca == 5 || c.BarraMarca == 7;
            if (!inteira) { Titulo(s, "Onde fica"); string[] on = { "À esquerda", "Em cima", "À direita", "Embaixo" }; Opcoes(s, new[] { on[c.Lado] + " do ícone", on[(c.Lado + 2) % 4] + " do ícone" }, c.BarraMarcaLugar, delegate(int i) { c.BarraMarcaLugar = i; barra.Refazer(false); Montar(true); }); }
            if (c.BarraMarca != 2 && c.BarraMarca != 7) foreach (Medida1 m in Aj.Todas) if (m.Grupo == "Marca" && (m.K == "bar.marca" || m.K == "bar.marcalongo" && c.BarraMarca == 0 || m.K == "bar.marcavao" && !inteira)) Ajuste(s, m);
            LinhaCor(s, "Marca", "Cor da marca");
            s = Cartao("Separadores"); Nota(s, "Entre os aplicativos: botão direito em um ícone, ou o botão + da barra. Entre os blocos: Itens da barra, em Ordem na barra. Depois é só arrastar para o lugar."); Opcoes(s, new[] { "Linha", "Ponto", "Só espaço" }, c.BarraSep, delegate(int i) { c.BarraSep = i; barra.Refazer(false); Montar(true); });
            foreach (Medida1 m in Aj.Todas) if (m.Grupo == "Separador" && (m.K == "sep.vao" || c.BarraSep == 0 || c.BarraSep == 1 && m.K == "sep.esp")) Ajuste(s, m); if (c.BarraSep != 2) LinhaCor(s, "Separador", "Cor dos separadores");
            Chave(s, "Separar sozinho os fixados dos outros abertos", c.SepAuto, delegate(bool v) { c.SepAuto = v; barra.Refazer(false); });
        }
        static void Titulo(Panel s, string t) { TextBlock x = Ui.Texto(t, 15, Tema.Tinta, false); x.Margin = new Thickness(4, 10, 0, 2); s.Children.Add(x); }

        void CartaoFluidez()
        {
            Config c = Tema.C; StackPanel s = Cartao("Fluidez"); Chave(s, "Abrir tudo rápido", c.Rapida, delegate(bool v) { c.Rapida = v; c.Salvar(); }); Nota(s, "Painéis, menu e busca abrem em no máximo um quarto de segundo, mesmo com a duração das animações maior.");
            Chave(s, "Proteger a interface quando o PC estiver no limite", c.Protecao, delegate(bool v) { c.Protecao = v; c.Salvar(); }); Nota(s, "Com o processador acima de 88%, programas pesados em segundo plano cedem a vez. O programa em uso nunca é mexido, e tudo volta ao normal depois.");
            Chave(s, "Usar a placa de vídeo no explorador", c.Placa, delegate(bool v) { c.Placa = v; c.Salvar(); }); Nota(s, "Desligado, a barra usa menos memória quando o explorador está aberto. Vale para as próximas janelas dele.");
            Nota(s, "Agora: processador " + Fluidez.Cpu + "%, RAM " + Fluidez.Ram + "%. Memória reservada para a barra: " + Fluidez.Reservado + " MB.");
            if (!Ferramentas.Tem(Organizacao.OTIMIZA, "otimizar.ps1")) return; s = Cartao("Otimizar o PC"); bool feito = Ferramentas.Otimizado; Nota(s, feito ? "O PC já foi otimizado. O que mudou está anotado e pode voltar a ser como era." : "Ajusta a prioridade da barra, a memória virtual, a compressão da memória e o plano de energia. O Windows pede permissão de administrador, e dá para desfazer aqui mesmo.");
            Acao(s, feito ? "redo" : "pulso", feito ? "Desfazer a otimização" : "Otimizar agora", delegate { Ferramentas.Otimizar(!feito); });
        }

        // ---------- Busca, Alt+Tab, Win+Tab, cantos e tela cheia ----------
        void CartaoBusca()
        {
            Config c = Tema.C; StackPanel s = Cartao("Busca no meio da tela"); Atalho at = Atalhos.De("busca"); bool minha = at.Acao != "busca" || at.Ligado && (at.Tecla != 0x20 || at.Mod != 1 && at.Mod != 2), ligada = at.Ligado && at.Acao == "busca";
            Opcoes(s, new[] { "Ctrl+Espaço", "Alt+Espaço", "Desligada" }, minha ? -1 : !at.Ligado ? 2 : at.Mod - 1, delegate(int i) { if (i < 2) { Atalho n = Atalhos.Padrao("busca"); n.Mod = i + 1; string e = Atalhos.Impede(n); if (e != null) { MessageBox.Show(this, e, Title); return; } c.Atalhos[c.Atalhos.IndexOf(at)] = n; } else at.Ligado = false; SalvarAtalhos(); }); if (minha && ligada) Aviso(s, "Agora ela abre com " + Atalhos.Combo(at.Mod, at.Tecla) + "."); Acao(s, "term", "Escolher outras teclas", delegate { Pagina(ATALHOS); });
            Nota(s, "Encontra aplicativos, janelas abertas, arquivos das suas pastas e configurações. Também faz contas e pesquisa na web."); Acao(s, "lupa", "Abrir a busca", barra.AbrirBusca); Nota(s, "Arraste a barra de busca para qualquer lugar: ela abre sempre ali, mesmo depois de reiniciar."); if (c.BuscaX >= 0) Acao(s, "redo", "Voltar a busca para o meio", delegate { c.BuscaX = c.BuscaY = -1; c.Salvar(); Montar(true); });
            if (ligada) { Chave(s, "Atalho funciona em tela cheia", c.BuscaCheia, delegate(bool v) { c.BuscaCheia = v; c.Salvar(); }); Chave(s, "Atalho funciona em tela cheia sem borda", c.BuscaSemBorda, delegate(bool v) { c.BuscaSemBorda = v; c.Salvar(); }); Nota(s, "Desligado, o jogo ou o vídeo recebe a tecla normalmente e a busca não abre por cima."); }
            if (ligada) Fora(s, "Programas que ficam com o atalho para eles:", c.BuscaFora, delegate(List<string> l) { c.BuscaFora = l; });
        }
        void Trocas()
        {
            Config c = Tema.C; StackPanel s = Cartao("Alternar entre janelas"); foreach (string z in new[] { "alttab", "wintab" }) { Atalho a = Atalhos.De(z); if (a.Acao == (z == "alttab" ? "alternar" : "geral")) Chave(s, Atalhos.Combo(a.Mod, a.Tecla).Replace(" ", "") + " novo", a.Ligado, delegate(bool v) { if (v && Atalhos.Impede(a) != null) { MessageBox.Show(this, Atalhos.Impede(a), Title); Montar(true); return; } a.Ligado = v; Atalhos.Salvar(barra); }); } Acao(s, "term", "Mudar as teclas", delegate { Pagina(ATALHOS); }); Ajustes(s, "Alternar"); Nota(s, "No Alt+Tab, as setas também escolhem, Delete fecha a janela e Esc cancela. No Win+Tab, as áreas de trabalho ficam em cima.");
        }
        void PaginaAnimJanelas()
        {
            Config c = Tema.C; Action liga = delegate { c.Salvar(); AnimJanelas.Ligar(barra.Dispatcher); }; StackPanel s = Cartao("Janelas dos programas"); Chave(s, "Animar as janelas dos programas", c.JanAnim, delegate(bool v) { c.JanAnim = v; liga(); Montar(true); }); if (c.JanAnim && !c.Animar) Aviso(s, "As animações da barra estão desligadas em Bordas e animações. Ligue lá para estas funcionarem.");
            Nota(s, "Vale para janelas comuns, com barra de título. Ficam de fora os jogos, as janelas maximizadas ao abrir e ao mover, as do mosaico e os programas abertos como administrador."); if (!c.JanAnim) { Aviso(s, "Desligado, a barra não acompanha as janelas e nada muda nelas."); return; }
            Acao(s, "tocar", "Ver uma amostra", delegate { AnimJanelas.Mostrar(c.JanAbre, c.JanMove, c.JanFecha); }); Prontos(s, new[] { "Hyprland", "Discreta", "Divertida", "Retrô", "Surpresa" }, delegate(int i) { int[][] q = { new[] { 7, 1, 1 }, new[] { 1, 2, 0 }, new[] { 6, 11, 2 }, new[] { 10, 8, 3 }, new[] { AnimJanelas.Abre.Length - 1, AnimJanelas.Fecha.Length - 1, AnimJanelas.Move.Length - 1 } }; c.JanAbre = q[i][0]; c.JanFecha = q[i][1]; c.JanMove = q[i][2]; AnimJanelas.Ligar(barra.Dispatcher); });
            s = Cartao("Ao abrir"); Opcoes(s, AnimJanelas.Abre, c.JanAbre, delegate(int i) { c.JanAbre = i; liga(); Montar(true); if (i > 0) AnimJanelas.Mostrar(i, 0, 0); });
            s = Cartao("Ao fechar"); Opcoes(s, AnimJanelas.Fecha, c.JanFecha, delegate(int i) { c.JanFecha = i; liga(); Montar(true); if (i > 0) AnimJanelas.Mostrar(0, 0, i); }); Nota(s, "Funciona ao fechar pelo X da janela, com Alt+F4 ou pela barra. Um programa que fecha sozinho some como sempre.");
            s = Cartao("Ao soltar depois de mover"); Opcoes(s, AnimJanelas.Move, c.JanMove, delegate(int i) { c.JanMove = i; liga(); Montar(true); if (i > 0) AnimJanelas.Mostrar(0, i, 0); });
            s = Cartao("Tempo e força"); Ajustes(s, "JanelasMov"); Padroes(s, "JanelasMov");
            s = Cartao("Programas sem animação"); Fora(s, "Escolha os que devem abrir e fechar do jeito de sempre:", c.JanFora, delegate(List<string> l) { c.JanFora = l; });
        }
        void PaginaCantos()
        {
            Config c = Tema.C; StackPanel s = Cartao("Cantos dos programas"); if (Onze.Sim) Nota(s, "O Windows 11 já arredonda as janelas dos programas, então a barra não precisa fazer isso."); else Chave(s, "Arredondar as janelas dos programas", c.CantosApps, delegate(bool v) { c.CantosApps = v; c.Salvar(); barra.Cantear(); Montar(true); });
            if (c.CantosApps && !Onze.Sim) { Ajustes(s, "Programas"); Chave(s, "Em janela", c.CurvaJanela, delegate(bool v) { c.CurvaJanela = v; c.Salvar(); barra.Cantear(); }); Chave(s, "Maximizados", c.CurvaMax, delegate(bool v) { c.CurvaMax = v; c.Salvar(); barra.Cantear(); }); Chave(s, "Em tela cheia, com ou sem borda", c.CurvaCheia, delegate(bool v) { c.CurvaCheia = v; c.Salvar(); barra.Cantear(); }); Fora(s, "Programas que ficam com o canto reto:", c.CantosFora, delegate(List<string> l) { c.CantosFora = l; barra.Cantear(); }); } if (!Onze.Sim) Nota(s, "Durante o arrasto, os cantos somem e voltam ao soltar.");
            s = Cartao("Janelas maximizadas"); Chave(s, "Nunca passar por baixo da barra", c.RespeitaBarra, delegate(bool v) { c.RespeitaBarra = v; c.Salvar(); Eventos.Acordar(); }); Nota(s, "Alguns programas se maximizam na tela inteira. A barra os coloca de volta no espaço certo.");
            s = Cartao("Tela cheia"); Chave(s, "Esconder a barra e as bordas", !c.CheiaBarra, delegate(bool v) { c.CheiaBarra = !v; c.Salvar(); barra.ReverCheia(); }); Chave(s, "Esconder o painel rápido", !c.CheiaPainel, delegate(bool v) { c.CheiaPainel = !v; c.Salvar(); barra.AjustarTopo(false); }); Nota(s, "Vale para jogos, vídeos e programas sem borda que ocupam a tela inteira. Tudo volta na hora ao sair, trocar de janela ou fechar o programa.");
        }
        // Lista de programas, escolhidos entre os que estao abertos
        void Fora(Panel s, string titulo, List<string> atual, Action<List<string>> muda)
        {
            Nota(s, titulo); WrapPanel w = new WrapPanel(); w.Margin = new Thickness(4, 0, 0, 0); foreach (string z in atual) { string k = z; w.Children.Add(Ui.Ficha(k.Replace(".exe", "") + "   ×", true, delegate { List<string> l = new List<string>(atual); l.Remove(k); muda(l); Tema.C.Salvar(); Montar(true); })); }
            List<string> ab = new List<string>(); foreach (Janela j in Midia.Abertas) { string e = Midia.Exe(j); if (e != "" && e != Sistema.Arquivo.ToLowerInvariant() && !ab.Contains(e) && !atual.Contains(e)) ab.Add(e); } foreach (string z in ab) { string k = z; w.Children.Add(Ui.Ficha("+ " + k.Replace(".exe", ""), false, delegate { List<string> l = new List<string>(atual); l.Add(k); muda(l); Tema.C.Salvar(); Montar(true); })); } s.Children.Add(w);
        }

        // ---------- Bordas e menu ----------
        void Bordas()
        {
            Config c = Tema.C; StackPanel s = Cartao("Moldura"); Chave(s, "Bordas ao redor da tela", c.Moldura, delegate(bool v) { c.Moldura = v; c.Salvar(); barra.Encostar(); Montar(true); });
            Chave(s, "Cantos da tela arredondados", c.Cantos, delegate(bool v) { c.Cantos = v; barra.Refazer(false); });
            Nota(s, "As bordas dão a volta na tela inteira: no quarto lado, a borda é a própria barra. As janelas maximizadas param antes delas. Somem em jogos e vídeos em tela cheia.");
            if (c.Moldura)
            {
                s = Cartao("Estilos prontos"); Prontos(s, new[] { "Clássica", "Discreta", "Fio de luz", "Degradê", "Arco-íris", "Colinas", "Gota", "Três ondas", "Ponta", "Larga", "Grossa" }, delegate(int i)
                {
                    // modo, linha, tipo da linha, espessura, altura, largura
                    int[][] q = { new[] { 0, 1, 0, 6, 22, 170 }, new[] { 2, 0, 0, 3, 22, 170 }, new[] { 2, 1, 1, 3, 22, 170 }, new[] { 0, 1, 2, 6, 22, 170 }, new[] { 0, 1, 3, 5, 24, 220 }, new[] { 3, 1, 0, 7, 24, 260 }, new[] { 4, 1, 0, 6, 38, 170 }, new[] { 5, 1, 0, 6, 28, 200 }, new[] { 6, 1, 0, 6, 32, 180 }, new[] { 3, 1, 1, 10, 18, 420 }, new[] { 2, 0, 0, 16, 22, 170 } };
                    c.MolduraModo = q[i][0]; c.MolduraLinha = q[i][1] == 1; c.MolduraLinhaTipo = q[i][2]; Aj.Mudar("borda.esp", q[i][3]); Aj.Mudar("borda.alt", q[i][4]); Aj.Mudar("borda.larg", q[i][5]); barra.Encostar();
                });
                s = Cartao("Ao encostar o mouse"); Opcoes(s, Moldura.Modos, c.MolduraModo, delegate(int i) { c.MolduraModo = i; c.Salvar(); barra.Encostar(); Montar(true); }); if (c.MolduraModo != 2) Chave(s, "A onda continua no lado da barra", c.MolduraBarra, delegate(bool v) { c.MolduraBarra = v; c.Salvar(); barra.Encostar(); });
                s = Cartao("Linha colorida"); Chave(s, "Linha na cor de destaque", c.MolduraLinha, delegate(bool v) { c.MolduraLinha = v; c.Salvar(); barra.Encostar(); Montar(true); }); if (c.MolduraLinha) Opcoes(s, Moldura.Linhas, c.MolduraLinhaTipo, delegate(int i) { c.MolduraLinhaTipo = i; c.Salvar(); barra.Encostar(); Montar(true); });
                s = Cartao("Medidas");
                Ajustes(s, "Bordas"); Padroes(s, "Bordas"); Nota(s, "A cor fica em Cores e tema. A opacidade é a mesma da barra.");
            }
        }
        void PaginaMenu()
        {
            Config c = Tema.C; StackPanel s = Cartao("Botão direito na área de trabalho"); Chave(s, "Usar o menu novo", c.MenuDesk, delegate(bool v) { c.MenuDesk = v; c.Salvar(); MenuDesk.Ligar(barra); });
            Nota(s, "Vale para o espaço vazio da área de trabalho. Em cima de um ícone, e em Mais opções do Windows, aparece o menu original, com as opções dos programas instalados.");
            Acao(s, "vai", "Ver o menu agora", delegate { POINT p; NatJ.GetCursorPos(out p); MenuDesk.Abrir(p.X, p.Y); }); Nota(s, "Botões seus podem aparecer nesse menu: crie em Barra, Meus botões.");
            s = Cartao("Dois cliques"); Chave(s, "Dois cliques no vazio escondem ou mostram os ícones", c.MesaDuplo, delegate(bool v) { c.MesaDuplo = v; c.Salvar(); MenuDesk.Ligar(barra); });
            s = Cartao("O que aparece no menu"); WrapPanel w = new WrapPanel(); w.Margin = new Thickness(4, 0, 0, 0); foreach (Opcao z in MenuDesk.Opcoes(0, 0)) { if (z.Nome == null || z.Nome == MenuDesk.CONFIGURAR) continue; string k = z.Nome; w.Children.Add(Ui.Ficha(k, !c.MenuFora.Contains(k), delegate { if (!c.MenuFora.Remove(k)) c.MenuFora.Add(k); c.Salvar(); Montar(true); })); } s.Children.Add(w); Aviso(s, "Clique para esconder ou mostrar cada linha.");
            s = Cartao("Como o menu entra"); Opcoes(s, MenuModerno.Entradas, c.MenuAnim, delegate(int i) { c.MenuAnim = i; c.Salvar(); Montar(true); });
            s = Cartao("Medidas do menu"); Ajustes(s, "Menu"); LinhaCor(s, "MenuFundo", "Cor do fundo"); LinhaCor(s, "MenuLinha", "Cor do contorno"); Padroes(s, "Menu");
            s = Cartao("Aparência do menu"); Chave(s, "Mostrar os ícones", !c.MenuSemIcones, delegate(bool v) { c.MenuSemIcones = !v; c.Salvar(); }); Chave(s, "Mostrar a fileira de botões no alto", !c.MenuSemRapidas, delegate(bool v) { c.MenuSemRapidas = !v; c.Salvar(); }); Chave(s, "Mostrar as teclas de atalho", !c.MenuSemTeclas, delegate(bool v) { c.MenuSemTeclas = !v; c.Salvar(); }); Medida(s, "Opacidade do menu", 30, 100, 1, c.OpacMenu, "%", delegate(double v) { c.OpacMenu = (int)v; }, null); Nota(s, "Vale para os menus da área de trabalho, dos widgets e do explorador novo. O menu original do Windows não muda.");
        }

        // ---------- Explorador ----------
        void Explorador()
        {
            Config c = Tema.C; StackPanel s = Cartao("Explorador novo"); Chave(s, "Usar o explorador novo", c.ArqNovo, delegate(bool v) { c.ArqNovo = v; c.Salvar(); barra.Teclas(); barra.Fixados(); Montar(true); });
            if (!c.ArqNovo) { Nota(s, "Desligado. Tudo na barra abre o Explorador original do Windows."); return; }
            Chave(s, "Abrir no lugar do original", c.ArqPadrao, delegate(bool v) { c.ArqPadrao = v; c.Salvar(); barra.Teclas(); barra.Fixados(); });
            Nota(s, "Vale para Win+E e para o Explorador fixado na barra. O original continua no PC: outros programas ainda o abrem, e o botão direito numa pasta também.");
            Acao(s, "folder", "Abrir o explorador novo", delegate { Arquivos.Abrir(null); }); Chave(s, "Abrir com as abas da última vez", c.ArqLembrar, delegate(bool v) { c.ArqLembrar = v; c.Salvar(); });
            s = Cartao("Recursos dentro do explorador"); Chave(s, "Extrair .rar, .zip, .7z e outros", c.ArqExtrair, delegate(bool v) { c.ArqExtrair = v; c.Salvar(); }); Nota(s, "Botão direito no arquivo: extrair aqui ou em uma pasta nova. Usa o WinRAR ou o 7-Zip do PC, sem abrir a janela deles. Um .zip comum funciona sem nenhum dos dois.");
            Chave(s, "Aumentar e diminuir pastas e arquivos", c.ArqZoom, delegate(bool v) { c.ArqZoom = v; c.Salvar(); Arquivos.Retemar(); }); Nota(s, "Segure Ctrl e gire a roda do mouse, ou use os botões no canto de baixo.");
            Chave(s, "Ver fotos dentro do explorador", c.ArqFotos, delegate(bool v) { c.ArqFotos = v; c.Salvar(); }); Nota(s, "Dois cliques abrem a foto ali mesmo. As setas passam para a próxima, a roda aproxima e Esc fecha."); s = Cartao("Aparência");
            Opcoes(s, new[] { "Blocos", "Lista" }, c.ArqLista ? 1 : 0, delegate(int i) { c.ArqLista = i == 1; c.Salvar(); Arquivos.Retemar(); Montar(true); });
            Chave(s, "Painel de detalhes", c.ArqPainel, delegate(bool v) { c.ArqPainel = v; c.Salvar(); Arquivos.Retemar(); }); Chave(s, "Caixas de seleção", c.ArqCaixas, delegate(bool v) { c.ArqCaixas = v; c.Salvar(); Arquivos.Retemar(); }); Chave(s, "Pastas na cor do tema", c.ArqPastaTema, delegate(bool v) { c.ArqPastaTema = v; c.Salvar(); Arquivos.Retemar(); }); Chave(s, "Mostrar extensões", c.ArqExtensoes, delegate(bool v) { c.ArqExtensoes = v; c.Salvar(); Arquivos.Retemar(); }); Chave(s, "Mostrar itens ocultos", c.ArqOcultos, delegate(bool v) { c.ArqOcultos = v; c.Salvar(); Arquivos.Retemar(); });
            Ajustes(s, "Explorador"); Opaca(s, "Opacidade", Arquivos.APP); Padroes(s, "Explorador");
        }
        void CartaoOriginal()
        {
            StackPanel s = Cartao("Explorador original do Windows"); foreach (object[] z in Original.Opcoes) { object[] o = z; Chave(s, (string)o[0], Original.Ligada(o), delegate(bool v) { Original.Mudar(o, v); }); }
            Nota(s, "São opções do próprio Windows, da sua conta. Cada uma só muda quando você toca nela. Janelas já abertas podem precisar ser reabertas.");
        }

        // ---------- Avancado ----------
        static string corAberta;
        void CartaoFonte()
        {
            Config c = Tema.C; StackPanel s = Cartao("Fonte"); TextBox q; Border cx = Ui.Busca("Nome de uma fonte instalada", out q); cx.Background = Tema.B(Tema.Alto); s.Children.Add(cx); WrapPanel w = new WrapPanel(); w.Margin = new Thickness(4, 0, 0, 0); s.Children.Add(w);
            Action<string> usar = delegate(string f) { c.Fonte = f; barra.Retemar(); }; Action lista = delegate
            {
                w.Children.Clear(); string t = q.Text.Trim(); w.Children.Add(Ui.Ficha("Rubik (padrão)", string.IsNullOrEmpty(c.Fonte), delegate { usar(null); })); if (!string.IsNullOrEmpty(c.Fonte)) w.Children.Add(Ui.Ficha(c.Fonte, true, null)); int n = 0;
                List<string> nomes = new List<string>(); foreach (FontFamily f in Fonts.SystemFontFamilies) nomes.Add(f.Source); nomes.Sort(StringComparer.CurrentCultureIgnoreCase); foreach (string f in nomes) if (f != c.Fonte && (t == "" ? f.StartsWith("Segoe UI") || f == "Bahnschrift" || f == "Consolas" || f == "Georgia" : f.IndexOf(t, StringComparison.CurrentCultureIgnoreCase) >= 0) && n++ < 14) { string k = f; Botao b = Ui.Ficha(k, false, delegate { usar(k); }); ((TextBlock)b.Child).FontFamily = new FontFamily(k); w.Children.Add(b); }
            }; q.TextChanged += delegate { lista(); }; lista();
        }
        void CartaoVisuais()
        {
            StackPanel s = Cartao("Visuais salvos"); Border cx; Nota(s, "Guarda cores, medidas, fonte, animações, papel de parede e ordem da barra. Seus aplicativos fixados não mudam."); TextBox nome; cx = Ui.Busca("Nome do visual e Enter para salvar o atual", out nome); cx.Background = Tema.B(Tema.Alto); s.Children.Add(cx); nome.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Enter && Aj.SalvarVisual(nome.Text)) Montar(true); };
            foreach (string z in Aj.Visuais()) { string k = z; DockPanel d = new DockPanel(); Botao x = Ui.Mini("x", "Apagar este visual (clique duas vezes)", null); bool certeza = false; x.Clique = delegate { if (certeza) { Aj.ApagarVisual(k); Montar(true); } else { certeza = true; x.Tom(Tema.Perigo); } }; DockPanel.SetDock(x, Dock.Right); d.Children.Add(x); d.Children.Add(Ui.Linha(Icones.Traco("pincel", 19), k, delegate { if (Aj.UsarVisual(k)) { barra.Retemar(); barra.Refazer(true); barra.AjustarTopo(true); } })); s.Children.Add(d); }

        }
        void Avancado()
        {
            StackPanel s = Cartao("Medidas dos painéis"); Ajustes(s, "Painéis"); Padroes(s, "Painéis"); s = Cartao("Código-fonte"); Nota(s, "Todo o programa está em texto, na pasta codigo. O arquivo Personalizado.cs é seu: tem exemplos prontos e as próximas versões não vão substituí-lo.");
            Acao(s, "term", "Editar o Personalizado.cs", delegate { Bandeja.Rodar("notepad.exe \"" + System.IO.Path.Combine(Registro.Pasta, "codigo", "Personalizado.cs") + "\""); }); Acao(s, "folder", "Abrir a pasta do código", delegate { Arquivos.Abrir(System.IO.Path.Combine(Registro.Pasta, "codigo")); });
            Acao(s, "redo", "Recompilar e abrir de novo", barra.Atualizar); Nota(s, "Se houver um erro no código, a versão anterior continua valendo e o motivo aparece em Início.");
        }
        void CartaoCores()
        {
            StackPanel s = Cartao("Cada cor do seu jeito"); Nota(s, "Clique na cor para ajustar, ou escreva o código dela. O x volta à cor do tema."); foreach (string[] z in Aj.Cores) LinhaCor(s, z[0], z[1]);
            if (Tema.C.CoresMinhas.Count > 0) Acao(s, "redo", "Voltar todas às cores do tema", delegate { Tema.C.CoresMinhas = new List<CorMinha>(); barra.Retemar(); });
        }
        // Uma miniatura de cada tema, com as cores de verdade
        void Amostras(Panel s)
        {
            WrapPanel w = new WrapPanel(); w.Margin = new Thickness(4, 0, 0, 4);
            for (int v = 0; v < Tema.Nomes.Length; v++)
            {
                int i = v < Tema.MINHAS ? v : v == Tema.Nomes.Length - 1 ? Tema.MINHAS : v + 1, k = i; bool sel = Tema.C.Tema == i; Paleta p = Tema.Amostra(i); Grid g = new Grid(); g.Width = 122; g.Height = 62; Border f = new Border(); f.CornerRadius = new CornerRadius(12); f.Background = Tema.B(p.Fundo); f.BorderThickness = new Thickness(2); f.BorderBrush = Tema.B(sel ? Tema.Ac : Tema.Alto); g.Children.Add(f);
                Border barra1 = new Border(); barra1.Width = 14; barra1.CornerRadius = new CornerRadius(7); barra1.Background = Tema.B(p.Pilula); barra1.Margin = new Thickness(10, 10, 0, 10); barra1.HorizontalAlignment = HorizontalAlignment.Left; g.Children.Add(barra1);
                Border ac = new Border(); ac.Width = ac.Height = 10; ac.CornerRadius = new CornerRadius(5); ac.Background = Tema.B(p.Ac); ac.Margin = new Thickness(12, 12, 0, 0); ac.HorizontalAlignment = HorizontalAlignment.Left; ac.VerticalAlignment = VerticalAlignment.Top; g.Children.Add(ac);
                Color[] cs = { p.Tinta, p.Fraca, p.Ac }; double[] ls = { 58, 40, 28 }; for (int n = 0; n < 3; n++) { Border l = new Border(); l.Width = ls[n]; l.Height = 6; l.CornerRadius = new CornerRadius(3); l.Background = Tema.B(cs[n]); l.Margin = new Thickness(36, 14 + n * 13, 0, 0); l.HorizontalAlignment = HorizontalAlignment.Left; l.VerticalAlignment = VerticalAlignment.Top; g.Children.Add(l); }
                StackPanel q = new StackPanel(); q.Children.Add(g); TextBlock t = Ui.Rotulo(Tema.Nomes[i], 13); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 5, 0, 0); if (sel) t.Foreground = Tema.B(Tema.Ac); q.Children.Add(t);
                Botao b = new Botao(q, null, delegate { Tema.C.Tema = k; Tema.C.Destaque = -1; barra.Retemar(); }); b.Width = 134; b.Padding = new Thickness(4, 5, 4, 5); b.Margin = new Thickness(0, 0, 6, 6); b.CornerRadius = new CornerRadius(14); w.Children.Add(b);
            }
            s.Children.Add(w);
        }
        // Escolhe uma cor no olho: quadro de saturacao e brilho, faixa de matiz e codigo
        void Escolhedor(Panel s, string id, string cor, Action<string> muda)
        {
            Color at; if (!Aj.Cor(cor, out at)) at = Tema.Ac; TextBox t; Border b = Ui.Busca("#rrggbb", out t); b.Width = 110; b.Height = 32; b.HorizontalAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(4, 4, 0, 0); b.Background = Tema.B(Tema.Alto); t.Text = Hex(at);
            Quadro q = new Quadro(at); q.Margin = new Thickness(4, 6, 0, 4); q.Mudou = delegate(Color c) { t.Text = Hex(c); }; q.Soltou = delegate(Color c) { muda(Hex(c)); barra.Retemar(); }; s.Children.Add(q); s.Children.Add(b);
            t.KeyDown += delegate(object o, KeyEventArgs e) { Color c; if (e.Key == Key.Enter && Aj.Cor(t.Text.Trim(), out c)) { muda(Hex(c)); barra.Retemar(); } };
        }
        void LinhaCor(Panel s, string k, string nome)
        {
            Color at = Aj.CorDe(k) ?? DoTema(k); DockPanel d = new DockPanel(); d.Height = 42; d.Margin = new Thickness(4, 0, 0, 0); Border am = new Border(); am.Width = am.Height = 26; am.CornerRadius = new CornerRadius(13); SolidColorBrush tinta = Tema.B(at); am.Background = tinta; am.BorderBrush = Tema.B(Tema.Apagada); am.BorderThickness = new Thickness(1); Botao ab = new Botao(am, "Ajustar", delegate { corAberta = corAberta == k ? null : k; Montar(true); }); ab.Width = ab.Height = 36; DockPanel.SetDock(ab, Dock.Left); d.Children.Add(ab);
            Botao x = Ui.Mini("x", "Voltar à cor do tema", delegate { Aj.MudarCor(k, null); barra.Retemar(); }); x.Visibility = Aj.CorDe(k) == null ? Visibility.Hidden : Visibility.Visible; DockPanel.SetDock(x, Dock.Right); d.Children.Add(x); TextBox t; Border b = Ui.Busca("#rrggbb", out t); b.Width = 104; b.Height = 32; b.Margin = new Thickness(0, 0, 6, 0); b.Background = Tema.B(Tema.Alto); t.Text = Hex(at); DockPanel.SetDock(b, Dock.Right); d.Children.Add(b); TextBlock n = Ui.Rotulo(nome, 15); n.Foreground = Tema.B(Tema.Tinta); n.Margin = new Thickness(10, 0, 0, 0); d.Children.Add(n); s.Children.Add(d);
            t.KeyDown += delegate(object o, KeyEventArgs e) { Color c; if (e.Key == Key.Enter && Aj.Cor(t.Text.Trim(), out c)) { Aj.MudarCor(k, Hex(c)); barra.Retemar(); } }; t.TextChanged += delegate { Color c; if (Aj.Cor(t.Text.Trim(), out c)) tinta.Color = c; }; if (corAberta != k) return;
            Quadro qd = new Quadro(at); qd.Margin = new Thickness(46, 2, 0, 12); qd.Mudou = delegate(Color c) { t.Text = Hex(c); }; qd.Soltou = delegate(Color c) { Aj.MudarCor(k, Hex(c)); barra.Retemar(); }; s.Children.Add(qd);
        }
        static Color DoTema(string k) { switch (k) { case "Marca": case "Logo": case "Contorno": return Tema.Ac; case "PilulaLinha": return Tema.Apagada; case "MenuLinha": return Tema.Alto; case "LogoFundo": return Tema.C.LogoFundo > 2 ? Tema.Ac : Tema.Alto; case "Separador": return Tema.Apagada; case "Pilula": return Tema.Pilula; case "Alto": return Tema.Alto; case "Tinta": return Tema.Tinta; case "Fraca": return Tema.Fraca; case "Apagada": return Tema.Apagada; case "Ac": return Tema.Ac; case "On": return Tema.On; case "Perigo": return Tema.Perigo; case "Relogio": return Tema.Relogio; default: return Tema.Fundo; } }
        static string Hex(Color c) { return "#" + c.R.ToString("x2") + c.G.ToString("x2") + c.B.ToString("x2"); }

        // ---------- Curva desenhada a mao ----------
        void EditorCurva(Panel s)
        {
            double[] m = Tema.C.MinhaCurva; const double W = 240, H = 120, TOPO = 60; Canvas c = new Canvas(); c.Width = W + 24; c.Height = H + TOPO * 2; c.Margin = new Thickness(4, 6, 0, 6); c.HorizontalAlignment = HorizontalAlignment.Left; Path p = new Path(), a1 = new Path(), a2 = new Path(); p.Stroke = Tema.B(Tema.Ac); p.StrokeThickness = 3; a1.Stroke = a2.Stroke = Tema.B(Tema.Apagada); a1.StrokeThickness = a2.StrokeThickness = 1.5; Border fundo = new Border(); fundo.Width = W + 24; fundo.Height = c.Height; fundo.CornerRadius = new CornerRadius(14); fundo.Background = Tema.B(Tema.Fundo); c.Children.Add(fundo); c.Children.Add(a1); c.Children.Add(a2); c.Children.Add(p);
            Func<double, double, Point> P = delegate(double x, double y) { return new Point(12 + x * W, TOPO + (1 - y) * H); }; Border[] bs = new Border[2]; TextBlock t = Ui.Nota(""); Action pinta = delegate { Point p0 = P(0, 0), p1 = P(m[0], m[1]), p2 = P(m[2], m[3]), p3 = P(1, 1); PathFigure f = new PathFigure(); f.StartPoint = p0; f.Segments.Add(new BezierSegment(p1, p2, p3, true)); PathGeometry g = new PathGeometry(); g.Figures.Add(f); p.Data = g; a1.Data = new LineGeometry(p0, p1); a2.Data = new LineGeometry(p3, p2); for (int i = 0; i < 2; i++) { Point q = i == 0 ? p1 : p2; Canvas.SetLeft(bs[i], q.X - 9); Canvas.SetTop(bs[i], q.Y - 9); } CultureInfo ci = CultureInfo.InvariantCulture; t.Text = "bezier = " + m[0].ToString("0.##", ci) + ", " + m[1].ToString("0.##", ci) + ", " + m[2].ToString("0.##", ci) + ", " + m[3].ToString("0.##", ci); };
            for (int i = 0; i < 2; i++)
            {
                int k = i; Border b = new Border(); b.Width = b.Height = 18; b.CornerRadius = new CornerRadius(9); b.Background = Tema.B(Tema.Tinta); b.Cursor = Cursors.Hand; bs[i] = b; c.Children.Add(b); b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { b.CaptureMouse(); e.Handled = true; };
                b.MouseMove += delegate(object o, MouseEventArgs e) { if (!b.IsMouseCaptured) return; Point q = e.GetPosition(c); m[k * 2] = Math.Round(Math.Max(0, Math.Min(1, (q.X - 12) / W)), 2); m[k * 2 + 1] = Math.Round(Math.Max(-.45, Math.Min(1.45, 1 - (q.Y - TOPO) / H)), 2); pinta(); }; b.MouseLeftButtonUp += delegate { b.ReleaseMouseCapture(); Tema.C.Salvar(); Entrar(); };
            }
            pinta(); s.Children.Add(c); s.Children.Add(t); Nota(s, "Arraste as duas bolinhas. É o mesmo formato bezier do Hyprland.");
        }

        // ---------- Botoes proprios ----------
        static BotaoMeu novo;
        void MeusBotoes()
        {
            Config c = Tema.C; StackPanel s = Cartao("Criar um botão"); if (novo == null) novo = new BotaoMeu(); BotaoMeu n = novo; TextBox a, b; Border f = Ui.Busca("Nome", out a); f.Background = Tema.B(Tema.Alto); a.Text = n.Nome ?? ""; a.TextChanged += delegate { n.Nome = a.Text; }; s.Children.Add(f);
            f = Ui.Busca("O que abrir: site, programa, pasta, arquivo ou comando", out b); f.Background = Tema.B(Tema.Alto); b.Text = n.Comando ?? ""; b.TextChanged += delegate { n.Comando = b.Text; }; s.Children.Add(f);
            Acao(s, "folder", "Escolher um programa ou arquivo", delegate { Microsoft.Win32.OpenFileDialog d = new Microsoft.Win32.OpenFileDialog(); if (d.ShowDialog(this) == true) { n.Comando = "\"" + d.FileName + "\""; if (string.IsNullOrEmpty(n.Nome)) n.Nome = System.IO.Path.GetFileNameWithoutExtension(d.FileName); Montar(true); } });
            Nota(s, "Páginas prontas do Windows:"); WrapPanel w = new WrapPanel(); w.Margin = new Thickness(4, 0, 0, 0); foreach (string[] z in Bandeja.Paginas) { string[] q = z; w.Children.Add(Ui.Ficha(q[0], n.Comando == q[1], delegate { n.Nome = q[0]; n.Comando = q[1]; Montar(true); })); } s.Children.Add(w);
            Nota(s, "Ícone:"); w = new WrapPanel(); w.Margin = new Thickness(4, 0, 0, 0); Botao au = Ui.Ficha("Automático", string.IsNullOrEmpty(n.Icone), delegate { n.Icone = null; Montar(true); }); au.Margin = new Thickness(0, 2, 8, 2); w.Children.Add(au); foreach (string z in Icones.Nomes) { string k = z; Botao i = new Botao(Icones.Traco(k, 18), null, delegate { n.Icone = k; Montar(true); }); i.Width = i.Height = 36; i.Margin = new Thickness(0, 2, 2, 2); i.Ativo = n.Icone == k; w.Children.Add(i); } s.Children.Add(w);
            Acao(s, "img", !string.IsNullOrEmpty(n.Icone) && !Icones.Tem(n.Icone) ? "Usando " + System.IO.Path.GetFileName(n.Icone) : "Usar uma imagem minha", delegate { string i = Arquivo("Ícone do botão"); if (i != null && Icones.Arquivo(i) != null) { n.Icone = i; Montar(true); } }); Chave(s, "Mostrar também no menu da área de trabalho", n.Menu, delegate(bool v) { n.Menu = v; });
            WrapPanel fim = new WrapPanel(); fim.Margin = new Thickness(4, 8, 0, 0); fim.Children.Add(Ui.Ficha("Testar", false, delegate { Bandeja.Rodar(n.Comando); })); fim.Children.Add(Ui.Ficha("Criar botão", true, delegate { if (string.IsNullOrWhiteSpace(n.Comando)) { MessageBox.Show(this, "Escolha o que o botão deve abrir.", Title); return; } if (string.IsNullOrWhiteSpace(n.Nome)) n.Nome = n.Comando; n.Id = Guid.NewGuid().ToString("N").Substring(0, 8); c.Botoes.Add(n); c.BandejaOrdem.Add("meu:" + n.Id); novo = null; barra.Mudou(); })); s.Children.Add(fim);
            if (c.Botoes.Count == 0) return; s = Cartao("Meus botões"); foreach (BotaoMeu z in new List<BotaoMeu>(c.Botoes)) { BotaoMeu k = z; DockPanel d = new DockPanel(); Botao x = Ui.Mini("x", "Apagar", delegate { c.Botoes.Remove(k); c.BandejaOrdem.Remove("meu:" + k.Id); c.Ocultos.Remove("meu:" + k.Id); barra.Mudou(); }), ed = Ui.Mini("pincel", "Mudar", delegate { c.Botoes.Remove(k); c.BandejaOrdem.Remove("meu:" + k.Id); c.Ocultos.Remove("meu:" + k.Id); novo = k; barra.Mudou(); }); DockPanel.SetDock(x, Dock.Right); DockPanel.SetDock(ed, Dock.Right); d.Children.Add(x); d.Children.Add(ed); d.Children.Add(Ui.Linha(Barra.IconeMeu(k, 19), k.Nome, delegate { Bandeja.Rodar(k.Comando); })); s.Children.Add(d); }
        }
        static string[] Tray(string id) { string[] q; if (TRAY.TryGetValue(id, out q) || Bandeja.Extras.TryGetValue(id, out q)) return q; foreach (Vivo v in Tema.C.Vivos) if ("app:" + v.Chave == id) return new[] { v.Nome, "ponto" }; foreach (BotaoMeu b in Tema.C.Botoes) if ("meu:" + b.Id == id) return new[] { b.Nome, Icones.Tem(b.Icone) ? b.Icone : "ponto" }; return null; }

        // ---------- Painel rapido: temas e mascote ----------
        static Botao Miniatura(FrameworkElement g, string nome, bool sel, double larg, Action a)
        {
            StackPanel q = new StackPanel(); Border f = new Border(); f.CornerRadius = new CornerRadius(12); f.BorderThickness = new Thickness(2); f.BorderBrush = Tema.B(sel ? Tema.Ac : Tema.Alto); f.Child = g; q.Children.Add(f); TextBlock t = Ui.Rotulo(nome, 13); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 5, 0, 0); if (sel) t.Foreground = Tema.B(Tema.Ac); q.Children.Add(t);
            Botao b = new Botao(q, null, a); b.Width = larg; b.Padding = new Thickness(4, 5, 4, 5); b.Margin = new Thickness(0, 0, 6, 6); b.CornerRadius = new CornerRadius(14); System.Windows.Automation.AutomationProperties.SetName(b, nome + (sel ? " (em uso)" : "")); return b;
        }
        void PaginaTemasPainel()
        {
            Config c = Tema.C; Action feito = delegate { c.Salvar(); barra.AjustarTopo(true); Montar(true); }; StackPanel s = Cartao("Temas prontos"); WrapPanel w = new WrapPanel(); w.Margin = new Thickness(4, 0, 0, 4);
            w.Children.Add(Miniatura(TemasDoPainel.Mini(0, 0, 126, 72), "Igual à barra", TemasDoPainel.Padrao, 140, delegate { c.TopoTema = c.TopoFundo = 0; feito(); }));
            foreach (string[] z in TemasDoPainel.Prontos) { int t = TemasDoPainel.Tema1(z[1]) + 1, f = int.Parse(z[2]); w.Children.Add(Miniatura(TemasDoPainel.Mini(t, f, 126, 72), z[0], c.TopoTema == t && c.TopoFundo == f, 140, delegate { c.TopoTema = t; c.TopoFundo = f; feito(); })); } s.Children.Add(w); Acao(s, "dash", "Ver o painel agora", delegate { barra.AbrirTopo(); });
            Nota(s, "O tema do painel rápido vale só para ele. A barra, os menus e as outras janelas continuam com o tema geral.");
            s = Cartao("Desenho de fundo"); w = new WrapPanel(); w.Margin = new Thickness(4, 0, 0, 4); for (int i = 0; i < TemasDoPainel.Fundos.Length; i++) { int k = i; w.Children.Add(Miniatura(TemasDoPainel.Mini(c.TopoTema, i, 126, 72), TemasDoPainel.Fundos[i], TemasDoPainel.Fundo == i, 140, delegate { c.TopoFundo = k; feito(); })); } s.Children.Add(w);
            s = Cartao("Cores do painel"); w = new WrapPanel(); w.Margin = new Thickness(4, 0, 0, 0); w.Children.Add(Ui.Ficha("As da barra", c.TopoTema <= 0, delegate { c.TopoTema = 0; feito(); }));
            for (int i = 0; i < Tema.Nomes.Length; i++) { if (i == Tema.MINHAS) continue; int k = i + 1; Paleta p = Tema.Amostra(i); Botao b = Ui.Ficha(Tema.Nomes[i], c.TopoTema == k, delegate { c.TopoTema = k; feito(); }); UIElement txt = b.Child; b.Child = null; StackPanel q = Fila(); Border o = new Border(); o.Width = o.Height = 16; o.CornerRadius = new CornerRadius(8); o.Background = Tema.B(p.Ac); o.BorderBrush = Tema.B(p.Fundo); o.BorderThickness = new Thickness(3); o.Margin = new Thickness(12, 0, -6, 0); o.VerticalAlignment = VerticalAlignment.Center; q.Children.Add(o); q.Children.Add(txt); b.Child = q; w.Children.Add(b); } s.Children.Add(w);
        }
        void PaginaMascote()
        {
            Config c = Tema.C; Action feito = delegate { c.Salvar(); barra.AjustarTopo(true); Montar(true); }; StackPanel s = Cartao("Quem dança com a música"); WrapPanel w = new WrapPanel(); w.Margin = new Thickness(4, 0, 0, 4); bool meu = !string.IsNullOrEmpty(c.Boneco); string atual = string.IsNullOrEmpty(c.Mascote) ? "capivara" : c.Mascote;
            foreach (string[] z in Mascotes.Todos)
            {
                string id = z[0]; FrameworkElement m = Mascotes.Novo(id); m.Width = 112; m.Height = 104; m.Margin = new Thickness(7, 14, 7, 6); Botao b = Miniatura(m, z[1], !meu && atual == id, 140, delegate { c.Mascote = id; c.Boneco = null; feito(); });
                // com o mouse em cima, ele mostra como danca
                DispatcherTimer t = null; b.MouseEnter += delegate { if (t != null) return; System.Diagnostics.Stopwatch r = System.Diagnostics.Stopwatch.StartNew(); t = new DispatcherTimer(DispatcherPriority.Render); t.Interval = TimeSpan.FromMilliseconds(33); t.Tick += delegate { ((IDanca)m).Quadro(r.Elapsed.TotalSeconds + .01, .6, true); }; t.Start(); }; Action para = delegate { if (t == null) return; t.Stop(); t = null; ((IDanca)m).Quadro(0, 0, false); }; b.MouseLeave += delegate { para(); }; b.Unloaded += delegate { para(); }; w.Children.Add(b);
            }
            s.Children.Add(w); Nota(s, "Passe o mouse em cima para ver a dança de cada um. No painel, ele dança no ritmo do volume enquanto a música toca.");
            s = Cartao("Um mascote seu"); if (meu) Aviso(s, "Usando " + System.IO.Path.GetFileName(c.Boneco)); Acao(s, "img", "Usar um GIF ou imagem minha", delegate { Microsoft.Win32.OpenFileDialog d = new Microsoft.Win32.OpenFileDialog(); d.Filter = "GIF e imagens|*.gif;*.png;*.jpg;*.jpeg"; if (d.ShowDialog(this) == true) { c.Boneco = d.FileName; feito(); } }); if (meu) Acao(s, "redo", "Voltar ao mascote desenhado", delegate { c.Boneco = null; feito(); });
        }

        void ServicoMidia()
        {
            int e = Midia.Servico(); StackPanel s = Cartao("Música"); Nota(s, "Mostra só música: do Spotify, Deezer, TIDAL, Apple Music, AIMP e outros programas, e de sites como YouTube Music, Spotify, SoundCloud e músicas no YouTube. Vídeos comuns, chamadas e outros sons ficam de fora.");
            Chave(s, "Reconhecer a música pelo som nos vídeos do YouTube", !Tema.C.SomFora, delegate(bool v) { Tema.C.SomFora = !v; Tema.C.Salvar(); }); Nota(s, "Quando nem o título nem o YouTube dizem que é música, a barra ouve alguns segundos do som que sai do navegador e decide pelo ritmo e pelas notas. Leva uns 20 a 30 segundos, só acontece com o painel aberto ou com o widget de música na tela, e só quando nenhum outro programa está com som. Nada é gravado nem enviado, e o microfone não é usado.");
            Chave(s, "Confirmar músicas e buscar capas na internet", Tema.C.MusicaWeb, delegate(bool v) { Tema.C.MusicaWeb = v; Tema.C.Salvar(); }); Nota(s, "O título de um vídeo do YouTube é procurado no próprio YouTube, que diz se ele é da categoria Música. A capa e o álbum vêm do catálogo público do iTunes. Desligado, só aparece o que dá para reconhecer sem internet, e sem capa.");
            if (e == 4)
            {
                Aviso(s, "O serviço de mídia do Windows está desligado neste PC. Sem ele, a barra descobre a música pelo título da aba, sem capa nem tempo.");
                Acao(s, "music", "Ligar o serviço (pede permissão de administrador)", delegate { try { ProcessStartInfo p = new ProcessStartInfo(Sistema.Do("reg.exe"), "add HKLM\\SYSTEM\\CurrentControlSet\\Services\\NPSMSvc /v Start /t REG_DWORD /d 3 /f"); p.Verb = "runas"; p.UseShellExecute = true; p.WindowStyle = ProcessWindowStyle.Hidden; using (Process q = Process.Start(p)) if (q != null) q.WaitForExit(8000); Montar(true); MessageBox.Show(this, Midia.Servico() == 4 ? "O Windows não deixou mudar o serviço." : "Pronto. Reinicie o PC para a capa e os controles aparecerem.", Title); } catch (System.ComponentModel.Win32Exception) { } });
            }
            else if (e == -1) Aviso(s, "Este Windows não tem o serviço de mídia. A barra descobre a música pelo título da aba, e pausar, voltar e avançar apertam o botão da própria página. O tempo da música não aparece."); else if (Midia.Falta) Aviso(s, "O serviço de mídia do Windows não respondeu. Por enquanto a barra usa o título da aba, sem o tempo da música. Se o serviço foi ligado agora, reinicie o PC.");
        }
    }
}
