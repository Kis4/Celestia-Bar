# Celestia Bar

A Celestia Bar é uma barra para usar no lugar da barra de tarefas do Windows 10 e 11. Ela vem com busca, painéis, widgets e um programa de configurações para você deixar tudo com a sua cara.

Ela é grátis e o código está todo aqui. Você baixa a pasta, abre um arquivo e o próprio Windows monta o programa no seu PC. Ela não altera nenhum arquivo do sistema.

![A barra na área de trabalho](imagens/barra.jpg)

**Ir direto para:** [Instalar](#instalar) · [Usar no dia a dia](#usar-no-dia-a-dia) · [Esconder a barra do Windows](#esconder-a-barra-do-windows) · [Atualizar](#atualizar) · [Remover](#remover) · [Problemas comuns](#problemas-comuns)

## O que ela tem

- Barra em qualquer lado da tela, com os ícones na ordem que você quiser.
- Busca de programas, arquivos e contas com `Ctrl` + `Espaço`.
- Prévia das janelas quando você passa o mouse no ícone.
- 20 widgets para a área de trabalho, como relógio, clima, música, calendário, tarefas, notícias, relógio mundial e fase da lua.
- As notificações do Windows no visual da barra, com 18 temas e alguns sons para escolher.
- Atalhos de teclado que você muda e cria do seu jeito.
- 11 mascotes que dançam quando toca música.
- 57 ícones para o botão do menu, com marcas do Windows, do Linux e desenhos modernos.
- Temas, cores, bordas e animações para mexer à vontade.
- Dá para usar junto com o Wallpaper Engine.
- Um explorador de arquivos próprio, que só é usado se você ligar.
- Uma tela de login própria, com aviso do que muda na segurança.

![Os 11 mascotes](imagens/mascotes.jpg)

![Alguns dos widgets](imagens/widgets.jpg)

## O que mudou na 11.6

**Novo**
- As notificações do Windows podem aparecer com a cara da barra. Você escolhe o tema, o som, o tamanho e o canto da tela. Vem desligado.
- Uma página só de atalhos. Dá para trocar as teclas do `Alt` + `Tab` e do `Win` + `Tab` e criar atalhos para abrir programas, mexer no som, nas janelas e mais.
- Os ícones dos programas em segundo plano mudam na hora. O do Discord acende quando você fala, por exemplo.
- Você pode puxar um ícone da setinha, ou da própria barra do Windows, e soltar na Celestia Bar.
- Widgets podem ficar por cima da barra.
- O explorador de arquivos ganhou bastante coisa: desfazer com `Ctrl` + `Z`, Lixeira, painel de detalhes, grupos, filtros na busca e um menu do botão direito bem mais completo.

**Corrigido**
- Quem usa o Wallpaper Engine não precisa mais ver o papel de parede comum ao ligar ou desligar o PC. É só ligar a opção em **Configurações → Área de trabalho**.
- O fundo animado na tela de login começa certo quando o PC liga.

![Alguns temas de notificação](imagens/notificacoes.jpg)

A lista completa fica em **Configurações → Início**.

## Instalar

Precisa ser Windows 10 ou 11 de 64 bits. O .NET Framework 4.8, que ela usa, já vem nas versões atuais dos dois.

1. Aqui na página, clique em **Code → Download ZIP**.
2. Extraia numa pasta que você não vai mudar de lugar, como `Documentos\Celestia Bar`. Só não use `Arquivos de Programas`, porque lá precisa de administrador.
3. Abra o **`Instalar.bat`** e espere alguns segundos. A barra aparece sozinha.

O Windows pode avisar que o arquivo veio da internet. Nesse caso, clique em **Mais informações → Executar assim mesmo**. Se quiser ver o que o programa faz antes de abrir, o código está na pasta `codigo`.

Na primeira vez, a barra do Windows continua na tela junto com a nova. Ela só some se você mandar.

## Usar no dia a dia

![O programa de configurações](imagens/configuracoes.jpg)

Para abrir as **configurações**, clique com o botão direito num espaço vazio da barra ou abra o `Configuracoes.bat`. Se não achar alguma coisa, use a pesquisa no canto de cima: escreva "cor" ou "relógio", por exemplo, e ela leva você até a opção.

| Quero | Como faz |
|---|---|
| Buscar programas, arquivos, contas ou a web | `Ctrl` + `Espaço` |
| Abrir o menu da barra | Tecla `Windows` |
| Trocar de janela | `Alt` + `Tab` ou `Win` + `Tab` |
| Mudar ou criar atalhos | **Configurações → Atalhos** |
| Ver a prévia de um programa | Passe o mouse no ícone dele |
| Fixar um programa | Clique no `+` da barra, ou arraste o ícone de um programa aberto |
| Ver os apps em segundo plano | Clique na setinha da barra |
| Deixar um app em segundo plano sempre à vista | Clique na setinha e arraste o ícone para a barra |
| Mover um ícone | Arraste |
| Tirar um ícone ou encerrar um programa | Botão direito no ícone |
| Mostrar a área de trabalho | Clique no ponto do fim da barra |
| Abrir o menu original da área de trabalho | `Shift` + botão direito |

Em **Configurações → Atalhos** você escolhe as teclas e o que cada uma faz:

![A página de atalhos](imagens/atalhos.jpg)

Para trocar o ícone do menu, vá em **Configurações → Barra → Ícone**:

![Os ícones do menu](imagens/icones.jpg)

## Esconder a barra do Windows

Dá para fazer de dois jeitos, e nos dois você consegue voltar atrás.

**Esconder.** Em **Configurações → Início → Barra do Windows**, ligue **Esconder a barra do Windows**. Se a Celestia Bar fechar, a barra original volta sozinha. Comece por este.

**Tirar de vez.** Abra `ferramentas\Barra do Windows\Remover.bat`. Aqui a barra original não volta nem se a Celestia Bar fechar. O script também pede permissão de administrador para a Celestia Bar abrir mais rápido junto com o Windows. Se não quiser, é só recusar essa parte.

**Trazer de volta.** Abra `ferramentas\Barra do Windows\Restaurar.bat` e siga o que aparecer na tela.

## Explorador novo (adicional)

A Celestia Bar tem um explorador de arquivos próprio, com as cores do seu tema. Ele vem **desligado**, então o do Windows continua funcionando normalmente até você trocar.

1. Abra **Configurações → Explorador**.
2. Ligue **Abrir no lugar do original**.

Na mesma página dá para ligar ou desligar a extração de arquivos, o zoom das pastas e o visualizador de fotos. Arquivo `.zip` comum abre direto, e dá para criar um pelo botão direito. Para `.rar` e `.7z`, você precisa ter o WinRAR ou o 7-Zip. Se não gostar, desligue **Abrir no lugar do original** e o do Windows volta.

## Tela de login (opcional)

![A tela de login](imagens/login.jpg)

> **Leia antes de ligar.** Esta tela é mais bonita, mas **protege menos que a do Windows**. Para ela aparecer ao ligar o PC, o Windows passa a entrar sozinho na sua conta e guarda sua senha cifrada no computador. Quem for administrador do PC consegue ler essa senha. Use só no seu PC de casa, nunca no do trabalho ou num que outras pessoas usam.

### 1. Usar ao bloquear pela barra

1. Abra **Configurações → Tela de login** e veja se **Usar esta tela ao bloquear pela barra** está ligado. Ele já vem assim e só vale para o botão de bloquear da barra. Se não quiser, desligue.
2. Em **Como desbloquear**, escolha:
   - **Senha do Windows:** a senha da sua conta, conferida pelo próprio Windows e nunca guardada pela barra.
   - **PIN da barra:** um PIN só desta tela, criado ali mesmo.
   - **Pelo Windows:** abre a tela do Windows, que aceita PIN, digital e rosto. É a mais protegida.
   - **Sem senha:** só visual. Qualquer pessoa entra.
3. Escolha modelo, imagem e cores, e teste em **Ver em tela cheia** antes de continuar. O fundo também pode ser o papel animado do Wallpaper Engine, se ele estiver aberto.

O `Win` + `L` continua abrindo a tela do Windows.

### 2. Usar ao ligar o PC

Faça a parte 1 primeiro e confirme que você consegue entrar.

1. Abra `ferramentas\Tela de login\Ativar ao ligar o PC.bat` e aceite o pedido de administrador.
2. O script explica o que vai mudar e pergunta se quer continuar. Digite `S` e aperte `Enter`.
3. Uma janela do Windows, **Contas de Usuário**, se abre. Clique na sua conta e **desmarque** "Os usuários devem digitar um nome de usuário e uma senha para usar este computador". Clique em **OK**.
4. O Windows pede a senha da conta duas vezes. É a **senha**, não o PIN. Em conta Microsoft, é a senha dessa conta.
5. Volte à janela do script, siga o que ela disser e reinicie o PC.

Você só digita a senha na janela do Windows. A Celestia Bar não a vê.

### Voltar para a tela do Windows

Abra `ferramentas\Tela de login\Desativar.bat`. Se você ficar preso na tela de login, clique em **Entrar pelo Windows**.

## Atualizar

De tempos em tempos a barra olha aqui no GitHub se saiu versão nova. Quando sai, aparece um botão na barra e em **Configurações → Início**. Clique nele e espere: a barra fecha, atualiza e abre de novo.

- Suas configurações e o arquivo `codigo\Personalizado.cs` não são mexidos.
- Se der algo errado, você continua com a versão que já tinha.
- Se você mudou outros arquivos da pasta `codigo`, eles são trocados pelos novos. Os antigos ficam em `registros\antes-da-atualizacao`.
- O que mudou em cada versão fica em **Configurações → Início**.
- Não quer que ela procure? Desligue **Avisar quando sair uma versão nova**.

Para atualizar na mão, baixe o ZIP de novo, copie por cima e abra o `Instalar.bat`.

## Remover

1. Se ligou a tela de login ao iniciar o PC, abra `ferramentas\Tela de login\Desativar.bat`.
2. Se usou a otimização, abra `ferramentas\Otimizacao do PC\Desfazer.bat`.
3. Abra `ferramentas\Barra do Windows\Restaurar.bat`.
4. Em **Configurações → Explorador**, desligue **Abrir no lugar do original**, se estiver ligado.
5. Em **Configurações → Início**, desligue **Abrir a barra quando o PC ligar**. Depois abra `Encerrar.bat`.
6. Apague a pasta do programa e a pasta `%LOCALAPPDATA%\BarraLateral`.

## Problemas comuns

**A barra não abre.** Abra o `Instalar.bat` de novo e veja o que ele diz. O erro completo fica em `registros\compilacao.txt`.

**O antivírus reclamou.** Alguns estranham porque o programa é montado no seu PC e não tem assinatura digital, que é paga. Se ficar na dúvida, o código está aqui para você conferir.

**Quero a barra do Windows de volta.** Abra `ferramentas\Barra do Windows\Restaurar.bat`.

**Achei um erro.** Abra uma **Issue** aqui no GitHub e conte o que aconteceu. Se puder, mande junto o `registros\erros.txt`, mas dê uma olhada antes: ele pode ter nomes de pastas suas.

## Windows 10 e Windows 11

É o mesmo programa nos dois. No 11, os cantos arredondados das janelas são os do próprio Windows, por isso essa opção não aparece lá.

Nas versões mais novas do 11, o Windows não deixa outros programas lerem os ícones em segundo plano. Lá a barra não consegue mostrar esses ícones nem arrastá-los.

O suporte ao Windows 11 é mais recente e foi menos testado. Se algo ficar fora do lugar, abra uma **Issue** e diga qual é a sua versão. Para descobrir, aperte `Win` + `R` e digite `winver`.

## Pastas

| Pasta | O que tem |
|---|---|
| `codigo` | O programa, em C#. Suas mudanças vão em `Personalizado.cs` |
| `recursos`, `fontes` | Ícone, imagens e a fonte Rubik |
| `ferramentas\Barra do Windows` | Esconder, tirar ou restaurar a barra original |
| `ferramentas\Tela de login` | Ligar ou desligar a tela de login ao iniciar o PC |
| `ferramentas\Otimizacao do PC` | Ajustes opcionais de desempenho, com como desfazer |

Se você já usava uma versão antiga, não precisa mover nada. A barra passa os arquivos para as pastas novas e guarda os originais em `registros\antes-da-organizacao`.

Com o uso, aparecem também o `config.json` (suas configurações), a pasta `registros` (erros e desempenho) e a pasta `visuais` (os visuais que você salvou). Isso tudo fica só no seu PC.

## Privacidade

Você não cria conta e a barra não coleta seus dados. Se você ligar as notificações da barra, elas são lidas no seu PC e não saem dele. A barra só usa a internet para buscar:

- versões novas: esta página do GitHub
- clima: [Open-Meteo](https://open-meteo.com), com a cidade que você escolher
- notícias: Google Notícias e G1
- músicas: Apple iTunes e YouTube, com o título do que está tocando, para achar a capa e saber se o vídeo é música
- ícones de sites e as pesquisas que você fizer: Google

## Licença

[GPL 3](LICENSE). Pode usar, mudar e passar para frente. Se distribuir uma versão modificada, ela precisa continuar com o código aberto e com a mesma licença.

A fonte [Rubik](https://github.com/googlefonts/rubik) usa a licença SIL Open Font 1.1.
