| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# The Counterspy: Infiltrate, Disguise, Discover

Alguém no prédio está vendendo segredos, e a prova está no papel. Entre pela porta da frente, pegue
cada página, suma quando o alarme tocar e leve o nome ao contratante. Um jogo 2D de furtividade
feito com MonoGame (C#/.NET).

Este é um **jogo didático**, construído com a skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
o código é todo documentado, e a [documentação](#aprenda-com-o-código) explica como e por que
ele foi feito assim.

## Recursos

- **Pressão que só aumenta:** cada papel deixa os guardas mais rápidos e atentos, e o último fecha
  o prédio. Aí você se esconde, ou é pego.
- **Ferramentas, não armas:** barulho atrai guardas, um interruptor os cega, armários escondem, e o
  elevador é o único lugar que eles nunca usam.
- **Disfarces que ganham tempo:** faxineiro, funcionário de escritório, técnico ou guarda. Funcionam
  de longe; de perto, todo guarda começa a desconfiar.
- **Testemunhas:** funcionários que veem você mexendo em uma mesa chamam a segurança.
- **Furtividade justa:** você sempre vê o que os guardas veem, e a barra no topo diz *por que* você
  parece suspeito. Os guardas só sabem o que viram: correm até o último lugar onde viram você.
- **Seis contratos, seis novidades:** a startup (o básico), a agência (disfarces), o banco
  (elevadores e um cofre), o laboratório (câmeras, cegas no escuro), a torre (cofres barulhentos) e
  o quartel-general (escuridão e um espião que caça você).

- **Estrelas:** cumprir o contrato, não disparar alarme antes do último papel e bater o tempo-alvo. Estrelas abrem
  novos contratos.
- **Missão rápida:** qualquer prédio liberado, com os guardas, o número de papéis e as luzes do seu
  jeito.
- **Opções:** 5 idiomas (English, Português, Español, Italiano, Deutsch); três volumes; tela
  cheia; 4 temas de cores; um botão para os efeitos de movimento. Teclado e controle funcionam
  ao mesmo tempo.
- **Sem arquivos de arte ou som:** a arte é feita de formas simples, e os efeitos e a música do
  menu são sintetizados no código.

## Capturas de tela

<table>
<tr>
<td align="center"><img src="docs/media/images/main-menu.png" alt="Menu principal"><br><sub>Menu principal</sub></td>
<td align="center"><img src="docs/media/images/mission-agency.png" alt="A agência durante o cerco: esconda-se até desistirem"><br><sub>A agência durante o cerco: esconda-se até desistirem</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/mission-tower.png" alt="A torre: um cofre leva tempo e faz cliques"><br><sub>A torre: um cofre leva tempo e faz cliques</sub></td>
<td align="center"><img src="docs/media/images/mission-laboratory.png" alt="O laboratório: câmeras varrem o chão"><br><sub>O laboratório: câmeras varrem o chão</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/mission-headquarters.png" alt="O quartel-general: o espião para de fingir"><br><sub>O quartel-general: o espião para de fingir</sub></td>
<td align="center"><img src="docs/media/images/campaign.png" alt="Contratos e estrelas"><br><sub>Contratos e estrelas</sub></td>
</tr>
</table>

## Vídeos

Gravações sem som, feitas com F3:

- [A startup: serviço limpo, três estrelas](docs/media/videos/video-20261225-003000.mp4) (1:12)
- [A agência: uma testemunha chama a segurança](docs/media/videos/video-20261225-003119.mp4) (0:39)
- [O banco: capturado durante o cerco](docs/media/videos/video-20261225-003214.mp4) (1:53)

## Requisitos

O jogo de desktop só precisa do [.NET 10 SDK](https://dotnet.microsoft.com/download). As outras
versões são opcionais:

| Versão | Projeto | MonoGame | O que instalar além do .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/TheCounterspy` | DesktopGL 3.8.6.1 | Nada |
| Navegador | `src/TheCounterspy.Web` | WebGL2 3.8.7-preview.1 (uma prévia) | Workload `wasm-tools` |
| Android 9 ou mais novo | `src/TheCounterspy.Android` | Android 3.8.6.1 | Workload `android`, Android SDK e um JDK |

Os comandos estão em [Gerar as versões de navegador e Android](docs/03-how-to/README.pt-BR.md#gerar-as-versões-de-navegador-e-android).

## Executar

```bash
dotnet run --project src/TheCounterspy
dotnet test
```

O primeiro build restaura as ferramentas de conteúdo do MonoGame
(`.config/dotnet-tools.json`) e compila as fontes.

## Como jogar

| | Teclado | Controle | Toque |
|---|---|---|---|
| Andar | A/D ou setas para os lados | Analógico esquerdo ou direcional | Polegar esquerdo, em qualquer ponto da metade esquerda |
| Correr | Shift | RB ou RT | Segure a metade direita |
| Escada (aperte), elevador (segure) | W/S ou setas para cima e para baixo | Analógico esquerdo ou direcional | Polegar esquerdo para cima ou para baixo |
| Vasculhar, esconder-se, trocar de roupa, luzes | E ou Espaço | A | Toque na metade direita |
| Fazer barulho | R | B | Botão na barra |
| Pausa | Esc ou P | Start | Botão no canto |
| Menus | Setas, Enter, Esc (ou o mouse) | Direcional, A, B | Botões na tela, ou dois toques na linha |
| Tela cheia | F11 ou Alt+Enter | — | — |
| Captura de tela | F2 | — | — |
| Gravar vídeo (precisa do ffmpeg) | F3 | — | — |

1. **Vasculhe** as mesas com o sinal amarelo, longe dos olhares. Algumas guardam um papel.
2. **Sinta a pressão:** depois de cada papel, os guardas andam mais rápido e enxergam mais longe.
3. **Suma** depois do último. Você tem alguns segundos; então os guardas caçam você, e um deles
   vigia a saída.
4. **Saia** pela porta verde quando o caminho estiver livre, ou libere-o com um barulho.

A faixa sob cada teto mostra quem pode estar na sala: cinza para todos, verde para escritório e
faxina, azul para técnicos, vermelha só para a segurança.

Em builds de Debug, **F9** conclui a missão e **F10** faz você ser capturado na hora, útil para
explorar os últimos contratos.

## Aprenda com o código

| Capítulo | O que você vai aprender |
|---|---|
| [1. Arquitetura](docs/01-architecture/README.pt-BR.md) | Camadas, a regra "o Core não conhece o MonoGame", padrões, sistemas de coordenadas |
| [2. Furtividade e navegação](docs/02-stealth-and-navigation/README.pt-BR.md) | Loop do jogo, rotas por escadas, linha de visão, suspeita, luz e barulho, guardas, o cerco |
| [3. Receitas](docs/03-how-to/README.pt-BR.md) | Adicionar tela, texto, idioma, contrato, disfarce, guarda, som; capturar tela e vídeo; publicar |
| [4. Contratos e equilíbrio](docs/04-contracts-and-balance/README.pt-BR.md) | Uma ideia nova por contrato, tensão crescente, estrelas, equilíbrio por simulação |
| [5. Áudio](docs/05-audio/README.pt-BR.md) | Como sons e música são sintetizados sem arquivos |

Regras garantidas pelo build: avisos são erros, sem usings implícitos, tipos de referência
anuláveis e **documentação XML obrigatória** em todo membro público.

## Publicação

`scripts/publish.ps1` roda os testes e gera um pacote autocontido por sistema em
`artifacts/release/<versão>/` ([detalhes](docs/03-how-to/README.pt-BR.md#publicar-uma-versão)).

## Contribuição e licença

Contribuições são bem-vindas: veja [CONTRIBUTING](CONTRIBUTING.pt-BR.md). O código está sob a
[Licença MIT](LICENSE).

## Créditos

Conceito original: [The Counterspy: Infiltrate, Disguise, Discover](https://github.com/cpzjunior/project-ideas/blob/main/game-concepts/beginner/the-counterspy-infiltrate-disguise-discover/README.pt-BR.md),
do repositório [project-ideas](https://github.com/cpzjunior/project-ideas).

Fontes: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) e Anonymous Pro
(Mark Simonson), ambas sob a SIL Open Font License (veja `src/TheCounterspy/Content/Fonts`).
Música e efeitos sonoros: originais, gerados pelo código do jogo.
