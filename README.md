# Celestia Bar

Uma barra nova para o Windows 10 e 11, com painéis, busca, widgets, tela de login e um programa de configurações. Não instala nada e não altera arquivos do Windows: o programa é montado no seu PC pelo compilador que já vem com o sistema.

![A barra na área de trabalho](imagens/barra.jpg)

**Neste manual:** [Instalar](#instalar) · [Usar no dia a dia](#usar-no-dia-a-dia) · [Esconder a barra do Windows](#esconder-a-barra-do-windows) · [Explorador novo (adicional)](#explorador-novo-adicional) · [Tela de login (opcional)](#tela-de-login-opcional) · [Atualizar](#atualizar) · [Remover](#remover) · [Problemas comuns](#problemas-comuns)

## Instalar

Você precisa do Windows 10 ou 11 de 64 bits. O .NET Framework 4.8 já vem com as versões atuais dos dois.

1. Nesta página, clique em **Code → Download ZIP**.
2. Extraia numa pasta que não vai mudar de lugar, como `Documentos\Celestia Bar`. Não use uma pasta que precise de administrador, como `Arquivos de Programas`.
3. Abra **`Instalar.bat`**. A barra aparece em alguns segundos.

Se o Windows avisar que o arquivo veio da internet, clique em **Mais informações → Executar assim mesmo**. Todo o código está na pasta `codigo`, para quem quiser ler antes.

Ao abrir pela primeira vez, a barra do Windows continua na tela. Nada é escondido ou trocado sem você pedir.

## Usar no dia a dia

![O programa de configurações](imagens/configuracoes.jpg)

Para abrir as **configurações**, clique com o botão direito num espaço vazio da barra ou abra `Configuracoes.bat`. No alto à esquerda há uma pesquisa: digite o que procura, como "cor" ou "relógio", e ela leva até a opção.

| Para | Faça |
|---|---|
| Buscar programas, arquivos, contas ou a web | `Ctrl` + `Espaço` |
| Abrir o menu da barra | Tecla `Windows` |
| Trocar de janela | `Alt` + `Tab` ou `Win` + `Tab` |
| Ver a prévia de um programa | Passe o mouse no ícone dele |
| Fixar um programa | Clique no `+` da barra, ou arraste o ícone de um programa aberto |
| Ver os apps em segundo plano | Clique na setinha da barra |
| Mover um ícone | Arraste |
| Tirar um ícone ou encerrar um programa | Botão direito no ícone |
| Mostrar a área de trabalho | Clique no ponto do fim da barra |
| Abrir o menu original da área de trabalho | `Shift` + botão direito |

A barra pode ficar em qualquer lado da tela. A posição, as cores, os widgets, as animações e as bordas ficam nas configurações.

## Esconder a barra do Windows

Há dois jeitos, e os dois têm volta.

**Esconder.** Em **Configurações → Geral → Barra do Windows**, ligue **Esconder a barra do Windows**. Se a Celestia Bar fechar, a barra original volta sozinha. É o jeito recomendado para começar.

**Tirar de vez.** Abra `ferramentas\Barra do Windows\Remover.bat`. A barra original não volta nem se a Celestia Bar fechar. O script também pede permissão de administrador para a Celestia Bar abrir junto com o Windows, sem espera. Você pode recusar essa parte.

**Trazer de volta.** Abra `ferramentas\Barra do Windows\Restaurar.bat` e siga o que aparecer na tela.

## Explorador novo (adicional)

A Celestia Bar traz um explorador de arquivos próprio, nas cores do seu tema. Ele é **adicional**: vem desligado, e o explorador do Windows continua sendo o padrão até você mudar.

1. Abra **Configurações → Explorador**.
2. Ligue **Abrir no lugar do original**.

Na mesma página dá para ligar ou desligar a extração de arquivos, o zoom das pastas e o visualizador de fotos. Um `.zip` comum abre sem nenhum programa extra; `.rar` e `.7z` precisam do WinRAR ou do 7-Zip. Para voltar ao explorador do Windows, desligue **Abrir no lugar do original**.

## Tela de login (opcional)

![A tela de login](imagens/login.jpg)

> **Leia antes.** Esta tela é visual e **protege menos que a do Windows**. Para ela aparecer ao ligar o PC, o Windows passa a entrar sozinho na sua conta e guarda a senha cifrada no PC. Um administrador do computador consegue lê-la. Use só num PC de casa, nunca num do trabalho ou compartilhado.

### 1. Usar ao bloquear pela barra

1. Abra **Configurações → Tela de login** e ligue **Usar esta tela ao bloquear pela barra**.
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

A barra confere esta página de tempos em tempos. Quando sai uma versão nova, aparece um botão de atualização na barra e em **Configurações → Geral**. Um clique baixa, confere e troca os arquivos.

- As notas de cada versão, com data e hora, ficam em **Configurações → Geral**.
- Suas configurações e o arquivo `codigo\Personalizado.cs` são mantidos.
- Se algo der errado, a versão que você tem continua funcionando.
- Mudanças que você fez em outros arquivos de `codigo` são trocadas. Uma cópia da versão anterior fica em `registros\antes-da-atualizacao`.
- Para não procurar versões novas, desligue **Avisar quando sair uma versão nova**.

Para atualizar à mão, baixe o ZIP de novo, copie por cima e abra `Instalar.bat`.

## Remover

1. Se ligou a tela de login ao iniciar o PC, abra `ferramentas\Tela de login\Desativar.bat`.
2. Se usou a otimização, abra `ferramentas\Otimizacao do PC\Desfazer.bat`.
3. Abra `ferramentas\Barra do Windows\Restaurar.bat`.
4. Em **Configurações → Explorador**, desligue **Abrir no lugar do original**, se estiver ligado.
5. Em **Configurações → Geral**, desligue **Abrir a barra quando o PC ligar**. Depois abra `Encerrar.bat`.
6. Apague a pasta do programa e a pasta `%LOCALAPPDATA%\BarraLateral`.

## Problemas comuns

**A barra não abre.** Abra `Instalar.bat` de novo e leia a mensagem. O detalhe fica em `registros\compilacao.txt`.

**O antivírus reclamou.** O programa é montado no seu PC e não tem assinatura digital paga, o que alguns antivírus estranham. O código está todo aqui para conferir.

**A barra do Windows sumiu e quero de volta.** Abra `ferramentas\Barra do Windows\Restaurar.bat`.

**Achei um erro.** Abra uma **Issue** nesta página e conte o que aconteceu. O arquivo `registros\erros.txt` ajuda; confira antes se não há nada seu nele, como nomes de pastas.

## Windows 10 e Windows 11

O programa é o mesmo nos dois. No Windows 11, os cantos arredondados das janelas são os do próprio sistema, então essa opção não aparece nas configurações. O suporte ao Windows 11 é novo: se algo ficar fora do lugar, avise em **Issues** com a versão do seu Windows (`Win` + `R`, `winver`).

## Pastas

| Pasta | O que tem |
|---|---|
| `codigo` | O programa, em C#. Suas mudanças vão em `Personalizado.cs` |
| `recursos`, `fontes` | Ícone, imagens e a fonte Rubik |
| `ferramentas\Barra do Windows` | Esconder, tirar ou restaurar a barra original |
| `ferramentas\Tela de login` | Ligar ou desligar a tela de login ao iniciar o PC |
| `ferramentas\Otimizacao do PC` | Ajustes opcionais de desempenho, com como desfazer |

Quem vem de uma versão antiga não precisa mover nada: a barra leva os arquivos para as pastas novas sozinha e guarda os originais em `registros\antes-da-organizacao`.

Ao usar, o programa cria `config.json` (suas configurações), `registros` (erros e desempenho) e `visuais` (visuais salvos). Eles ficam só no seu PC.

## Privacidade

Não há conta nem coleta de dados. O programa só acessa a internet para:

- versões novas: esta página do GitHub
- clima: [Open-Meteo](https://open-meteo.com), com a cidade que você escolher
- notícias: Google Notícias e G1
- capa das músicas: Apple iTunes e YouTube, com o título da música que está tocando
- ícones de sites e pesquisas que você fizer: Google

## Licença

[GPL 3](LICENSE). Você pode usar, mudar e distribuir, desde que as versões modificadas que distribuir continuem com o código aberto e a mesma licença.

A fonte [Rubik](https://github.com/googlefonts/rubik) usa a licença SIL Open Font 1.1.
