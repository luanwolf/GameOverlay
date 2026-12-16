using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;

namespace GameOverlay
{
    /// <summary>
    /// Counts frames per process from ETW present events (same source PresentMon uses).
    /// No injection into the game: zero impact on the game process and safe with anti-cheat.
    /// </summary>
    public sealed class FpsMonitor : IDisposable
    {
        static readonly Guid Dxgi = new("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9");
        static readonly Guid D3d9 = new("783ACA0A-790E-4D7F-8451-AA850511C6B9");
        static readonly Guid DxgKrnl = new("802EC45A-1E99-4B83-9920-87C98277BA9D");

        class Track { public readonly Queue<double> Frames = new(); public double Last; }

        readonly TraceEventSession session;
        readonly Dictionary<int, Track> api = new(), kernel = new();
        readonly object gate = new();

        public FpsMonitor()
        {
            session = new TraceEventSession("GameOverlay-FPS") { StopOnDispose = true };
            // Filter at the source to just the present events, so the session stays cheap
            session.EnableProvider(Dxgi, TraceEventLevel.Informational, ulong.MaxValue,
                new TraceEventProviderOptions { EventIDsToEnable = new List<int> { 42, 55 } }); // Present_Start, PresentMPO_Start
            session.EnableProvider(D3d9, TraceEventLevel.Informational, ulong.MaxValue,
                new TraceEventProviderOptions { EventIDsToEnable = new List<int> { 1 } });      // Present_Start
            // shortcut: DxgKrnl Present_Info (184) is only a fallback for Vulkan/OpenGL; verify per game if numbers look off
            session.EnableProvider(DxgKrnl, TraceEventLevel.Informational, 0x1 | 0x8000000,
                new TraceEventProviderOptions { EventIDsToEnable = new List<int> { 184 } });
            session.Source.AllEvents += OnEvent;
            Task.Run(() => session.Source.Process());
        }

        void OnEvent(TraceEvent e)
        {
            var t = e.TimeStamp.Ticks / 10000.0;
            lock (gate)
            {
                var map = e.ProviderGuid == DxgKrnl ? kernel : api;
                if (!map.TryGetValue(e.ProcessID, out var tr)) map[e.ProcessID] = tr = new Track();
                tr.Frames.Enqueue(t);
                tr.Last = t;
                while (t - tr.Frames.Peek() > 1000) tr.Frames.Dequeue();
            }
        }

        /// <returns>FPS of the process and the frame times (ms) of its last second; (null, empty) when it is not presenting.</returns>
        public (float? fps, double[] frameTimes) Get(int pid)
        {
            var now = DateTime.Now.Ticks / 10000.0;
            lock (gate)
            {
                Prune(api, now); Prune(kernel, now);
                var tr = Fresh(api, pid, now) ?? Fresh(kernel, pid, now);
                if (tr == null) return (null, Array.Empty<double>());
                var t = tr.Frames.ToArray();
                var deltas = new double[t.Length - 1];
                for (int i = 1; i < t.Length; i++) deltas[i - 1] = t[i] - t[i - 1];
                var span = t[^1] - t[0];
                return (span > 0 ? (float)(deltas.Length * 1000.0 / span) : null, deltas);
            }
        }

        static Track Fresh(Dictionary<int, Track> map, int pid, double now) =>
            // ETW real-time buffers flush about once a second, hence the 2.5 s staleness window
            map.TryGetValue(pid, out var tr) && tr.Frames.Count >= 2 && now - tr.Last <= 2500 ? tr : null;

        static void Prune(Dictionary<int, Track> map, double now)
        {
            foreach (var pid in map.Where(kv => now - kv.Value.Last > 10000).Select(kv => kv.Key).ToList()) map.Remove(pid);
        }

        public void Dispose() => session.Dispose();
    }
}
