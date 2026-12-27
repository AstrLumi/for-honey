using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace MiAmorApp
{
    public static class WindowBlurHelper
    {
        private enum AccentState
        {
            ACCENT_DISABLED = 0,
            ACCENT_ENABLE_GRADIENT = 1,
            ACCENT_ENABLE_TRANSPARENTGRADIENT = 2,
            ACCENT_ENABLE_BLURBEHIND = 3,
            ACCENT_ENABLE_ACRYLICBLURBEHIND = 4,
            ACCENT_INVALID_STATE = 5
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct AccentPolicy
        {
            public AccentState AccentState;
            public int AccentFlags;
            public uint GradientColor;
            public int AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WindowCompositionAttributeData
        {
            public WindowCompositionAttribute Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        private enum WindowCompositionAttribute
        {
            WCA_ACCENT_POLICY = 19
        }

        [DllImport("user32.dll")]
        private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

        public static void ApplyBlur(Window window, bool enable, double opacity)
        {
            try
            {
                WindowInteropHelper helper = new WindowInteropHelper(window);
                if (helper.Handle == IntPtr.Zero) return;

                AccentPolicy accent = new AccentPolicy();
                if (enable)
                {
                    // Subtle dark purple tint (#341539 -> R=0x34, G=0x15, B=0x39 -> ABGR = AA391534)
                    byte alpha = (byte)Math.Max(40, Math.Min(230, (int)(opacity * 255.0)));
                    uint abgr = ((uint)alpha << 24) | ((uint)0x39 << 16) | ((uint)0x15 << 8) | (uint)0x34;
                    accent.AccentState = AccentState.ACCENT_ENABLE_BLURBEHIND;
                    accent.AccentFlags = 2;
                    accent.GradientColor = abgr;
                }
                else
                {
                    accent.AccentState = AccentState.ACCENT_DISABLED;
                    accent.AccentFlags = 0;
                    accent.GradientColor = 0;
                }

                int size = Marshal.SizeOf(accent);
                IntPtr ptr = Marshal.AllocHGlobal(size);
                try
                {
                    Marshal.StructureToPtr(accent, ptr, false);
                    WindowCompositionAttributeData data = new WindowCompositionAttributeData();
                    data.Attribute = WindowCompositionAttribute.WCA_ACCENT_POLICY;
                    data.SizeOfData = size;
                    data.Data = ptr;
                    SetWindowCompositionAttribute(helper.Handle, ref data);
                }
                finally
                {
                    Marshal.FreeHGlobal(ptr);
                }
            }
            catch
            {
                // Fallback gracefully to WPF alpha transparency if OS blocks composition attribute
            }
        }
    }
}
