| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 3. Receitas

Guias passo a passo para as mudanças mais comuns, com os arquivos que cada uma toca. Os
comentários no código continuam em inglês, como o resto do projeto.

## Adicionar uma tela (cena)

1. Crie `Scenes/MyScene.cs`, derivando de `Scene`.
2. Monte um `Menu` no construtor e receba a tela para onde voltar.
3. Implemente `Update` (chamando `_menu.Update(Input, Services.Audio)`) e `Draw`.
4. Abra a tela a partir de outra: `Services.Scenes.Switch(new MyScene(Services, this));`

```csharp
/// <summary>Example screen with a single button.</summary>
public sealed class MyScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    public MyScene(GameServices services, IScene back)
        : base(services)
    {
        _menu = new Menu { OnBack = () => Services.Scenes.Switch(back) }
            .Add(new ButtonItem(() => Text.Get("options.back"), () => Services.Scenes.Switch(back)));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds) => _menu.Update(Input, Services.Audio);

    /// <inheritdoc />
    public override void Draw(Renderer renderer) => _menu.Draw(renderer);
}
```

A troca acontece no começo do próximo update (`SceneManager`), então uma tela pode pedir uma
troca no meio do próprio `Update` com segurança.

## Adicionar um texto traduzido

Todos os textos ficam em **um** lugar: a tabela de `scripts/generate-texts.cs`, com os cinco
idiomas lado a lado.

1. Adicione uma linha: `("my.key", "English", "Português", "Español", "Italiano", "Deutsch"),`.
2. Rode `dotnet run scripts/generate-texts.cs` na raiz do repositório. Ele reescreve
   `src/TheCounterspy/Content/Lang/*.json`.
3. Use o texto: `Text.Get("my.key")`, ou `Text.Format("my.key", valor)` para os marcadores
   `{0}`.
4. Rode `dotnet test`. Ele falha se faltar uma chave em algum idioma, se os marcadores forem
   diferentes entre os idiomas, se faltar uma chave montada a partir dos dados do jogo (por
   exemplo `contract.{Id}` para um contrato novo) ou se um texto usar um caractere que as fontes
   não desenham (só o Latin-1 está incluído).

Mantenha os textos curtos: as linhas de menu têm largura fixa. Textos longos (história,
dicas) são desenhados com `Renderer.DrawWrapped`, que os quebra em linhas.

## Adicionar um idioma

1. Adicione uma coluna à tabela de `scripts/generate-texts.cs` e o código em `codes`.
2. Registre o idioma em `Localization/LanguageCatalog.cs` (`All` e, se quiser,
   `FromCulture`).
3. Se o idioma precisar de caracteres além do Latin-1, adicione uma `CharacterRegion` aos
   arquivos `.spritefont` em `Content/Fonts/` e use uma fonte que os tenha.

## Adicionar uma opção

1. Adicione a propriedade em `Settings/GameSettings.cs` e limite o valor em `Sanitize`.
2. Adicione um método em `Scenes/GameServices.cs` que altera, aplica e salva.
3. Adicione uma linha em `Scenes/OptionsScene.cs` (`ChoiceItem`, `SliderItem` ou
   `ButtonItem`).
4. Adicione o rótulo à tabela de textos e gere de novo.

<table>
<tr>
<td align="center"><img src="../media/images/options.png" alt="Opções"><br><sub>Opções</sub></td>
</tr>
</table>

## Adicionar um contrato

Um contrato é um dado em `Core/Contracts/ContractCatalog.cs`:

1. Adicione um valor a `ContractId`, na ordem da história.
2. Adicione uma `ContractDefinition`: as estrelas que ela exige, um `MissionRules` e os andares,
   do mais alto para o mais baixo. Cada andar são dois textos de 32 caracteres: o que há ali e
   qual é a zona.
3. Adicione os textos: `contract.{Id}`, `.description`, `.help`, `briefing.{Id}`,
   `epilogue.{Id}`.
