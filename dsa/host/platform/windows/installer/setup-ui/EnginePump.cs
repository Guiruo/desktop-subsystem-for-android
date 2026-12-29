namespace Pixel.Setup
{
    using System;
    using System.Collections.Concurrent;
    using System.Runtime.InteropServices;

    /// <summary>
    /// The windowless side of setup: when nothing is shown (quiet, or embedded), the
    /// engine still wants a parent window for apply, and its callbacks still have to be
    /// handed to one thread that is not the engine's. This is a hidden Win32 window with
    /// a message loop on the bootstrapper application's own thread, doing the job the
    /// WPF dispatcher and HwndSource did, without initializing WinUI: a quiet
    /// installation is run by the service as SYSTEM, with no desktop for XAML to draw on.
    /// </summary>
    internal sealed class EnginePump : IDisposable
    {
        private const uint WmApp = 0x8000;
        private const uint WmRunAction = WmApp + 1;
        private const uint WmStop = WmApp + 2;

        private readonly ConcurrentQueue<Action> actions = new ConcurrentQueue<Action>();
        private readonly WndProc wndProc;
        private IntPtr handle;
        private bool disposed;

        internal EnginePump()
        {
            this.wndProc = this.WindowProc;
            var windowClass = new WndClassEx
            {
                Size = (uint)Marshal.SizeOf<WndClassEx>(),
                WndProc = Marshal.GetFunctionPointerForDelegate(this.wndProc),
                Instance = GetModuleHandle(null),
                ClassName = "PixelSetupHiddenWindow",
            };
            if (RegisterClassEx(ref windowClass) == 0 && Marshal.GetLastWin32Error() != ErrorClassAlreadyExists)
            {
                throw new InvalidOperationException("could not register the hidden window class");
            }

            this.handle = CreateWindowEx(
                0, windowClass.ClassName, "PixelSetup", 0, 0, 0, 0, 0,
                IntPtr.Zero, IntPtr.Zero, windowClass.Instance, IntPtr.Zero);
            if (this.handle == IntPtr.Zero)
            {
                throw new InvalidOperationException("could not create the hidden window");
            }
        }

        private const int ErrorClassAlreadyExists = 1410;

        internal IntPtr Handle => this.handle;

        /// <summary>Queues work for the message loop's thread, as BeginInvoke did.</summary>
        internal void Post(Action action)
        {
            this.actions.Enqueue(action);
            PostMessage(this.handle, WmRunAction, IntPtr.Zero, IntPtr.Zero);
        }

        /// <summary>Runs the message loop until Stop is posted. Engine callbacks arrive on
        /// the engine's threads; what they queue here runs on this thread, in order.</summary>
        internal void RunMessageLoop()
        {
            while (GetMessage(out var message, IntPtr.Zero, 0, 0) > 0)
            {
                if (message.Msg == WmStop)
                {
                    break;
                }

                TranslateMessage(ref message);
                DispatchMessage(ref message);
            }
        }

        internal void Stop()
        {
            if (this.handle != IntPtr.Zero)
            {
                PostMessage(this.handle, WmStop, IntPtr.Zero, IntPtr.Zero);
            }
        }

        public void Dispose()
        {
            if (this.disposed)
            {
                return;
            }

            this.disposed = true;
            if (this.handle != IntPtr.Zero)
            {
                DestroyWindow(this.handle);
                this.handle = IntPtr.Zero;
            }
        }

        private IntPtr WindowProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            if (msg == WmRunAction)
            {
                while (this.actions.TryDequeue(out var action))
                {
                    action();
                }

                return IntPtr.Zero;
            }

            return DefWindowProc(hwnd, msg, wParam, lParam);
        }

        private delegate IntPtr WndProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WndClassEx
        {
            public uint Size;
            public uint Style;
            public IntPtr WndProc;
            public int ClassExtra;
            public int WindowExtra;
            public IntPtr Instance;
            public IntPtr Icon;
            public IntPtr Cursor;
            public IntPtr Background;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string MenuName;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string ClassName;
            public IntPtr IconSmall;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Message
        {
            public IntPtr Hwnd;
            public uint Msg;
            public IntPtr WParam;
            public IntPtr LParam;
            public uint Time;
            public int PointX;
            public int PointY;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string moduleName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern ushort RegisterClassEx(ref WndClassEx windowClass);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateWindowEx(
            uint exStyle, string className, string windowName, uint style,
            int x, int y, int width, int height,
            IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);

        [DllImport("user32.dll")]
        private static extern bool DestroyWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern int GetMessage(out Message message, IntPtr hwnd, uint filterMin, uint filterMax);

        [DllImport("user32.dll")]
        private static extern bool TranslateMessage(ref Message message);

        [DllImport("user32.dll")]
        private static extern IntPtr DispatchMessage(ref Message message);

        [DllImport("user32.dll")]
        private static extern IntPtr DefWindowProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
    }
}
