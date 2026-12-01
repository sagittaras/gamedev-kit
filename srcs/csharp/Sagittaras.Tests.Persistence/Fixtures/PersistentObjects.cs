using Sagittaras.Persistence;
using Sagittaras.Persistence.Attributes;

namespace Sagittaras.Tests.Persistence.Fixtures;

// Every type carrying PersistentClassAttribute here is found by the discovery tests scanning this assembly, so they
// all have to be valid and keyed uniquely. The types the registration is expected to refuse carry no attribute.

public enum Difficulty
{
    Easy,
    Normal,
    Hard,
}

/// <summary>
///     Persists through its properties - values of every kind the serializer handles, one renamed and private.
/// </summary>
[PersistentClass("profile")]
public class PlayerProfile : IBeforePersistentLoad, IAfterPersistentLoad
{
    [PersistentProperty]
    public string Name { get; set; } = "";

    [PersistentProperty]
    public int Level { get; set; }

    [PersistentProperty]
    public Difficulty Difficulty { get; set; }

    [PersistentProperty]
    public List<string> Achievements { get; set; } = new();

    [PersistentProperty]
    public Dictionary<string, int> Counters { get; set; } = new();

    [PersistentProperty("gold")]
    private int Coins { get; set; }

    /// <summary>
    ///     Not persistent - stays out of the save.
    /// </summary>
    public int Transient { get; set; }

    /// <summary>
    ///     Level as each hook saw it, prefixed by the hook.
    /// </summary>
    public List<string> Calls { get; } = new();

    public int GetCoins()
    {
        return Coins;
    }

    public void SetCoins(int coins)
    {
        Coins = coins;
    }

    public void BeforePersistentLoad()
    {
        Calls.Add($"before:{Level}");
    }

    public void AfterPersistentLoad()
    {
        Calls.Add($"after:{Level}");
    }
}

public class InventoryState
{
    public List<string> Items { get; set; } = new();

    public int Capacity { get; set; }
}

/// <summary>
///     Persists as a whole state object of a reference type.
/// </summary>
[PersistentClass("inventory")]
public class Inventory : ISaveable<InventoryState>
{
    public List<string> Items { get; } = new();

    public int Capacity { get; set; }

    public InventoryState CaptureState()
    {
        return new InventoryState { Items = Items.ToList(), Capacity = Capacity };
    }

    public void RestoreState(InventoryState state)
    {
        Items.Clear();
        Items.AddRange(state.Items);
        Capacity = state.Capacity;
    }
}

public struct AudioState
{
    public float Volume { get; set; }

    public bool Muted { get; set; }
}

/// <summary>
///     Persists as a whole state object of a value type.
/// </summary>
public class AudioSettings : ISaveable<AudioState>
{
    public float Volume { get; set; }

    public bool Muted { get; set; }

    public AudioState CaptureState()
    {
        return new AudioState { Volume = Volume, Muted = Muted };
    }

    public void RestoreState(AudioState state)
    {
        Volume = state.Volume;
        Muted = state.Muted;
    }
}

/// <summary>
///     Abstract persistent type - discovered and resolved to whatever implements it.
/// </summary>
[PersistentClass("progress")]
public abstract class Progress
{
    [PersistentProperty]
    public int Chapter { get; set; }
}

public class StoryProgress : Progress
{
}

/// <summary>
///     Open generic type - skipped by the discovery, there is no single type to persist.
/// </summary>
[PersistentClass("generic")]
public class GenericHolder<T>
{
    [PersistentProperty]
    public T? Value { get; set; }
}

public class PrivateSetterBase
{
    [PersistentProperty]
    public int Value { get; private set; }

    public void Change(int value)
    {
        Value = value;
    }
}

/// <summary>
///     Inherits a persistent property whose setter is private to the base type.
/// </summary>
public class PrivateSetterDerived : PrivateSetterBase
{
}

/// <summary>
///     Throws while its state is captured or restored.
/// </summary>
public class FailingSaveable : ISaveable<int>
{
    public int CaptureState()
    {
        throw new InvalidOperationException("Capture failed.");
    }

    public void RestoreState(int state)
    {
        throw new InvalidOperationException("Restore failed.");
    }
}

public class NothingToPersist
{
    public int Value { get; set; }
}

public class PersistsBothWays : ISaveable<int>
{
    [PersistentProperty]
    public int Value { get; set; }

    public int CaptureState()
    {
        return Value;
    }

    public void RestoreState(int state)
    {
        Value = state;
    }
}

public class SeveralStates : ISaveable<int>, ISaveable<string>
{
    int ISaveable<int>.CaptureState()
    {
        return 0;
    }

    void ISaveable<int>.RestoreState(int state)
    {
    }

    string ISaveable<string>.CaptureState()
    {
        return "";
    }

    void ISaveable<string>.RestoreState(string state)
    {
    }
}

public class ReadOnlyProperty
{
    [PersistentProperty]
    public int Value { get; } = 1;
}

public class WriteOnlyProperty
{
    private int _value;

    [PersistentProperty]
    public int Value
    {
        set => _value = value;
    }

    public int Read()
    {
        return _value;
    }
}

public class SharedName
{
    [PersistentProperty("value")]
    public int First { get; set; }

    [PersistentProperty("value")]
    public int Second { get; set; }
}
