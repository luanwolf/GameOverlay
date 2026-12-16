<div align="center">
  <img src="assets/banner.png" alt="GameOverlay" width="520" />

  <p>
    <a href="https://github.com/luanwolf/GameOverlay/releases/latest"><img alt="Versão" src="https://img.shields.io/github/v/release/luanwolf/GameOverlay?label=vers%C3%A3o&color=2F8CFF&style=flat-square" /></a>
    <img alt="Plataforma" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?style=flat-square&logo=windows&logoColor=white" />
    <img alt="C#" src="https://img.shields.io/badge/C%23-WPF%20.NET%208-512BD4?style=flat-square&logo=dotnet&logoColor=white" />
    <img alt="Tamanho" src="https://img.shields.io/badge/tamanho-~13%20MB-2b3140?style=flat-square" />
    <a href="LICENSE"><img alt="Licença" src="https://img.shields.io/badge/licença-MIT-2b3140?style=flat-square" /></a>
  </p>
</div>

O GameOverlay mostra o desempenho do PC por cima do jogo, numa linha discreta no estilo do contador da Steam:
QPS (quadros por segundo), tempo de quadro, uso e temperatura da CPU e da GPU, VRAM, RAM, bateria e relógio.
Cada métrica pode ter o seu mini gráfico ao lado do número.

Ele percebe sozinho quando um jogo está aberto e some quando você sai. Não injeta nada no jogo, então não pesa e não
mexe com anti-cheat.

Feito por **Heyash**.

```text
QPS 144 6,9 ms ▁▂▁▇▁ | CPU 37% 62°C ▃▄▃▅ | GPU 96% 68°C ▆▇▆▇ | VRAM 5,4/8 GB | RAM 12,4/32 GB | 21:40
```

![Tela de métricas do GameOverlay, com a prévia do overlay no topo](assets/metricas.png)

## Começando

