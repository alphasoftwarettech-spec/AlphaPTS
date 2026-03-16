using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AlphaPTS.UI.Services
{
    public class KeyboardHookService : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;

        private static LowLevelKeyboardProc _proc;
        private static IntPtr _hookID = IntPtr.Zero;
        private bool _isEnabled = true;

        public event EventHandler<Keys> OnKeyPressed;

        public bool IsEnabled
        {
            get => _isEnabled;
            set
            {
                _isEnabled = value;
                if (_isEnabled && _hookID == IntPtr.Zero)
                {
                    SetHook();
                }
                else if (!_isEnabled && _hookID != IntPtr.Zero)
                {
                    UnhookWindowsHookEx(_hookID);
                    _hookID = IntPtr.Zero;
                }
            }
        }

        public KeyboardHookService()
        {
            _proc = HookCallback;
            SetHook();
        }

        private void SetHook()
        {
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                _hookID = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (!_isEnabled)
                return CallNextHookEx(_hookID, nCode, wParam, lParam);

            if (nCode >= 0 && wParam == (IntPtr)WM_KEYDOWN)
            {
                int vkCode = Marshal.ReadInt32(lParam);
                Keys key = (Keys)vkCode;

                if (IsFunctionKey(key))
                {
                    OnKeyPressed?.Invoke(this, key);
                }
            }

            return CallNextHookEx(_hookID, nCode, wParam, lParam);
        }

        private bool IsFunctionKey(Keys key)
        {
            return (key >= Keys.F1 && key <= Keys.F12);
        }

        public static int GetCameraChannelFromKey(Keys key, bool shiftPressed)
        {
            if (key < Keys.F1 || key > Keys.F12)
                return -1;

            int baseChannel = (int)(key - Keys.F1);

            if (shiftPressed)
                return baseChannel + 12;

            return baseChannel;
        }

        public void Dispose()
        {
            if (_hookID != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookID);
                _hookID = IntPtr.Zero;
            }
        }

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);
    }

    public class CameraHotkeyManager
    {
        private readonly KeyboardHookService _keyboardHook;
        public event EventHandler<CameraHotkeyEventArgs> OnCameraTrigger;
        public event EventHandler OnF1Pressed;      // ✨ F1 - Manuel tetik

        public CameraHotkeyManager()
        {
            _keyboardHook = new KeyboardHookService();
            _keyboardHook.OnKeyPressed += KeyboardHook_OnKeyPressed;
        }

        private void KeyboardHook_OnKeyPressed(object sender, Keys key)
        {
            // ✨ F1 - Manuel tetik
            if (key == Keys.F1)
            {
                OnF1Pressed?.Invoke(this, EventArgs.Empty);
                return;
            }

            bool shiftPressed = (Control.ModifierKeys & Keys.Shift) == Keys.Shift;
            int channel = KeyboardHookService.GetCameraChannelFromKey(key, shiftPressed);

            if (channel >= 0)
            {
                OnCameraTrigger?.Invoke(this, new CameraHotkeyEventArgs
                {
                    CameraChannel = channel,
                    Key = key,
                    ShiftPressed = shiftPressed
                });
            }
        }

        public void SetEnabled(bool enabled)
        {
            _keyboardHook.IsEnabled = enabled;
        }

        public void Dispose()
        {
            _keyboardHook?.Dispose();
        }
    }

    public class CameraHotkeyEventArgs : EventArgs
    {
        public int CameraChannel { get; set; }
        public Keys Key { get; set; }
        public bool ShiftPressed { get; set; }
    }
}
