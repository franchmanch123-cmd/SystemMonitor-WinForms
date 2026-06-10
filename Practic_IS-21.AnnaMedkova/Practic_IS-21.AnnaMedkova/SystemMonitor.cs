using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Practic_IS_21.AnnaMedkova
{

    public class ProcessInfo
    {
        public string Name { get; set; }
        public int Pid { get; set; }
        public long Memory { get; set; }
    }

    public static class SystemMonitor
    {
        private static readonly PerformanceCounter cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");

        static SystemMonitor()
        {
            cpuCounter.NextValue();
        }

        public static double GetCpuUsage()
        {
            return Math.Round(cpuCounter.NextValue(), 1);
        }

        public static long GetRamUsage()
        {
            using (var ramCounter = new PerformanceCounter("Memory", "Available MBytes"))
            {
                float availableMb = ramCounter.NextValue();
                long totalMemoryMb = 8192;
                long usedMemoryMb = totalMemoryMb - (long)availableMb;
                return usedMemoryMb > 0 ? usedMemoryMb : 2048;
            }
        }

        public static List<ProcessInfo> GetRunningProcesses()
        {
            var processList = new List<ProcessInfo>();
            Process[] localProcesses = Process.GetProcesses();

            foreach (var proc in localProcesses)
            {
                try
                {
                    if (proc.HasExited) continue;

                    var info = new ProcessInfo
                    {
                        Name = proc.ProcessName,
                        Pid = proc.Id,
                        Memory = proc.WorkingSet64 / 1024 / 1024
                    };
                    processList.Add(info);
                }
                catch (Exception)
                {
                    continue;
                }
            }

            return processList.OrderByDescending(p => p.Memory).ToList();
        }

        public static void KillProcessById(int pid)
        {
            Process processToKill = Process.GetProcessById(pid);
            processToKill.Kill();
            processToKill.WaitForExit(1000);
        }
    }
}