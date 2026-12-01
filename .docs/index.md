<h1 align="center">Sagittaras Game Development Kit</h1>

<p align="center">
    <a href="./guard-clauses/index.md"><img src="https://img.shields.io/badge/Sagittaras.GuardClauses-darkgreen?style=flat-square" alt="Sagittaras.GuardClauses"/></a>
    <a href="./dices/index.md"><img src="https://img.shields.io/badge/Sagittaras.Dices-blueviolet?style=flat-square" alt="Sagittaras.Dices"/></a>
    <a href="./timing/index.md"><img src="https://img.shields.io/badge/Sagittaras.Timing-blue?style=flat-square" alt="Sagittaras.Timing"/></a>
    <a href="./messaging/index.md"><img src="https://img.shields.io/badge/Sagittaras.Messaging-crimson?style=flat-square" alt="Sagittaras.Messaging"/></a>
    <a href="./progression/index.md"><img src="https://img.shields.io/badge/Sagittaras.Progression-orange?style=flat-square" alt="Sagittaras.Progression"/></a>
    <a href="./conditions/index.md"><img src="https://img.shields.io/badge/Sagittaras.Conditions-darkcyan?style=flat-square" alt="Sagittaras.Conditions"/></a>
    <a href="./scripting/index.md"><img src="https://img.shields.io/badge/Sagittaras.Scripting-goldenrod?style=flat-square" alt="Sagittaras.Scripting"/></a>
    <a href="./commands/index.md"><img src="https://img.shields.io/badge/Sagittaras.Commands-slategray?style=flat-square" alt="Sagittaras.Commands"/></a>
    <a href="./persistence/index.md"><img src="https://img.shields.io/badge/Sagittaras.Persistence-teal?style=flat-square" alt="Sagittaras.Persistence"/></a>
</p>

**Game Development Kit** is a collection of open-source C# libraries by [Sagittaras Games](https://sagittaras.games),
built and battle-tested during the development of our own titles — *Spellborn* and *Vectro Blast*. We open-source
these solutions so the indie community can benefit from the same tools we rely on, and to demonstrate the quality of
our engineering.

## Installation

### Package Manager

