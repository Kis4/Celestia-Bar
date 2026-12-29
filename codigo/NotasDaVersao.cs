// O que mudou em cada versao, com a data e a hora em que ela saiu. A mais nova vem primeiro.
// Escreva para quem usa: o titulo diz o que e, o texto diz o que muda no dia a dia, sem palavra tecnica.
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
        public readonly int Tipo, Pagina; public readonly string Titulo, Texto; public bool Mascotes;
        Nota(int tipo, string titulo, string texto, int pagina) { Tipo = tipo; Titulo = titulo; Texto = texto; Pagina = pagina; }
        public static readonly string[] Tipos = { "Novidades", "Melhorias", "Problemas resolvidos" };
        public static Nota Novo(string titulo, string texto, int pagina = -1) { return new Nota(0, titulo, texto, pagina); }
        public static Nota Melhor(string titulo, string texto, int pagina = -1) { return new Nota(1, titulo, texto, pagina); }
        public static Nota Certo(string titulo, string texto, int pagina = -1) { return new Nota(2, titulo, texto, pagina); }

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
            Image i = new Image(); i.Source = b; i.Stretch = Stretch.Uniform; i.MaxWidth = 560; i.HorizontalAlignment = HorizontalAlignment.Left; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality);
            Border m1 = new Border(); m1.CornerRadius = new CornerRadius(14); m1.Background = Tema.B(Tema.Fundo); m1.Padding = new Thickness(10, 4, 10, 8); m1.Margin = new Thickness(0, 8, 0, 4); m1.HorizontalAlignment = HorizontalAlignment.Left; m1.Child = i; return m1;
        }
    }

    public sealed class NotaVersao
    {
        public readonly string Versao, Quando, Resumo; public readonly Nota[] Mudancas;
        public NotaVersao(string versao, string quando, string resumo, params Nota[] mudancas) { Versao = versao; Quando = quando; Resumo = resumo; Mudancas = mudancas; }

        public static readonly NotaVersao[] Todas =
        {
            new NotaVersao("11.6", "28/12/2026 às 21:23", "Notificações no visual da barra, atalhos do seu jeito e um explorador de arquivos muito mais completo.",
                Nota.Novo("Notificações no visual da barra", "Os avisos do Windows aparecem no estilo da Celestia Bar. São 18 temas, com transparência, tamanho e canto da tela à sua escolha.", 30),
                Nota.Novo("Sons de notificação", "Piano, Bolha, Marimba, Suave, Passarinho, o do próprio Windows ou um arquivo seu. Tem controle de volume e dá para deixar mudo.", 30),
                Nota.Novo("Página de atalhos", "Mude as teclas do Alt+Tab, do Win+Tab e dos outros atalhos da barra, ou crie os seus para abrir programas, controlar o som, mexer nas janelas e muito mais.", 31),
                Nota.Novo("Ícones que mudam na hora", "Os ícones dos programas da setinha agora acompanham o programa. O do Discord, por exemplo, acende quando você fala.", 20),
                Nota.Novo("Arraste ícones para a barra", "Puxe um ícone da setinha ou da barra do Windows e solte na Celestia Bar. Ele fica lá, sempre à vista.", 20),
                Nota.Novo("Widgets por cima da barra", "Com a opção ligada, você arrasta um widget para cima da barra e ele fica lá.", 10),
                Nota.Novo("Desfazer no explorador", "Ctrl+Z volta atrás quando você move, copia, renomeia ou exclui um arquivo por engano. Ctrl+Y refaz.", 8),
                Nota.Novo("Painel de detalhes", "Mostra a imagem, o começo do texto, o tamanho da pasta e as datas do que estiver selecionado. Abre com Alt+P.", 8),
                Nota.Novo("Lixeira, Recentes e Rede", "Agora ficam no lado esquerdo do explorador. Dá para restaurar arquivos e esvaziar a Lixeira por ali.", 8),
                Nota.Novo("Mais jeitos de organizar", "Agrupe por tipo, data, tamanho ou letra, selecione arrastando o mouse e clique no nome da coluna para ordenar.", 8),
                Nota.Novo("Busca com filtros", "Procure só imagens, vídeos ou documentos, pela data ou pelo tamanho. O botão fica ao lado da busca.", 8),
                Nota.Melhor("Menu do botão direito no explorador", "Compactar em .zip, renomear vários de uma vez, copiar para outra pasta, girar fotos, imprimir e criar atalhos. Em Mais opções abre o menu completo do Windows.", 8),
                Nota.Melhor("Transparência mais fácil de achar", "A do painel agora também está na página Painel rápido, e a da barra na página Barra.", 4),
                Nota.Certo("Wallpaper Engine ao ligar e desligar o PC", "A imagem comum aparecia no lugar da animada. Com a opção ligada, a barra deixa ali um quadro do seu papel de parede animado.", 2),
                Nota.Certo("Wallpaper Engine na tela de login", "Ao ligar o PC, o fundo começa com um quadro da animação e passa a se mexer quando o Wallpaper Engine abre.", 11)),
            new NotaVersao("11.5", "28/12/2026 às 13:34", "Uma versão para deixar a barra estável e com muito mais opções de visual.",
                Nota.Novo("11 mascotes para dançar com você", "Gato, panda, raposa, coelho, pinguim, sapo, robô, fantasma, polvo e dino chegaram para acompanhar a capivara. O que você escolher dança no painel quando toca música.", 28).ComMascotes(),
                Nota.Novo("10 widgets novos", "Mascote, disco de música, tarefas, notícias, internet, espaço nos discos, relógio mundial, progresso do ano, saudação e fase da lua. Todos ficam na área de trabalho.", 10),
                Nota.Novo("57 ícones para o botão do menu", "Marcas do Windows, do Linux e desenhos modernos. Dá para mudar a cor, o fundo, o tamanho e o que acontece ao passar o mouse.", 29),
                Nota.Novo("30 temas novos", "Mais combinações de cores prontas para a barra inteira.", 1),
                Nota.Novo("Temas só para o painel rápido", "O painel pode ter cores e desenho de fundo diferentes do resto da barra.", 27),
                Nota.Novo("Mais bordas", "Agora são 11 estilos para a moldura da tela, com linha acesa, degradê e arco-íris.", 7),
                Nota.Novo("Mais animações", "6 jeitos diferentes de a barra e os painéis se mexerem.", 6),
                Nota.Novo("Transparência à sua escolha", "O menu do botão direito e esta janela têm cada um o seu controle. O desta janela fica aqui na página Início.", 25),
                Nota.Melhor("Configurações mais fáceis", "Cada assunto tem uma linha no menu da esquerda e abas no alto. As explicações ficam no botão \"?\"."),
                Nota.Melhor("Balão de texto opcional", "Dá para desligar o nome que aparece ao passar o mouse nos itens da barra.", 12),
                Nota.Melhor("Músicas do YouTube", "A barra ouve o som do vídeo para saber se é música, mesmo quando o título não diz. Nada é gravado nem enviado.", 22),
                Nota.Melhor("Computador ligando", "A barra aparece mais rápido e a do Windows some mais cedo."),
                Nota.Certo("Clique na miniatura do programa", "Às vezes o clique não abria nada, abria o programa vizinho, ou a janela voltava menor e mostrava outro programa atrás. Agora abre o programa certo, do tamanho que ele estava.", 5),
                Nota.Certo("Botão de atualizar", "Se a internet falhar no meio ou uma versão vier com defeito, a barra tenta de novo e fica na versão que funciona.", 0),
                Nota.Certo("A barra volta sozinha", "Se ela fechar por causa de um erro, abre de novo em seguida."),
                Nota.Certo("Wallpaper Engine parado", "Depois de muito tempo com uma janela maximizada, o papel de parede não voltava a se mexer. Agora a barra percebe e pede para ele continuar.", 2),
                Nota.Certo("Setinha dos aplicativos escondidos", "Ela abre na hora e mostra também os programas que acabaram de abrir.", 20),
                Nota.Certo("Música que não aparecia", "O widget de música se perdia com várias abas abertas no Firefox. Agora ele encontra a aba que está tocando."),
                Nota.Certo("Espaço das janelas", "Mostrar a barra do Windows empurrava as janelas, e elas não voltavam mais."),
                Nota.Certo("Cantos arredondados", "Voltaram a funcionar nas janelas maximizadas.", 23),
                Nota.Certo("Botões que não funcionavam depois de atualizar", "Não é mais preciso reiniciar a barra na mão depois de uma atualização.")),
            new NotaVersao("11.4", "27/12/2026 às 21:01", "Melhor convivência com o Wallpaper Engine e widgets que não somem.",
                Nota.Novo("Wallpaper Engine na tela de login", "O fundo da tela que pede a senha pode ser o seu papel de parede animado.", 11),
                Nota.Novo("Notas da atualização", "Esta lista, com a data e a hora de cada versão."),
                Nota.Melhor("Fechar programas pesados pela miniatura", "O X mostra que o programa está fechando. Se ele travar, aparece a opção de forçar.", 5),
                Nota.Melhor("Pasta do programa organizada", "Os arquivos ganharam nomes mais claros. Suas configurações continuam iguais."),
                Nota.Certo("Papel de parede animado", "Ele sumia quando o Wallpaper Engine trocava de imagem.", 2),
                Nota.Certo("Widgets que sumiam", "Eles desapareciam quando você voltava para a área de trabalho.", 10)),
            new NotaVersao("11.3", "27/12/2026 às 16:57", "Aplicativos em segundo plano na barra e um explorador de arquivos mais completo.",
                Nota.Novo("Setinha na barra", "Mostra os aplicativos que estão abertos em segundo plano, como no Windows.", 20),
                Nota.Novo("Arrastar para fixar", "Arraste o ícone de um programa aberto e ele fica preso na barra."),
                Nota.Novo("Explorador de arquivos", "Abre arquivos compactados, mostra suas fotos e deixa mudar o tamanho das pastas. É opcional.", 8),
                Nota.Melhor("Miniaturas", "Mostram a última imagem do programa, mesmo minimizado.", 5),
                Nota.Melhor("Atalho da busca em jogos", "O Ctrl + Espaço pode ficar desligado em tela cheia.", 13),
                Nota.Melhor("Menos memória", "A barra ficou mais leve."),
                Nota.Certo("Configurações que voltavam sozinhas", "As cores escolhidas, as barrinhas e a posição da página não se perdem mais.")),
            new NotaVersao("11.2", "27/12/2026 às 16:11", "Atualizações encontradas mais cedo.",
                Nota.Melhor("Procurar versão nova", "A barra também procura quando você abre as configurações.")),
            new NotaVersao("11.1", "27/12/2026 às 13:38", "A barra chega ao Windows 11.",
                Nota.Novo("Windows 11", "A barra funciona nele também."),
                Nota.Novo("Pesquisa nas configurações", "Digite o que procura e vá direto para a opção."),
                Nota.Novo("Atualização automática", "A barra avisa quando sai uma versão nova e atualiza com um clique."))
        };
    }
}
