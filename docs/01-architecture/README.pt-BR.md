| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Arquitetura

The Counterspy é um único projeto MonoGame cujas camadas são separadas por pasta. Uma regra
sustenta tudo: **`Core/` não sabe que o MonoGame existe**, e as dependências só apontam para ele.

```text
Scenes  UI  Rendering  Input  Audio  Localization  Settings
   \      \      |        |      |         |          /
                          Core
        (prédio, pessoas, investigação, missão)
```

Por causa dessa regra, uma missão inteira roda sem janela. Os testes montam um corredor com um
guarda, e a simulação de equilíbrio joga milhares de missões em segundos.

## O que fica onde

| Pasta | Conteúdo |
|---|---|
| `Core/Building/` | `BuildingMap` (lido de texto), `Navigator` (rotas), `Elevator`, `SecurityCamera` |
| `Core/People/` | `Walker` (um corpo que anda e usa escadas), `Guard`, `Employee`, traços e roupas |
| `Core/Investigation/` | `CaseFile` (a verdade), `Clue`, `Dossier` (o que o jogador sabe) |
| `Core/` | `Mission` (uma missão, do início ao fim), `Agent`, `MissionRules`, `MissionResult`, `SuspicionRules` |
| `Core/Contracts/` | `ContractCatalog` (os seis contratos), `CampaignProgress` |
| `Core/Controllers/`, `Core/Simulation/` | `IAgentController`, `AgentBot`, `BalanceSimulator` |
| `Core/Events/` | O barramento de eventos e os eventos de uma missão |
| `Scenes/` | Uma classe por tela, mais a barra de status e o painel do dossiê |
| `Rendering/` | Tela virtual, prédio e pessoas desenhados com formas, paletas, captura de quadros |
| `Input/`, `UI/`, `Audio/`, `Localization/`, `Settings/` | Dispositivos, menus, som sintetizado, traduções, saves |
| `CounterspyGame.cs` | A raiz de composição: cria cada serviço uma vez e liga todos |

## Dois mundos de coordenadas

O Core nunca fala em pixels da tela. Um `Place` é um andar e uma posição horizontal:
`new Place(2, 340f)`. O andar 0 é o térreo, e não há Y, porque ninguém pula.

`Rendering/BuildingLayout.cs` é a única classe que sabe onde o prédio está na tela virtual de
1280x720. Exemplo, em um prédio de cinco andares (120 px por andar): o andar 2 fica em
`700 - 2 x 120 = 460`, então o lugar acima é desenhado em (340, 460). Em um prédio de três
andares, cada andar tem 150 px, e o mesmo lugar vai para (340, 400) sem que nenhuma regra
perceba.

## Padrões, e por que estão aqui

- **Composição em vez de herança:** `Agent`, `Guard` e `Employee` *possuem* um `Walker`. Uma
  classe base comum misturaria três jeitos de decidir que não têm relação.
- **Comando e estratégia:** o jogador e o bot implementam `IAgentController` e devolvem um
  `AgentCommand` ("andar para a esquerda, correndo"). A missão impõe os mesmos limites aos dois.
- **Barramento de eventos:** `Mission` publica `ClueFound` ou `AlarmRaised` sem saber que um som
  toca e uma faixa aparece. As cenas assinam em `Enter` e cancelam em `Exit`.
- **Duas visões da verdade:** `CaseFile` sabe quem é o espião; `Dossier` só sabe o que foi
  encontrado. A tela desenha o dossiê, então um bug de desenho não revela a solução.
- **Regras como dados:** um contrato é um registro `MissionRules` alterado com `with`, mais um
  mapa escrito em texto. Um prédio novo é uma entrada nova, não um `if` novo.
- **Máquinas de estados:** `SceneManager` para telas, `MissionPhase` para a missão, `GuardState`
  para um guarda.
- **Aleatoriedade com semente:** a mesma semente e os mesmos comandos repetem a mesma missão. Os
  testes dependem disso, e as simulações também.

```csharp
// Uma missão inteira em um teste: sem janela, sem relógio, sem mocks.
var mission = new Mission(map, rules, new EventBus(), seed: 1);
mission.Update(1f / 60f, new AgentCommand(1f, Run: true));
```

## Comparando com uma aplicação de negócios

| Aplicação de negócios | Este jogo |
|---|---|
| Chega uma requisição, sai uma resposta | Um loop chama `Update` e `Draw` 60 vezes por segundo |
| Repositórios e um banco de dados | Dois arquivos JSON pequenos, corrigidos ao carregar (`JsonFileStore<T>`) |
| Serviços chamam uns aos outros | A missão publica eventos |
| Um contêiner de injeção de dependência | Umas trinta linhas de `new` em `CounterspyGame.LoadContent` |
| Validação dos dados de entrada | `BuildingMap.Parse` rejeita um mapa com erro de digitação |

Um sistema de entidades e componentes seria mais do que este jogo precisa: há um agente, até
cinco guardas e até oito funcionários.

Voltar ao [README](../../README.pt-BR.md) · Próximo: [2. Furtividade e navegação](../02-stealth-and-navigation/README.pt-BR.md)
