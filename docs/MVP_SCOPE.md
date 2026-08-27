# RIFTBORN — MVP Scope & Dependency Order

The vertical slice is not "all 17 MVP features half-built". It is **the 30-second loop, working and fun**, plus the seams for everything else.

## The loop we must prove first

```
Battle → Reward → 3 skill choices → Next battle → Build gets stronger
   → Elite → Boss → Loot → Permanent upgrade → New run
```

If this is not fun, no shop, guild, pet, mount or PvP system will save it.

---

## System dependency graph

Build order is forced by these arrows. Nothing above may be started before everything it points to exists.

```
Foundation (Rng, math)
   └─► Stats (StatSheet, StatModifier)
          └─► Content definitions (Hero/Enemy/Ability/Status/RunSkill)
                 └─► Damage pipeline
                        ├─► Status effects
                        ├─► Abilities
                        └─► Triggers
                               └─► BattleSimulation
                                      ├─► RunLoadout (acquired skills → combatant)
                                      │      └─► Skill drafting (3 cards)
                                      └─► RunController (encounter state machine)
                                             ├─► Presentation (battle view, floaters)
                                             ├─► UI (HUD, card select, results)
                                             └─► Progression + Save
                                                    └─► Idle rewards
```

---

## Status

### Done — Stage 1 (playable loop)

| # | Feature | Where |
|---|---|---|
| 1 | Deterministic RNG, stat system | `Core/Foundation`, `Core/Stats` |
| 2 | Data-driven content model | `Core/Content` |
| 3 | Varyn — hero with real stats + signature ability | `Core/Content/StarterContent.cs` |
| 4 | Central damage pipeline | `Core/Combat/DamageCalculator.cs` |
| 5 | Status effects (bleed, marks, buffs, stun-ready) | `Core/Combat/StatusRuntime.cs` |
| 6 | Trigger system (on-hit / crit / kill / periodic / low-HP) | `Core/Combat/TriggerRuntime.cs` |
| 7 | Summons | `Core/Combat/EffectResolver.cs` |
| 8 | Auto battle simulation, 20 Hz fixed tick | `Core/Combat/BattleSimulation.cs` |
| 9 | Normal / Elite / Boss enemies with distinct kits | `Core/Content/StarterContent.cs` |
| 10 | 3-card roguelike draft with rarity weighting | `Core/Run/RunSkillDraft.cs` |
| 11 | Skills genuinely change the next battle | `Core/Run/RunLoadout.cs` |
| 12 | Synergy detection (Blood Reaper) | `Core/Run/RunLoadout.cs` |
| 13 | Run state machine, encounter ladder | `Core/Run/RunController.cs` |
| 14 | Equipment model feeding stats | `Core/Progression/Equipment*.cs` |
| 15 | Hero level / XP / Power | `Core/Progression` |
| 16 | Save DTOs + `ISaveStore` abstraction | `Core/Save` |
| 17 | Unity presentation, HUD, card select screen | `Unity/Presentation`, `Unity/UI` |
| 18 | ScriptableObject authoring layer + content generator | `Unity/Content`, `Game/Editor` |
| 19 | Headless balance probe over complete runs | `tools/CoreTests` |

### Next — Stage 2 (completes the MVP list)

- Board / dice movement as `BoardEncounterSource` (`IEncounterSource` already exists for it)
- Loot drops + rarity reveal screen
- Permanent progression screen (hero upgrade, talents)
- Offline / idle reward calculation (8h cap)
- Local save wiring end-to-end

### Deliberately NOT started

Shop · Pet · Mount · Guild · Arena · Season Pass · Monetisation · Endless Abyss.

Architecture supports all of them. None gets a line of code until Stage 1 is *fun*.

---

## Measured balance

From `dotnet run --project tools/CoreTests -- --balance`, 400 runs per strategy:

| | Random picks | Reads the cards |
|---|---|---|
| Clear rate | 21% | **54%** |
| Runs reaching a synergy | 3% | 26% |
| Build growth (boss DPS / encounter-1 DPS) | 2.25x | **2.63x** |
| Health entering the boss | 61% | 81% |

Encounter pacing: normal **9.2s**, elite **18.7s**, boss **27s**. A full run is 2-3 minutes.

The gap between the two columns is the design working: the game is playable without thinking
and meaningfully better when you do. Re-run the probe after any change to `StarterContent`.

## Definition of "fun" for Stage 1

Measurable, not vibes:

1. A run is 3–5 minutes.
2. The player makes a decision at least every 25 seconds.
3. By encounter 6 the hero must visibly kill faster than at encounter 1 (target: 2.5× DPS).
4. At least one draft per run should present a genuinely hard choice, not an obvious pick.
5. Losing must feel like a build problem, not a dice problem.
