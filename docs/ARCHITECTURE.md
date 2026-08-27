# RIFTBORN — Technical Architecture

> Idle Roguelike RPG · Unity · Portrait Mobile (Android / iOS)
> Status: vertical slice in progress. This document is the contract every new system must respect.

---

## 1. The one rule

**Game logic never references `UnityEngine`.**

The project is split into two assemblies:

| Assembly | Location | References Unity? | Responsibility |
|---|---|---|---|
| `Riftborn.Core` | `Assets/Game/Core` | **No** (`noEngineReferences: true`) | Rules, math, simulation, state, save models |
| `Riftborn.Unity` | `Assets/Game/Unity` | Yes | Rendering, input, UI, audio, file IO, ScriptableObject authoring |
| `Riftborn.Editor` | `Assets/Game/Editor` | Yes (editor only) | Content generation tools, scene setup |
| `Riftborn.Tests.EditMode` | `Assets/Tests/EditMode` | Test-only | NUnit tests against Core |

The `noEngineReferences` flag in `Riftborn.Core.asmdef` makes this **compiler-enforced**, not a convention people forget.

### Why this is not over-engineering

Four features on the roadmap are impossible without it:

1. **Idle / offline rewards** — must simulate battles with no scene loaded.
2. **Endless Abyss** — batch-simulate hundreds of floors to compute a player's ceiling.
3. **Async PvP (Arena)** — replay a battle from an opponent snapshot, deterministically, possibly server-side.
4. **CI** — `dotnet build && dotnet run` runs the full rules test suite in seconds without a Unity licence.

Retro-fitting this after 40k lines of `MonoBehaviour` is a rewrite. Doing it on day one costs two `.asmdef` files.

---

## 2. Layer map

```
┌──────────────────────────────────────────────────────────┐
│  Riftborn.Unity                                          │
│                                                          │
│  Bootstrap ── builds the runtime object graph            │
│  UI ──────── reads Core state, sends intents             │
│  Presentation ── consumes BattleEvent stream → juice     │
│  Content ── ScriptableObjects that BUILD Core data       │
│  Services ── SaveStore (file IO), Clock, Audio           │
└───────────────────────┬──────────────────────────────────┘
                        │ one-way dependency
┌───────────────────────▼──────────────────────────────────┐
│  Riftborn.Core                                           │
│                                                          │
│  Run ──────── RunController, drafting, encounter flow    │
│  Combat ───── BattleSimulation, damage, statuses         │
│  Progression ─ HeroState, levels, power, equipment       │
│  Content ──── plain-C# definitions + IContentCatalog     │
│  Stats ────── StatSheet, StatModifier                    │
│  Foundation ─ DeterministicRng, math                     │
│  Save ─────── DTOs + ISaveStore abstraction              │
└──────────────────────────────────────────────────────────┘
```

Core never calls up. Unity observes Core through **events** and **polled state**, never the reverse.

---

## 3. Data-driven content

Content is **plain C# definition objects** (`HeroDefinition`, `RunSkillDefinition`, ...). ScriptableObjects are an *authoring front-end* that produce those objects:

```
RunSkillAsset (ScriptableObject)  ──Build()──►  RunSkillDefinition (plain C#)
                                                        │
                                                        ▼
                                                  ContentCatalog
```

Consequences:

- Designers author in the Unity Inspector.
- Tests and headless simulation build the same definitions in code (`StarterContent`), no Unity assets required.
- Content can later come from a downloaded JSON/remote-config file with **zero changes to gameplay code** — just another `IContentCatalog` source.

`IContentCatalog` is the single lookup surface: `GetHero(id)`, `GetEnemy(id)`, `GetStatus(id)`, `GetAbility(id)`, `GetRunSkill(id)`, ...

### Adding content should require zero new C# classes

A run skill is expressed as data in four buckets:

| Bucket | Covers | Example |
|---|---|---|
| `Modifiers` | flat / % stat changes | Power Strike: `+25% Attack` |
| `Triggers` | *when X happens, do Y* | Blood Edge: `OnBasicAttackHit → ApplyStatus(bleed)` |
| `ConditionalAmps` | situational damage multipliers | Execution: `target HP < 20% → +120% damage` |
| `GrantsAbilityIds` | new active abilities | future |

`BehaviorId` is the escape hatch for genuinely unique cards — a registered `IRunSkillBehavior` looked up by id. Expect fewer than 5% of cards to need it. **Reach for data first.**

---

## 4. Deterministic simulation

`BattleSimulation` is a **fixed-timestep tick machine** (20 Hz, `TickDelta = 0.05s`). Unity calls `Advance(deltaTime)`, which drains an accumulator into whole ticks. Frame rate never changes the outcome.

Randomness comes from `DeterministicRng` (PCG32) held in **separate streams** per concern:

```
RunRandom
 ├── Combat   (crit, dodge, trigger chance)
 ├── Draft    (which 3 cards are offered)
 ├── Loot     (drops, affix rolls)
 └── Map      (board layout, dice)
```

Separate streams mean adding a crit roll can't shift tomorrow's loot table. A run is fully reproducible from `(seed, player decisions)` — which is what makes replays, bug reports, and Arena verification possible.

> **Known limitation:** we use `float`. Cross-platform bit-exact determinism (required only if a *server* must re-verify a client battle) would need fixed-point math. The seams are in place (`GameMath`); the swap is contained. Not needed for MVP.