4. Dê cores a ele em `Rendering/BuildingPalettes.cs`.
5. Rode os testes e a simulação de equilíbrio (abaixo).

| Caractere | Significado | Observações |
|---|---|---|
| `#` | Parede | As duas pontas do andar precisam ser parede; uma no meio divide o andar |
| `.` | Chão | |
| `D` | Porta | Abre para quem chega perto; bloqueia a visão enquanto fechada |
| `S` | Escada | Ligada ao `S` da mesma coluna um andar acima ou abaixo |
| `L` | Elevador | Mesma coluna em andares vizinhos, sem buracos |
| `k` | Mesa | Pode guardar um papel; `k`, `K` e `X` juntos devem ser ao menos quatro |
| `K` | Mesa com papel | Sempre guarda um papel |
| `X` | Cofre | Sempre guarda um papel; lento e barulhento |
| `i` | Interruptor | A luz da sala, entre as portas e paredes mais próximas |
| `C` | Armário | Um lugar para se esconder |
| `j` `o` `t` `s` | Araras | Faxineiro, roupa social, jaleco, uniforme de guarda |
| `V` | Câmera | Pende do teto e varre 130 px para cada lado |
| `g` `e` | Guarda, funcionário | Pontos de partida possíveis; a missão sorteia entre eles |
| `E` | Saída | Exatamente uma, no térreo |

Zonas: `P` pública, `O` escritórios, `T` técnica, `S` segurança.

```text
layout  #..k.e.iD..S...C.Di.e..k.Dik.e.#    último andar
zones   OOOOOOOOOPPPPPPPPPOOOOOOOOOOOOOO
layout  #.o..eiD...S..k..g.Di.e.S..C.k.#
zones   OOOOOOOOPPPPPPPPPPPPOOOOOOOOOOOO
layout  #E....g..i.S.C..Di...j..S...e..#    térreo
zones   PPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPP
```

*A agência.* `ContractTests` confere todos os mapas: tudo alcançável a pé, papéis e guardas
suficientes, nenhum buraco nos poços de elevador, nenhuma escada para lugar nenhum. Um erro de
digitação vira um teste quebrado, não uma fase estranha.

<table>
<tr>
<td align="center"><img src="../media/images/mission-agency.png" alt="O mesmo mapa no jogo, durante o cerco"><br><sub>O mesmo mapa no jogo, durante o cerco</sub></td>
</tr>
</table>

## Adicionar um disfarce

1. Adicione um valor a `Outfit` e uma linha a `OutfitCatalog` (`Core/People/Outfits.cs`): as
   zonas que ele abre, quão estranho é vasculhar com ele e se os guardas o reconhecem.
2. Dê à arara dele um caractere em `BuildingMap.Parse`.
3. Dê a ele uma aparência em `PeopleArt.Agent` e adicione `outfit.{Outfit}` e
   `outfit.{Outfit}.help`.

## Adicionar um tipo de guarda

Adicione um valor a `GuardKind` e uma linha a `GuardCatalog`: velocidades, alcance da visão,
descanso, chance de mudar de andar e tempo de reação. Uma personalidade nova é uma linha nova,
não um `if` novo. O teste `Running_away_beats_every_guard` lembra você de mantê-los mais lentos
que o agente.

## Ajustar a dificuldade

Não ajuste só pela sensação. `BalanceSimulator` joga centenas de missões com três agentes do
computador (`BotProfile.Weak`, `Medium`, `Strong`) em poucos segundos:

```csharp
var report = BalanceSimulator.Measure(ContractCatalog.Get(ContractId.Bank), BotProfile.Medium, runs: 300);
Console.WriteLine($"{report.CompletionRate:P0} completed, {report.Captured} captured");
```

O jeito mais rápido de rodar é um teste, ou um pequeno projeto de console que referencia o
projeto do jogo. Os ajustes, do mais suave ao mais forte:

