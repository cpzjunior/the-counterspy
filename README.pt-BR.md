| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# The Counterspy

Alguém no prédio está vendendo segredos. Entre pela porta da frente, pegue a roupa certa
emprestada, vasculhe as mesas, descubra quem é o espião e saia antes que os guardas descubram
você. Um jogo 2D de furtividade e dedução feito com MonoGame (C#/.NET).

Este é um **jogo didático**, construído com a skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
o código é todo documentado, e a [documentação](#aprenda-com-o-código) explica como e por que
ele foi feito assim.

## Recursos

- **Um mistério diferente a cada vez:** o espião, os suspeitos e as pistas são sorteados de
  novo em cada missão, e as provas sempre apontam para exatamente uma pessoa.
- **Um dossiê que mostra o raciocínio:** traços que combinam com uma pista ficam verdes, e
  contradições, vermelhas. A leitura para o relógio.
- **Disfarces com um preço:** faxineiro, funcionário de escritório, técnico ou guarda. Cada um
  abre algumas áreas e tem a sua fraqueza.
- **Furtividade justa:** você sempre vê o que os guardas veem, e a barra no topo diz *por que*
  você parece suspeito.
- **Guardas que só sabem o que viram:** eles correm até o último lugar onde viram você,
  procuram e desistem. Portas bloqueiam a visão, armários escondem, e guardas nunca usam o
  elevador.
- **Seis contratos, seis novidades:** a startup (o básico), a agência (disfarces), o banco
  (elevadores), o laboratório (câmeras), a torre (provas plantadas) e o quartel-general
  (escuridão e um espião que foge).
- **Estrelas:** cumprir o contrato, não deixar rastro e bater o tempo-alvo. Estrelas abrem
  novos contratos.
- **Missão rápida:** qualquer prédio liberado, com os guardas, os suspeitos, a pista plantada e
  as luzes do seu jeito.
- **Opções:** 5 idiomas (English, Português, Español, Italiano, Deutsch); três volumes; tela
  cheia; 4 temas de cores; um botão para os efeitos de movimento. Teclado e controle funcionam
  ao mesmo tempo.
- **Sem arquivos de arte ou som:** a arte é feita de formas simples, e os efeitos e a música do
  menu são sintetizados no código.

## Capturas de tela

<table>
<tr>
<td align="center"><img src="docs/media/images/main-menu.png" alt="Menu principal"><br><sub>Menu principal</sub></td>
<td align="center"><img src="docs/media/images/mission-agency.png" alt="A agência: um guarda vem dar uma olhada"><br><sub>A agência: um guarda vem dar uma olhada</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/dossier-tower.png" alt="O dossiê: uma destas pistas é mentira"><br><sub>O dossiê: uma destas pistas é mentira</sub></td>
<td align="center"><img src="docs/media/images/mission-laboratory.png" alt="O laboratório: câmeras varrem o chão"><br><sub>O laboratório: câmeras varrem o chão</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/mission-headquarters.png" alt="O quartel-general: as lanternas entregam os guardas"><br><sub>O quartel-general: as lanternas entregam os guardas</sub></td>
<td align="center"><img src="docs/media/images/campaign.png" alt="Contratos e estrelas"><br><sub>Contratos e estrelas</sub></td>
</tr>
</table>

## Requisitos

- [SDK do .NET 10](https://dotnet.microsoft.com/download)
- Windows, Linux ou macOS (MonoGame DesktopGL)

## Executar

```bash
dotnet run --project src/TheCounterspy
dotnet test
```

O primeiro build restaura as ferramentas de conteúdo do MonoGame
(`.config/dotnet-tools.json`) e compila as fontes.

## Como jogar

| | Teclado | Controle |
|---|---|---|
| Andar | A/D ou setas para os lados | Analógico esquerdo ou direcional |
| Correr | Shift | RB ou RT |
| Escada (aperte), elevador (segure) | W/S ou setas para cima e para baixo | Analógico esquerdo ou direcional |
| Vasculhar, esconder-se, trocar de roupa | E ou Espaço | A |
| Acusar o suspeito ao seu lado | F | X |
| Dossiê | Tab ou Q | Y |
| Pausa | Esc ou P | Start |
| Menus | Setas, Enter, Esc (ou o mouse) | Direcional, A, B |
| Tela cheia | F11 ou Alt+Enter | — |
| Captura de tela | F2 | — |
| Gravar vídeo (precisa do ffmpeg) | F3 | — |

1. **Vasculhe** as mesas com o sinal amarelo. Algumas guardam uma pista sobre o espião.
2. **Observe** os funcionários: passe perto deles, e os detalhes vão para o dossiê.
3. **Acuse** quando restar um só suspeito. Uma acusação errada dispara o alarme.
4. **Saia** pela porta verde do térreo.

A faixa sob cada teto mostra quem pode estar na sala: cinza para todos, verde para escritório e
faxina, azul para técnicos, vermelha só para a segurança.

Em builds de Debug, **F9** conclui a missão e **F10** faz você ser capturado na hora, útil para
explorar os últimos contratos.

## Aprenda com o código

| Capítulo | O que você vai aprender |
|---|---|
| [1. Arquitetura](docs/01-architecture/README.pt-BR.md) | Camadas, a regra "o Core não conhece o MonoGame", padrões, sistemas de coordenadas |
| [2. Furtividade e navegação](docs/02-stealth-and-navigation/README.pt-BR.md) | Loop do jogo, rotas por escadas, linha de visão, suspeita, comportamento dos guardas, elevadores |
| [3. Receitas](docs/03-how-to/README.pt-BR.md) | Adicionar tela, texto, idioma, contrato, disfarce, traço, guarda, som; capturar tela e vídeo; publicar |
| [4. Investigação e contratos](docs/04-investigation-and-contracts/README.pt-BR.md) | Gerar mistérios com solução, provas plantadas, estrelas, equilíbrio por simulação |
| [5. Áudio](docs/05-audio/README.pt-BR.md) | Como sons e música são sintetizados sem arquivos |

Regras garantidas pelo build: avisos são erros, sem usings implícitos, tipos de referência
anuláveis e **documentação XML obrigatória** em todo membro público.

## Publicação

`scripts/publish.ps1` roda os testes e gera um zip autocontido por sistema em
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
