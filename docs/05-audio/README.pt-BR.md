| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 5. Áudio: sons e música sem arquivos de áudio

O jogo não traz nenhum arquivo `.wav` ou `.mp3`. Todo som é **sintetizado no código** quando o
jogo abre e entregue ao MonoGame como um `SoundEffect`.

## Como um som é feito

Som é uma lista de números (*amostras*), dezenas de milhares por segundo, que descrevem como
o alto-falante se mexe. `ToneGenerator` escreve esses números:

1. **Oscilador:** uma onda que se repete. A onda *quadrada* soa áspera (o fliperama
   clássico); a *triangular* soa suave, mais perto de uma flauta.
2. **Deslize de altura:** a frequência vai de um valor inicial a um final. Subindo soa alegre;
   descendo soa como uma perda.
3. **Envelope:** o volume ao longo do tempo. Uma subida de 4 ms evita estalos; o desvanecer
   linear dá o "blip".
4. **PCM de 16 bits:** cada amostra vira um número entre -32768 e 32767, o formato que o
   MonoGame toca.

Exemplo: `ToneGenerator.Generate(523f, 1046f, 0.22f, Waveform.Triangle, 0.42f)` dura 220 ms,
então tem `44100 x 0,22 = 9702` amostras, e sua altura sobe uma oitava (de 523 Hz a 1046 Hz): o
sininho de um papel.

## Os sons de uma missão

| Som | Receita | Sensação |
|---|---|---|
| `PaperTaken` | Triangular, 523 → 1046 Hz, 220 ms | Uma oitava acima, e mais agudo a cada papel |
| `SearchEmpty` | Triangular, 300 → 240 Hz, 120 ms | Um dar de ombros |
| `Disguise` | Triangular, 360 → 720 Hz, 140 ms | Roupa nova |
| `Hide` | Quadrada suave, 190 → 130 Hz, 90 ms | A porta de um armário |
| `Knock` | Quadrada, 210 → 120 Hz, 80 ms | Os nós dos dedos na parede |
| `LightSwitch` | Quadrada, 900 → 500 Hz, 30 ms | Clique |
| `SafeClick` | Quadrada, 1200 → 700 Hz, 40 ms | Um clique mais alto, que todos ouvem |
| `Odd` | Triangular, 260 → 390 Hz, 200 ms | "Hã?": sobe, como uma pergunta |
| `Tension` | Triangular, 110 → 80 Hz, 110 ms | Um coração, mais rápido quanto mais perto do alarme |
| `Alarm`, `AlarmEnd` | Quadrada, 700 → 420 Hz; triangular, 440 → 330 Hz | Perigo e alívio |
| `Siren` | Triangular, 440 → 740 Hz, 800 ms, repetida | O cerco |
| `SpyRevealed` | Quadrada, 220 → 110 Hz, 600 ms | Alguém parou de fingir |
| `Elevator` | Triangular, 1046 Hz, 350 ms | "Ding" |
| `Completed`, `Failed` | Subida longa, descida longa | O fim da missão |
| `Star` | Subida curta, mais aguda a cada estrela | Estrelas aparecendo uma a uma |

O coração é um aviso *antes* da punição: começa com a suspeita em 65 e acelera de uma batida a cada
0,75 s até uma a cada 0,3 s. No quartel-general, ele também bate enquanto o espião está no mesmo
andar: os ouvidos sabem antes dos olhos.

A altura de uma estrela é definida na hora de tocar (`AudioService.Play(cue, pitch)`), sem
sintetizar de novo: o MonoGame desloca o mesmo buffer até uma oitava para cima ou para baixo.

## A música

`Audio/Music/` tem um sintetizador minúsculo:

- `Song` e `Note` descrevem a música como dados (altura, início, duração, instrumento).
- `MenuTheme` é a partitura: 16 compassos a 112 BPM em ré menor, acordes Dm - Dm - Bb - A7, uma
  variação passando por Gm e uma seção do meio mais clara (F - C - Gm - Dm) sem bateria.
- O **baixo caminha** em notas curtas a cada tempo: fundamental, quinta, oitava, quinta. São os
  passos de alguém de casaco longo atravessando um saguão vazio.
- `SongRenderer` transforma a partitura em amostras: melodia com um vibrato leve, acordes
  quebrados, baixo e um bumbo suave, e depois um filtro passa-baixa delicado.

### Regras que a deixam agradável por horas

| Regra | Por quê | Conferido por |
|---|---|---|
| Melodia só em D F G A C (pentatônica de ré menor) | Nenhuma nota dissonante sobre nenhum acorde | `MusicTests` |
| Nada acima de G5 (784 Hz) | Sons agudos cansam o ouvido | `MusicTests` |
| Um loop completo de 16 compassos (64 tempos) | O loop nunca tropeça | `MusicTests` |
| Toda nota termina dentro do loop | Nenhuma nota é cortada quando o loop recomeça | `MusicTests` |
| Ondas triangulares e filtro passa-baixa | Timbre suave, sem aspereza | — |
| Pausas e uma seção sem bateria | O ouvido descansa | — |
| Pico em 0,55 | Nunca mais alta que o jogo | `MusicTests` (pico) |

`MusicService` toca em loop com transições suaves: toca nos menus (e no menu de pausa), some
durante as missões e volta de onde parou.

Anterior: [4. Contratos e equilíbrio](../04-contracts-and-balance/README.pt-BR.md) · Voltar ao [README](../../README.pt-BR.md)