- `SuspicionFactor` nas regras do contrato;
- `HeadStartSeconds`, o tempo para sumir depois do último papel;
- o número de guardas e o `GuardKind` deles;
- o mapa: mais portas e armários facilitam, um corredor longo e aberto dificulta;
- `GuardCatalog` e `SuspicionRules` (afetam todos os contratos).

Os números atuais estão no
[capítulo 4](../04-contracts-and-balance/README.pt-BR.md#equilíbrio-por-simulação).

## Adicionar um efeito sonoro

1. Adicione um valor a `SoundCue` em `Audio/AudioService.cs`.
2. Sintetize-o no construtor de `AudioService` com `ToneGenerator.Generate`.
3. Toque-o onde fizer sentido, normalmente num tratador de evento de `MissionScene`:
   `Services.Audio.Play(SoundCue.MyCue);`

## Mudar a música

`Audio/Music/MenuTheme.cs` é a partitura: acordes, melodia, baixo e bateria como listas de
notas. Mude as notas, rode o jogo e escute. `MusicTests` protegem as regras de conforto
(nada acima de G5, melodia na escala pentatônica de ré menor, um loop completo de 16
compassos).

## Mudar o ícone

O ícone é desenhado no código por `scripts/make-icon.cs`. Mude as formas e rode
`dotnet run scripts/make-icon.cs` na raiz do repositório: ele reescreve
`src/TheCounterspy/Icon.ico` (vários tamanhos, para o Windows) e `Icon.bmp` (o ícone da
janela).

## Capturar tela e vídeo

Ambos funcionam nos builds de Debug e de Release. As capturas vão para
`Pictures/The Counterspy/` e os vídeos para `Videos/The Counterspy/` (ou para a pasta pessoal,
onde essas pastas não existem).

- **F2** salva um PNG da tela virtual de 1280x720, sem as barras pretas, qualquer que seja o
  tamanho da janela.
- **F3** começa e termina uma gravação em MP4 (H.264, 60 fps). Um ponto vermelho piscando
  aparece na janela durante a gravação; ele não entra no vídeo.

Uma mensagem curta no rodapé da janela confirma que cada captura foi salva, ou explica uma
falha (ffmpeg não encontrado, arquivo não salvo). Como o ponto vermelho, ela é desenhada só na
janela e nunca aparece nas capturas nem nos vídeos.

A gravação precisa do [ffmpeg](https://ffmpeg.org) no `PATH` (no Windows:
`winget install Gyan.FFmpeg`, depois reabra o terminal ou a IDE). Sem ele, o F3 só mostra uma
mensagem.

Como funciona (`Rendering/FrameCapture.cs`): depois de `Renderer.EndFrame`, o quadro continua
no `RenderTarget2D` do renderer. A captura de tela chama `SaveAsPng` nele; o gravador copia o
quadro com `GetData` e escreve os pixels crus na entrada padrão de um processo `ffmpeg`, que
os codifica. Bom saber:

- O vídeo é mudo: o MonoGame não expõe o áudio mixado. Use o
  [OBS Studio](https://obsproject.com) quando um trailer precisar de som.
- Ler a GPU a cada quadro custa alguns milissegundos, e o jogo espera se o ffmpeg ficar para
  trás. Nenhum quadro é perdido, mas uma máquina lenta roda mais devagar durante a gravação.
- Fechar o jogo encerra a gravação e ainda deixa um arquivo que toca. Parar o jogo com o botão
  Stop do depurador mata o processo e pode deixar um arquivo quebrado: pare com F3 antes.

## Gerar as versões de navegador e Android

As duas compilam os mesmos arquivos do jogo de desktop; cada projeto só acrescenta um ponto de
entrada e uma classe de plataforma. Elas não estão na solution, porque precisam de ferramentas
extras e o jogo de desktop não.

### Navegador

**Usa:** o projeto `src/TheCounterspy.Web`, o .NET compilado para WebAssembly e uma prévia do
MonoGame, a primeira com suporte à web.

**Instale**, só uma vez (o `dotnet-serve` é um pequeno servidor web para testar):

```bash
dotnet workload restore src/TheCounterspy.Web/TheCounterspy.Web.csproj
dotnet tool install -g dotnet-serve
```

**Gere e teste:**

```bash
dotnet publish src/TheCounterspy.Web -c Release -o artifacts/web
dotnet serve -d artifacts/web/wwwroot -p 8080
```

Abra `http://localhost:8080`. Abrir o `index.html` direto do disco não funciona. Para publicar,
envie o conteúdo de `artifacts/web/wwwroot` para o itch.io ou o GitHub Pages como está. Os saves
ficam no navegador do jogador.

### Android

**Usa:** o projeto `src/TheCounterspy.Android`, o MonoGame estável, o Android SDK e um JDK. O Visual
Studio não é necessário.

**Instale**, só uma vez. O segundo comando baixa o Android SDK e o JDK para `C:\android` e aceita
as licenças do Android; os dois últimos dizem ao build onde eles estão. No Linux e no macOS, troque
as pastas e defina as duas variáveis no seu shell.

```powershell
dotnet workload install android
dotnet build src/TheCounterspy.Android -t:InstallAndroidDependencies -f net10.0-android "-p:AndroidSdkDirectory=C:\android\sdk" "-p:JavaSdkDirectory=C:\android\jdk" -p:AcceptAndroidSDKLicenses=True
[Environment]::SetEnvironmentVariable('ANDROID_HOME', 'C:\android\sdk', 'User')
[Environment]::SetEnvironmentVariable('JAVA_HOME', 'C:\android\jdk', 'User')
```

Depois, abra um novo terminal. Se você usa o Visual Studio, a carga de trabalho "Desenvolvimento de
interface do usuário de aplicativo multiplataforma do .NET" substitui este passo.

**Gere e teste**, com um celular conectado (depuração USB ligada) ou um emulador aberto:

```bash
dotnet build src/TheCounterspy.Android -t:Run
```

Para ter um `.apk` e copiar para o celular, use `./scripts/publish.ps1 -Android`
([Publicar uma versão](#publicar-uma-versão)).

Para atender outro sistema, implemente `Platform/IGamePlatform.cs` em um projeto como esses.

## Publicar uma versão

`scripts/publish.ps1` gera os pacotes que os jogadores baixam. Ele roda no PowerShell 7.4+
(Windows, Linux ou macOS):

1. Mude a versão em **dois** lugares: `<Version>` no `TheCounterspy.csproj` e
   `GameInfo.Version` (mostrada no menu). O script para se os dois não baterem.
2. Rode `./scripts/publish.ps1` na raiz do repositório. Ele roda os testes, publica um build
   Release autocontido por sistema (o jogador não precisa do .NET) e empacota cada um em
   `artifacts/release/<versão>/`.
3. Crie a tag `v<versão>` (por exemplo `v1.1.0`) no GitHub e anexe os pacotes na release.

O padrão são todos os sistemas desktop que o MonoGame suporta: Windows, Linux e macOS, cada um
em x64 e ARM64. Escolha menos com `-Runtimes win-x64, linux-x64`. Builds Release não têm as
teclas de debug (F9/F10). Os pacotes de Windows são `.zip`; os de Linux e macOS são `.tar.gz`,
que guarda a permissão de executar o jogo. O build de macOS não é notarizado pela Apple, então
na primeira abertura o jogador precisa autorizá-lo nos ajustes de privacidade e segurança do
sistema.

O script vem da skill e encontra sozinho o projeto, o nome e a versão. `-Web` acrescenta a
versão de navegador em `.zip` e `-Android` acrescenta um `.apk`, assinado com a chave de debug
do computador que o gera: o celular só atualiza o jogo se o `.apk` novo tiver a mesma chave.

Anterior: [2. Furtividade e navegação](../02-stealth-and-navigation/README.pt-BR.md) · Próximo: [4. Contratos e equilíbrio](../04-contracts-and-balance/README.pt-BR.md)
