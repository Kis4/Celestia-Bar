// O que mudou em cada versao, com a data e a hora em que ela saiu. A mais nova vem primeiro.
// Uma linha curta por mudanca, escrita para quem usa. As mais importantes vem primeiro: so elas aparecem com a lista fechada.
// O numero no fim leva a pagina das configuracoes (ver NOMES em Configuracoes.cs)
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BarraLateral
{
    public sealed class Nota
    {
        public readonly int Tipo, Pagina; public readonly string Texto; public bool Mascotes;
        Nota(int tipo, string texto, int pagina) { Tipo = tipo; Texto = texto; Pagina = pagina; }
        public static readonly string[] Tipos = { "Novo", "Melhor", "Corrigido" };
        public static Nota Novo(string texto, int pagina = -1) { return new Nota(0, texto, pagina); }
        public static Nota Melhor(string texto, int pagina = -1) { return new Nota(1, texto, pagina); }
        public static Nota Certo(string texto, int pagina = -1) { return new Nota(2, texto, pagina); }

        public Nota ComMascotes() { Mascotes = true; return this; }

        // A foto da turma toda dancando, feita na hora com os proprios desenhos: nao ocupa arquivo e acompanha o tema
        static WeakReference foto; static Color corDaFoto;
        static BitmapSource Fotografar()
        {
            UniformGrid g = new UniformGrid(); g.Columns = 6; foreach (string[] m in BarraLateral.Mascotes.Todos) { FrameworkElement f = BarraLateral.Mascotes.Novo(m[0]); f.Width = 230; f.Height = 212; f.Margin = new Thickness(10, 34, 10, 6); IDanca d = f as IDanca; if (d != null) for (double q = .04; q < 1.3; q += .04) d.Quadro(q, .6, true); g.Children.Add(f); }
            g.Measure(new Size(1500, 520)); g.Arrange(new Rect(0, 0, 1500, 520)); g.UpdateLayout();
            DrawingVisual v = new DrawingVisual(); using (DrawingContext c = v.RenderOpen()) c.DrawRectangle(new VisualBrush(g), null, new Rect(0, 0, 840, 291)); RenderTargetBitmap b = new RenderTargetBitmap(840, 291, 96, 96, PixelFormats.Pbgra32); b.Render(v); b.Freeze(); return b;
        }
        public static FrameworkElement Turma()
        {
            BitmapSource b = foto == null || corDaFoto != Tema.Ac ? null : foto.Target as BitmapSource; if (b == null) { b = Fotografar(); foto = new WeakReference(b); corDaFoto = Tema.Ac; }
            Image i = new Image(); i.Source = b; i.Stretch = Stretch.Uniform; i.MaxWidth = 340; i.HorizontalAlignment = HorizontalAlignment.Left; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality);
            Border m1 = new Border(); m1.CornerRadius = new CornerRadius(14); m1.Background = Tema.B(Tema.Fundo); m1.Padding = new Thickness(10, 4, 10, 8); m1.Margin = new Thickness(0, 8, 0, 4); m1.HorizontalAlignment = HorizontalAlignment.Left; m1.Child = i; return m1;
        }
    }

    public sealed class NotaVersao
    {
        public readonly string Versao, Quando, Resumo; public readonly Nota[] Mudancas;
        public NotaVersao(string versao, string quando, string resumo, params Nota[] mudancas) { Versao = versao; Quando = quando; Resumo = resumo; Mudancas = mudancas; }

        public static readonly NotaVersao[] Todas =
        {
            new NotaVersao("11.8", "30/12/2026 às 22:04", "Fotos e vídeos na área de trabalho, janelas animadas e muito mais para mudar.",
                Nota.Novo("Widget de foto passa uma pasta inteira", 10),
                Nota.Novo("Widget de vídeo e GIF", 10),
                Nota.Novo("Animações ao abrir, fechar e mover janelas", 32),
                Nota.Novo("18 outros widgets, com cor, curva e giro", 10),
                Nota.Novo("Papel de parede que troca sozinho, com efeitos", 2),
                Nota.Novo("Fundo, contorno e pílulas da barra do seu jeito", 3),
                Nota.Novo("Botão direito com medidas, animação e linhas à escolha", 25),
                Nota.Novo("Dois cliques no vazio escondem os ícones", 25),
                Nota.Novo("Segundos e 12 horas no relógio da barra", 3),
                Nota.Certo("As configurações não voltam ao topo ao adicionar um widget", 10),
                Nota.Certo("Adicionar ou remover um widget não reinicia os outros", 10)),
            new NotaVersao("11.7", "29/12/2026 às 14:54", "Instalador novo, demonstração na primeira vez e uma revisão completa.",
                Nota.Novo("Instalador simples, sem janela preta"),
                Nota.Novo("Demonstração com visuais para escolher", 0),
                Nota.Certo("Barra e bordas voltam sempre ao sair da tela cheia", 7),
                Nota.Melhor("A barra usa bem menos memória"),
                Nota.Melhor("Os arquivos .bat viraram botões nas configurações"),
                Nota.Melhor("Arquivos extraídos da internet passam pelo aviso do Windows", 8),
                Nota.Melhor("A espera do PIN errado não zera mais", 11),
                Nota.Melhor("Senha escondida ao extrair arquivos", 8),
                Nota.Melhor("O PC não entra sozinho em Wi-Fi sem senha"),
                Nota.Certo("Jogos em janela sem borda são reconhecidos"),
                Nota.Certo("Ícones não somem quando o explorador reinicia"),
                Nota.Certo("Atalhos não param com o PC ocupado", 31),
                Nota.Certo("O timer de foco não zera ao trocar o tema", 10),
                Nota.Certo("O widget de nota guarda até a última letra", 10)),
            new NotaVersao("11.6", "28/12/2026 às 21:23", "Notificações, atalhos e um explorador mais completo.",
                Nota.Novo("Notificações no visual da barra, com 18 temas", 30),
                Nota.Novo("Sons de notificação com volume", 30),
                Nota.Novo("Página para mudar e criar atalhos", 31),
                Nota.Novo("Desfazer, detalhes e busca com filtros no explorador", 8),
                Nota.Novo("Ícones da setinha mudam na hora, como o do Discord", 20),
                Nota.Novo("Arraste ícones da setinha para a barra", 20),
                Nota.Novo("Widgets por cima da barra", 10),
                Nota.Novo("Lixeira, Recentes e Rede no explorador", 8),
                Nota.Melhor("Botão direito mais completo no explorador", 8),
                Nota.Certo("Wallpaper Engine ao ligar e desligar o PC", 2),
                Nota.Certo("Wallpaper Engine na tela de login", 11)),
            new NotaVersao("11.5", "28/12/2026 às 13:34", "Mais opções de visual e uma barra mais estável.",
                Nota.Novo("11 mascotes que dançam com a música", 28).ComMascotes(),
                Nota.Novo("10 widgets novos", 10),
                Nota.Novo("57 ícones para o botão do menu", 29),
                Nota.Novo("30 temas novos, e temas só do painel", 1),
                Nota.Novo("11 estilos de borda e 6 animações", 7),
                Nota.Novo("Transparência das configurações e do botão direito", 25),
                Nota.Melhor("Configurações mais organizadas"),
                Nota.Melhor("A barra ouve se o vídeo é música", 22),
                Nota.Melhor("Aparece mais rápido ao ligar o PC"),
                Nota.Certo("Clique na miniatura abre o programa certo", 5),
                Nota.Certo("Botão de atualizar mais seguro", 0),
                Nota.Certo("Wallpaper Engine volta a se mexer", 2),
                Nota.Certo("Cantos arredondados nas janelas maximizadas", 23)),
            new NotaVersao("11.4", "27/12/2026 às 21:01", "Wallpaper Engine e widgets que não somem.",
                Nota.Novo("Wallpaper Engine na tela de login", 11),
                Nota.Novo("Notas da atualização"),
                Nota.Melhor("Fechar programas pesados pela miniatura", 5),
                Nota.Certo("Widgets não somem mais", 10),
                Nota.Certo("Papel de parede animado não some mais", 2)),
            new NotaVersao("11.3", "27/12/2026 às 16:57", "Segundo plano na barra e explorador novo.",
                Nota.Novo("Setinha com os aplicativos em segundo plano", 20),
                Nota.Novo("Arraste um programa para fixar"),
                Nota.Novo("Explorador que abre .zip, .rar e fotos", 8),
                Nota.Melhor("Miniaturas com a última imagem do programa", 5),
                Nota.Certo("Configurações não voltam mais sozinhas")),
            new NotaVersao("11.2", "27/12/2026 às 16:11", "Atualizações encontradas mais cedo.",
                Nota.Melhor("Procura versão nova ao abrir as configurações")),
            new NotaVersao("11.1", "27/12/2026 às 13:38", "A barra chega ao Windows 11.",
                Nota.Novo("Funciona no Windows 11"),
                Nota.Novo("Pesquisa nas configurações"),
                Nota.Novo("Atualização com um clique"))
        };
    }
}
