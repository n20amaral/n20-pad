namespace Pad.Core;

/// <summary>Tells open pages that a pad was saved, by any replica.</summary>
public interface IPadChanges
{
    /// <summary>Calls <paramref name="onChanged"/> after every save or delete of the pad. Dispose to stop.</summary>
    IDisposable Subscribe(PadName name, Func<Task> onChanged);
}
