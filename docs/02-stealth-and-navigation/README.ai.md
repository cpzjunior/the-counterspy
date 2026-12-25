The game runs a fixed 60 Hz step; `Mission.Update` caps the step at 1/20 s and processes elevators, agent, employees, doors, guards, cameras, the spy, lights, suspicion, witnesses and endings, in that order, so guards look through doors that opened in the same step.

Movement: `Walker` holds a `Place`, a facing and a stairs timer (1 s per flight, out of sight, one flight per key press). The agent walks at 105 px/s and runs at 185; guards walk at 50 to 66 and run at 130 to 170; employees stroll at 48; the hunting spy runs at 174. Elevators (`Elevator`, 1.25 floors per second) are called and ridden by holding up or down; the rider is invisible while the car moves; orders are ignored while it is moving.

Navigation: `Navigator` builds a graph of stair landings (same walkable span: distance; same column on neighboring floors: 110 px), runs Floyd-Warshall once per building and answers `NextStep(from, to)` with the position to walk to and the stair direction. Elevators are excluded so that guards and employees never use them, which makes them the agent's escape route; `withElevators: true` includes them for the spy only.

Sight: `Guard.CanSee` checks the floor, facing, range (Rookie 200, Officer 240, Veteran 270 px; 25% more after two papers), darkness (70 px) and `BuildingMap.IsClear` (walls and closed doors). During a chase or search guards also notice the agent within 90 px behind them. Doors open for anyone within 32 px. Cone drawing uses `Mission.SightEndOf`, so what is drawn matches what is checked. Cameras (`SecurityCamera`) sweep 130 px to each side with a 55 px half-width over 7 s and see nothing in a dark room.

Suspicion (`SuspicionRules`, pure): Tampering 50/s times the outfit factor, Trespassing 44/s, Wanted 40/s, Impostor 34/s (guard uniform within 60 px of a guard, never on camera), Running 28/s, CloseLook 22/s (any outfit within 90 px of a guard). Only the highest reason of the surest witness counts, so one message can explain it. Multipliers: distance factor from 1.4 to 0.6 across the sight range (1 for cameras) and `MissionRules.SuspicionFactor`. Thresholds: 45 makes watching guards investigate, 100 raises the alarm. Decay is 14/s after 1 s without odd looks. After an alarm suspicion is 40.

Outfits: Visitor (Public, factor 1), Cleaner (Public, Office, 0.8), Office (Public, Office, 0.5), Technician (Public, Office, Tech, 0.5), Guard (all, 0.5, known to guards). An alarm marks the outfit as wanted for 20 s, refreshed while the alarm lasts; changing clothes clears it.

Tools: noise (`AgentCommand.Noise`, 380 px along the floor through doors, 4 s cooldown) makes guards investigate and the spy follow; light switches (`SpotKind.Switch`) darken a room between walls and doors, and after 8 s the nearest free guard is sent to the switch, any guard who passes it turns it on; lockers hide.

Witnesses: an employee facing the agent within 160 px (80 in office clothes, 70 in the dark) for 0.6 s while the agent searches, changes or cracks a safe sends the nearest patrolling guard, then rests 8 s. A "!" is drawn before the call.

Pressure (`Guard.Pressure`): after one paper guards walk 25% faster and rest 40% less; after two they see 25% farther and change floors with a chance of at least 0.4.

Lockdown: the last paper sets the phase to Leaving, raises the alarm without counting it, and gives `MissionRules.HeadStartSeconds`. Then the guard nearest to the exit is posted there (`Guard.Post`, 30 s, always expires) and the others chase to the last desk with two extra sweeps; a lone guard hunts instead of watching the exit.

Spy hunter (`SpyHunter`, when `MissionRules.SpyHunts`): takes over the body of a random employee after the head start, 174 px/s, sight 280 px, immune to disguises, looks around for 2.2 s where the trail ends and then guesses the agent's floor with a chance of 0.55, never the place.

Guards: Patrol (random far point on the span, pause, turn halfway; roam chance to other floors), Investigate, Chase (toward the last seen place, not the agent), Search (4 s). An alarm sends every guard who sees the agent plus the nearest one. Fairness: guards run slower than the agent (tested), are startled for 0.8 to 1.6 s before chasing, and lose an agent who hides or changes outfit unseen; hiding in view of a chasing guard fails (`KnowsHidingPlace`). Capture distance is 24 px.

Darkness (`MissionRules.IsDark`) only limits the player: `Renderer.DrawDarkness` erases light spots (agent 125 px, exit, elevators, guards, the spy's lamp) and flashlight beams from a dark overlay; guards see as usual. The bot also ignores darkness.