1. Baixe o `GameOverlay.zip` na [página de releases](https://github.com/luanwolf/GameOverlay/releases/latest).
2. Extraia e abra o `GameOverlay.exe`. O Windows pede permissão de administrador: é para ler a temperatura da CPU e
   contar os quadros do jogo.
3. Ele se instala sozinho em `%LOCALAPPDATA%\Programs\GameOverlay`, cria o atalho no Menu Iniciar e abre as configurações.
   Pronto: o ícone fica perto do relógio e o overlay aparece quando você abrir um jogo.

> [!NOTE]
> Precisa do [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0). Se ele não estiver no PC,
> o próprio `GameOverlay.exe` avisa e abre a página para baixar.

> [!TIP]
> O GameOverlay se atualiza sozinho pela última release daqui do GitHub e mantém as suas configurações. Ele procura
> versão nova um minuto depois de abrir e a cada 6 horas, e só troca quando não tem jogo nem configurações abertos.

## O que dá pra fazer

### Métricas

| Métrica | Detalhe |
| --- | --- |
| QPS | Quadros por segundo do jogo que está na frente, contados pelos eventos do próprio Windows (a mesma fonte do PresentMon) |
| Tempo de quadro | Quanto cada quadro leva para ficar pronto, em milissegundos. O gráfico mostra cada quadro do último segundo, e os picos são as engasgadas |
| CPU | Uso e temperatura, com gráfico de uso |
| GPU | Uso e temperatura da placa de vídeo dedicada, com gráfico de uso |
| VRAM | Quanto está em uso e quanto a placa tem no total (5,4/8 GB) |
| RAM | Em uso e total |
| Bateria | Só em notebook. Fica vermelha abaixo de 20% fora da tomada |
| Relógio | Hora atual no fim da linha |

Cada item e cada gráfico liga e desliga separado. Temperatura a partir de 85 °C fica na cor de alerta.

### Visual

| Opção | Detalhe |
| --- | --- |
| Posição | Seis pontos da tela: cantos e centro, em cima ou embaixo |
| Layout | Tudo numa linha, separado por `\|`, ou um item embaixo do outro |
| Fonte | 10 fontes que já vêm no Windows. A Consolas é a padrão |
| Tamanho e transparência | Tamanho do texto, opacidade do overlay de 0 a 100% e do fundo separada |
| Cores | Rótulos, valores, fundo e alerta |
| Prévia | O topo da janela mostra o overlay com as opções que você está mexendo, antes de aplicar |
| Tema | Janela de configurações clara, escura ou seguindo o Windows, com o visual do Windows 11 |

![Página Aparência no tema claro](assets/aparencia.png)

![Overlay na vertical, com cor laranja nos rótulos](assets/vertical.png)

### Quando aparece

- **Só durante jogos:** reconhece jogos da Steam, Epic, GOG, Xbox, Riot, Ubisoft, EA, Battle.net, Rockstar e Amazon pela
  pasta, e qualquer programa em tela cheia que esteja desenhando quadros.
- **Listas:** na página Jogos dá para forçar um jogo que ele não reconhece e ignorar programas. Navegadores, players de
  vídeo e o ShareX já vêm ignorados, assim o overlay não aparece em vídeo nem nos seus prints.
- **Atalho de teclado:** `Ctrl+Alt+O` mostra ou esconde o overlay na hora, até dentro do jogo e fora dele. Apertar de novo
  volta ao automático. Dá para trocar a combinação ou desligar em Comportamento; o atalho novo vale na hora.
- **Pela bandeja:** _Mostrar overlay_, no ícone perto do relógio, liga e desliga sem abrir as configurações.
- **Aplicar:** as mudanças só valem quando você clica em _Aplicar_, e aí entram na hora.

## Dicas do dia a dia

- **O overlay não aparece no jogo:** em tela cheia exclusiva nenhum overlay de fora aparece (a Steam entra dentro do jogo
  para isso). Troque o jogo para _tela cheia sem bordas_ ou _janela sem bordas_. A maioria dos jogos novos já usa esse modo.
- **QPS mostra `--`:** o jogo ainda não desenhou nenhum quadro, ou ele usa Vulkan/OpenGL por um caminho que o Windows não
  avisa. Nesses o QPS usa um contador reserva, menos testado que o do DirectX.
- **Temperatura da CPU não aparece:** precisa do app aberto como administrador. Algumas placas-mãe não expõem o sensor.
- **Iniciar com o Windows:** aparece em _Aplicativos de inicialização_ do Gerenciador de Tarefas, como os outros apps, e dá para
  desligar por lá. Ao entrar no Windows ele sobe como administrador por uma tarefa do Agendador, sem o aviso do UAC.
- **O atalho não funciona:** outro programa pode já usar a mesma combinação. As configurações avisam quando isso acontece; escolha outra.
- **Um programa vira "jogo" sem ser:** coloque o `.exe` dele em _Nunca tratar como jogo_, na página Jogos.

> [!IMPORTANT]
> O `.exe` não tem assinatura digital, então o Windows pode mostrar o aviso do SmartScreen na primeira vez.
> Clique em _Mais informações_ e depois em _Executar assim mesmo_.
>
> Achou um bug? Abra uma [issue](https://github.com/luanwolf/GameOverlay/issues) com os passos, a versão do Windows
> e o jogo. O arquivo `%APPDATA%\GameOverlay\error.log` ajuda bastante.

## Desinstalar

Em **Configurações do Windows > Aplicativos > Aplicativos instalados**, procure _GameOverlay_ e clique em _Desinstalar_.
Isso apaga o app, o atalho, o início com o Windows e as configurações.

## Desenvolvimento

<details>
<summary>Compilar o projeto</summary>

### Pré-requisitos

- [.NET SDK](https://dotnet.microsoft.com/download) 8 ou mais novo.
- [GitHub CLI](https://cli.github.com/) (`gh`) logado, só para publicar releases.

### Compilando

```powershell
.\build.ps1
```

Roda os testes (`Tests\`) e gera o `dist\GameOverlay.exe`, um exe único que usa o .NET 8 Desktop Runtime do PC.
Abrir ele de lá instala por cima da cópia instalada (feche o GameOverlay antes). Para depurar, `dotnet build GameOverlay`
gera a versão com as DLLs ao lado, que roda de onde está e não se instala.

### Publicando uma versão

```powershell
.\release.ps1 notas.md
```

Troque a versão no `<Version>` do `GameOverlay\GameOverlay.csproj`, faça commit e push, e rode o script: ele testa,
compila, monta o `dist\GameOverlay.zip` e cria a release `v<Version>` com as notas do arquivo. A tag sai do `<Version>`:
é ela que o atualizador compara, e ele só aceita um zip com um `GameOverlay.exe` da Heyash Softwares nessa versão ou mais nova.

### Estrutura

```text
GameOverlay/
  App.xaml.cs          # início, ícone perto do relógio, laço que lê os sensores e desenha o overlay
  OverlayWindow.xaml   # janela do overlay: transparente, deixa o clique passar, nunca rouba o foco
  OverlayView.cs       # desenho do overlay (texto e mini gráficos), usado também na prévia das configurações
  SettingsWindow.xaml  # configurações no estilo do Windows 11 (Mica, tema claro/escuro)
  Card.cs              # cartão das configurações (ícone, título, descrição e controle)
  FpsMonitor.cs        # QPS e tempo de quadro pelos eventos de apresentação de quadro do Windows (ETW)
  Sensors.cs           # CPU, GPU e VRAM pelo LibreHardwareMonitor; RAM e bateria pelo Windows
  GameDetector.cs      # decide se o programa da frente é um jogo
  Settings.cs          # configurações em %APPDATA%\GameOverlay\settings.json
  Autostart.cs         # início com o Windows: chave Run (Gerenciador de Tarefas) + tarefa que abre como administrador sem UAC
  GlobalHotkey.cs      # atalho de teclado global (RegisterHotKey) para mostrar ou esconder
  Installer.cs         # instalação por usuário, atalho e entrada em Aplicativos instalados
  Updater.cs           # atualização automática pela última release do GitHub (confere o SHA-256 e troca o exe)
Tests/                 # testes da detecção de jogos e das configurações
make-banner.ps1        # desenha o banner deste README
build.ps1              # roda os testes e compila
release.ps1            # compila, monta o zip e publica a release
```

### Como funciona

- **QPS:** uma sessão ETW escuta os eventos `Present` do DXGI, do Direct3D 9 e do DxgKrnl e conta por processo.
  Nada entra no jogo.
- **Overlay:** janela WPF transparente com `WS_EX_TRANSPARENT` e `WS_EX_NOACTIVATE`, posicionada no monitor do jogo e
  colocada de volta no topo a cada atualização, porque alguns jogos se jogam por cima.
- **Leve:** os sensores só são lidos enquanto o overlay está na tela. Fora do jogo o app só olha qual janela está na frente.
- **Aplicar:** a janela de configurações edita uma cópia. _Aplicar_ troca a cópia, salva e acorda o laço na hora.

</details>

## Créditos

- [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) (MPL-2.0) lê os sensores de CPU e GPU.
- [TraceEvent](https://github.com/microsoft/perfview) (MIT), da Microsoft, recebe os eventos ETW.
- Ideia do contador inspirada no overlay de desempenho da Steam. Nenhum código veio de lá.

## Licença

MIT. Os detalhes estão em [LICENSE](LICENSE).
