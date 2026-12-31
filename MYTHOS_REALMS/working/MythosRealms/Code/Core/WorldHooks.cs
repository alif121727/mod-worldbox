using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Fan-out point for "a world is now ready" (fresh generation or a save was loaded).
    /// Systems that keep caches rebuild them here from data stored on the world's objects.
    /// </summary>
    public static class WorldHooks
    {
        private static readonly List<KeyValuePair<string, Action>> _onReady = new List<KeyValuePair<string, Action>>();

        public static void AddReadyHandler(string pName, Action pAction)
        {
            if (pAction != null) _onReady.Add(new KeyValuePair<string, Action>(pName, pAction));
        }

        public static void OnWorldReady()
        {
            foreach (KeyValuePair<string, Action> handler in _onReady)
            {
                try { handler.Value(); }
                catch (Exception e) { MfeLog.Throttled("world ready " + handler.Key, e); }
            }
        }
    }
}
