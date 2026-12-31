using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Sakuga
{
    /// <summary>
    /// Dev: a frame profiler. "perf [seconds] [uncap]" times each part of the mod's frame (moves, every
    /// FrameTick subscriber, the Brain, effects) and its patches on the game's hot paths (unit updates, hits,
    /// forces, drawing) for that long, then logs them by milliseconds per frame, with the frame time and the
    /// world's counts (units, fighters, spirits, moves, particles). "uncap" lifts vsync and the frame cap so
    /// the frame time is the real cost. Off (one bool test per timed call) unless a run is going.
    /// </summary>
    internal static class Perf
    {
        internal sealed class Acc
        {
            public readonly string Name;
            public long Ticks, Max, Bytes, FrameTicks;
            public int Calls, Gcs;

            public Acc(string name)
            {
                Name = name;
            }
        }

        public static bool On;
        private static readonly Dictionary<string, Acc> _acc = new Dictionary<string, Acc>();
        private static readonly double TickMs = 1000.0 / Stopwatch.Frequency;
        private static float _left;
        private static int _frames;
        private static double _frameMs, _worstFrame;
        private static int _vsync = -1, _fps = int.MinValue;
        private static long _gc0;
        private static int _gcCount0;
        private static long _frameStart;
        private static readonly Acc Frame = Get("~ mod frame (all parts)");

        public static Acc Get(string name)
        {
            if (!_acc.TryGetValue(name, out Acc a))
            {
                a = new Acc(name);
                _acc[name] = a;
            }
            return a;
        }

        // the heap at each open timer of the main thread (what was allocated inside it: garbage the GC must collect)
        private static readonly long[] _mem = new long[64];
        private static int _depth;
        private static int _main = -1;
        private static bool _threadBytes;

        public static long T0()
        {
            if (!On)
            {
                return 0L;
            }
            if (System.Threading.Thread.CurrentThread.ManagedThreadId == _main && _depth < _mem.Length)
            {
                _mem[_depth++] = _threadBytes ? GC.GetAllocatedBytesForCurrentThread() : GC.GetTotalMemory(false);
            }
            return Stopwatch.GetTimestamp();
        }

        public static void Add(Acc a, long t0)
        {
            if (!On || t0 == 0L)
            {
                return;
            }
            if (System.Threading.Thread.CurrentThread.ManagedThreadId == _main && _depth > 0)
            {
                long b = (_threadBytes ? GC.GetAllocatedBytesForCurrentThread() : GC.GetTotalMemory(false)) - _mem[--_depth];
                if (b > 0)
                {
                    a.Bytes += b;
                }
            }
            long d = Stopwatch.GetTimestamp() - t0;
            a.Ticks += d;
            a.Calls++;
            if (a.FrameTicks == 0)
            {
                _touched.Add(a);
            }
            a.FrameTicks += d;
            if (d > a.Max)
            {
                a.Max = d;
            }
        }

        /// <summary>The FrameTick subscribers one by one, each timed (and one failing no longer stops the rest).</summary>
        private static Action<float> _frameTickOf;
        private static Delegate[] _frameTicks;

        public static void FrameTick(float dt)
        {
            Action<float> all = Hooks.FrameTick;
            if (all == null)
            {
                return;
            }
            if ((object)all != _frameTickOf)
            {
                // (the handlers change only at load: the list is made once, not every frame)
                _frameTicks = all.GetInvocationList();
                _frameTickOf = all;
            }
            Delegate[] list = _frameTicks;
            for (int i = 0; i < list.Length; i++)
            {
                Action<float> h = (Action<float>)list[i];
                long t0 = T0();
                try
                {
                    h(dt);
                }
                catch (Exception e)
                {
                    SakugaMod.Report("frame tick " + Label(h), e);
                }
                if (On)
                {
                    Add(Of("tick", h, Label(h)), t0);
                }
            }
        }

        private static Action<Fighter, float> _fighterTickOf;
        private static Delegate[] _fighterTicks;

        /// <summary>The per-fighter handlers (Hooks.FighterTick): one call as before, or each timed while a run goes.</summary>
        public static void FighterTick(Fighter f, float dt)
        {
            Action<Fighter, float> all = Hooks.FighterTick;
            if (all == null)
            {
                return;
            }
            if (!On)
            {
                all(f, dt);
                return;
            }
            if ((object)all != _fighterTickOf)
            {
                _fighterTicks = all.GetInvocationList();
                _fighterTickOf = all;
            }
            for (int i = 0; i < _fighterTicks.Length; i++)
            {
                Action<Fighter, float> h = (Action<Fighter, float>)_fighterTicks[i];
                long t0 = T0();
                h(f, dt);
                Add(Of("fighter", h, Label(h)), t0);
            }
        }

        private static readonly Dictionary<Delegate, string> _labels = new Dictionary<Delegate, string>();

        private static string Label(Delegate d)
        {
            if (!_labels.TryGetValue(d, out string s))
            {
                Type t = d.Method.DeclaringType;
                while (t != null && t.Name.StartsWith("<", StringComparison.Ordinal) && t.DeclaringType != null)
                {
                    t = t.DeclaringType;   // (a lambda: its class)
                }
                string m = d.Method.Name;
                if (m.StartsWith("<", StringComparison.Ordinal))
                {
                    int e = m.IndexOf('>');
                    m = e > 1 ? m.Substring(1, e - 1) + "*" : "lambda";
                }
                s = (t != null ? t.Name : "?") + "." + m;
                _labels[d] = s;
            }
            return s;
        }

        /// <summary>The start of the mod's frame (SimulationPatch) and its end: the whole of it, and the frame time.</summary>
        public static void FrameBegin()
        {
            _frameStart = T0();
            _frameGc = GC.CollectionCount(0);
        }

        private static readonly List<Acc> _touched = new List<Acc>(256);
        private static int _frameGc, _spikes, _spikeGcs;
        private static readonly List<string> _spikeLog = new List<string>();

        public static void FrameEnd()
        {
            if (!On)
            {
                return;
            }
            Add(Frame, _frameStart);
            _frames++;
            double modMs = Frame.FrameTicks * TickMs;
            if (modMs > 6.0)
            {
                // a spike: what took the time in it, and whether the GC ran inside it
                bool gc = GC.CollectionCount(0) != _frameGc;
                _spikes++;
                if (gc)
                {
                    _spikeGcs++;
                }
                if (_spikeLog.Count < 25)
                {
                    StringBuilder sb = new StringBuilder();
                    sb.Append("spike ").Append(modMs.ToString("F1")).Append(" ms").Append(gc ? " (GC ran)" : "").Append(':');
                    foreach (Acc x in _touched.Where(x => x != Frame && x.Name.StartsWith("patch MapBox.checkMain", StringComparison.Ordinal) == false)
                        .OrderByDescending(x => x.FrameTicks).Take(5))
                    {
                        sb.Append(' ').Append(x.Name).Append(' ').Append((x.FrameTicks * TickMs).ToString("F1")).Append(';');
                    }
                    _spikeLog.Add(sb.ToString());
                }
            }
            for (int i = 0; i < _touched.Count; i++)
            {
                _touched[i].FrameTicks = 0;
            }
            _touched.Clear();
            double ms = Time.unscaledDeltaTime * 1000.0;
            _frameMs += ms;
            if (ms > _worstFrame && _frames > 3)
            {
                _worstFrame = ms;
            }
            _left -= Time.unscaledDeltaTime;
            if (_left <= 0f)
            {
                Stop();
            }
        }

        public static void Start(float seconds, bool uncap)
        {
            foreach (Acc a in _acc.Values)
            {
                a.Ticks = a.Max = a.Bytes = 0;
                a.Calls = 0;
            }
            _main = System.Threading.Thread.CurrentThread.ManagedThreadId;
            _depth = 0;
            _spikes = _spikeGcs = 0;
            _spikeLog.Clear();
            _touched.Clear();
            _frames = 0;
            _frameMs = _worstFrame = 0;
            _left = seconds;
            if (uncap)
            {
                _vsync = QualitySettings.vSyncCount;
                _fps = Application.targetFrameRate;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
            }
            _gc0 = GC.GetTotalMemory(false);
            _gcCount0 = GC.CollectionCount(0);
            try
            {
                long b0 = GC.GetAllocatedBytesForCurrentThread();
                byte[] probe = new byte[1 << 20];
                long b1 = GC.GetAllocatedBytesForCurrentThread();
                _threadBytes = b1 - b0 >= probe.Length;
                Dev.Log("perf: per-thread allocation counter " + (_threadBytes ? "works" : "returns nothing (" + (b1 - b0) + ")") + "; " + GC.MaxGeneration + " GC generations; incremental GC "
                    + UnityEngine.Scripting.GarbageCollector.isIncremental + " (slice " + UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds / 1000000.0 + " ms), mode "
                    + UnityEngine.Scripting.GarbageCollector.GCMode);
            }
            catch (Exception e)
            {
                _threadBytes = false;
                Dev.Log("perf: no per-thread allocation counter (" + e.GetType().Name + ")");
            }
            On = true;
            Dev.Quiet = true;
            Dev.Log("perf: sampling " + seconds + " s" + (uncap ? " uncapped" : ""));
        }

        private static void Stop()
        {
            On = false;
            Dev.Quiet = false;
            if (_vsync >= 0)
            {
                QualitySettings.vSyncCount = _vsync;
                Application.targetFrameRate = _fps;
                _vsync = -1;
            }
            int n = Mathf.Max(1, _frames);
            StringBuilder sb = new StringBuilder();
            sb.Append("perf over ").Append(_frames).Append(" frames: frame ").Append((_frameMs / n).ToString("F2")).Append(" ms avg (")
                .Append((1000.0 / Math.Max(0.01, _frameMs / n)).ToString("F0")).Append(" fps), worst ").Append(_worstFrame.ToString("F1"))
                .Append(" ms; mod ").Append((Frame.Ticks * TickMs / n).ToString("F2")).Append(" ms/frame in its frame; gc gen0 +")
                .Append(GC.CollectionCount(0) - _gcCount0).Append(", heap ").Append(((GC.GetTotalMemory(false) - _gc0) / 1024).ToString()).Append(" KB");
            Dev.Log(sb.ToString());
            Dev.Log("perf world: units " + (World.world != null ? World.world.units.Count : 0) + " fighters " + Fighters.Count + " spirits " + Spirits.Count
                + " moves " + Moves.Count + " particles " + Fx.Live + " speed " + (Config.time_scale_asset != null ? Config.time_scale_asset.id : "?"));
            Dev.Log("  mod frame allocates " + (Frame.Bytes / 1024.0 / n).ToString("F1") + " KB/frame; spikes over 6 ms: " + _spikes + " (" + _spikeGcs + " with a GC inside)");
            foreach (string sp in _spikeLog)
            {
                Dev.Log("  " + sp);
            }
            foreach (Acc a in _acc.Values.Where(x => x.Calls > 0 && x != Frame).OrderByDescending(x => x.Ticks).Take(45))
            {
                Dev.Log("  " + (a.Ticks * TickMs / n).ToString("F3").PadLeft(8) + " ms/f  " + a.Name.PadRight(42) + " calls/f " + (a.Calls / (float)n).ToString("F1").PadLeft(7)
                    + "  max " + (a.Max * TickMs).ToString("F2") + " ms  alloc " + (a.Bytes / 1024.0 / n).ToString("F1") + " KB/f");
            }
            Dev.Log("perf done");
        }

        private static readonly Dictionary<object, Acc> _byKey = new Dictionary<object, Acc>();

        /// <summary>A timer per key (a move's technique or type, a hazard's type), made once.</summary>
        public static Acc Of(string kind, object key, string name)
        {
            if (!_byKey.TryGetValue(key, out Acc a))
            {
                a = Get(kind + " " + name);
                _byKey[key] = a;
            }
            return a;
        }

        [SakugaInit]
        private static void Init()
        {
            Dev.Commands["perf"] = a => Start(Dev.ArgF(a, 1, 10f), Dev.Arg(a, 2, "") == "uncap");
        }
    }
}
