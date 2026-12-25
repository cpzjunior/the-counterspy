| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. Furtividade e navegação

Este capítulo acompanha um passo do jogo, das teclas até um guarda dizer "Hã?".

## O loop

O MonoGame chama `Update` 60 vezes por segundo com um passo fixo, e `Mission` nunca aceita um
passo maior que 1/20 s. Um engasgo deixa o jogo mais lento em vez de teleportar pessoas através
das paredes. Dentro de `Mission.Update`, a ordem importa:

1. elevadores, 2. agente, 3. funcionários, 4. portas, 5. guardas, 6. câmeras, 7. o espião, 8. luzes,
9. suspeita, 10. testemunhas, 11. finais.

As portas vêm antes dos guardas, então um guarda enxerga através de uma porta que acabou de
abrir no mesmo passo.

## Um prédio é um grafo minúsculo

Visto de lado, só há uma pergunta interessante no caminho até um lugar: *qual escada?* Por isso
não há busca em grade aqui. `Navigator` trata cada patamar de escada como um nó:

- patamares no mesmo trecho de andar são ligados, ao custo da distância;
- patamares um acima do outro são ligados, ao custo de 110 px (cerca de um segundo andando);
- **Floyd-Warshall** calcula a menor distância entre cada par, uma vez por prédio.

Com cerca de uma dúzia de patamares, é um laço triplo de uma dúzia: nada. Cada pergunta
seguinte testa "patamar mais próximo daqui, patamar mais próximo de lá" e responde com um passo:
*ande até X e depois suba*. Seguir uma rota é perguntar de novo a cada passo, então um alvo que
se mexe não é um caso especial.

Os elevadores **não** estão no grafo, de propósito. Guardas e funcionários usam as escadas, então
o elevador é a rota de fuga do agente. Uma decisão de design tomada ao deixar algo de fora.
Há uma exceção: o espião do quartel-general recebe um segundo `Navigator`, que inclui os elevadores.

## Eles conseguem me ver?

`Guard.CanSee` faz primeiro as perguntas baratas:

1. Mesmo andar, e fora da escada?
2. À frente, dentro do alcance (200 a 270 px, um quarto a mais depois de dois papéis)?
3. Fora de uma sala escura, ou a até 70 px?
4. Nada no meio? `BuildingMap.IsClear` procura paredes e **portas fechadas**.

As portas abrem para quem está a até 32 px e fecham em seguida. Isso faz delas a ferramenta de
furtividade mais útil do prédio, e ninguém precisou programar "use a porta para se esconder".

O que é desenhado é o que é verificado: `BuildingArt.AddGuardCone` termina o cone de luz onde
`Mission.SightEndOf` diz que a visão termina. Se o cone não encosta em você, você não foi visto.

## Da conduta à suspeita

`SuspicionRules.Judge` é uma função pura: entra uma `Conduct`, saem um motivo e uma taxa.

| Conduta | Suspeita por segundo |
|---|---|
| Vasculhar ou trocar de roupa | 50 x o fator da roupa |
| Estar em uma zona onde a roupa não combina | 44 |
| Usar a roupa do último alarme | 40 |
| Estar de uniforme a até 60 px de um guarda | 34 |
| Correr | 28 |
| Ficar a até 90 px de um guarda, com qualquer roupa | 22 |

Só conta a coisa **mais estranha**, e só a testemunha **mais segura**. Somar tudo seria mais
fácil de escrever e impossível de explicar ao jogador em uma linha na tela.

A taxa é multiplicada pela distância (1,4 ao lado do guarda, 0,6 no limite da visão) e pelo fator
do próprio contrato. Exemplo: vasculhar como visitante, a 120 px de um guarda que enxerga 240 px.
O fator é `1,4 - 0,8 x 0,5 = 1,0`, então a suspeita cresce 50 por segundo. Uma busca leva 2 s:
termina exatamente em 100, o alarme. Vasculhe atrás de uma porta ou no
escuro.

Em 45, o guarda vem dar uma olhada. Em 100, o alarme dispara. Quando ninguém acha o agente
estranho, a suspeita espera um segundo e depois cai 14 por segundo.

## Disfarces

| Roupa | Abre | Vasculhar parece... | Fraqueza |
|---|---|---|---|
| Visitante | público | estranho (x1) | quase tudo é proibido |
| Faxineiro | escritórios | estranho (x0,8) | faxineiro não lê documentos |
| Roupa social | escritórios | menos estranho (x0,5) | só escritórios, mas os funcionários só notam a até 80 px |
| Jaleco | escritórios, técnico | menos estranho (x0,5) | fica bem dentro do prédio |
| Uniforme | tudo | menos estranho (x0,5) | guardas de verdade o reconhecem a até 60 px |

