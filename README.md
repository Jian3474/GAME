# RIFTBORN

**Idle Roguelike RPG** — portrait mobile (Android / iOS), Unity + C#.

```
Battle → Reward → 3 skill choices → Next battle → Build gets stronger
   → Elite → Boss → Loot → Permanent upgrade → New run
```

Auto battle. The player's decisions are which path, which card, which build, which gear,
which hero. Easy to play, difficult to master.

---

## Status

The **battle → card → battle** loop is implemented, tested and balance-probed.
See [`docs/MVP_SCOPE.md`](docs/MVP_SCOPE.md) for what is done and what is next.

- Hero: **Varyn**, Void Assassin — real stats, a signature ability, level growth
- 4 enemies: two normals, an elite with a bleed ability, a boss with an enrage phase
- 15 roguelike cards + 1 synergy, all data-driven
- Statuses, triggers, summons, conditional damage amps, shields, lifesteal
- Deterministic 20 Hz auto-battle simulation
- 73 passing Core tests, runnable without Unity

## Layout

```
Assets/Game/Core/      Rules. Pure C#, no UnityEngine. The game is in here.
Assets/Game/Unity/     Rendering, UI, input, file IO.
Assets/Game/Editor/    Content generation and scene setup tools.
Assets/Content/        Authored ScriptableObject assets.
Assets/Tests/EditMode/ NUnit tests against Core.
tools/CoreTests/       Runs those same tests outside Unity. The CI gate.
docs/                  Architecture and scope.
```

The split between `Core` and `Unity` is enforced by the compiler
(`Riftborn.Core.asmdef` sets `noEngineReferences: true`) and is the load-bearing
decision of the project — see [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) §1.

## Running the tests

No Unity licence, GPU or network needed:

```bash
dotnet run --project tools/CoreTests          # 73 tests, ~0.2s
```

## Running the balance probe

Simulates hundreds of complete runs headlessly and reports encounter pacing, clear
rate and build growth against the targets in `docs/MVP_SCOPE.md`:

```bash
dotnet run --project tools/CoreTests -- --balance
dotnet run --project tools/CoreTests -- --balance --verbose   # plus card pick rates
```

Re-run this after any change to `StarterContent` numbers. Balance guesses are worthless.

## Opening in Unity

Requires **Unity 2022.3 LTS** (see `ProjectSettings/ProjectVersion.txt`).

`ProjectSettings/` is intentionally minimal — Unity generates its defaults on first open.
After opening:

1. `Riftborn → Setup → Generate Starter Content` writes the ScriptableObject assets.
2. `Riftborn → Setup → Create Prototype Scene` builds a playable scene.
3. Press Play.
