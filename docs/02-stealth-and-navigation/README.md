| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. Stealth and navigation

This chapter follows one step of the game, from the keys to a guard saying "Hm?".

## The loop

MonoGame calls `Update` 60 times per second with a fixed step, and `Mission` never accepts a
step longer than 1/20 s. A hiccup slows the game down instead of teleporting people through
walls. Inside `Mission.Update` the order matters:

1. elevators, 2. agent, 3. employees, 4. doors, 5. guards, 6. cameras, 7. the spy, 8. lights,
9. suspicion, 10. witnesses, 11. endings.

Doors come before guards, so a guard looks through a door that just opened in the same step.

## A building is a tiny graph

Seen from the side, there is only one interesting question on the way to a place: *which
stairs?* So there is no grid search here. `Navigator` treats each stair landing as a node:

- landings on the same stretch of floor are connected, at the cost of the distance;
- landings above each other are connected, at the cost of 110 px (about a second of walking);
- **Floyd-Warshall** computes the shortest distance between every pair, once per building.

With about a dozen landings, that is a triple loop of a dozen: nothing. Each later question
tries "nearest landing here, nearest landing there" and answers with one step: *walk to X,
then go up*. Following a route is asking again after each step, so a target that moves is not
a special case.

Elevators are **not** in the graph, on purpose. Guards and employees use the stairs, so the
elevator is the agent's own way out. A design decision made by leaving something out. There is one
exception: the spy of the headquarters gets a second `Navigator` that includes the elevators.

## Can they see me?

`Guard.CanSee` asks cheap questions first:

1. Same floor, and not on the stairs?
2. In front, within the sight range (200 to 270 px, a quarter more after two papers)?
3. Not in a dark room, or within 70 px?
4. Nothing in between? `BuildingMap.IsClear` looks for walls and **closed doors**.

Doors open for anyone within 32 px and close behind them. That makes them the most useful
stealth tool in the building, and nobody had to program "use the door to hide".

What is drawn is what is checked: `BuildingArt.AddGuardCone` ends the light cone where
`Mission.SightEndOf` says the view ends. If the cone does not touch you, you were not seen.

## From conduct to suspicion

`SuspicionRules.Judge` is a pure function: a `Conduct` goes in, a reason and a rate come out.

| Conduct | Suspicion per second |
|---|---|
| Searching or changing clothes | 50 x the outfit's factor |
| In a zone where the outfit does not belong | 44 |
| Wearing an outfit from the last alarm | 40 |
| In a guard uniform, within 60 px of a guard | 34 |
| Running | 28 |
| Standing within 90 px of a guard, in any outfit | 22 |

Only the **oddest** thing counts, and only the **surest** witness. Adding everything up would
be easier to write, and impossible to explain to the player in one line on the screen.

The rate is multiplied by the distance (1.4 next to the guard, 0.6 at the edge of the view) and
by the contract's own factor. Worked example: searching as a visitor, 120 px from an officer
who sees 240 px. The factor is `1.4 - 0.8 x 0.5 = 1.0`, so suspicion grows by 50 per second. A
search takes 2 s: it ends exactly at 100, the alarm. Search behind a door instead, or in the dark.

At 45 the guard walks over to have a look. At 100 the alarm goes off. When nobody finds the
agent odd, suspicion waits one second and then falls by 14 per second.

## Disguises

| Outfit | Opens | Searching looks... | Weakness |
|---|---|---|---|
| Visitor | public | odd (x1) | almost everything is off limits |
| Cleaner | offices | odd (x0.8) | cleaners do not read files |
| Office clothes | offices | less odd (x0.5) | only offices, but employees notice only within 80 px |
| Lab coat | offices, technical | less odd (x0.5) | hangs deep in the building |
| Uniform | everything | less odd (x0.5) | real guards see through it within 60 px |

In the first version of this game, the right clothes made guards harmless, and the tension was gone.
Now a disguise only **buys time**: within 90 px, suspicion rises whatever you wear. Walking past a
guard costs a little; standing next to one costs a lot.

An alarm makes the outfit **wanted** for 20 seconds. Changing clothes ends that at once, which
gives racks a second use.

## Light, noise and witnesses

Avoiding guards is only half of stealth. The other half is changing the room:

| Tool | What it does | What it costs |
|---|---|---|
| Noise | Guards within 380 px on the floor come to look | They come to *you*; 4 s until the next one |
| Light switch | In the dark, people see 70 px and cameras nothing | After 8 s a guard comes to turn it on |
| Locker | Out of sight | Time, and the nerve to wait |

Each tool attracts attention somewhere, so using it is a decision and not a reflex.

**Employees** do not mind strangers, but they do mind strangers going through a desk. One who sees it
within 160 px for 0.6 s sends the nearest free guard. A yellow "!" appears *before* the call: walk
away, and nothing happens. A warning before every penalty is a rule of this game.

## Guards who only know what they saw

```text
Patrol --(suspicion 45)--> Investigate --(nothing there)--> Patrol
Patrol --(alarm)--> Chase --(lost sight, reached last place)--> Search --(4 s)--> Patrol
```

The important detail is the target of `Chase`: not the agent, but the **last place the agent was
seen**. Slip through a door, and the guard runs to the door. Everything fun about fleeing comes
from that one line.

Three more decisions keep it fair:

- every guard runs slower than the agent (a test checks it);
- a chase starts with a moment of surprise, 0.8 to 1.6 s;
- climbing into a locker *in front of* a chasing guard does not work.

## The lockdown

The last paper always raises the alarm. What follows is a small script:

1. A **head start** of 3 seconds (5 in the startup), with a countdown on the screen.
2. The guard nearest to the exit runs there and **watches it** (`GuardState.Guarding`).
3. The others run to the empty desk, look around, and then **sweep** two more places each.

The order to watch the exit expires after 30 seconds, whatever happens. That single timer proves
that the mission can always be finished, and a test repeats the proof. Impatient players can knock
on a wall and slip past.

<table>
<tr>
<td align="center"><img src="../media/images/mission-agency.png" alt="The agency during the lockdown: the agent is in the locker"><br><sub>The agency during the lockdown: the agent is in the locker</sub></td>
</tr>
</table>

## The spy

In the headquarters, one more person joins the hunt. `SpyHunter` breaks the rules the player has
learned about guards: faster (174 px/s, against 170 of the best guard and 185 of the agent), takes
the elevator, sees through every disguise and never gives up.

What makes it bearable is what the spy does **not** know. When the trail ends, the spy guesses the
agent's *floor* about half of the time, never the exact place. Doors, lockers, darkness and noise
still work.

## Darkness

In the headquarters, guards see as far as always; only the player sees less. A dark image is
built apart, light is erased from it (agent, exit, elevators, flashlights, the spy's lamp), and the
result is laid over the building. Flashlights turn the guards' cones, which were a help, into the
only thing you can see from afar.

<table>
<tr>
<td align="center"><img src="../media/images/mission-headquarters.png" alt="The headquarters: the spy, in the red circle, has just dropped the act"><br><sub>The headquarters: the spy, in the red circle, has just dropped the act</sub></td>
</tr>
</table>

Previous: [1. Architecture](../01-architecture/README.md) · Next: [3. How-to recipes](../03-how-to/README.md)