Na primeira versão deste jogo, a roupa certa tornava os guardas inofensivos, e a tensão sumia. Agora
um disfarce só **ganha tempo**: a menos de 90 px, a suspeita sobe com qualquer roupa. Passar por um
guarda custa pouco; ficar ao lado dele custa caro.

Um alarme deixa a roupa **procurada** por 20 segundos. Trocar de roupa acaba com isso na hora, o que
dá às araras uma segunda utilidade.

## Luz, barulho e testemunhas

Evitar guardas é só metade da furtividade. A outra metade é mudar a sala:

| Ferramenta | O que faz | O que custa |
|---|---|---|
| Barulho | Guardas a até 380 px no andar vêm olhar | Eles vêm até *você*; 4 s até o próximo |
| Interruptor | No escuro, pessoas enxergam 70 px e câmeras, nada | Depois de 8 s, um guarda vem acender |
| Armário | Fora de vista | Tempo, e a coragem de esperar |

Toda ferramenta chama atenção em algum lugar, então usá-la é uma decisão, e não um reflexo.

Os **funcionários** não ligam para estranhos, mas ligam para estranhos mexendo em uma mesa. Quem vê
isso a até 160 px por 0,6 s manda o guarda livre mais próximo. Um "!" amarelo aparece *antes* do
chamado: afaste-se, e nada acontece. Um aviso antes de cada punição é uma regra deste jogo.

## Guardas que só sabem o que viram

```text
Patrol --(suspeita 45)--> Investigate --(nada ali)--> Patrol
Patrol --(alarme)--> Chase --(perdeu de vista, chegou ao último lugar)--> Search --(4 s)--> Patrol
```

O detalhe importante é o alvo de `Chase`: não é o agente, e sim o **último lugar onde o agente
foi visto**. Passe por uma porta, e o guarda corre até a porta. Tudo o que há de divertido em
fugir vem dessa única linha.

Mais três decisões mantêm a disputa justa:

- todo guarda corre menos que o agente (um teste confere);
- uma perseguição começa com um momento de surpresa, de 0,8 a 1,6 s;
- entrar em um armário *na frente de* um guarda que persegue você não funciona.

## O cerco

O último papel sempre dispara o alarme. O que vem depois é um pequeno roteiro:

1. Uma **vantagem** de 3 segundos (5 na startup), com contagem na tela.
2. O guarda mais próximo da saída corre até lá e a **vigia** (`GuardState.Guarding`).
3. Os outros correm até a mesa vazia, procuram e depois **varrem** mais dois lugares cada um.

A ordem de vigiar a saída expira em 30 segundos, aconteça o que acontecer. Esse único cronômetro
prova que a missão sempre pode ser terminada, e um teste repete a prova. Quem não tem paciência pode
bater na parede e escapar por trás.

<table>
<tr>
<td align="center"><img src="../media/images/mission-agency.png" alt="A agência durante o cerco: o agente está no armário"><br><sub>A agência durante o cerco: o agente está no armário</sub></td>
</tr>
</table>

## O espião

No quartel-general, mais uma pessoa entra na caçada. `SpyHunter` quebra as regras que o jogador
aprendeu sobre os guardas: é mais rápido (174 px/s, contra 170 do melhor guarda e 185 do agente), usa
o elevador, não cai em nenhum disfarce e nunca desiste.

O que o torna suportável é o que ele **não** sabe. Quando a trilha acaba, ele acerta o *andar* do
agente cerca de metade das vezes, nunca o lugar exato. Portas, armários, escuridão e barulho ainda
funcionam.

## Escuridão

No quartel-general, os guardas enxergam tão longe quanto sempre; só o jogador vê menos. Uma imagem
escura é montada à parte, a luz é apagada dela (agente, saída, elevadores, lanternas, a lâmpada do
espião), e o resultado cobre o prédio. As lanternas transformam os cones dos guardas, que eram uma
ajuda, na única coisa visível de longe.

<table>
<tr>
<td align="center"><img src="../media/images/mission-headquarters.png" alt="O quartel-general: o espião, no círculo vermelho, acabou de parar de fingir"><br><sub>O quartel-general: o espião, no círculo vermelho, acabou de parar de fingir</sub></td>
</tr>
</table>

Anterior: [1. Arquitetura](../01-architecture/README.pt-BR.md) · Próximo: [3. Receitas](../03-how-to/README.pt-BR.md)
