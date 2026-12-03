namespace NLTB.Core.Events
{
    /// <summary>
    /// Marker interface implemented by all strongly-typed GameEventBus event payloads.
    /// Implement on readonly structs to keep event publishing allocation-free.
    /// </summary>
    public interface IGameEvent
    {
    }
}
