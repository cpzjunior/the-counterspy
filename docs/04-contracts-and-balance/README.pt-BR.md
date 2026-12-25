| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Contratos e equilíbrio

Como uma missão constrói tensão, o que cada contrato acrescenta e como os números foram encontrados.

## Uma curva por missão

Uma missão de furtividade tem um problema natural: terminado o serviço, a saída é um passeio. Aqui o
próprio serviço dificulta a saída.

| Momento | O que muda | O que o jogador sente |
|---|---|---|
| Entrada | Os guardas passeiam e descansam | "Tenho tempo" |
| Primeiro papel | Andam 25% mais rápido e descansam menos | "Eles perceberam" |
| Segundo papel | Enxergam 25% mais longe e trocam de andar | "Nenhum lugar é seguro" |
| Último papel | Alarme, contagem, todos caçam | "Corre!" |
| A saída | Um guarda na porta, silêncio | "Espera... agora!" |

A parte silenciosa do fim importa tanto quanto a sirene. Tensão precisa de contraste, e ficar em um
armário enquanto passos se aproximam é o melhor momento do jogo.

Os papéis também substituíram uma regra. Na primeira versão, o jogador precisava encontrar o espião
entre os funcionários e acusá-lo. Era um bom quebra-cabeça, mas pedia calma em um jogo sobre nervos,
e o final ficava sem graça. Agora os papéis dão o nome do espião, e o epílogo o entrega.
**Remover uma boa ideia que puxa para outro lado também é design.**

## Os contratos

| Contrato | Andares | Papéis | Guardas | Novidade | Estrelas para abrir | Tempo-alvo |
|---|---|---|---|---|---|---|
| A Startup | 3 | 2 | 1 novato | Vasculhar, esconder-se, fazer barulho | 0 | 1:50 |
| A Agência | 3 | 3 | 2 oficiais | Zonas, disfarces, interruptores | 1 | 2:40 |
| O Banco | 4 | 3, um na área do cofre | 3 oficiais | Elevador, uniforme de guarda | 3 | 3:10 |
| O Laboratório | 4 | 3 | 3 oficiais | Câmeras, cegas no escuro | 5 | 3:20 |
| A Torre | 5 | 4, dois em cofres | 3 oficiais | Cofres | 8 | 4:20 |
| O Quartel-General | 5 | 3 | 3 veteranos | Escuridão, o espião caça | 11 | 3:50 |

Uma ideia nova por contrato, e cada ideia encontra as antigas: o interruptor aprendido na agência é
o que vence as câmeras do laboratório.

Os **cofres** transformam tempo em decisão. Abrir um leva 5 segundos, e a cada 1,5 segundo ele faz um
clique alto o bastante para guardas a até 240 px. O progresso fica, então o jogador escolhe: terminar
agora, ou parar, esconder-se e voltar.

<table>
<tr>
<td align="center"><img src="../media/images/mission-tower.png" alt="A torre: abrindo um cofre no quarto andar"><br><sub>A torre: abrindo um cofre no quarto andar</sub></td>
</tr>
</table>

Os papéis são sorteados entre as mesas a cada missão, exceto na área do cofre do banco (`K` no mapa) e
nos cofres da torre (`X`), que sempre guardam um.

## Estrelas

| Estrela | Condição |
|---|---|
| Contrato cumprido | Sair com todos os papéis |
| Sem deixar rastro | Nenhum alarme antes do último papel |
| Abaixo do tempo | Terminar dentro do tempo-alvo |

O alarme do último papel é inevitável, então não custa estrela. Os contratos abrem pelo **total** de
estrelas, nunca mais que duas por contrato anterior mais uma (um teste confere). Quem empacar em um
contrato pode voltar e melhorar outro.

## Equilíbrio por simulação

`BalanceSimulator` joga com um bot que segue o mesmo ciclo de uma pessoa: disfarçar-se, vasculhar,
esconder-se, sair. Os três perfis diferem no tempo de reação (0,7, 0,35 e 0,15 s), no descuido (60%,
25%, 3%) e nos hábitos: o fraco nunca troca de roupa.

Resultados de 300 missões por linha:

| Contrato | Bot | Concluídas | Sem rastro | Abaixo do tempo | Tempo médio |
|---|---|---|---|---|---|
| Startup | Weak | 89% | 80% | 85% | 80s |
| Startup | Medium | 97% | 97% | 92% | 85s |
| Startup | Strong | 99% | 99% | 98% | 73s |
| Agency | Weak | 70% | 46% | 67% | 104s |
| Agency | Medium | 79% | 62% | 66% | 131s |
| Agency | Strong | 92% | 87% | 72% | 141s |
| Bank | Weak | 32% | 12% | 32% | 116s |
| Bank | Medium | 73% | 59% | 65% | 154s |
| Bank | Strong | 83% | 72% | 57% | 179s |
| Laboratory | Weak | 37% | 20% | 36% | 106s |
| Laboratory | Medium | 50% | 37% | 43% | 163s |
| Laboratory | Strong | 73% | 71% | 51% | 185s |
| Tower | Weak | 21% | 6% | 21% | 176s |
| Tower | Medium | 44% | 38% | 39% | 222s |
| Tower | Strong | 66% | 64% | 45% | 251s |
| Headquarters | Weak | 26% | 17% | 26% | 118s |
| Headquarters | Medium | 32% | 19% | 30% | 182s |
| Headquarters | Strong | 52% | 40% | 38% | 202s |

O que os números dizem:

- a startup é fácil até para o bot descuidado, como um primeiro contrato deve ser;
- do banco em diante, ignorar os disfarces falha na maioria das vezes;
- o último contrato ainda é um cara ou coroa para o melhor bot.

O que eles não dizem: se é *divertido* e quão difícil é para pessoas. O bot conhece o prédio de cor e
enxerga no escuro, mas nunca faz barulho, mexe em uma luz ou usa o elevador. A primeira versão deste
jogo também tinha bons números. Foi preciso uma pessoa jogar para dizer que era chato.

`BalanceTests` repete uma versão curta desta tabela, então um ajuste "inofensivo" que dificulte o
primeiro contrato quebra os testes.

## Modo de debug

Em builds de Debug, F9 conclui a missão e F10 faz o agente ser capturado. Os dois passam pelo final
normal (`Mission.ForceEnd`), então eventos, estrelas e saves se comportam como em uma missão real.

Anterior: [3. Receitas](../03-how-to/README.pt-BR.md) · Próximo: [5. Áudio](../05-audio/README.pt-BR.md)
