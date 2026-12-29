<div align="center">

<img src="imagens/capa.jpg" alt="Celestia Bar: uma área de trabalho com a barra, relógio, clima, música e calendário" width="100%">

<br><br>

**[⬇️ Baixar](https://github.com/Kis4/Celestia-Bar/releases/latest)** · [Recursos](#recursos) · [Instalar](#instalar) · [Atalhos](#atalhos) · [Se algo der errado](#se-algo-der-errado) · [Privacidade](#privacidade)

</div>

A Celestia Bar é uma barra nova para o Windows 10 e 11. Ela fica no lugar da barra de tarefas e vem com painel rápido, busca, widgets, temas e um explorador de arquivos. É grátis, o código está todo aqui e ela não altera nenhum arquivo do Windows.

## Recursos

- **Painel rápido:** calendário, clima, música, notícias e o uso do PC, no alto da tela.
- **Busca:** programas, arquivos, contas e a web com `Ctrl` + `Espaço`.
- **Temas:** 49 prontos, ou as cores do seu papel de parede. Claro ou escuro.
- **Bordas:** a moldura da tela acompanha o mouse, muda de cor e tem 11 estilos.
- **Widgets:** 20 para a área de trabalho, como relógio, música, tarefas e fase da lua.
- **Notificações:** os avisos do Windows no visual da barra, com 18 temas e som próprio.
- **Atalhos:** troque as teclas ou crie os seus.
- **Wallpaper Engine:** funciona junto, inclusive na tela de login.
- **Leve:** nos nossos testes, usa menos de 150 MB de memória.

![O painel rápido aberto sobre um fundo abstrato roxo e rosa](imagens/painel.jpg)

<div align="center"><img src="imagens/painel.gif" alt="O mouse desliza no alto da tela e o painel rápido desce" width="720"></div>

![Seis áreas de trabalho com temas, bordas e posições da barra diferentes](imagens/temas.jpg)

![O programa de configurações](imagens/configuracoes.jpg)

![O explorador de arquivos, com abas e painel de detalhes](imagens/explorador.jpg)

![Os 11 mascotes que dançam quando toca música](imagens/mascotes.jpg)

![Mais seis áreas de trabalho, com widgets, painel e notificações](imagens/temas-2.jpg)

## Instalar

Você precisa do Windows 10 ou 11 de 64 bits. Não precisa ser administrador.

1. Baixe o **[CelestiaBar-Instalador.exe](https://github.com/Kis4/Celestia-Bar/releases/latest/download/CelestiaBar-Instalador.exe)**.
2. Abra, veja se as opções estão do seu gosto e clique em **Instalar**.
3. A barra aparece e mostra uma demonstração rápida. Escolha um visual e pronto.

A opção **Remover a barra antiga do Windows** já vem marcada. Ela só esconde a barra antiga: se a Celestia Bar fechar, a do Windows volta sozinha.

> [!NOTE]
> O instalador ainda não tem assinatura digital, que é paga. Por isso o Windows pode mostrar uma tela azul dizendo que não conhece o programa. Se você baixou desta página, clique em **Mais informações** e depois em **Executar assim mesmo**. Para conferir o arquivo, compare com o `SHA256SUMS.txt` que fica junto dele.

**Para atualizar**, clique no botão que aparece na barra quando sai uma versão nova. Suas configurações continuam como estão.

**Para remover**, abra a lista de aplicativos do Windows, procure por Celestia Bar e clique em **Desinstalar**. Tudo volta a ser como era.

## Atalhos

| Quero | Como faz |
|---|---|
| Abrir as configurações | Botão direito na barra, ou na área de trabalho e em **Configurações da barra** |
| Abrir o painel rápido | Deslize o mouse no alto da tela até o meio |
| Ver meus programas | Tecla `Windows` ou o primeiro ícone da barra |
| Buscar qualquer coisa | `Ctrl` + `Espaço` |
| Trocar de janela | `Alt` + `Tab` ou `Win` + `Tab` |
| Fixar um programa | Arraste o ícone dele na barra, ou clique no `+` |
| Ver os programas em segundo plano | Clique na setinha da barra |
| Mostrar a área de trabalho | Clique no ponto do fim da barra |
| Abrir o menu antigo da área de trabalho | `Shift` + botão direito |

As teclas podem ser trocadas em **Configurações → Atalhos**.

<div align="center"><img src="imagens/configurar.gif" alt="Botão direito na área de trabalho abrindo o programa de configurações" width="720"></div>

<div align="center"><img src="imagens/programas.gif" alt="Abrindo a lista de programas e a busca" width="720"></div>

## Extras que vêm desligados

<details>
<summary><b>Explorador de arquivos no lugar do original</b></summary>
<br>

Abra **Configurações → Explorador** e ligue **Abrir no lugar do original**. Arquivo `.zip` abre direto. Para `.rar` e `.7z`, você precisa ter o WinRAR ou o 7-Zip. Se não gostar, é só desligar a mesma opção.

</details>

<details>
<summary><b>Tela de login própria</b> (leia antes de ligar)</summary>
<br>

![A tela de login](imagens/login.jpg)

> [!WARNING]
> Esta tela é mais bonita, mas **protege menos que a do Windows**. Para ela aparecer ao ligar o PC, o Windows passa a entrar sozinho na sua conta e guarda a sua senha cifrada no computador. Quem for administrador do PC consegue ler essa senha. Use só no seu PC de casa.

**Para usar só ao bloquear pela barra,** abra **Configurações → Tela de login**, escolha como desbloquear e teste em **Ver em tela cheia**. O `Win` + `L` continua abrindo a tela do Windows.

**Para usar também ao ligar o PC,** faça antes a parte de cima e confirme que você consegue entrar. Depois:

1. Em **Configurações → Tela de login**, clique em **Pôr esta tela no lugar da do Windows**.
2. Aceite o pedido de administrador, leia o aviso, digite `S` e aperte `Enter`.
3. Na janela **Contas de Usuário**, clique na sua conta e desmarque "Os usuários devem digitar um nome de usuário e uma senha para usar este computador". Clique em **OK** e digite a senha da conta. É a senha, não o PIN.
4. Reinicie o PC.

Para voltar atrás, clique em **Voltar para a tela do Windows**, na mesma página. Se ficar preso na tela, clique em **Entrar pelo Windows**.

</details>

## Se algo der errado

**O Windows ou o antivírus reclamou.** O programa ainda é pouco conhecido e não tem assinatura digital. Confira se você baixou daqui. Se o seu antivírus bloquear mesmo assim, abra uma [Issue](https://github.com/Kis4/Celestia-Bar/issues) dizendo qual é, para eu mandar o arquivo para análise.

**Quero a barra do Windows de volta.** Vá em **Configurações → Início → Barra do Windows** e desligue **Esconder a barra do Windows**.

**Faltam ícones da setinha no Windows 11.** Nas versões mais novas do 11, o Windows não deixa outros programas lerem esses ícones. O suporte ao 11 é mais recente e foi menos testado.

**Achei um erro.** Abra uma [Issue](https://github.com/Kis4/Celestia-Bar/issues) e conte o que aconteceu. Se puder, mande junto o `registros\erros.txt` da pasta do programa. Dê uma olhada nele antes, porque pode ter nomes de pastas suas.

## Privacidade

Você não cria conta e a barra não coleta nada. As configurações ficam só no seu PC. A internet é usada para buscar:

- versões novas, nesta página do GitHub
- clima, no [Open-Meteo](https://open-meteo.com), com a cidade que você escolher
- notícias, no Google Notícias e no G1
- capas e nomes de músicas, no Apple iTunes e no YouTube, com o título do que está tocando
- ícones de sites e as pesquisas que você fizer, no Google

## Para quem programa

O programa é todo em C#, sem nada para instalar: ele é montado pelo compilador que já vem com o Windows. Para montar tudo a partir do código, abra o PowerShell na pasta do projeto e rode:

```powershell
powershell -ExecutionPolicy Bypass -File instalador\montar.ps1
```

O instalador e a versão portátil saem na pasta `saida`. As suas mudanças podem ficar em `codigo\Personalizado.cs`, que as atualizações nunca trocam.

## Licença

[GPL 3](LICENSE). Pode usar, mudar e passar para frente. Se distribuir uma versão modificada, ela precisa continuar com o código aberto e com a mesma licença. A fonte [Rubik](https://github.com/googlefonts/rubik) usa a licença SIL Open Font 1.1.
