using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Sakuga
{
    /// <summary>
    /// Compiles the mod's code ahead of its first use. The game's runtime compiles each method the first time it
    /// runs, and with hundreds of techniques that is a small hitch every time one is seen for the first time in a
    /// session (a fighter weighing a technique, a set piece starting). Once the first world is up, the methods are
    /// compiled a few milliseconds' worth per frame on the main thread, so none of it lands in a fight.
    /// </summary>
    internal static class Prewarm
    {
        private static bool _started;
        public static int Methods, Done;
        public static double Ms;
        private static int _frames;
        private const int PoolTarget = 900;

        /// <summary>Starts the prewarm once (the first time a world is loaded).</summary>
        public static void Begin()
        {
            if (_started || World.world == null)
            {
                return;
            }
            _started = true;
            if (Dev.On && System.IO.File.Exists(System.IO.Path.Combine(Dev.Dir, "noprewarm")))
            {
                Dev.Log("prewarm: skipped (dev/noprewarm)");
                return;
            }
            try
            {
                World.world.StartCoroutine(Run());
            }
            catch (Exception e)
            {
                SakugaMod.Report("prewarm", e);
            }
        }

        private static IEnumerator Run()
        {
            // a few frames for the world to settle first
            for (int i = 0; i < 30; i++)
            {
                yield return null;
            }
            List<RuntimeMethodHandle> todo = new List<RuntimeMethodHandle>(16384);
            const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            Type[] types;
            try
            {
                types = typeof(Prewarm).Assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                types = Array.FindAll(e.Types, t => t != null);
            }
            foreach (Type t in types)
            {
                if (t.IsGenericTypeDefinition || t.IsInterface || t.ContainsGenericParameters)
                {
                    continue;
                }
                MethodBase[] ms;
                try
                {
                    List<MethodBase> list = new List<MethodBase>(t.GetMethods(All));
                    list.AddRange(t.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly));
                    ms = list.ToArray();
                }
                catch
                {
                    continue;
                }
                foreach (MethodBase m in ms)
                {
                    if (m.IsAbstract || m.ContainsGenericParameters || m.GetMethodBody() == null)
                    {
                        continue;
                    }
                    todo.Add(m.MethodHandle);
                }
            }
            Methods = todo.Count;
            Stopwatch total = Stopwatch.StartNew();
            Stopwatch slice = new Stopwatch();
            int i2 = 0;
            while (i2 < todo.Count)
            {
                slice.Restart();
                // (a light slice per frame: the world keeps running smoothly while it compiles)
                while (i2 < todo.Count && slice.Elapsed.TotalMilliseconds < 2.5)
                {
                    try
                    {
                        // (on this runtime PrepareMethod does nothing; asking for the native code compiles it)
                        todo[i2].GetFunctionPointer();
                    }
                    catch
                    {
                        // (a method the runtime can't compile ahead: it compiles on first use as before)
                    }
                    i2++;
                    Done = i2;
                }
                _frames++;
                yield return null;
            }
            // then the particle pool, a slice per frame too
            while (Fx.WarmPool(PoolTarget, 2.0) < PoolTarget)
            {
                _frames++;
                yield return null;
            }
            total.Stop();
            Ms = total.Elapsed.TotalMilliseconds;
            if (Dev.On)
            {
                Dev.Log("prewarm: " + Methods + " methods compiled ahead and " + PoolTarget + " effect sprites pooled over " + (Ms / 1000.0).ToString("F2") + " s (" + _frames + " frames)");
            }
        }
    }
}
