// ESTE ARQUIVO E SEU. As proximas versoes da barra nunca vao substitui-lo.
// Escreva aqui em C# e use Configuracoes > Avancado > Recompilar para ver o resultado.
//
// Coisas uteis:
//   Tema.Ac, Tema.Fundo, Tema.Tinta ............ cores em uso
//   Ui.Texto("oi", 15, Tema.Tinta, true) ....... um texto
//   Icones.Traco("sol", 19) .................... um icone desenhado
//   new Botao(conteudo, "dica", delegate { }) .. um botao com animacao
//   Apps.Uri("https://...") .................... abre um endereco ou programa
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BarraLateral
{
    public static class Personalizado
    {
        // Chamado sempre que a barra e montada. "itens" sao os blocos, na ordem da tela.
        public static void AoMontarBarra(Barra barra, Panel itens)
        {
            // Exemplo: tire as barras do comeco da linha abaixo para inclinar todos os textos
            // itens.SetValue(System.Windows.Documents.TextElement.FontStyleProperty, FontStyles.Italic);
        }

        // Chamado quando um painel (menu, volume, calendario...) acaba de ser montado.
        public static void AoMontarPainel(Panel conteudo) { }

        // Chamado depois que as cores do tema sao calculadas. Da para trocar qualquer uma.
        public static void AoAplicarTema()
        {
            // Tema.Ac = Tema.Cor("#ff00aa");
        }

        // Botoes extras no menu da area de trabalho: nome, icone e o que fazer.
        public static void AoMontarMenu(List<Opcao> opcoes)
        {
            // opcoes.Add(new Opcao("Meu site", "globe", delegate { Apps.Uri("https://example.com"); }));
        }
    }
}
