| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Investigação e contratos

Um jogo de furtividade precisa de um motivo para estar no prédio. Aqui é um pequeno quebra-cabeça
lógico, escrito de novo a cada missão.

## O caso

Cada funcionário tem quatro traços: cabelo, acessório, crachá e hábito, com quatro valores cada.
O espião é um deles e não faz nada de especial: passeia e faz pausas como todo mundo. Só as pistas
o entregam, e cada pista afirma um traço do espião.

Você descobre as pistas vasculhando mesas, e os traços **observando** as pessoas: um segundo a até
140 px, sem nada no meio. O dossiê então compara os dois.

## Mistérios que sempre têm solução

Traços e pistas aleatórios serviriam muitas vezes para duas pessoas, ou para nenhuma.
`CaseFile.Create` não conta com a sorte; constrói e depois confere:

1. Sorteia o espião e escolhe os traços que as pistas vão contar.
2. Para cada pista, acrescenta uma **isca**: uma cópia do espião com exatamente aquele traço
   trocado.
3. Preenche os lugares restantes com pessoas aleatórias.
4. Conta quem combina com todas as provas. Se não for exatamente uma pessoa, recomeça.

O passo 2 é o que torna o quebra-cabeça bom. Pule uma pista, e a isca dela ainda combina: toda
pista importa. O passo 4 é o que o torna *correto*, e um teste o repete em 3.000 casos gerados.

Exemplo, com duas pistas ("cabelo ruivo", "usa óculos"):

| Pessoa | Cabelo | Acessório | Contradições |
|---|---|---|---|
| Ana, quem espiona | ruivo | óculos | 0 |
| Bruno, primeira isca | loiro | óculos | 1 |
| Clara, segunda isca | ruivo | chapéu | 1 |
| Diego, aleatório | grisalho | cachecol | 2 |

## Provas plantadas

Na torre, uma pista extra é falsa. Ela sempre contradiz uma verdadeira ("crachá verde", "crachá
roxo"), então o jogador percebe que há algo errado, mas não qual delas mente.

Seria fácil criar regras especiais para isso. Uma desigualdade basta:

```csharp
// Descartado quando contradições > pistas plantadas.
found.Count(trait => person[KindOf(trait)] != trait) <= plantedClues
```

Sem mentiras, uma contradição descarta um suspeito. Com uma mentira, o espião contradiz exatamente
uma pista, a falsa, então são necessárias duas contradições para descartar alguém. O gerador
garante que todos os outros tenham ao menos duas.

<table>
<tr>
<td align="center"><img src="../media/images/dossier-tower.png" alt="Cinco pistas, uma delas falsa: duas contradições descartam um suspeito"><br><sub>Cinco pistas, uma delas falsa: duas contradições descartam um suspeito</sub></td>
</tr>
</table>

## A acusação

Nada impede você de acusar cedo. É uma aposta: uma acusação errada dispara o alarme, custa a
estrela "sem deixar rastro", e a segunda encerra a missão (a terceira, na startup). O dossiê nunca
diz "este é o espião". Ele risca pessoas e deixa o último passo para você.

## Os contratos

| Contrato | Andares | Suspeitos | Pistas | Guardas | Novidade | Estrelas para abrir | Tempo-alvo |
|---|---|---|---|---|---|---|---|
| A Startup | 3 | 4 | 2 | 1 novato | Vasculhar, observar, acusar | 0 | 1:30 |
| A Agência | 3 | 5 | 3 | 2 oficiais | Zonas e disfarces | 1 | 2:00 |
| O Banco | 4 | 6 | 3 | 3 oficiais | Elevador, uniforme de guarda | 3 | 2:20 |
| O Laboratório | 4 | 6 | 4 | 3 oficiais | Câmeras, jaleco | 5 | 2:50 |
| A Torre | 5 | 8 | 4 + 1 falsa | 4 oficiais | Provas plantadas | 8 | 3:40 |
| O Quartel-General | 5 | 8 | 4 | 5 veteranos | Escuridão, espião em fuga | 11 | 3:20 |

A startup não tem zonas restritas, então só vasculhar e correr parecem estranhos. O resto pode
esperar. No quartel-general, o espião joga uma bomba de fumaça (0,6 s) e corre para a rua a
140 px/s, e você corre a 185: alcançá-lo é questão de pegar a escada certa.

## Estrelas

| Estrela | Condição |
|---|---|
| Contrato cumprido | Desmascarar o espião e sair |
| Sem deixar rastro | Nenhum alarme, nenhuma acusação errada |
| Abaixo do tempo | Terminar dentro do tempo-alvo |

Os contratos abrem pelo **total** de estrelas, nunca mais que duas por contrato anterior mais uma
(um teste confere). Quem empacar em um contrato pode voltar e melhorar outro.

## Equilíbrio por simulação

`BalanceSimulator` joga com um bot que segue o mesmo ciclo de uma pessoa: disfarçar-se, vasculhar,
observar, acusar, sair. Ele se esconde dos guardas e não olha a solução. Os três perfis diferem no
tempo de reação (0,7, 0,35 e 0,15 s), no descuido (60%, 25%, 3%) e nos hábitos: o fraco nunca troca
de roupa.

Resultados de 300 missões por linha:

| Contrato | Bot | Concluídas | Sem rastro | Abaixo do tempo | Tempo médio |
|---|---|---|---|---|---|
| Startup | Weak | 95% | 90% | 95% | 52s |
| Startup | Medium | 99% | 96% | 99% | 52s |
| Startup | Strong | 100% | 100% | 100% | 42s |
| Agency | Weak | 83% | 78% | 83% | 65s |
| Agency | Medium | 95% | 89% | 93% | 73s |
| Agency | Strong | 100% | 100% | 100% | 66s |
| Bank | Weak | 40% | 15% | 37% | 100s |
| Bank | Medium | 97% | 94% | 96% | 87s |
| Bank | Strong | 98% | 94% | 97% | 77s |
| Laboratory | Weak | 13% | 3% | 13% | 107s |
| Laboratory | Medium | 75% | 66% | 75% | 107s |
| Laboratory | Strong | 100% | 100% | 100% | 108s |
| Tower | Weak | 17% | 9% | 17% | 126s |
| Tower | Medium | 74% | 60% | 74% | 143s |
| Tower | Strong | 71% | 66% | 71% | 144s |
| Headquarters | Weak | 11% | 5% | 11% | 111s |
| Headquarters | Medium | 50% | 39% | 49% | 133s |
| Headquarters | Strong | 53% | 47% | 53% | 123s |

O que os números dizem:

- a startup é fácil até para o bot descuidado, como um primeiro contrato deve ser;
- do banco em diante, ignorar os disfarces falha na maioria das vezes, que é a lição da agência;
- o último contrato ainda é um cara ou coroa para o melhor bot.

O que eles não dizem: se é *divertido* e quão difícil é para pessoas. O bot conhece o prédio de
cor, enxerga no escuro e nunca usa o elevador. Pessoas precisam de mais tempo, então os tempos-alvo
ficam cerca de 50 a 75% acima da média do bot médio, e quase todo bot que termina fica abaixo do
tempo.

`BalanceTests` repete uma versão curta desta tabela, então um ajuste "inofensivo" que dificulte o
primeiro contrato quebra o build.

## Modo de debug

Em builds de Debug, F9 conclui a missão e F10 faz o agente ser capturado. Os dois passam pelo final
normal (`Mission.ForceEnd`), então eventos, estrelas e saves se comportam como em uma missão real.

Anterior: [3. Receitas](../03-how-to/README.pt-BR.md) · Próximo: [5. Áudio](../05-audio/README.pt-BR.md)