---

## 5. Combat pipeline

Every point of damage in the game goes through **one** function: `DamageCalculator.Resolve`.

```
DamagePacket { source, target, baseAmount, damageType, tags, canCrit }
        │
        ├─ 1. dodge roll                    → Dodged, stop
        ├─ 2. outgoing amp   (DamageAmp, SkillDamage, BossDamage, StatusDamage)
        ├─ 3. conditional amps (Execution, "vs bleeding", ...)
        ├─ 4. crit roll      (CritChance → × CritDamage)
        ├─ 5. incoming amp   (target DamageTakenAmp — e.g. Void Mark)
        ├─ 6. mitigation     (Defense curve, DamageReduction)
        ├─ 7. shield absorb
        └─ 8. apply, emit events, fire triggers (lifesteal, OnTakeDamage, OnKill)
                                 → DamageResult
```

Adding a damage type, a resistance, or a new amp source means editing **one pipeline**, not hunting 30 call sites. This is the single most important structural decision in the combat code.

`DamageTag` is a `[Flags]` enum (`BasicAttack | Ability | DamageOverTime | Summon | AreaOfEffect`) so amps can target precisely — "+40% skill damage" and "+50% DoT damage" are the same mechanism.

### Status effects

`StatusDefinition` covers buffs, debuffs, DoTs and control in one type: duration, stack mode, tick interval, tick damage, stat modifiers, and flags (`Stun`, `Silence`, `Buff`, `Debuff`).

DoT damage **snapshots** the applier's Attack at apply time (standard ARPG practice) so a buff expiring mid-bleed does not retroactively weaken it.

### Trigger recursion

Triggers can cause damage which can fire triggers. `BattleContext` carries a depth counter capped at `MaxTriggerDepth = 3`. Infinite loops are structurally impossible.

---

## 6. Event stream drives the juice

The simulation emits value-type `BattleEvent`s into an `IBattleEventSink`:

```
BattleStart, BasicAttack, AbilityCast, Damage, Heal, ShieldGained,
StatusApplied, StatusExpired, Summon, Death, Dodge, BattleEnd
```

- **Core** does not know what a damage number *looks like*.
- **Presentation** subscribes and spawns floaters, screen shake, hit-stop, sounds.
- **Headless idle simulation** subscribes with `NullBattleEventSink` and pays nothing.

`BattleEvent` is a `readonly struct` passed by `in` — no per-hit garbage. On mobile, allocation in the combat loop is a frame-hitch generator.

---

## 7. Run flow

```
RunController (Core state machine)

  NotStarted ─StartRun()─► EncounterReady ─BeginEncounter()─► Battling
                                  ▲                              │
                                  │                        (sim resolves)
                                  │                              ▼
                             ChooseSkill()◄── ChoosingSkill ◄─ Victory
                                                                 │
                                                            Defeat│
                                                                 ▼
                                                              Failed
                             (last encounter cleared) ─► Completed
```

Encounters come from an `IEncounterSource`. Today that is `LinearEncounterSource` (a generated ladder: normals → elite → normals → boss). The **board/dice system plugs in as a second implementation** (`BoardEncounterSource`) without touching `RunController`, battle, or drafting. That is the whole point of the interface.

---

## 8. Persistence

`SaveService` owns versioned `SaveData` and delegates bytes to `ISaveStore`.

- Today: `FileSaveStore` (`Application.persistentDataPath`, atomic write via temp + replace).
- Later: `CloudSaveStore` — same interface, no gameplay changes.

`SaveData` uses **flat lists, not dictionaries**, so Unity's `JsonUtility` can serialise it on device without a third-party dependency. `SaveMigrator` handles `Version` bumps; never break old saves silently.

---

## 9. Conventions

- `readonly struct` for hot-path value types (`BattleEvent`, `StatModifier`, `DamagePacket`).
- No LINQ, no `foreach` over interfaces, no string concat inside the tick loop.
- Ids are lowercase snake_case strings (`varyn`, `rift_husk`, `blood_edge`) — stable, greppable, save-file friendly, remote-config friendly.
- One public type per file, filename matches type.
- Percent-type stats (`CritChance`, `Dodge`, `Lifesteal`) are stored **0..1** and modified with `Flat`. Magnitude stats (`Attack`, `MaxHealth`) are modified with `PercentAdd` (`0.25` = +25%).
- `Managers` are coordinators, not buckets. If a class exceeds ~300 lines, it is doing two jobs.

---

## 10. Testing

`Assets/Tests/EditMode` holds NUnit tests against Core.

The same test files compile **outside Unity** via `tools/CoreTests`, a dependency-free console runner with a tiny NUnit shim. Run:

```bash
dotnet run --project tools/CoreTests
```

This is the CI gate. It needs no Unity licence, no GPU, no network.

`tools/UnityTypeCheck` does the same for the Unity-facing assemblies, compiling them against a
hand-written stub of the engine API. It catches our own mistakes; it cannot catch a stub that
misrepresents Unity. Treat a green build as "self-consistent", not "verified" — see the header
comment in that project.

### Balance is measured, not guessed

`dotnet run --project tools/CoreTests -- --balance` simulates hundreds of complete runs and
reports encounter pacing, clear rate and build growth against the targets in MVP_SCOPE.md.
It models two players — one picking at random, one reading the cards — because a loop is only
healthy when both land in a sane band. Any change to content numbers should be justified by
its output.
