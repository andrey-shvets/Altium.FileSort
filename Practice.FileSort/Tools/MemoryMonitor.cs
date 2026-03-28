using System.Runtime.InteropServices;

namespace Practice.FileSort.Tools;

public static class MemoryMonitor
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private class MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys; // This is the actual free RAM
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;

        public MEMORYSTATUSEX()
        {
            dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
        }
    }

    [return: MarshalAs(UnmanagedType.Bool)]
    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

    /// <summary>
    /// Returns the amount of physical memory currently available on the system in bytes.
    /// </summary>
    public static ulong GetAvailableFreeRam()
    {
        var stat = new MEMORYSTATUSEX();

        if (GlobalMemoryStatusEx(stat))
            return stat.ullAvailPhys;

        return 0;
    }
}
