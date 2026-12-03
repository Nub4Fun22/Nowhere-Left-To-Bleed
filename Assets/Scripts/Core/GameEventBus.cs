using System;
using System.Collections.Generic;
using NLTB.Core.Events;
using UnityEngine;

namespace NLTB.Core
{
    /// <summary>
    /// Central, zero-allocation, type-safe event bus enforcing strict decoupling between
    /// WorldGen, Player, Anatomy, AI, UI, and Audio assemblies.
    /// Safe for Unity Enter Play Mode Options (Domain Reload disabled) and re-entrant subscribe/unsubscribe calls.
    /// </summary>
    public static class GameEventBus
    {
        private static readonly List<Action> ChannelResetCallbacks = new List<Action>(32);
        private static readonly object RegistryLock = new object();

        /// <summary>
        /// Total number of events published in the current session (diagnostic counter for F3 telemetry).
        /// </summary>
        public static long TotalPublishedCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSubsystemRegistration()
        {
            ClearAll();
        }

        /// <summary>
        /// Subscribes a handler to strongly-typed event payloads of type <typeparamref name="T"/>.
        /// Duplicate subscriptions of the exact same delegate are safely ignored.
        /// </summary>
        public static void Subscribe<T>(Action<T> handler) where T : struct, IGameEvent
        {
            if (handler == null)
            {
                return;
            }

            Channel<T>.Subscribe(handler);
        }

        /// <summary>
        /// Unsubscribes a previously registered handler for event type <typeparamref name="T"/>.
        /// Safe to call during active event dispatch.
        /// </summary>
        public static void Unsubscribe<T>(Action<T> handler) where T : struct, IGameEvent
        {
            if (handler == null)
            {
                return;
            }

            Channel<T>.Unsubscribe(handler);
        }

        /// <summary>
        /// Publishes an immutable struct event to all active subscribers of <typeparamref name="T"/>.
        /// Exceptions inside an individual subscriber are caught and logged without interrupting other listeners.
        /// </summary>
        public static void Publish<T>(in T eventData) where T : struct, IGameEvent
        {
            TotalPublishedCount++;
            Channel<T>.Publish(in eventData);
        }

        /// <summary>
        /// Returns the active subscriber count for event type <typeparamref name="T"/>.
        /// </summary>
        public static int GetSubscriberCount<T>() where T : struct, IGameEvent
        {
            return Channel<T>.SubscriberCount;
        }

        /// <summary>
        /// Clears all subscribers for a specific event type <typeparamref name="T"/>.
        /// </summary>
        public static void Clear<T>() where T : struct, IGameEvent
        {
            Channel<T>.Clear();
        }

        /// <summary>
        /// Clears every registered event channel. Called automatically on Unity SubsystemRegistration
        /// and intended for clean teardown in automated tests or full scene resets.
        /// </summary>
        public static void ClearAll()
        {
            lock (RegistryLock)
            {
                for (int i = 0; i < ChannelResetCallbacks.Count; i++)
                {
                    ChannelResetCallbacks[i]?.Invoke();
                }

                TotalPublishedCount = 0;
            }
        }

        private static void RegisterResetCallback(Action resetCallback)
        {
            lock (RegistryLock)
            {
                ChannelResetCallbacks.Add(resetCallback);
            }
        }

        /// <summary>
        /// Per-event-type static generic channel providing O(1) dispatch without dictionary lookups or boxing.
        /// </summary>
        private static class Channel<T> where T : struct, IGameEvent
        {
            private static readonly List<Action<T>> Handlers = new List<Action<T>>(16);
            private static readonly List<Action<T>> PendingAdds = new List<Action<T>>(4);
            private static readonly List<Action<T>> PendingRemoves = new List<Action<T>>(4);
            private static int _publishDepth;
            private static bool _clearRequested;

            static Channel()
            {
                RegisterResetCallback(Clear);
            }

            public static int SubscriberCount => Handlers.Count;

            public static void Subscribe(Action<T> handler)
            {
                if (_publishDepth > 0)
                {
                    PendingRemoves.Remove(handler);
                    if (!Handlers.Contains(handler) && !PendingAdds.Contains(handler))
                    {
                        PendingAdds.Add(handler);
                    }

                    return;
                }

                if (!Handlers.Contains(handler))
                {
                    Handlers.Add(handler);
                }
            }

            public static void Unsubscribe(Action<T> handler)
            {
                if (_publishDepth > 0)
                {
                    PendingAdds.Remove(handler);
                    if (!PendingRemoves.Contains(handler))
                    {
                        PendingRemoves.Add(handler);
                    }

                    return;
                }

                Handlers.Remove(handler);
            }

            public static void Publish(in T eventData)
            {
                int count = Handlers.Count;
                if (count == 0)
                {
                    return;
                }

                _publishDepth++;
                try
                {
                    for (int i = 0; i < count; i++)
                    {
                        Action<T> handler = Handlers[i];
                        if (handler == null || PendingRemoves.Contains(handler))
                        {
                            continue;
                        }

                        try
                        {
                            handler.Invoke(eventData);
                        }
                        catch (Exception ex)
                        {
                            Debug.LogException(ex);
                        }
                    }
                }
                finally
                {
                    _publishDepth--;
                    if (_publishDepth == 0)
                    {
                        FlushPendingMutations();
                    }
                }
            }

            public static void Clear()
            {
                if (_publishDepth > 0)
                {
                    _clearRequested = true;
                    PendingAdds.Clear();
                    return;
                }

                Handlers.Clear();
                PendingAdds.Clear();
                PendingRemoves.Clear();
                _clearRequested = false;
            }

            private static void FlushPendingMutations()
            {
                if (_clearRequested)
                {
                    Handlers.Clear();
                    PendingAdds.Clear();
                    PendingRemoves.Clear();
                    _clearRequested = false;
                    return;
                }

                if (PendingRemoves.Count > 0)
                {
                    for (int i = 0; i < PendingRemoves.Count; i++)
                    {
                        Handlers.Remove(PendingRemoves[i]);
                    }

                    PendingRemoves.Clear();
                }

                if (PendingAdds.Count > 0)
                {
                    for (int i = 0; i < PendingAdds.Count; i++)
                    {
                        Action<T> candidate = PendingAdds[i];
                        if (candidate != null && !Handlers.Contains(candidate))
                        {
                            Handlers.Add(candidate);
                        }
                    }

                    PendingAdds.Clear();
                }
            }
        }
    }
}
