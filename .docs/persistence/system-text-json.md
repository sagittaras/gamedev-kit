# Sagittaras.Persistence.SystemTextJson

`Sagittaras.Persistence.SystemTextJson` is the serializer of [Sagittaras.Persistence](./index.md) for .NET projects
outside Unity — a dedicated server, a tool, a game on a .NET engine. The core of Persistence ships no serializer on
purpose, so that no format library is forced onto the projects using it; this package plugs System.Text.Json in.

Unity projects do not need it — the Unity package of Persistence brings its own serializer over Newtonsoft.Json.

## Installation

| | |
|---|---|
| Namespace | `Sagittaras.Persistence.SystemTextJson` |
| Unity package | — (Unity uses the Newtonsoft.Json serializer of the Persistence Unity package) |
| NuGet package ([nuget.org](https://www.nuget.org/packages/Sagittaras.Persistence.SystemTextJson/)) | `Sagittaras.Persistence.SystemTextJson` |

See [NuGet](../index.md#nuget) for adding the package to your project.

## Dependencies

| Package | Required |
|---|---|
| [Sagittaras.Persistence](./index.md) | ✅ |
| [Sagittaras.GuardClauses](../guard-clauses/index.md) | ✅ |
| `System.Text.Json` 10.0.15 or newer | ✅ |

NuGet brings all of them along. On .NET 10 and newer, System.Text.Json is a part of the framework and the framework's
own version is used.

## Usage

```csharp
using Sagittaras.Persistence;
using Sagittaras.Persistence.Building;
using Sagittaras.Persistence.Storage;
using Sagittaras.Persistence.SystemTextJson;

ISaveManager saves = new SaveRegistryBuilder()
    .WithStorage(new FileSaveStorage("saves", ".json"))
    .WithSerializer(new SystemTextJsonSaveSerializer())
    .Register(() => settings)
    .Build();
```

## Default Options

`SystemTextJsonSaveSerializer.CreateDefaultOptions()` returns the options the parameterless constructor uses. They
differ from the defaults of System.Text.Json where a save calls for it:

| Option | Value | Why |
|---|---|---|
| `WriteIndented` | `true` | The saves stay readable and diffable. |
| `IncludeFields` | `true` | State objects of games are often made of public fields, which System.Text.Json skips otherwise. |
| `NumberHandling` | `AllowNamedFloatingPointLiterals` | `NaN` and `Infinity` are written as `"NaN"` and `"Infinity"` rather than refused. |
| `Encoder` | all Unicode ranges | A player named *Žluťoučký kůň* reads as such in the file, not as `žluťoučký`. |

Enums are written as numbers and the property names as they are, the same as the Newtonsoft.Json serializer of the
Unity package does, so a save moves between the two.

Hand in options of your own — starting from the defaults keeps what they take care of:

```csharp
JsonSerializerOptions options = SystemTextJsonSaveSerializer.CreateDefaultOptions();
options.Converters.Add(new JsonStringEnumConverter());

ISaveSerializer serializer = new SystemTextJsonSaveSerializer(options);
```

The names of persistent properties are written as the properties name them — a `PropertyNamingPolicy` applies to the
objects inside them, not to the names of the section. `PropertyNameCaseInsensitive` applies to reading both.

## Trimming and Native AOT

A trimmed or ahead-of-time compiled application cannot serialize through reflection. Generate a
`JsonSerializerContext` for the types written into the saves — the state objects of `ISaveable<TState>` and the types
of the persistent properties, each property being written with its own type — and hand it in as the type info resolver:

```csharp
[JsonSerializable(typeof(InventoryState))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(List<string>))]
internal partial class SaveJsonContext : JsonSerializerContext
{
}

JsonSerializerOptions options = SystemTextJsonSaveSerializer.CreateDefaultOptions();
options.TypeInfoResolver = SaveJsonContext.Default;

ISaveSerializer serializer = new SystemTextJsonSaveSerializer(options);
```

Mind that the core reaches the persistent types through reflection as well — it finds their persistent properties,
or the two methods of `ISaveable<TState>`, while the manager is built. Keep those types from being trimmed away, for
example with a `TrimmerRootDescriptor`; running the core under Native AOT has not been verified yet.