Every package is a signed Unity package on [OpenUPM](https://openupm.com), named `com.sagittaras.gamedevkit.<package>`
(each package's documentation gives its exact name) and requiring Unity 2021.3 or newer. The Package Manager
installs the dependencies between the packages for you. Add a package in one of two ways.

**With [openupm-cli](https://github.com/openupm/openupm-cli)** — run in your Unity project's folder:

```bash
openupm add com.sagittaras.gamedevkit.<package>
```

**With a scoped registry** — add it once in **Project Settings → Package Manager → Scoped Registries**:

| Field | Value |
| --- | --- |
| Name | `Sagittaras Games` |
| URL | `https://package.openupm.com` |
| Scope(s) | `com.sagittaras.gamedevkit` |

Then install the packages from **My Registries** in the Package Manager window.

### NuGet

Outside of Unity, every package is on [NuGet](https://www.nuget.org/profiles/sagittaras) under its namespace
(`Sagittaras.<Package>`, as each package's documentation lists it), targeting .NET Standard 2.1.
NuGet installs the dependencies between the packages for you:

```bash
dotnet add package Sagittaras.<Package>
```

Symbols are on the NuGet symbol server, with Source Link — Rider or Visual Studio step into the package's source
straight from GitHub. The Unity Package Manager doesn't read NuGet packages; in Unity, use OpenUPM above.

### Without a Package Manager

Every version also has its **[GitHub Release](https://github.com/sagittaras/gamedev-kit/releases)** with a zip archive
of the compiled assemblies, including the DLLs of the kit packages it depends on. Reference them from a .NET project,
or extract the archive under `Assets/Plugins/` in Unity — but never install the same package through OpenUPM
and `Assets/Plugins/` at once, or Unity reports duplicate assemblies.

#### `.pdb` and `.xml` files

Alongside every `.dll`, the archive also carries a matching `.pdb` and `.xml` file (the Unity package ships them too,
with no extra step). Neither is required for the package to work, but both are worth keeping, especially if you're
coming from Unity's own C# scripting and haven't worked much with precompiled .NET assemblies before:

- **`.xml`** is the assembly's documentation file. It carries the same `<summary>` descriptions you'd see in
  this documentation, but surfaced directly in your IDE — hover over any type or method from the package (e.g.
  in Rider or Visual Studio) and you get IntelliSense tooltips, instead of having to jump back here or into
  decompiled code to see what something does.
- **`.pdb`** carries debug symbols. Without it, an exception thrown inside the package shows up in stack traces
  as an unhelpful reference to the assembly with no file or line number. With the matching `.pdb` next to the
  `.dll`, stack traces resolve to the actual file and line, which makes bug reports (and your own debugging)
  far more useful.

Drop both files in the same `Assets/Plugins/` folder as the `.dll` — Unity picks them up automatically, no extra
configuration needed. The `.pdb` also carries Source Link, so Rider or Visual Studio can step
into the package's source straight from GitHub.

---

## Packages

### Sagittaras.Dices

Dice rolling and randomness abstractions for game logic. Provides a flexible `IDiceBag` interface with a swappable
RNG adapter, `DieRoll` value type for configuring multi-sided dice, `Chance`-based probability evaluation,
and a weighted `ChanceTable<T>` for loot tables and procedural selection. Extension methods on both `IDiceBag`
and `Chance` cover common patterns like coin flips and weighted picks.

```csharp
IDiceBag dice = DiceBag.Instance;

// Roll a d20 (base 0, 20 sides)
int result = dice.Roll(new DieRoll(0, 20));

// Evaluate a 30% chance — Chance accepts float (0.0–100.0) or int (0–10000)
bool success = dice.Try(new Chance(30f));

// Coin flip between two values
string side = dice.FlipCoin("Heads", "Tails");

// Weighted loot table
var table = new ChanceTable<string>(new Dictionary<string, Chance>
{
    { "Common",    new Chance(60f) },
    { "Rare",      new Chance(30f) },
    { "Legendary", new Chance(10f) },
});

if (table.TryNext(out string? loot))
{
    Debug.Log($"Dropped: {loot}");
}
```

> 📦 [Documentation](./dices/index.md) · **Unity:** [`com.sagittaras.gamedevkit.dices`](https://openupm.com/packages/com.sagittaras.gamedevkit.dices/) · **NuGet:** [`Sagittaras.Dices`](https://www.nuget.org/packages/Sagittaras.Dices/) · **Dependencies:** [Sagittaras.GuardClauses](#sagittarasguardclauses)

---

### Sagittaras.GuardClauses

Lightweight guard clause pattern for defensive programming. Provides a fluent `Guard.Against` entry point
with extension methods for common validation — ranges, comparisons and zero guards over numbers, single-word
and non-empty guards over strings, and invariants of an object's own state — that throw descriptively
instead of failing silently.

```csharp
public void SetHealth(int value, int max)
{
    Guard.Against.LessThan(value, 0);       // value must be >= 0
    Guard.Against.GreaterThan(value, max);  // value must be <= max

    _health = value;
}
```

> 📦 [Documentation](./guard-clauses/index.md) · **Unity:** [`com.sagittaras.gamedevkit.guard-clauses`](https://openupm.com/packages/com.sagittaras.gamedevkit.guard-clauses/) · **NuGet:** [`Sagittaras.GuardClauses`](https://www.nuget.org/packages/Sagittaras.GuardClauses/) · **Dependencies:** none

---

### Sagittaras.Timing

Delta-time based timer primitives for game loops. Provides `IntervalTimer` for recurring interval tracking,
`CallbackTimer` for registering actions that fire at a set rate, and `Cooldown` for single-shot duration
guards that wait for an explicit reset — all driven by manual `deltaTime` accumulation.

```csharp
// Fire logic every 2 seconds
var timer = new IntervalTimer(2f);

// Invoke a callback every 0.5 s
var spawner = new CallbackTimer(0.5f, () => SpawnEnemy());

// Global cooldown — 500 ms, controlled reset
var gcd = new Cooldown(0.5f);
if (gcd.IsReady) 
{ 
    ExecuteAction(); 
    gcd.Reset(); 
}
```

> 📦 [Documentation](./timing/index.md) · **Unity:** [`com.sagittaras.gamedevkit.timing`](https://openupm.com/packages/com.sagittaras.gamedevkit.timing/) · **NuGet:** [`Sagittaras.Timing`](https://www.nuget.org/packages/Sagittaras.Timing/) · **Dependencies:** [Sagittaras.GuardClauses](#sagittarasguardclauses)

---

### Sagittaras.Messaging

Mediator / Pub-Sub library for loosely coupled communication between game components. Components exchange
plain `IMediatorContract` messages through a central `IMediator`, so publishers and subscribers never need
direct references to each other. Delivery is synchronous, duplicate subscriptions are deduplicated by
delegate identity, and subscriber exceptions are caught and surfaced through a static `ExceptionRaised`
event instead of interrupting the publish.

```csharp
public record PlayerDied(string PlayerName) : IMediatorContract;

IMediator mediator = Mediator.Instance;
mediator.Subscribe<PlayerDied>(OnPlayerDied);

mediator.Publish(new PlayerDied("Hero"));

void OnPlayerDied(PlayerDied contract)
{
    Debug.Log($"{contract.PlayerName} has died.");
}
```

> 📦 [Documentation](./messaging/index.md) · **Unity:** [`com.sagittaras.gamedevkit.messaging`](https://openupm.com/packages/com.sagittaras.gamedevkit.messaging/) · **NuGet:** [`Sagittaras.Messaging`](https://www.nuget.org/packages/Sagittaras.Messaging/) · **Dependencies:** none

---

### Sagittaras.Progression

Level and experience progression for games. Provides `Experience` and `Progress` value types for tracking
experience towards the next level, a `Level` type exposing `Gain`/`LevelUp` for resolving level-ups (including
multiple at once), and a swappable `IExperienceFormula` — defaulting to an exponential curve — for defining how
much experience each level requires.

```csharp
Level level = new Level(1);

LevelGainResult result = level.Gain(new Experience(1000));
if (result.LeveledUp)
{
    Debug.Log($"Gained {result.LevelsGained} level(s)!");
}

level = result;
```

> 📦 [Documentation](./progression/index.md) · **Unity:** [`com.sagittaras.gamedevkit.progression`](https://openupm.com/packages/com.sagittaras.gamedevkit.progression/) · **NuGet:** [`Sagittaras.Progression`](https://www.nuget.org/packages/Sagittaras.Progression/) · **Dependencies:** [Sagittaras.GuardClauses](#sagittarasguardclauses)

---

### Sagittaras.Conditions

Data-driven conditions describing requirements of game entities. A condition is plain data — what to check, on
whom, against which value — so requirements can live in your content files instead of in code. Checks are
registered once as handlers, subjects are picked from the evaluation context by resolvers, and a `ConditionManager`
combines evaluators of different contexts (spells, quests, items) into a single entry point.

```csharp
public record CastContext(IUnit Caster, IUnit? Target);

public class LevelHandler : ComparisonHandler<IUnit>
{
    protected override int GetActualValue(ICondition condition, IUnit subject) => subject.Level;
}

IConditionEvaluator<CastContext> evaluator = new ConditionEvaluatorBuilder<CastContext, IUnit>()
    .WithHandler(GameConditions.Level, new LevelHandler())
    .WithResolver(GameConditions.Caster, context => context.Caster)
    .WithResolver(GameConditions.Target, context => context.Target)
    .Build();

// Spell is an IConditional - every condition it carries must be satisfied.
if (evaluator.Evaluate(spell, new CastContext(caster, target)))
{
    Cast(spell);
}
```

> 📦 [Documentation](./conditions/index.md) · **Unity:** [`com.sagittaras.gamedevkit.conditions`](https://openupm.com/packages/com.sagittaras.gamedevkit.conditions/) · **NuGet:** [`Sagittaras.Conditions`](https://www.nuget.org/packages/Sagittaras.Conditions/) · **Dependencies:** none

---

### Sagittaras.Scripting

Extensible hook-points for wiring custom logic into the core of your game. A core module declares its hook-points
as an abstract base script, extending modules derive from it and override only what they care about, and the core
reaches them through an `IScriptManager` without ever referencing them. Scripts are found by scanning an assembly,
they may target the game as a whole, a kind of entity, or one living instance of it, and the per-instance ones are
pooled so that spawns do not allocate.

```csharp
// The core declares where its behavior can be altered.
[GameScript]
public abstract class CreatureScript : ITransientEntityScript<CreatureSpawn>
{
    public virtual void Initialize(ITransientScriptedEntity entity, in CreatureSpawn args) { }

    public virtual void OnAggro() { }
    public virtual int OnDamageTaken(int damage) => damage;
}

// An extending module answers for one creature.
[ScriptedEntity("boss_onyxia")]
public class OnyxiaScript : CreatureScript
{
    public override int OnDamageTaken(int damage) => damage * 2;
}

// Boot once...
IScriptManager scripts = new ScriptRegistryBuilder()
    .Discover(typeof(OnyxiaScript).Assembly)
    .Build();

// ...then reach the hook-point from the core, knowing nothing about the module.
scripts.Instantiate<CreatureScript, CreatureSpawn>(creature, in args);
int damage = scripts.Call<CreatureScript, int>(creature, script => script.OnDamageTaken(100));
```

> 📦 [Documentation](./scripting/index.md) · **Unity:** [`com.sagittaras.gamedevkit.scripting`](https://openupm.com/packages/com.sagittaras.gamedevkit.scripting/) · **NuGet:** [`Sagittaras.Scripting`](https://www.nuget.org/packages/Sagittaras.Scripting/) · **Dependencies:** none

---

### Sagittaras.Commands

The backend of an in-game developer console. Commands are types arranged in a hierarchy — `spawn entity goblin`
walks it down to the command doing the work — and declare typed arguments, options and flags that reach them
already read, converted and validated, so the same command runs from a console line, a button in the editor
tooling or a script. A line that cannot be read is answered with an output pointing at the wrong word, an output can
carry more than text for a console with an interface of its own, and a built-in help describes whatever was
registered.

```csharp
public class GodCommand : Command
{
    private static readonly Flag Off = new("off", "Turn the mode off instead of on");

    public GodCommand() : base("god", "Makes the player unkillable")
    {
        Accepts(Off);
    }

    public override ICommandOutput Invoke(ICommandInput input)
    {
        return CommandOutput.Success(input.GetValue<bool>(Off) ? "God mode off." : "God mode on.");
    }
}

// Boot once...
ICommandManager commands = new CommandRegistryBuilder()
    .Add(new GodCommand())
    .WithHelp()
    .Build();

// ...then run whatever is typed into the console.
ICommandOutput output = commands.Execute("god --off");
```

> 📦 [Documentation](./commands/index.md) · **Unity:** [`com.sagittaras.gamedevkit.commands`](https://openupm.com/packages/com.sagittaras.gamedevkit.commands/) · **NuGet:** [`Sagittaras.Commands`](https://www.nuget.org/packages/Sagittaras.Commands/) · **Dependencies:** [Sagittaras.GuardClauses](#sagittarasguardclauses)

---

### Sagittaras.Persistence

Saving and loading of game state into named slots. A persistent type keeps a value per marked property, or hands its
whole state over as an object of its own; the objects are registered once while the game boots, with resolvers that
may hand them over to a dependency injection container, and a single call then saves or loads them all. The
serializer and the storage behind it are adapters — the Unity package writes JSON files through Newtonsoft.Json,
or player preferences on WebGL, saves on pause and quit, and inspects the saves in an editor window; .NET projects
outside Unity add the System.Text.Json serializer from
[`Sagittaras.Persistence.SystemTextJson`](./persistence/system-text-json.md).

```csharp
[PersistentClass("settings")]
public class GameSettings
{
    [PersistentProperty]
    public float MusicVolume { get; set; } = 0.8f;
}

// Boot once...
ISaveManager saves = UnityPersistence.CreateBuilder()
    .Register(() => settings)
    .Build();

// ...then load the player's slot, and save it whenever the application may go away.
saves.Load("main");
AutoSave.Attach(saves, "main");
```

> 📦 [Documentation](./persistence/index.md) · **Unity:** [`com.sagittaras.gamedevkit.persistence`](https://openupm.com/packages/com.sagittaras.gamedevkit.persistence/) · **NuGet:** [`Sagittaras.Persistence`](https://www.nuget.org/packages/Sagittaras.Persistence/) · **Dependencies:** [Sagittaras.GuardClauses](#sagittarasguardclauses)

---

## FAQ
See [FAQ](./faq.md)