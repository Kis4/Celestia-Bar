// O que mudou em cada versao, com a data e a hora em que ela saiu. A mais nova vem primeiro.
using System.Collections.Generic;

namespace BarraLateral
{
    public sealed class NotaVersao
    {
        public readonly string Versao, Quando; public readonly string[] Mudancas;
        public NotaVersao(string versao, string quando, params string[] mudancas) { Versao = versao; Quando = quando; Mudancas = mudancas; }

        public static readonly NotaVersao[] Todas =
        {
            new NotaVersao("11.4", "27/12/2026 às 21:01",
                "Wallpaper Engine: o papel animado não some mais quando ele troca de imagem, e os cantos das janelas acompanham a animação.",
                "Tela de login: o fundo pode ser o papel animado do Wallpaper Engine.",
                "Widgets: não ficam mais escondidos ao voltar para a área de trabalho.",
                "Prévias: o X acompanha o fechamento dos programas pesados e oferece forçar quando eles não respondem.",
                "Configurações reorganizadas por assunto, com um menu dividido em grupos.",
                "Notas da atualização na página Geral.",
                "Pasta do programa mais organizada. Suas configurações continuam como estavam."),
            new NotaVersao("11.3", "27/12/2026 às 16:57",
                "Setinha na barra com os aplicativos em segundo plano.",
                "Arrastar o ícone de um programa aberto fixa ele na barra.",
                "Explorador novo com página própria: extrai arquivos, muda o tamanho das pastas e mostra fotos.",
                "Prévias mostram a última imagem do programa, e o atalho da busca pode ficar desligado em tela cheia.",
                "Correções na escolha de cores, nas barrinhas e na rolagem das configurações.",
                "Menos memória usada."),
            new NotaVersao("11.2", "27/12/2026 às 16:11",
                "A procura por versões novas também acontece ao abrir as configurações."),
            new NotaVersao("11.1", "27/12/2026 às 13:38",
                "Funciona no Windows 11.",
                "Pesquisa dentro das configurações.",
                "Recebe versões novas sozinha.")
        };
    }
}
