# Sagittaras.Persistence

`Sagittaras.Persistence` saves the state of a game into named slots and loads it back. You mark what is to be
kept — a property here, a whole state object there — register the objects once while the game boots, and from
then on a single call saves them all, or loads them all, into the slot the player is playing.

The idea behind it is to keep **what is saved** apart from **how and where it is written**. A persistent object never
sees a file, a JSON library or a storage key — it declares its state, and the manager hands that state to a
serializer and a storage, both of which are adapters. That is what keeps the core free of any serialization library,
what lets the Unity package write JSON files through Newtonsoft.Json while a server writes something else, and what
lets a game put its saves into an anti-cheat vault or a cloud save without touching a single persistent type.

## Installation

| | |
|---|---|
| Namespace | `Sagittaras.Persistence` (core), `Sagittaras.Persistence.Unity` (Unity layer) |
| Unity package ([OpenUPM](https://openupm.com/packages/com.sagittaras.gamedevkit.persistence/)) | `com.sagittaras.gamedevkit.persistence` |
| NuGet package ([nuget.org](https://www.nuget.org/packages/Sagittaras.Persistence/)) | `Sagittaras.Persistence` |

See [Installation](../index.md#installation) for adding the package to your project.

The NuGet package is the core alone. The Unity package adds the Unity layer on top of it — the Newtonsoft.Json
serializer, storage in files or player preferences, the auto save, the Save Inspector and the IL2CPP stripping
protection.

## Dependencies

| Package | Required |
|---|---|
| [Sagittaras.GuardClauses](../guard-clauses/index.md) | ✅ |
| `com.unity.nuget.newtonsoft-json` (Unity package only) | ✅ |

When installing the package manually, make sure the packages listed above are present too. The Unity Package Manager
resolves Newtonsoft.Json from Unity's own registry.

## Architecture

```
PersistentClassAttribute          ← marks a persistent type and names the key of its section
    ├── PersistentPropertyAttribute   ← a value kept per property       → section { "Name": value, ... }
    └── ISaveable<TState>             ← the whole state as one object   → section = the serialized TState

ISaveRegistryBuilder              ← collects the persistent objects while the game boots
    └── ISaveManager                  ← saves and loads them, slot by slot
            ├── ISaveSerializer           ← turns the state into text and back   → adapter (NewtonsoftSaveSerializer)
            └── ISaveStorage              ← keeps the sections of the slots       → FileSaveStorage, PlayerPrefsSaveStorage

IBeforePersistentLoad / IAfterPersistentLoad   ← callbacks around the load of an object
```

A **slot** is a named save — the one save of a game that has a single one, or one of several the player picks from.
It holds a **section** per persistent object, keyed by the key the object was registered under, so saving a single
object touches only its section and a section of an object that is no longer registered is left alone. Every save
also writes a section of the package's own, `_slot`, recording the format the slot is written in and when it was
saved.

The namespaces follow what a type is about. The root holds what a persistent object *is* and the manager; `Attributes`
the marking of the types; `Building` the registration; `Serialization` and `Storage` the two contracts of the adapters,
with the file and in-memory storages beside the latter. The Unity layer mirrors that layout under
`Sagittaras.Persistence.Unity`: its root holds `UnityPersistence` and `AutoSave`, `Serialization` the Newtonsoft.Json
adapter with its converter of the Unity structs, and `Storage` the player preferences storage. The editor tooling - the
Save Inspector and the IL2CPP stripping protection - lives in `Sagittaras.Persistence.Unity.Editor`.

## Getting Started

### Unity

```csharp
using Sagittaras.Persistence;
using Sagittaras.Persistence.Attributes;
using Sagittaras.Persistence.Unity;
using UnityEngine;

// What is kept - a value per marked property, under a key that outlives renaming the type.
[PersistentClass("settings")]
public class GameSettings
{
    [PersistentProperty]
    public float MusicVolume { get; set; } = 0.8f;

    [PersistentProperty]
    public string Language { get; set; } = "en";
}

public class GameBootstrap : MonoBehaviour
{
    public static GameSettings Settings { get; } = new();

    public static ISaveManager Saves { get; private set; }

    private void Awake()
    {
        // Boot once - JSON files in Application.persistentDataPath/Saves, player preferences on WebGL.
        Saves = UnityPersistence.CreateBuilder()
            .Register(() => Settings)
            .Build();

        // Load the slot - the first run loads a slot that does not exist yet, which leaves the defaults.
        Saves.Load("main");

        // Save whenever the application may be about to go away.
        AutoSave.Attach(Saves, "main");
    }
}
```

The slot is a folder of readable JSON files:

```
<persistentDataPath>/Saves/
    main/
        _slot.json          { "format": 1, "savedAt": "2026-11-30T16:35:18.0379418Z" }
        settings.json       { "MusicVolume": 0.8, "Language": "en" }
        settings.json.bak   ← the previous version of the section
```

Open **Tools → Sagittaras → Save Inspector** to see the slots and edit their sections value by value or as JSON.

### Sample

The Unity package carries the **Save Slots Demo** — import it from the package's **Samples** tab in the Package Manager
and open the *Save Slots Demo* scene. It puts everything on this page in one place:

- three game slots to switch between, with **Save**, **Load** and **Delete**, each listed with the time it was saved,
- a player persisting as a state object (`ISaveable<DemoPlayerState>`) — its position and color,
- progress persisting through its properties (`[PersistentProperty]`) — coins, play time and a list of achievements,
- settings kept by a manager of their own in a slot of their own, so switching game slots never touches them,
- `IBeforePersistentLoad` resetting the player and the progress, so a slot holding nothing starts a new game,
- `AutoSave` keeping a saved slot up to date on pause, focus loss and quit — it follows a slot only once the slot holds
  a save, and stops following it before the slot is deleted, so neither an empty slot nor a deleted one gets written.

The demo is driven by buttons only, so it runs with either input handling, and it uses the built-in sprites and the
default sprite material, so it renders in the Built-in Render Pipeline and URP alike. Its saves go to the default
storage under the slots `demo-1` to `demo-3` and `demo-settings`, where the Save Inspector shows them.

### .NET

The core ships no serializer, so a .NET project brings an adapter over the library of its choice. Over
System.Text.Json it is a few lines:

```csharp
using System.Text.Json;
using System.Text.Json.Nodes;
using Sagittaras.Persistence.Serialization;

public class JsonSaveSerializer : ISaveSerializer
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public string Serialize(object? value, Type type)
    {
        return JsonSerializer.Serialize(value, type, Options);
    }

    public object? Deserialize(string data, Type type)
    {
        return JsonSerializer.Deserialize(data, type, Options);
    }

    public string SerializeMembers(IReadOnlyList<SaveMember> members)
    {
        JsonObject json = new();
        foreach (SaveMember member in members)
        {
            json[member.Name] = JsonSerializer.SerializeToNode(member.Value, member.Type, Options);
        }

        return json.ToJsonString(Options);
    }

    public ISaveMemberReader DeserializeMembers(string data)
    {
        return new Reader(JsonNode.Parse(data)!.AsObject());
    }

    private sealed class Reader : ISaveMemberReader
    {
        private readonly JsonObject _json;

        public Reader(JsonObject json)
        {
            _json = json;
        }

        public bool TryRead(string name, Type type, out object? value)
        {
            if (!_json.TryGetPropertyValue(name, out JsonNode? node))
            {
                value = null;
                return false;
            }

            value = node?.Deserialize(type, Options);
            return true;
        }
    }
}
```

```csharp
ISaveManager saves = new SaveRegistryBuilder()
    .WithStorage(new FileSaveStorage("saves", ".json"))
    .WithSerializer(new JsonSaveSerializer())
    .Register(() => settings)
    .Build();
```

## Describing the State

A persistent type describes its state one of two ways, never both — the registration refuses a type that would leave
the choice open.

**Persistent properties** keep a value per marked property. The property needs a getter and a setter of any
visibility, and its value is handed to the serializer with the declared type of the property — numbers, strings,
enums, lists, dictionaries and nested objects alike. The value is written under the name of the property, or under
the name given to the attribute, which lets the property be renamed without losing the saves:

```csharp
[PersistentClass("profile")]
public class PlayerProfile
{
    [PersistentProperty]
    public int Level { get; set; }

    [PersistentProperty("gold")]
    private int Coins { get; set; }

    [PersistentProperty]
    public Dictionary<string, int> Kills { get; set; } = new();
}
```

A value the save does not hold leaves the property as it is, so a property added in a later version of the game keeps
its default on an older save, and a value the type no longer declares is ignored.

**A state object** is the explicit alternative: the type implements `ISaveable<TState>` and hands its state over as a
plain object of its own, written as a whole. No member of the persistent type is reached by reflection, the object
decides exactly what the save holds, and the shape of the save is a type that can be read and tested on its own:

```csharp
public class InventoryState
{
    public List<string> Items { get; set; } = new();
}

[PersistentClass("inventory")]
public class Inventory : MonoBehaviour, ISaveable<InventoryState>
{
    private readonly List<string> _items = new();

    public InventoryState CaptureState()
    {
        return new InventoryState { Items = _items.ToList() };
    }

    public void RestoreState(InventoryState state)
    {
        _items.Clear();
        _items.AddRange(state.Items);
    }
}
```

`RestoreState` is called only when the slot holds a state for the object.

## Registering the Objects

An object is registered with a **resolver** rather than an instance. The resolver is asked on every save and every
load, so it hands out whatever instance is current — a component of the loaded scene, a service of a session — and
an object whose resolver returns null is skipped until it exists:

```csharp
ISaveManager saves = UnityPersistence.CreateBuilder()
    .Register(() => Settings)                               // key from [PersistentClass]
    .Register("inventory", () => inventory ? inventory : null) // key given, a component that may be destroyed
    .Build();
```

Mind the destroyed components of Unity: a destroyed `MonoBehaviour` is not a C# null, so a resolver handing one out
returns it as `inventory ? inventory : null` to have it skipped.

**Discovery** registers every type of an assembly carrying `PersistentClassAttribute`. It finds the types, not their
instances, so the resolver of a type is the place to hand the persistent objects over to a dependency injection
container:

```csharp
ISaveManager saves = UnityPersistence.CreateBuilder()
    .Discover(typeof(SessionManager).Assembly, type => serviceProvider.GetService(type))
    .Build();
```

The assembly is named explicitly — a game knows which of its modules hold persistent types. Abstract types are
registered as well, so a base type resolved to whatever implements it persists by the members it declares.

Everything that can be said about a type before anything is saved — which way it persists, that its properties can be
read and written, that no two objects share a key — is checked while the manager is built, so a mistake surfaces at
boot, not in the first save of a player.

## Saving and Loading

```csharp
saves.Save("main");                    // every object whose instance resolves
saves.Save("main", "settings");        // a single object, the other sections left as they are
bool found = saves.Load("main");       // true when the slot held a state for any of the objects
bool exists = saves.Exists("slot-2");
saves.Delete("slot-2");

foreach (SaveSlotInfo slot in saves.GetSlots())
{
    Debug.Log($"{slot.Name}, saved {slot.SavedAt?.ToLocalTime()}");
}
```

Every resolved object goes through `IBeforePersistentLoad` and `IAfterPersistentLoad` on a load, **even when the slot
holds nothing for it** — including a slot that does not exist at all, which is what the first run of a game loads.
The first callback is the place to read data kept the old way, in player preferences or a file of the previous
version, before the save is applied over it; the second is the place to rebuild whatever is derived from the loaded
values.

Slot names and keys are limited to letters, digits, `_`, `-` and `.`, starting with a letter or a digit — they end up
as file names. Keys differing only in case are refused, as a part of the file systems would put both into one file.

## Adapters

### Serializer

`ISaveSerializer` receives the state in two shapes. A state object is written and read as a whole by `Serialize` and
`Deserialize`. Persistent properties — and the package's own record of a slot — are a set of named values of
different types, written by `SerializeMembers` as one object holding a value per name, and read lazily through the
`ISaveMemberReader` that `DeserializeMembers` returns: only the reader knows the type each name is to be read as.

The Unity package brings `NewtonsoftSaveSerializer`. Its default settings indent the JSON, write the common Unity
structs — vectors, quaternions, colors — by their components through `UnityValueConverter`, and leave strings looking
like dates as they are. Hand it settings of your own when the game needs more:

```csharp
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Sagittaras.Persistence.Unity;
using Sagittaras.Persistence.Unity.Serialization;

JsonSerializerSettings settings = NewtonsoftSaveSerializer.CreateDefaultSettings();
settings.Converters.Add(new StringEnumConverter());

ISaveManager saves = UnityPersistence.CreateBuilder()
    .WithSerializer(new NewtonsoftSaveSerializer(settings))
    .Register(() => Settings)
    .Build();
```

### Storage

`ISaveStorage` keeps the sections, one by one. The package ships three:

| Storage | Keeps the slots |
|---|---|
| `FileSaveStorage` | As files — a directory per slot, a file per section, written through a temporary file and swapped for the previous version, which stays as a backup. A crash in the middle of a save leaves the old section or the new one, never a half-written file. |
| `MemorySaveStorage` | In memory only — for tests and sessions that must not touch the player's saves. |
| `PlayerPrefsSaveStorage` (Unity) | In Unity's player preferences — the default on WebGL. Mind the platform limits: about 1 MB on WebGL, the registry on Windows. |

An adapter over a key-value store — an anti-cheat vault, a cloud save — maps a section onto an entry and keeps an
index of the slots and their sections, as key-value stores cannot be listed. `PlayerPrefsSaveStorage` is a complete
example of exactly that. Point the Save Inspector at such a storage from an editor script:

```csharp
using Sagittaras.Persistence.Unity.Editor;
using UnityEditor;

internal static class SaveInspectorSetup
{
    [InitializeOnLoadMethod]
    private static void UseGameStorage()
    {
        SaveInspectorWindow.StorageProvider = () => new MyVaultStorage();
    }
}
```

## Unity Layer

- **`UnityPersistence`** holds the defaults: `CreateBuilder()` sets up the default storage and serializer,
  `CreateDefaultStorage()` and `CreateDefaultSerializer()` hand them out alone, and `SavesDirectory` is where the files
  go.
- **`AutoSave`** saves a slot whenever the application is paused, loses the focus or quits — `AutoSave.Attach(saves,
  slot, triggers)` puts it on a game object of its own that survives scene loads. Its `Slot` may change at any time,
  or be null while the player has not picked a save yet. Mind that in the editor, every switch to another window
  during play mode is a loss of focus — leave `AutoSaveTriggers.FocusLost` out if that is in the way. The auto save
  writes whatever the game holds at that moment, so set `Slot` to null before deleting the slot it points at;
  otherwise the next trigger writes the state straight back and the deleted save reappears with whatever values the
  game was left with.
- **Save Inspector** (**Tools → Sagittaras → Save Inspector**) lists the slots of the storage, each with when it was
  saved and how many sections it holds, and shows the selected one as a card per section. It works on the storage,
  not on a running game — an edit is read on the next load.
  - **Fields** edits a JSON section value by value: strings, numbers and booleans in fields of their own, objects and
    arrays as foldouts, with items of an array removed or duplicated. Objects shaped like the Unity structs the
    serializer writes — `x, y, z`, `r, g, b, a` — get the vector and color fields of the editor. Long arrays and
    objects start collapsed.
  - **Raw** edits the section as text, in full and validated while typing, with the line and position of a mistake
    and a button to indent it. A section that is not JSON — written by a serializer of another format — is shown as
    text only.
  - **Auto Refresh** watches the storage while the window is open, so the saves of a game in play mode appear as they
    are written. It never overwrites an edit: a section changed on disk while edited is marked, and loaded from disk
    only on request. Unsaved edits are offered for saving when the window closes.
  - The context menu of a slot duplicates it, reveals its folder or deletes it.
- **IL2CPP** builds keep the persistent types: every type carrying `PersistentClassAttribute` is preserved together
  with the types of its persistent properties and its state object. A persistent type registered without the
  attribute is not known to the build — mark it with `[Preserve]` or list it in a `link.xml`.

## Usage Notes

- **Registration is the expensive half, on purpose.** Build the manager once while the game boots and share it; a
  save then only reads values and a load only writes them.
- **A key is forever.** It ties the data on the player's disk to the type. Renaming the type is safe, changing the key
  orphans every save already written.
- **Calls are synchronous and not thread-safe.** Restoring touches the objects of the game, which in Unity belong to
  the main thread.
- **A slot is not written all at once.** Sections are written one by one, so a crash between two of them leaves a slot
  holding some sections of the new save and some of the previous one — each of them whole.
- **A slot written by a newer version of the package is refused**, by a load as well as by a save, rather than read
  wrongly or left half in one format and half in another.
