using System;
using System.Management;

namespace EndometriosisClient.Services
{
    public enum GpuVendor
    {
        Nvidia,
        Amd,
        Intel,
        Unknown
    }

    public static class GpuDetector
    {
        public static GpuVendor Detect()
        {
            bool hasNvidia = false;
            bool hasAmd = false;
            bool hasIntel = false;

            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT Name FROM Win32_VideoController");

                foreach (ManagementObject obj in searcher.Get())
                {
                    string gpuName = obj["Name"]?.ToString() ?? string.Empty;

                    if (string.IsNullOrWhiteSpace(gpuName))
                        continue;

                    if (gpuName.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase))
                        hasNvidia = true;

                    if (gpuName.Contains("AMD", StringComparison.OrdinalIgnoreCase) ||
                        gpuName.Contains("Radeon", StringComparison.OrdinalIgnoreCase))
                        hasAmd = true;

                    if (gpuName.Contains("Intel", StringComparison.OrdinalIgnoreCase))
                        hasIntel = true;
                }
            }
            catch
            {
                return GpuVendor.Unknown;
            }

            if (hasNvidia)
                return GpuVendor.Nvidia;

            if (hasAmd)
                return GpuVendor.Amd;

            if (hasIntel)
                return GpuVendor.Intel;

            return GpuVendor.Unknown;
        }
    }
}