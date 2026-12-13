using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Farbound
{
    // The SDK lives in the user's Logitech installation. No DLL lookup in
    // GameData, the working directory, another game's folder or PATH.
    internal sealed class LogitechLighting : IFlightLighting
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private delegate bool ActionFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private delegate bool SetFn(int red, int green, int blue);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void ShutdownFn();

        [DllImport("kernel32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadLibraryExW(string path, IntPtr reserved, uint flags);
        [DllImport("kernel32.dll", ExactSpelling = true, CharSet = CharSet.Ansi)]
        private static extern IntPtr GetProcAddress(IntPtr handle, string name);
        [DllImport("kernel32.dll", ExactSpelling = true)]
        private static extern bool FreeLibrary(IntPtr handle);

        private IntPtr handle;
        private ActionFn save, restore;
        private SetFn set;
        private ShutdownFn shutdown;
        private bool initialized;

        private T Export<T>(string name) where T : class
        {
            IntPtr p = GetProcAddress(handle, name);
            if (p == IntPtr.Zero) throw new EntryPointNotFoundException(name);
            return (T)(object)Marshal.GetDelegateForFunctionPointer(p, typeof(T));
        }

        public bool Initialize()
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT || IntPtr.Size != 8 ||
                handle != IntPtr.Zero) return false;
            string root = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            if (string.IsNullOrEmpty(root) || !Path.IsPathRooted(root)) return false;
            string path = Path.Combine(root, "LGHUB", "sdks", "sdk_legacy_led_x64.dll");
            if (!File.Exists(path))
                path = Path.Combine(root, "Logitech Gaming Software", "SDK", "LED", "x64", "LogitechLed.dll");
            if (!File.Exists(path)) return false;
            // LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR | LOAD_LIBRARY_SEARCH_SYSTEM32.
            handle = LoadLibraryExW(path, IntPtr.Zero, 0x100 | 0x800);
            if (handle == IntPtr.Zero) return false;
            // Require the entire API, including restoration, before initialization.
            save = Export<ActionFn>("LogiLedSaveCurrentLighting");
            restore = Export<ActionFn>("LogiLedRestoreLighting");
            set = Export<SetFn>("LogiLedSetLighting");
            shutdown = Export<ShutdownFn>("LogiLedShutdown");
            initialized = Export<ActionFn>("LogiLedInit")();
            return initialized;
        }

        public bool Save() { return initialized && save(); }
        public bool Set(DeviceColor color) { return initialized && set(color.Red, color.Green, color.Blue); }
        public bool Restore() { return initialized && restore(); }

        public void Dispose()
        {
            IntPtr library = handle;
            handle = IntPtr.Zero;
            try { if (initialized) shutdown(); }
            finally
            {
                initialized = false;
                if (library != IntPtr.Zero) FreeLibrary(library);
            }
        }
    }
}
