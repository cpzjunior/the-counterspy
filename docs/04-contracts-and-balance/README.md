| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Contracts and balance

How a mission builds tension, what each contract adds, and how the numbers were found.

## One curve per mission

A stealth mission has a natural problem: once the job is done, the way out is a walk. Here the job
itself makes the way out harder.

| Moment | What changes | What the player feels |
|---|---|---|
| Entering | Guards stroll and rest | "I have time" |
| First paper | They walk 25% faster and rest less | "They noticed" |
| Second paper | They see 25% farther and change floors | "Nowhere is safe" |
| Last paper | Alarm, countdown, everybody hunts | "Run!" |
| The way out | One guard at the exit, silence | "Wait... now!" |

The quiet part at the end matters as much as the siren. Tension needs contrast, and sitting in a
locker while footsteps pass by is the best moment of the game.

The papers also replaced a rule. In the first version the player had to find the spy among the
employees and accuse them. It was a nice puzzle, but it asked for calm thinking in a game about
nerves, and the end fell flat. Now the papers name the spy, and the epilogue delivers the name.
**Removing a good idea that pulls in another direction is also design.**

## The contracts

| Contract | Floors | Papers | Guards | New idea | Stars to open | Par |
|---|---|---|---|---|---|---|
| The Startup | 3 | 2 | 1 rookie | Search, hide, make noise | 0 | 1:50 |
| The Agency | 3 | 3 | 2 officers | Zones, disguises, light switches | 1 | 2:40 |
| The Bank | 4 | 3, one in the vault | 3 officers | Elevator, guard uniform | 3 | 3:10 |
| The Laboratory | 4 | 3 | 3 officers | Cameras, blind in the dark | 5 | 3:20 |
| The Tower | 5 | 4, two in safes | 3 officers | Safes | 8 | 4:20 |
| Headquarters | 5 | 3 | 3 veterans | Darkness, the spy hunts | 11 | 3:50 |

One new idea per contract, and each idea meets the old ones: the switch learned in the agency is
what beats the cameras of the laboratory.

**Safes** turn time into a decision. Opening one takes 5 seconds, and every 1.5 seconds it clicks
loudly enough for guards within 240 px. The progress stays, so the player chooses: finish now, or
stop, hide and come back.

<table>
<tr>
<td align="center"><img src="../media/images/mission-tower.png" alt="The tower: opening a safe on the fourth floor"><br><sub>The tower: opening a safe on the fourth floor</sub></td>
</tr>
</table>

Papers are drawn among the desks in every mission, except in the vault (`K` on the map) and the
safes (`X`), which always hold one.

## Stars

| Star | Condition |
|---|---|
| Contract fulfilled | Get out with every paper |
| Not a trace | No alarm before the last paper |
| Under par time | Finish within the par |

The alarm of the last paper is unavoidable, so it does not cost a star. Contracts open by the
**total** of stars, never more than two per earlier contract plus one (a test checks it). A player
stuck on one contract can go back and polish another.

## Balance by simulation

`BalanceSimulator` plays with a bot that follows the same loop as a person: dress up, search, hide,
leave. Three profiles differ in reaction time (0.7, 0.35 and 0.15 s), carelessness (60%, 25%, 3%)
and habits: the weak one never changes clothes.

Results of 300 missions per row:

| Contract | Bot | Completed | Not a trace | Under par | Average time |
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

What the numbers say:

- the startup is easy even for the careless bot, as a first contract should be;
- from the bank on, ignoring the disguises fails most of the time;
- the last contract is still a coin toss for the best bot.

What they do not say: whether it is *fun*, and how hard it is for people. The bot knows the building
by heart and sees in the dark, but it never makes a noise, touches a light or takes the elevator. The
first version of this game had good numbers too. It took a person playing it to say that it was
boring.

`BalanceTests` repeats a short version of this table, so a "harmless" tweak that makes the first
contract hard fails the tests.

## Debug mode

In Debug builds, F9 completes the mission and F10 gets the agent captured. Both go through the
normal ending (`Mission.ForceEnd`), so events, stars and saves behave as in a real mission.

Previous: [3. How-to recipes](../03-how-to/README.md) · Next: [5. Audio](../05-audio/README.md)
