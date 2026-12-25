| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Investigation and contracts

A stealth game needs a reason to be in the building. Here it is a small logic puzzle, written
again for every mission.

## The case

Each employee has four traits: hair, accessory, badge and habit, with four values each. The spy
is one of them, and does nothing special: they stroll and take breaks like everybody else. Only
the clues give them away, and each clue states one trait of the spy.

You learn the clues by searching desks and the traits by **observing** people: a second within
140 px, with nothing in between. The dossier then compares both.

## Mysteries that can always be solved

Random traits and random clues would often fit two people, or none. `CaseFile.Create` does not
hope; it builds and then checks:

1. Draw the spy, and pick the traits the clues will tell.
2. For each clue, add a **decoy**: a copy of the spy with exactly that trait changed.
3. Fill the remaining places with random people.
4. Count who fits all the evidence. If it is not exactly one person, start over.

Step 2 is what makes the puzzle good. Skip a clue, and its decoy still fits: every clue matters.
Step 4 is what makes it *correct*, and a test repeats it for 3,000 generated cases.

Worked example, with two clues ("red hair", "wears glasses"):

| Person | Hair | Accessory | Contradictions |
|---|---|---|---|
| Ana, the spy | red | glasses | 0 |
| Bruno, first decoy | blond | glasses | 1 |
| Clara, second decoy | red | hat | 1 |
| Diego, random | gray | scarf | 2 |

## Planted evidence

In the tower, one extra clue is false. It always contradicts an honest one ("green badge",
"purple badge"), so the player can notice that something is wrong, but not which one lies.

It would be easy to add special rules for this. One inequality is enough:

```csharp
// Cleared when contradictions > planted clues.
found.Count(trait => person[KindOf(trait)] != trait) <= plantedClues
```

With no lies, one contradiction clears a suspect. With one lie, the spy contradicts exactly one
clue, the lie, so it takes two contradictions to clear somebody. The generator makes sure that
everyone else has at least two.

<table>
<tr>
<td align="center"><img src="../media/images/dossier-tower.png" alt="Five clues, one of them false: two contradictions clear a suspect"><br><sub>Five clues, one of them false: two contradictions clear a suspect</sub></td>
</tr>
</table>

## The accusation

Nothing stops you from accusing early. It is a bet: a wrong accusation raises the alarm, costs
the "not a trace" star, and the second one ends the mission (the third, in the startup). The
dossier never says "this is the spy". It crosses people out, and leaves the last step to you.

## The contracts

| Contract | Floors | Suspects | Clues | Guards | New idea | Stars to open | Par |
|---|---|---|---|---|---|---|---|
| The Startup | 3 | 4 | 2 | 1 rookie | Search, observe, accuse | 0 | 1:30 |
| The Agency | 3 | 5 | 3 | 2 officers | Zones and disguises | 1 | 2:00 |
| The Bank | 4 | 6 | 3 | 3 officers | Elevator, guard uniform | 3 | 2:20 |
| The Laboratory | 4 | 6 | 4 | 3 officers | Cameras, lab coat | 5 | 2:50 |
| The Tower | 5 | 8 | 4 + 1 false | 4 officers | Planted evidence | 8 | 3:40 |
| Headquarters | 5 | 8 | 4 | 5 veterans | Darkness, fleeing spy | 11 | 3:20 |

The startup has no restricted zones, so the only ways to look odd are searching and running.
Everything else can wait. In the headquarters the spy throws a smoke bomb (0.6 s) and runs for
the street at 140 px/s, and you run at 185: catching them is a matter of taking the right
stairs.

## Stars

| Star | Condition |
|---|---|
| Contract fulfilled | Expose the spy and get out |
| Not a trace | No alarm, no wrong accusation |
| Under par time | Finish within the par |

Contracts open by the **total** of stars, never more than two per earlier contract plus one (a
test checks it). A player stuck on one contract can go back and polish another.

## Balance by simulation

`BalanceSimulator` plays with a bot that follows the same loop as a person: dress up, search,
observe, accuse, leave. It hides from guards and does not look at the solution. Three profiles
differ in reaction time (0.7, 0.35 and 0.15 s), carelessness (60%, 25%, 3%) and habits: the weak
one never changes clothes.

Results of 300 missions per row:

| Contract | Bot | Completed | Not a trace | Under par | Average time |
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

What the numbers say:

- the startup is easy even for the careless bot, as a first contract should be;
- from the bank on, ignoring the disguises fails most of the time, which is the lesson of the
  agency;
- the last contract is still a coin toss for the best bot.

What they do not say: whether it is *fun*, and how hard it is for people. The bot knows the
building by heart, sees in the dark, and never takes the elevator. People need more time, so the
par times are about 50 to 75% above the average of the medium bot, and almost every bot that
finishes is under par.

`BalanceTests` repeats a short version of this table, so a "harmless" tweak that makes the first
contract hard breaks the build.

## Debug mode

In Debug builds, F9 completes the mission and F10 gets the agent captured. Both go through the
normal ending (`Mission.ForceEnd`), so events, stars and saves behave as in a real mission.

Previous: [3. How-to recipes](../03-how-to/README.md) · Next: [5. Audio](../05-audio/README.md)
