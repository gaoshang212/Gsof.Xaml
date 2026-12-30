using System;
using System.Runtime.InteropServices;

namespace Gsof.Xaml.BlankWindow.Native
{
    // Keep GetWindowRect and SetWindowPos in physical pixels across monitors.
    internal readonly struct PerMonitorDpiScope : IDisposable
    {
        private static bool supported = true;
        private readonly IntPtr previous;

        public PerMonitorDpiScope()
        {
            previous = IntPtr.Zero;
            if (!supported) return;

            try
            {
                previous = SetThreadDpiAwarenessContext(new IntPtr(-3)); // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE
            }
            catch (EntryPointNotFoundException)
            {
                // Windows versions before 10 1607 have no thread DPI override.
                supported = false;
            }
        }

        public void Dispose()
        {
            if (previous != IntPtr.Zero) SetThreadDpiAwarenessContext(previous);
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr dpiContext);
    }
}
