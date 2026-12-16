using System;
using System.Linq;
using LibreHardwareMonitor.Hardware;
using WinForms = System.Windows.Forms;

namespace GameOverlay
{
    public class Snapshot
    {
        public float? CpuLoad, CpuTemp, GpuLoad, GpuTemp, VramUsedMb, VramTotalMb;
        public double RamUsedGb, RamTotalGb;
        public int? BatteryPct;
        public bool Charging;
    }

    public sealed class Sensors : IDisposable
    {
        readonly Computer pc;
        readonly IHardware cpu, gpu;

        public Sensors()
        {
            pc = new Computer { IsCpuEnabled = true, IsGpuEnabled = true };
            pc.Open();
            cpu = pc.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.Cpu);
            // Prefer the dedicated GPU over the integrated one
            gpu = pc.Hardware.FirstOrDefault(h => h.HardwareType is HardwareType.GpuNvidia or HardwareType.GpuAmd)
               ?? pc.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.GpuIntel);
        }

        /// <summary>Only polls the hardware whose metrics are enabled, to stay light.</summary>
        public Snapshot Read(Settings s)
        {
            var r = new Snapshot();
            if (cpu != null && (s.ShowCpu || s.ShowCpuTemp))
            {
                cpu.Update();
                r.CpuLoad = Val(cpu, SensorType.Load, "CPU Total");
                r.CpuTemp = Val(cpu, SensorType.Temperature, "CPU Package", "Core (Tctl/Tdie)", "Core Average", "Core Max");
            }
            if (gpu != null && (s.ShowGpu || s.ShowGpuTemp || s.ShowVram))
            {
                gpu.Update();
                r.GpuLoad = Val(gpu, SensorType.Load, "GPU Core");
                r.GpuTemp = Val(gpu, SensorType.Temperature, "GPU Core");
                r.VramUsedMb = Val(gpu, SensorType.SmallData, "GPU Memory Used", "D3D Dedicated Memory Used");
                r.VramTotalMb = Val(gpu, SensorType.SmallData, "GPU Memory Total", "D3D Dedicated Memory Total");
            }
            if (s.ShowRam) (r.RamUsedGb, r.RamTotalGb) = Native.Ram();
            if (s.ShowBattery)
            {
                var ps = WinForms.SystemInformation.PowerStatus;
                if (!ps.BatteryChargeStatus.HasFlag(WinForms.BatteryChargeStatus.NoSystemBattery) && ps.BatteryLifePercent <= 1f)
                {
                    r.BatteryPct = (int)Math.Round(ps.BatteryLifePercent * 100);
                    r.Charging = ps.PowerLineStatus == WinForms.PowerLineStatus.Online;
                }
            }
            return r;
        }

        static float? Val(IHardware h, SensorType type, params string[] names)
        {
            foreach (var n in names)
            {
                var s = h.Sensors.FirstOrDefault(x => x.SensorType == type && x.Name == n && x.Value.HasValue);
                // without driver access LHM reports 0 °C instead of no value
                if (s != null && !(type == SensorType.Temperature && s.Value <= 0)) return s.Value;
            }
            return null;
        }

        public void Dispose() => pc.Close();
    }
}
