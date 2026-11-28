using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Management;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using FormsTimer = System.Windows.Forms.Timer;

[assembly: AssemblyTitle("ZeLux")]
[assembly: AssemblyDescription("Modern Standby (S0) compatible lightweight screen-off & audio mute utility")]
[assembly: AssemblyCompany("NEXSPACE")]
[assembly: AssemblyProduct("ZeLux")]
[assembly: AssemblyCopyright("Copyright (c) 2026 NEXSPACE")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]

namespace ZeLux
{
    internal static class NativeMethods
    {
        public const uint WM_SYSCOMMAND = 0x0112;
        public const int SC_MONITORPOWER = 0xF170;
        public const int MONITOR_OFF = 2;

        public const uint ES_CONTINUOUS = 0x80000000;
        public const uint ES_SYSTEM_REQUIRED = 0x00000001;
        public const uint ES_DISPLAY_REQUIRED = 0x00000002;
        public const uint POWER_REQUEST_CONTEXT_VERSION = 0;
        public const uint POWER_REQUEST_CONTEXT_SIMPLE_STRING = 0x00000001;
        public const int PowerRequestDisplayRequired = 0;
        public const int PowerRequestSystemRequired = 1;
        public const int PowerRequestExecutionRequired = 3;

        public const int WM_POWERBROADCAST = 0x0218;
        public const int PBT_POWERSETTINGCHANGE = 0x8013;
        public const int DEVICE_NOTIFY_WINDOW_HANDLE = 0;
        public static readonly Guid GUID_CONSOLE_DISPLAY_STATE = new Guid("6FE69556-704A-47A0-8F24-C28D936FDA47");

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;

        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_NOREPEAT = 0x4000;

        public const int ATTACH_PARENT_PROCESS = -1;
        public const int APPMODEL_ERROR_NO_PACKAGE = 15700;

        public delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct PHYSICAL_MONITOR
        {
            public IntPtr hPhysicalMonitor;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szPhysicalMonitorDescription;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct REASON_CONTEXT
        {
            public uint Version;
            public uint Flags;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string SimpleReasonString;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        public struct POWERBROADCAST_SETTING
        {
            public Guid PowerSetting;
            public uint DataLength;
            public byte Data;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BATTERY_REPORTING_SCALE
        {
            public uint Granularity;
            public uint Capacity;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SYSTEM_POWER_CAPABILITIES
        {
            [MarshalAs(UnmanagedType.U1)] public bool PowerButtonPresent;
            [MarshalAs(UnmanagedType.U1)] public bool SleepButtonPresent;
            [MarshalAs(UnmanagedType.U1)] public bool LidPresent;
            [MarshalAs(UnmanagedType.U1)] public bool SystemS1;
            [MarshalAs(UnmanagedType.U1)] public bool SystemS2;
            [MarshalAs(UnmanagedType.U1)] public bool SystemS3;
            [MarshalAs(UnmanagedType.U1)] public bool SystemS4;
            [MarshalAs(UnmanagedType.U1)] public bool SystemS5;
            [MarshalAs(UnmanagedType.U1)] public bool HiberFilePresent;
            [MarshalAs(UnmanagedType.U1)] public bool FullWake;
            [MarshalAs(UnmanagedType.U1)] public bool VideoDimPresent;
            [MarshalAs(UnmanagedType.U1)] public bool ApmPresent;
            [MarshalAs(UnmanagedType.U1)] public bool UpsPresent;
            [MarshalAs(UnmanagedType.U1)] public bool ThermalControl;
            [MarshalAs(UnmanagedType.U1)] public bool ProcessorThrottle;
            public byte ProcessorMinThrottle;
            public byte ProcessorMaxThrottle;
            [MarshalAs(UnmanagedType.U1)] public bool FastSystemS4;
            [MarshalAs(UnmanagedType.U1)] public bool Hiberboot;
            [MarshalAs(UnmanagedType.U1)] public bool WakeAlarmPresent;
            [MarshalAs(UnmanagedType.U1)] public bool AoAc;
            [MarshalAs(UnmanagedType.U1)] public bool DiskSpinDown;
            public byte HiberFileType;
            [MarshalAs(UnmanagedType.U1)] public bool AoAcConnectivitySupported;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)] public byte[] spare3;
            [MarshalAs(UnmanagedType.U1)] public bool SystemBatteriesPresent;
            [MarshalAs(UnmanagedType.U1)] public bool BatteriesAreShortTerm;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)] public BATTERY_REPORTING_SCALE[] BatteryScale;
            public uint AcOnLineWake;
            public uint SoftLidWake;
            public uint RtcWake;
            public uint MinDeviceWakeState;
            public uint DefaultLowLatencyWake;
        }

        [DllImport("powrprof.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetPwrCapabilities(out SYSTEM_POWER_CAPABILITIES spc);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("kernel32.dll")]
        public static extern uint SetThreadExecutionState(uint esFlags);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr PowerCreateRequest(ref REASON_CONTEXT context);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PowerSetRequest(IntPtr powerRequest, int requestType);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PowerClearRequest(IntPtr powerRequest, int requestType);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CloseHandle(IntPtr hObject);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr RegisterPowerSettingNotification(IntPtr hRecipient, ref Guid powerSettingGuid, int flags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnregisterPowerSettingNotification(IntPtr handle);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

        [DllImport("dxva2.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, out uint pdwNumberOfPhysicalMonitors);

        [DllImport("dxva2.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, uint dwPhysicalMonitorArraySize, [Out] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

        [DllImport("dxva2.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetMonitorBrightness(IntPtr hMonitor, out uint pdwMinimumBrightness, out uint pdwCurrentBrightness, out uint pdwMaximumBrightness);

        [DllImport("dxva2.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetMonitorBrightness(IntPtr hMonitor, uint dwNewBrightness);

        [DllImport("dxva2.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyPhysicalMonitors(uint dwPhysicalMonitorArraySize, [In] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool AttachConsole(int dwProcessId);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetCurrentPackageFullName(ref int packageFullNameLength, StringBuilder packageFullName);
    }

    internal sealed class SleepInhibitor : IDisposable
    {
        private IntPtr _powerRequestHandle;
        private bool _displayReqSet;
        private bool _systemReqSet;
        private bool _executionReqSet;

        public bool IsActive { get; private set; }

        public SleepInhibitor()
        {
            var context = new NativeMethods.REASON_CONTEXT
            {
                Version = NativeMethods.POWER_REQUEST_CONTEXT_VERSION,
                Flags = NativeMethods.POWER_REQUEST_CONTEXT_SIMPLE_STRING,
                SimpleReasonString = "ZeLux: Keep system active during blackout"
            };

            IntPtr handle = NativeMethods.PowerCreateRequest(ref context);
            if (handle == new IntPtr(-1))
            {
                handle = IntPtr.Zero;
            }
            _powerRequestHandle = handle;
        }

        public bool Enable(bool includeDisplayRequired)
        {
            uint esFlags = NativeMethods.ES_CONTINUOUS | NativeMethods.ES_SYSTEM_REQUIRED;
            if (includeDisplayRequired)
            {
                esFlags |= NativeMethods.ES_DISPLAY_REQUIRED;
            }

            bool anySucceeded = NativeMethods.SetThreadExecutionState(esFlags) != 0;

            if (_powerRequestHandle != IntPtr.Zero)
            {
                if (!_systemReqSet)
                {
                    _systemReqSet = NativeMethods.PowerSetRequest(_powerRequestHandle, NativeMethods.PowerRequestSystemRequired);
                }
                if (!_executionReqSet)
                {
                    _executionReqSet = NativeMethods.PowerSetRequest(_powerRequestHandle, NativeMethods.PowerRequestExecutionRequired);
                }

                if (includeDisplayRequired)
                {
                    if (!_displayReqSet)
                    {
                        _displayReqSet = NativeMethods.PowerSetRequest(_powerRequestHandle, NativeMethods.PowerRequestDisplayRequired);
                    }
                }
                else if (_displayReqSet)
                {
                    NativeMethods.PowerClearRequest(_powerRequestHandle, NativeMethods.PowerRequestDisplayRequired);
                    _displayReqSet = false;
                }

                if (_systemReqSet || _executionReqSet || _displayReqSet)
                {
                    anySucceeded = true;
                }
            }

            IsActive = anySucceeded;
            return anySucceeded;
        }

        public void Disable()
        {
            if (_powerRequestHandle != IntPtr.Zero)
            {
                if (_displayReqSet)
                {
                    NativeMethods.PowerClearRequest(_powerRequestHandle, NativeMethods.PowerRequestDisplayRequired);
                    _displayReqSet = false;
                }
                if (_executionReqSet)
                {
                    NativeMethods.PowerClearRequest(_powerRequestHandle, NativeMethods.PowerRequestExecutionRequired);
                    _executionReqSet = false;
                }
                if (_systemReqSet)
                {
                    NativeMethods.PowerClearRequest(_powerRequestHandle, NativeMethods.PowerRequestSystemRequired);
                    _systemReqSet = false;
                }
            }

            NativeMethods.SetThreadExecutionState(NativeMethods.ES_CONTINUOUS);
            IsActive = false;
        }

        public void Dispose()
        {
            Disable();
            if (_powerRequestHandle != IntPtr.Zero)
            {
                NativeMethods.CloseHandle(_powerRequestHandle);
                _powerRequestHandle = IntPtr.Zero;
            }
        }
    }

    internal enum ScreenOffMode
    {
        KeepAliveBlackout,
        HardwareMonitorOff
    }

    internal sealed class PowerModeInfo
    {
        public bool Detected { get; set; }
        public bool IsModernStandby { get; set; }
        public bool SupportsS3 { get; set; }
        public ScreenOffMode DefaultMode { get; set; }
    }

    internal static class PowerModeDetector
    {
        public static PowerModeInfo Detect()
        {
            try
            {
                NativeMethods.SYSTEM_POWER_CAPABILITIES spc;
                if (NativeMethods.GetPwrCapabilities(out spc))
                {
                    return new PowerModeInfo
                    {
                        Detected = true,
                        IsModernStandby = spc.AoAc,
                        SupportsS3 = spc.SystemS3,
                        DefaultMode = spc.AoAc ? ScreenOffMode.KeepAliveBlackout : ScreenOffMode.HardwareMonitorOff
                    };
                }
            }
            catch
            {
            }

            return new PowerModeInfo
            {
                Detected = false,
                IsModernStandby = true,
                SupportsS3 = false,
                DefaultMode = ScreenOffMode.KeepAliveBlackout
            };
        }
    }

    internal sealed class BrightnessController
    {
        private sealed class DdcciTarget
        {
            public int Index;
            public uint OriginalBrightness;
            public uint MinBrightness;
        }

        private bool _hasSavedState;
        private bool _hasSavedWmi;
        private byte _savedWmiBrightness;
        private readonly List<DdcciTarget> _savedDdcciTargets = new List<DdcciTarget>();

        private static string RestoreFilePath
        {
            get
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return Path.Combine(localAppData, "ZeLux", "restore_brightness.txt");
            }
        }

        public static bool TryGetBrightness(out byte brightness)
        {
            brightness = 0;
            try
            {
                var scope = new ManagementScope(@"\\.\root\wmi");
                var query = new ObjectQuery("SELECT CurrentBrightness FROM WmiMonitorBrightness");
                using (var searcher = new ManagementObjectSearcher(scope, query))
                using (ManagementObjectCollection results = searcher.Get())
                {
                    foreach (ManagementObject obj in results)
                    {
                        using (obj)
                        {
                            object raw = obj["CurrentBrightness"];
                            if (raw != null)
                            {
                                brightness = Convert.ToByte(raw);
                                return true;
                            }
                        }
                    }
                }
            }
            catch
            {
            }

            return false;
        }

        public static bool TrySetBrightness(byte brightness)
        {
            try
            {
                var scope = new ManagementScope(@"\\.\root\wmi");
                var query = new ObjectQuery("SELECT * FROM WmiMonitorBrightnessMethods");
                using (var searcher = new ManagementObjectSearcher(scope, query))
                using (ManagementObjectCollection results = searcher.Get())
                {
                    bool anySet = false;
                    foreach (ManagementObject obj in results)
                    {
                        using (obj)
                        {
                            obj.InvokeMethod("WmiSetBrightness", new object[] { (uint)1, brightness });
                            anySet = true;
                        }
                    }
                    return anySet;
                }
            }
            catch
            {
                return false;
            }
        }

        public static void CheckBrightness(out bool wmiOk, out byte wmiBrightness, out int ddcciTotal, out int ddcciSupported)
        {
            wmiOk = TryGetBrightness(out wmiBrightness);
            int total = 0;
            int supported = 0;

            ForEachPhysicalMonitor((index, hPhysicalMonitor) =>
            {
                total++;
                try
                {
                    uint min;
                    uint cur;
                    uint max;
                    if (NativeMethods.GetMonitorBrightness(hPhysicalMonitor, out min, out cur, out max))
                    {
                        supported++;
                    }
                }
                catch
                {
                }
            });

            ddcciTotal = total;
            ddcciSupported = supported;
        }

        public static void RestorePendingIfAny()
        {
            try
            {
                string path = RestoreFilePath;
                if (!File.Exists(path))
                {
                    return;
                }

                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                byte? pendingWmi = null;
                var pendingDdcci = new Dictionary<int, uint>();

                foreach (string rawLine in lines)
                {
                    if (string.IsNullOrWhiteSpace(rawLine))
                    {
                        continue;
                    }

                    string line = rawLine.Trim();
                    byte legacyVal;
                    if (byte.TryParse(line, out legacyVal) && legacyVal <= 100)
                    {
                        pendingWmi = legacyVal;
                        continue;
                    }

                    if (line.StartsWith("WMI=", StringComparison.OrdinalIgnoreCase))
                    {
                        byte wmiVal;
                        if (byte.TryParse(line.Substring(4), out wmiVal) && wmiVal <= 100)
                        {
                            pendingWmi = wmiVal;
                        }
                    }
                    else if (line.StartsWith("DDCCI=", StringComparison.OrdinalIgnoreCase))
                    {
                        string payload = line.Substring(6);
                        int sep = payload.IndexOf(':');
                        if (sep > 0)
                        {
                            int idx;
                            uint val;
                            if (int.TryParse(payload.Substring(0, sep), out idx) &&
                                uint.TryParse(payload.Substring(sep + 1), out val))
                            {
                                pendingDdcci[idx] = val;
                            }
                        }
                    }
                }

                if (pendingWmi.HasValue)
                {
                    TrySetBrightness(pendingWmi.Value);
                }

                if (pendingDdcci.Count > 0)
                {
                    ForEachPhysicalMonitor((index, hPhysicalMonitor) =>
                    {
                        uint target;
                        if (pendingDdcci.TryGetValue(index, out target))
                        {
                            try
                            {
                                NativeMethods.SetMonitorBrightness(hPhysicalMonitor, target);
                            }
                            catch
                            {
                            }
                        }
                    });
                }

                File.Delete(path);
            }
            catch
            {
            }
        }

        public void DimToZero()
        {
            if (_hasSavedState)
            {
                return;
            }

            _hasSavedWmi = false;
            _savedDdcciTargets.Clear();

            byte wmiCurrent;
            if (TryGetBrightness(out wmiCurrent))
            {
                _savedWmiBrightness = wmiCurrent;
                _hasSavedWmi = true;
            }

            ForEachPhysicalMonitor((index, hPhysicalMonitor) =>
            {
                try
                {
                    uint min;
                    uint cur;
                    uint max;
                    if (NativeMethods.GetMonitorBrightness(hPhysicalMonitor, out min, out cur, out max))
                    {
                        _savedDdcciTargets.Add(new DdcciTarget
                        {
                            Index = index,
                            OriginalBrightness = cur,
                            MinBrightness = min
                        });
                    }
                }
                catch
                {
                }
            });

            if (!_hasSavedWmi && _savedDdcciTargets.Count == 0)
            {
                return;
            }

            _hasSavedState = true;
            SavePendingFile();

            if (_hasSavedWmi)
            {
                TrySetBrightness(0);
            }

            if (_savedDdcciTargets.Count > 0)
            {
                var targetMap = new Dictionary<int, uint>();
                foreach (DdcciTarget t in _savedDdcciTargets)
                {
                    targetMap[t.Index] = t.MinBrightness;
                }

                ForEachPhysicalMonitor((index, hPhysicalMonitor) =>
                {
                    uint minTarget;
                    if (targetMap.TryGetValue(index, out minTarget))
                    {
                        try
                        {
                            NativeMethods.SetMonitorBrightness(hPhysicalMonitor, minTarget);
                        }
                        catch
                        {
                        }
                    }
                });
            }
        }

        public void RestoreBrightness()
        {
            if (!_hasSavedState)
            {
                return;
            }

            bool restoreWmi = _hasSavedWmi;
            byte targetWmi = _savedWmiBrightness;
            var ddcciMap = new Dictionary<int, uint>();
            foreach (DdcciTarget t in _savedDdcciTargets)
            {
                ddcciMap[t.Index] = t.OriginalBrightness;
            }

            _hasSavedState = false;
            _hasSavedWmi = false;
            _savedDdcciTargets.Clear();

            if (restoreWmi)
            {
                TrySetBrightness(targetWmi);
            }

            if (ddcciMap.Count > 0)
            {
                ForEachPhysicalMonitor((index, hPhysicalMonitor) =>
                {
                    uint orig;
                    if (ddcciMap.TryGetValue(index, out orig))
                    {
                        try
                        {
                            NativeMethods.SetMonitorBrightness(hPhysicalMonitor, orig);
                        }
                        catch
                        {
                        }
                    }
                });
            }

            DeletePendingFile();
        }

        private void SavePendingFile()
        {
            try
            {
                string path = RestoreFilePath;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                var lines = new List<string>();
                if (_hasSavedWmi)
                {
                    lines.Add("WMI=" + _savedWmiBrightness);
                }
                foreach (DdcciTarget t in _savedDdcciTargets)
                {
                    lines.Add(string.Format("DDCCI={0}:{1}", t.Index, t.OriginalBrightness));
                }

                File.WriteAllLines(path, lines.ToArray(), Encoding.UTF8);
            }
            catch
            {
            }
        }

        private static void DeletePendingFile()
        {
            try
            {
                string path = RestoreFilePath;
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
            }
        }

        private static void ForEachPhysicalMonitor(Action<int, IntPtr> action)
        {
            var hMonitors = new List<IntPtr>();
            try
            {
                NativeMethods.EnumDisplayMonitors(
                    IntPtr.Zero,
                    IntPtr.Zero,
                    delegate(IntPtr hMonitor, IntPtr hdc, ref NativeMethods.RECT rect, IntPtr data)
                    {
                        hMonitors.Add(hMonitor);
                        return true;
                    },
                    IntPtr.Zero);
            }
            catch
            {
                return;
            }

            int globalIndex = 0;
            foreach (IntPtr hMonitor in hMonitors)
            {
                uint count = 0;
                try
                {
                    if (!NativeMethods.GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out count) || count == 0)
                    {
                        continue;
                    }
                }
                catch
                {
                    continue;
                }

                var monitors = new NativeMethods.PHYSICAL_MONITOR[count];
                bool acquired = false;
                try
                {
                    acquired = NativeMethods.GetPhysicalMonitorsFromHMONITOR(hMonitor, count, monitors);
                    if (!acquired)
                    {
                        continue;
                    }

                    for (int i = 0; i < count; i++)
                    {
                        IntPtr hPhys = monitors[i].hPhysicalMonitor;
                        if (hPhys != IntPtr.Zero)
                        {
                            action(globalIndex, hPhys);
                        }
                        globalIndex++;
                    }
                }
                catch
                {
                }
                finally
                {
                    if (acquired)
                    {
                        try
                        {
                            NativeMethods.DestroyPhysicalMonitors(count, monitors);
                        }
                        catch
                        {
                        }
                    }
                }
            }
        }
    }

    internal sealed class BlackoutOverlayForm : Form
    {
        private readonly Stopwatch _shownStopwatch = new Stopwatch();
        private readonly Label _hintLabel;
        private readonly FormsTimer _hintHideTimer;
        private readonly FormsTimer _topMostTimer;
        private bool _closing;

        public event EventHandler DismissRequested;

        public BlackoutOverlayForm(Screen screen, string hintText)
        {
            FormBorderStyle = FormBorderStyle.None;
            BackColor = Color.Black;
            TopMost = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Bounds = screen.Bounds;
            KeyPreview = true;

            if (screen.Primary)
            {
                float dpiScale = 1.0f;
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    dpiScale = g.DpiX / 96.0f;
                }
                int labelWidth = (int)Math.Round(360 * dpiScale);
                int labelHeight = (int)Math.Round(32 * dpiScale);

                _hintLabel = new Label
                {
                    Text = string.IsNullOrEmpty(hintText) ? "クリック または キー入力で復帰" : hintText,
                    AutoSize = false,
                    Size = new Size(labelWidth, labelHeight),
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = Color.FromArgb(0x5A, 0x62, 0x70),
                    BackColor = Color.Black,
                    Font = new Font("Yu Gothic UI", 10.0f, FontStyle.Regular, GraphicsUnit.Point),
                    Location = new Point((screen.Bounds.Width - labelWidth) / 2, (int)(screen.Bounds.Height * 0.78))
                };
                _hintLabel.MouseDown += OnAnyUserInputMouse;
                Controls.Add(_hintLabel);

                _hintHideTimer = new FormsTimer { Interval = 1800 };
                _hintHideTimer.Tick += (s, e) =>
                {
                    _hintHideTimer.Stop();
                    if (_hintLabel != null && !_hintLabel.IsDisposed)
                    {
                        _hintLabel.Visible = false;
                    }
                };
            }

            _topMostTimer = new FormsTimer { Interval = 2000 };
            _topMostTimer.Tick += (s, e) => EnsureTopMost();

            MouseDown += OnAnyUserInputMouse;
            KeyDown += OnAnyUserInputKey;
            Deactivate += (s, e) =>
            {
                if (!_closing && !IsDisposed && Visible && !(Form.ActiveForm is BlackoutOverlayForm))
                {
                    try
                    {
                        BeginInvoke((MethodInvoker)EnsureTopMost);
                    }
                    catch
                    {
                    }
                }
            };
            FormClosing += (s, e) => { _closing = true; };
            Shown += (s, e) =>
            {
                _shownStopwatch.Restart();
                EnsureTopMost();
                _topMostTimer.Start();
                if (_hintHideTimer != null)
                {
                    _hintHideTimer.Start();
                }
            };
        }

        private void EnsureTopMost()
        {
            if (_closing || IsDisposed || !IsHandleCreated || !Visible)
            {
                return;
            }

            NativeMethods.SetWindowPos(
                Handle,
                NativeMethods.HWND_TOPMOST,
                0,
                0,
                0,
                0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
        }

        private void OnAnyUserInputMouse(object sender, MouseEventArgs e)
        {
            TryRequestDismiss();
        }

        private void OnAnyUserInputKey(object sender, KeyEventArgs e)
        {
            e.Handled = true;
            TryRequestDismiss();
        }

        private void TryRequestDismiss()
        {
            if (_shownStopwatch.ElapsedMilliseconds < 350)
            {
                return;
            }

            EventHandler handler = DismissRequested;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        protected override void Dispose(bool disposing)
        {
            _closing = true;
            if (disposing)
            {
                if (_topMostTimer != null)
                {
                    _topMostTimer.Stop();
                    _topMostTimer.Dispose();
                }
                if (_hintHideTimer != null)
                {
                    _hintHideTimer.Stop();
                    _hintHideTimer.Dispose();
                }
                if (_hintLabel != null && _hintLabel.Font != null)
                {
                    _hintLabel.Font.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class BlackoutManager : IDisposable
    {
        private readonly BrightnessController _brightnessController = new BrightnessController();
        private readonly List<BlackoutOverlayForm> _overlays = new List<BlackoutOverlayForm>();
        private Action _onDismissed;
        private bool _isActive;
        private bool _cursorHidden;

        public bool IsActive
        {
            get { return _isActive; }
        }

        public void StartBlackout(Action onDismissed, string hintText)
        {
            if (_isActive)
            {
                return;
            }

            _isActive = true;
            _onDismissed = onDismissed;
            _brightnessController.DimToZero();

            BlackoutOverlayForm primaryOverlay = null;
            foreach (Screen screen in Screen.AllScreens)
            {
                var overlay = new BlackoutOverlayForm(screen, hintText);
                overlay.DismissRequested += Overlay_DismissRequested;
                _overlays.Add(overlay);
                overlay.Show();
                if (screen.Primary)
                {
                    primaryOverlay = overlay;
                }
            }

            if (primaryOverlay != null)
            {
                primaryOverlay.Activate();
            }
            else if (_overlays.Count > 0)
            {
                _overlays[0].Activate();
            }

            if (!_cursorHidden)
            {
                Cursor.Hide();
                _cursorHidden = true;
            }
        }

        private void Overlay_DismissRequested(object sender, EventArgs e)
        {
            StopBlackout();
        }

        public void StopBlackout()
        {
            if (!_isActive)
            {
                return;
            }

            _isActive = false;

            foreach (BlackoutOverlayForm overlay in _overlays)
            {
                overlay.DismissRequested -= Overlay_DismissRequested;
                try
                {
                    overlay.Close();
                    overlay.Dispose();
                }
                catch
                {
                }
            }
            _overlays.Clear();

            if (_cursorHidden)
            {
                Cursor.Show();
                _cursorHidden = false;
            }

            _brightnessController.RestoreBrightness();

            Action callback = _onDismissed;
            _onDismissed = null;
            if (callback != null)
            {
                callback();
            }
        }

        public void Dispose()
        {
            StopBlackout();
        }
    }

    internal static class AudioController
    {
        private const int DataFlowRender = 0;
        private const int RoleMultimedia = 1;
        private const int ClsCtxAll = 23;
        private static readonly Guid IidIAudioEndpointVolume = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");

        public static bool TryGetMute(out bool isMuted)
        {
            isMuted = false;
            MMDeviceEnumerator enumerator = null;
            IMMDevice device = null;
            object endpointObj = null;
            IAudioEndpointVolume endpointVolume = null;

            try
            {
                enumerator = new MMDeviceEnumerator();
                var deviceEnumerator = (IMMDeviceEnumerator)enumerator;
                int hr = deviceEnumerator.GetDefaultAudioEndpoint(DataFlowRender, RoleMultimedia, out device);
                if (hr != 0 || device == null)
                {
                    return false;
                }

                Guid iid = IidIAudioEndpointVolume;
                hr = device.Activate(ref iid, ClsCtxAll, IntPtr.Zero, out endpointObj);
                if (hr != 0 || endpointObj == null)
                {
                    return false;
                }

                endpointVolume = (IAudioEndpointVolume)endpointObj;
                hr = endpointVolume.GetMute(out isMuted);
                return hr == 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                ReleaseCom(endpointVolume);
                if (!ReferenceEquals(endpointObj, endpointVolume))
                {
                    ReleaseCom(endpointObj);
                }
                ReleaseCom(device);
                ReleaseCom(enumerator);
            }
        }

        public static bool TryToggleMute(out bool newMuted)
        {
            newMuted = false;
            MMDeviceEnumerator enumerator = null;
            IMMDevice device = null;
            object endpointObj = null;
            IAudioEndpointVolume endpointVolume = null;

            try
            {
                enumerator = new MMDeviceEnumerator();
                var deviceEnumerator = (IMMDeviceEnumerator)enumerator;
                int hr = deviceEnumerator.GetDefaultAudioEndpoint(DataFlowRender, RoleMultimedia, out device);
                if (hr != 0 || device == null)
                {
                    return false;
                }

                Guid iid = IidIAudioEndpointVolume;
                hr = device.Activate(ref iid, ClsCtxAll, IntPtr.Zero, out endpointObj);
                if (hr != 0 || endpointObj == null)
                {
                    return false;
                }

                endpointVolume = (IAudioEndpointVolume)endpointObj;
                bool currentMuted;
                hr = endpointVolume.GetMute(out currentMuted);
                if (hr != 0)
                {
                    return false;
                }

                bool targetMuted = !currentMuted;
                Guid eventContext = Guid.Empty;
                hr = endpointVolume.SetMute(targetMuted, ref eventContext);
                if (hr != 0)
                {
                    return false;
                }

                newMuted = targetMuted;
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                ReleaseCom(endpointVolume);
                if (!ReferenceEquals(endpointObj, endpointVolume))
                {
                    ReleaseCom(endpointObj);
                }
                ReleaseCom(device);
                ReleaseCom(enumerator);
            }
        }

        private static void ReleaseCom(object obj)
        {
            if (obj != null && Marshal.IsComObject(obj))
            {
                try
                {
                    Marshal.ReleaseComObject(obj);
                }
                catch
                {
                }
            }
        }

        [ComImport]
        [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumerator
        {
        }

        [ComImport]
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig]
            int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IntPtr ppDevices);

            [PreserveSig]
            int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);

            [PreserveSig]
            int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IMMDevice ppDevice);

            [PreserveSig]
            int RegisterEndpointNotificationCallback(IntPtr pClient);

            [PreserveSig]
            int UnregisterEndpointNotificationCallback(IntPtr pClient);
        }

        [ComImport]
        [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig]
            int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        }

        [ComImport]
        [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            [PreserveSig]
            int RegisterControlChangeNotify(IntPtr pNotify);

            [PreserveSig]
            int UnregisterControlChangeNotify(IntPtr pNotify);

            [PreserveSig]
            int GetChannelCount(out uint pnChannelCount);

            [PreserveSig]
            int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);

            [PreserveSig]
            int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);

            [PreserveSig]
            int GetMasterVolumeLevel(out float pfLevelDB);

            [PreserveSig]
            int GetMasterVolumeLevelScalar(out float pfLevel);

            [PreserveSig]
            int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);

            [PreserveSig]
            int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);

            [PreserveSig]
            int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);

            [PreserveSig]
            int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);

            [PreserveSig]
            int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);

            [PreserveSig]
            int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);

            [PreserveSig]
            int GetVolumeStepInfo(out uint pnStep, out uint pnStepCount);

            [PreserveSig]
            int VolumeStepUp(ref Guid pguidEventContext);

            [PreserveSig]
            int VolumeStepDown(ref Guid pguidEventContext);

            [PreserveSig]
            int QueryHardwareSupport(out uint pdwHardwareSupportMask);

            [PreserveSig]
            int GetVolumeRange(out float pflVolumeMindB, out float pflVolumeMaxdB, out float pflVolumeIncrementdB);
        }
    }

    internal enum ButtonIconKind
    {
        Power,
        SpeakerOn,
        SpeakerMuted,
        SpeakerUnavailable
    }

    internal sealed class CircleIconButton : Control
    {
        private ButtonIconKind _iconKind;
        private bool _isHovered;
        private bool _isPressed;

        public CircleIconButton()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint |
                ControlStyles.SupportsTransparentBackColor,
                true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Size = new Size(96, 96);
        }

        public ButtonIconKind IconKind
        {
            get { return _iconKind; }
            set
            {
                if (_iconKind != value)
                {
                    _iconKind = value;
                    Invalidate();
                }
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(0, 0, Width, Height);
                Region = new Region(path);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovered = false;
            _isPressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _isPressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_isPressed)
            {
                _isPressed = false;
                Invalidate();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                OnClick(EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            float offset = _isPressed ? 2.0f : 0.0f;
            float margin = 3.0f;
            var circleRect = new RectangleF(
                margin + offset * 0.5f,
                margin + offset,
                Width - margin * 2.0f - offset,
                Height - margin * 2.0f - offset);

            Color topColor;
            Color bottomColor;
            GetGradientColors(out topColor, out bottomColor);

            if (_isPressed)
            {
                topColor = AdjustBrightness(topColor, -22);
                bottomColor = AdjustBrightness(bottomColor, -22);
            }
            else if (_isHovered)
            {
                topColor = AdjustBrightness(topColor, 18);
                bottomColor = AdjustBrightness(bottomColor, 18);
            }

            using (var brush = new LinearGradientBrush(circleRect, topColor, bottomColor, LinearGradientMode.Vertical))
            {
                g.FillEllipse(brush, circleRect);
            }

            using (var borderPen = new Pen(Color.FromArgb(70, 255, 255, 255), 1.5f))
            {
                g.DrawEllipse(borderPen, circleRect);
            }

            if (Focused)
            {
                var focusRect = RectangleF.Inflate(circleRect, -3.5f, -3.5f);
                using (var focusPen = new Pen(Color.FromArgb(140, 255, 255, 255), 1.5f))
                {
                    focusPen.DashStyle = DashStyle.Dot;
                    g.DrawEllipse(focusPen, focusRect);
                }
            }

            if (_iconKind == ButtonIconKind.Power)
            {
                DrawPowerGlyph(g, circleRect);
            }
            else
            {
                DrawSpeakerGlyph(g, circleRect, _iconKind);
            }
        }

        private void GetGradientColors(out Color topColor, out Color bottomColor)
        {
            switch (_iconKind)
            {
                case ButtonIconKind.SpeakerMuted:
                    topColor = Color.FromArgb(0xE5, 0x39, 0x35);
                    bottomColor = Color.FromArgb(0x8E, 0x00, 0x00);
                    break;
                case ButtonIconKind.SpeakerUnavailable:
                    topColor = Color.FromArgb(0x61, 0x67, 0x73);
                    bottomColor = Color.FromArgb(0x3E, 0x43, 0x4C);
                    break;
                default:
                    topColor = Color.FromArgb(0x00, 0x89, 0x7B);
                    bottomColor = Color.FromArgb(0x0A, 0x4D, 0xA2);
                    break;
            }
        }

        private static Color AdjustBrightness(Color c, int delta)
        {
            int r = Math.Max(0, Math.Min(255, c.R + delta));
            int g = Math.Max(0, Math.Min(255, c.G + delta));
            int b = Math.Max(0, Math.Min(255, c.B + delta));
            return Color.FromArgb(c.A, r, g, b);
        }

        public static void DrawPowerGlyph(Graphics g, RectangleF bounds)
        {
            float cx = bounds.X + bounds.Width / 2.0f;
            float cy = bounds.Y + bounds.Height / 2.0f;
            float r = bounds.Width * 0.27f;
            float stroke = Math.Max(2.2f, bounds.Width * 0.088f);

            using (var pen = new Pen(Color.White, stroke))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;

                var arcRect = new RectangleF(cx - r, cy - r + r * 0.06f, r * 2.0f, r * 2.0f);
                // 開口を上向きにして 300 度の円弧を描画
                g.DrawArc(pen, arcRect, -60.0f, 300.0f);

                float lineTop = cy - r * 1.08f;
                float lineBottom = cy + r * 0.05f;
                g.DrawLine(pen, cx, lineTop, cx, lineBottom);
            }
        }

        private static void DrawSpeakerGlyph(Graphics g, RectangleF bounds, ButtonIconKind kind)
        {
            float w = bounds.Width;
            float cx = bounds.X + w / 2.0f;
            float cy = bounds.Y + bounds.Height / 2.0f;

            // スピーカー本体（少し左寄り）
            float bodyLeft = cx - w * 0.24f;
            float coneMid = cx - w * 0.12f;
            float coneRight = cx + w * 0.01f;
            float boxHalfH = w * 0.085f;
            float coneHalfH = w * 0.19f;

            var speakerPoly = new[]
            {
                new PointF(bodyLeft, cy - boxHalfH),
                new PointF(coneMid, cy - boxHalfH),
                new PointF(coneRight, cy - coneHalfH),
                new PointF(coneRight, cy + coneHalfH),
                new PointF(coneMid, cy + boxHalfH),
                new PointF(bodyLeft, cy + boxHalfH)
            };

            using (var whiteBrush = new SolidBrush(Color.White))
            {
                g.FillPolygon(whiteBrush, speakerPoly);
            }

            float stroke = Math.Max(2.2f, w * 0.055f);
            using (var pen = new Pen(Color.White, stroke))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;

                if (kind == ButtonIconKind.SpeakerOn)
                {
                    float r1 = w * 0.12f;
                    var rect1 = new RectangleF(coneRight - r1 * 0.35f, cy - r1, r1 * 2.0f, r1 * 2.0f);
                    g.DrawArc(pen, rect1, -48.0f, 96.0f);

                    float r2 = w * 0.21f;
                    var rect2 = new RectangleF(coneRight - r2 * 0.22f, cy - r2, r2 * 2.0f, r2 * 2.0f);
                    g.DrawArc(pen, rect2, -52.0f, 104.0f);
                }
                else
                {
                    float xLeft = cx + w * 0.08f;
                    float xRight = cx + w * 0.23f;
                    float yTop = cy - w * 0.075f;
                    float yBottom = cy + w * 0.075f;
                    g.DrawLine(pen, xLeft, yTop, xRight, yBottom);
                    g.DrawLine(pen, xRight, yTop, xLeft, yBottom);
                }
            }
        }
    }

    internal enum AppLanguage
    {
        Japanese,
        English
    }

    internal sealed class AppSettings
    {
        public bool HasMode { get; set; }
        public ScreenOffMode Mode { get; set; }
        public bool HotkeyEnabled { get; set; }
        public bool HasLanguage { get; set; }
        public AppLanguage Language { get; set; }

        public AppSettings()
        {
            HasMode = false;
            Mode = ScreenOffMode.KeepAliveBlackout;
            HotkeyEnabled = true;
            HasLanguage = false;
            Language = GetSystemDefaultLanguage();
        }

        public static AppLanguage GetSystemDefaultLanguage()
        {
            try
            {
                if (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("ja", StringComparison.OrdinalIgnoreCase))
                {
                    return AppLanguage.Japanese;
                }
            }
            catch
            {
            }
            return AppLanguage.English;
        }
    }

    internal static class SettingsStore
    {
        public static string DefaultSettingsPath
        {
            get
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return Path.Combine(localAppData, "ZeLux", "settings.ini");
            }
        }

        public static AppSettings Load(string customPath = null)
        {
            var settings = new AppSettings();
            string path = string.IsNullOrEmpty(customPath) ? DefaultSettingsPath : customPath;

            try
            {
                if (!File.Exists(path))
                {
                    return settings;
                }

                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                foreach (string rawLine in lines)
                {
                    if (string.IsNullOrWhiteSpace(rawLine))
                    {
                        continue;
                    }

                    string line = rawLine.Trim();
                    if (line.StartsWith("#") || line.StartsWith(";"))
                    {
                        continue;
                    }

                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                    {
                        continue;
                    }

                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();

                    if (string.Equals(key, "Mode", StringComparison.OrdinalIgnoreCase))
                    {
                        ScreenOffMode parsedMode;
                        if (Enum.TryParse(val, true, out parsedMode))
                        {
                            settings.HasMode = true;
                            settings.Mode = parsedMode;
                        }
                    }
                    else if (string.Equals(key, "HotkeyEnabled", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsedBool;
                        if (bool.TryParse(val, out parsedBool))
                        {
                            settings.HotkeyEnabled = parsedBool;
                        }
                    }
                    else if (string.Equals(key, "Language", StringComparison.OrdinalIgnoreCase))
                    {
                        if (string.Equals(val, "ja", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(val, "Japanese", StringComparison.OrdinalIgnoreCase))
                        {
                            settings.HasLanguage = true;
                            settings.Language = AppLanguage.Japanese;
                        }
                        else if (string.Equals(val, "en", StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(val, "English", StringComparison.OrdinalIgnoreCase))
                        {
                            settings.HasLanguage = true;
                            settings.Language = AppLanguage.English;
                        }
                    }
                }
            }
            catch
            {
                return new AppSettings();
            }

            return settings;
        }

        public static bool Save(AppSettings settings, string customPath = null)
        {
            if (settings == null)
            {
                return false;
            }

            string path = string.IsNullOrEmpty(customPath) ? DefaultSettingsPath : customPath;
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                var lines = new List<string>();
                if (settings.HasMode)
                {
                    lines.Add("Mode=" + settings.Mode);
                }
                lines.Add("HotkeyEnabled=" + settings.HotkeyEnabled);
                if (settings.HasLanguage)
                {
                    lines.Add("Language=" + (settings.Language == AppLanguage.Japanese ? "ja" : "en"));
                }

                File.WriteAllLines(path, lines.ToArray(), Encoding.UTF8);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    internal static class StartupManager
    {
        private const string RunSubKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "ZeLux";

        public static bool IsPackagedApp()
        {
            try
            {
                int length = 0;
                int result = NativeMethods.GetCurrentPackageFullName(ref length, null);
                return result != NativeMethods.APPMODEL_ERROR_NO_PACKAGE;
            }
            catch
            {
                return false;
            }
        }

        public static void OpenWindowsStartupSettings()
        {
            try
            {
                Process.Start(new ProcessStartInfo("ms-settings:startupapps")
                {
                    UseShellExecute = true
                });
            }
            catch
            {
            }
        }

        public static string BuildRunCommand()
        {
            return "\"" + Application.ExecutablePath + "\" --minimized";
        }

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunSubKeyPath, false))
                {
                    if (key == null)
                    {
                        return false;
                    }

                    object raw = key.GetValue(ValueName);
                    string existing = raw as string;
                    if (string.IsNullOrWhiteSpace(existing))
                    {
                        return false;
                    }

                    return existing.IndexOf(Application.ExecutablePath, StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetEnabled(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunSubKeyPath, true))
                {
                    if (key == null)
                    {
                        return false;
                    }

                    if (enable)
                    {
                        key.SetValue(ValueName, BuildRunCommand(), RegistryValueKind.String);
                    }
                    else if (key.GetValue(ValueName) != null)
                    {
                        key.DeleteValue(ValueName, false);
                    }
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
    }

    internal sealed class SwitchForm : Form
    {
        private const int HotkeyIdScreenOff = 1;
        private const int HotkeyIdMute = 2;

        private readonly CircleIconButton _powerButton;
        private readonly CircleIconButton _muteButton;
        private readonly Label _powerLabel;
        private readonly Label _muteLabel;
        private readonly Label _modeStatusLabel;
        private readonly RadioButton _keepAliveRadio;
        private readonly RadioButton _hardwareOffRadio;
        private readonly Button _langButton;
        private readonly ToolTip _toolTip;
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _trayMenu;
        private readonly ToolStripMenuItem _toggleWindowMenuItem;
        private readonly ToolStripMenuItem _screenOffMenuItem;
        private readonly ToolStripMenuItem _muteMenuItem;
        private readonly ToolStripMenuItem _keepAliveMenuItem;
        private readonly ToolStripMenuItem _hardwareOffMenuItem;
        private readonly ToolStripMenuItem _hotkeyMenuItem;
        private readonly ToolStripMenuItem _startupMenuItem;
        private readonly ToolStripMenuItem _langMenuItem;
        private readonly ToolStripMenuItem _exitMenuItem;
        private readonly FormsTimer _monitorOffTimer;
        private readonly FormsTimer _audioPollTimer;
        private readonly Icon _appIcon;
        private readonly SleepInhibitor _sleepInhibitor = new SleepInhibitor();
        private readonly BlackoutManager _blackoutManager = new BlackoutManager();
        private readonly PowerModeInfo _powerModeInfo;

        private ScreenOffMode _currentMode;
        private AppLanguage _language;
        private bool _hasExplicitMode;
        private bool _hasExplicitLanguage;
        private bool _hotkeyEnabled;
        private bool _screenOffHotkeyRegistered;
        private bool _muteHotkeyRegistered;
        private bool _startHiddenPending;
        private bool _updatingModeUi;
        private IntPtr _powerNotifyHandle = IntPtr.Zero;
        private bool _waitingForDisplayOff;
        private bool _displayTurnedOff;
        private bool _allowClose;
        private bool _balloonShown;
        private bool _audioAvailable;
        private bool _isMuted;

        public SwitchForm() : this(false)
        {
        }

        public SwitchForm(bool startMinimized)
        {
            _startHiddenPending = startMinimized;
            _powerModeInfo = PowerModeDetector.Detect();
            AppSettings settings = SettingsStore.Load();
            _hasExplicitMode = settings.HasMode;
            _currentMode = settings.HasMode ? settings.Mode : _powerModeInfo.DefaultMode;
            _hasExplicitLanguage = settings.HasLanguage;
            _language = settings.HasLanguage ? settings.Language : AppSettings.GetSystemDefaultLanguage();
            _hotkeyEnabled = settings.HotkeyEnabled;

            float dpiScale = 1.0f;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                dpiScale = g.DpiX / 96.0f;
            }
            Func<int, int> scale = px => (int)Math.Round(px * dpiScale);

            Text = "ZeLux";
            ClientSize = new Size(scale(272), scale(194));
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(0x1E, 0x22, 0x2A);
            ForeColor = Color.White;
            Font = new Font("Yu Gothic UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);

            _appIcon = CreatePowerTrayIcon(32);
            Icon = _appIcon;

            _toolTip = new ToolTip
            {
                AutoPopDelay = 5000,
                InitialDelay = 300,
                ReshowDelay = 150
            };

            _powerButton = new CircleIconButton
            {
                IconKind = ButtonIconKind.Power,
                Location = new Point(scale(42), scale(14)),
                Size = new Size(scale(72), scale(72)),
                TabIndex = 0
            };
            _powerButton.Click += (s, e) => ScheduleScreenOff();

            _powerLabel = new Label
            {
                Text = "画面 OFF",
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(scale(20), scale(90)),
                Size = new Size(scale(116), scale(22)),
                ForeColor = Color.FromArgb(0xD8, 0xE2, 0xEE),
                Font = new Font("Yu Gothic UI", 9.0f, FontStyle.Bold, GraphicsUnit.Point)
            };

            _muteButton = new CircleIconButton
            {
                IconKind = ButtonIconKind.SpeakerOn,
                Location = new Point(scale(158), scale(14)),
                Size = new Size(scale(72), scale(72)),
                TabIndex = 1
            };
            _muteButton.Click += (s, e) => ToggleAudioMute();
            _toolTip.SetToolTip(_muteButton, "クリックでPC音量をミュート／解除します");

            _muteLabel = new Label
            {
                Text = "音声 ON",
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(scale(136), scale(90)),
                Size = new Size(scale(116), scale(22)),
                ForeColor = Color.FromArgb(0xD8, 0xE2, 0xEE),
                Font = new Font("Yu Gothic UI", 9.0f, FontStyle.Bold, GraphicsUnit.Point)
            };

            _modeStatusLabel = new Label
            {
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(scale(10), scale(118)),
                Size = new Size(scale(252), scale(22)),
                Font = new Font("Yu Gothic UI", 8.2f, FontStyle.Regular, GraphicsUnit.Point)
            };

            _keepAliveRadio = new RadioButton
            {
                Appearance = Appearance.Button,
                FlatStyle = FlatStyle.Flat,
                Text = "作業を止めない",
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(scale(12), scale(146)),
                Size = new Size(scale(120), scale(30)),
                Font = new Font("Yu Gothic UI", 8.2f, FontStyle.Bold, GraphicsUnit.Point),
                Cursor = Cursors.Hand,
                TabIndex = 2
            };
            _keepAliveRadio.FlatAppearance.BorderSize = 1;
            _keepAliveRadio.FlatAppearance.CheckedBackColor = Color.FromArgb(0x15, 0x65, 0xC0);
            _keepAliveRadio.FlatAppearance.MouseOverBackColor = Color.FromArgb(0x2F, 0x3A, 0x4C);
            _keepAliveRadio.FlatAppearance.MouseDownBackColor = Color.FromArgb(0x0D, 0x47, 0xA1);
            _keepAliveRadio.CheckedChanged += (s, e) =>
            {
                if (!_updatingModeUi && _keepAliveRadio.Checked)
                {
                    SetScreenOffMode(ScreenOffMode.KeepAliveBlackout);
                }
            };

            _hardwareOffRadio = new RadioButton
            {
                Appearance = Appearance.Button,
                FlatStyle = FlatStyle.Flat,
                Text = "画面を完全に消す",
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(scale(140), scale(146)),
                Size = new Size(scale(120), scale(30)),
                Font = new Font("Yu Gothic UI", 8.2f, FontStyle.Bold, GraphicsUnit.Point),
                Cursor = Cursors.Hand,
                TabIndex = 3
            };
            _hardwareOffRadio.FlatAppearance.BorderSize = 1;
            _hardwareOffRadio.FlatAppearance.CheckedBackColor = Color.FromArgb(0x15, 0x65, 0xC0);
            _hardwareOffRadio.FlatAppearance.MouseOverBackColor = Color.FromArgb(0x2F, 0x3A, 0x4C);
            _hardwareOffRadio.FlatAppearance.MouseDownBackColor = Color.FromArgb(0x0D, 0x47, 0xA1);
            _hardwareOffRadio.CheckedChanged += (s, e) =>
            {
                if (!_updatingModeUi && _hardwareOffRadio.Checked)
                {
                    SetScreenOffMode(ScreenOffMode.HardwareMonitorOff);
                }
            };

            _langButton = new Button
            {
                FlatStyle = FlatStyle.Flat,
                Text = "EN",
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(scale(232), scale(6)),
                Size = new Size(scale(34), scale(20)),
                Padding = new Padding(0),
                BackColor = Color.FromArgb(0x26, 0x2C, 0x36),
                ForeColor = Color.FromArgb(0xB8, 0xC2, 0xD0),
                Font = new Font("Yu Gothic UI", 7.5f, FontStyle.Bold, GraphicsUnit.Point),
                Cursor = Cursors.Hand,
                TabIndex = 4
            };
            _langButton.FlatAppearance.BorderSize = 1;
            _langButton.FlatAppearance.BorderColor = Color.FromArgb(0x3F, 0x47, 0x56);
            _langButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(0x32, 0x3B, 0x4B);
            _langButton.FlatAppearance.MouseDownBackColor = Color.FromArgb(0x1E, 0x24, 0x2F);
            _langButton.Click += (s, e) => ToggleLanguage();

            Controls.Add(_powerButton);
            Controls.Add(_powerLabel);
            Controls.Add(_muteButton);
            Controls.Add(_muteLabel);
            Controls.Add(_modeStatusLabel);
            Controls.Add(_keepAliveRadio);
            Controls.Add(_hardwareOffRadio);
            Controls.Add(_langButton);

            _toggleWindowMenuItem = new ToolStripMenuItem("ウィンドウを隠す", null, (s, e) => ToggleWindowVisibility());
            _screenOffMenuItem = new ToolStripMenuItem("画面をOFFにする", null, (s, e) => ScheduleScreenOff());
            _muteMenuItem = new ToolStripMenuItem("音量をミュートする", null, (s, e) => ToggleAudioMute());
            _keepAliveMenuItem = new ToolStripMenuItem("モード：作業を止めない（暗転カバー）", null, (s, e) => SetScreenOffMode(ScreenOffMode.KeepAliveBlackout));
            _hardwareOffMenuItem = new ToolStripMenuItem("モード：画面を完全に消す（電源OFF）", null, (s, e) => SetScreenOffMode(ScreenOffMode.HardwareMonitorOff));
            _hotkeyMenuItem = new ToolStripMenuItem("ショートカットキー有効（Ctrl+Alt+O / M）", null, (s, e) => ToggleHotkeysEnabled());
            _startupMenuItem = new ToolStripMenuItem("Windows起動時に自動起動", null, (s, e) => ToggleStartupRegistration());
            _langMenuItem = new ToolStripMenuItem("Language: English に切替", null, (s, e) => ToggleLanguage());
            _exitMenuItem = new ToolStripMenuItem("終了", null, (s, e) => ExitApplication());

            _trayMenu = new ContextMenuStrip();
            _trayMenu.Items.AddRange(new ToolStripItem[]
            {
                _toggleWindowMenuItem,
                new ToolStripSeparator(),
                _screenOffMenuItem,
                _muteMenuItem,
                new ToolStripSeparator(),
                _keepAliveMenuItem,
                _hardwareOffMenuItem,
                new ToolStripSeparator(),
                _hotkeyMenuItem,
                _startupMenuItem,
                _langMenuItem,
                new ToolStripSeparator(),
                _exitMenuItem
            });
            _trayMenu.Opening += (s, e) => UpdateTrayMenuLabels();

            _notifyIcon = new NotifyIcon
            {
                Icon = _appIcon,
                Text = "ZeLux",
                ContextMenuStrip = _trayMenu,
                Visible = true
            };
            _notifyIcon.MouseClick += NotifyIcon_MouseClick;

            _monitorOffTimer = new FormsTimer { Interval = 200 };
            _monitorOffTimer.Tick += MonitorOffTimer_Tick;

            _audioPollTimer = new FormsTimer { Interval = 500 };
            _audioPollTimer.Tick += (s, e) => RefreshAudioStatus();

            Resize += SwitchForm_Resize;
            FormClosing += SwitchForm_FormClosing;
            Shown += (s, e) => UpdateTrayMenuLabels();

            ApplyLanguageToUi();
            RefreshAudioStatus();
            _audioPollTimer.Start();
        }

        protected override void SetVisibleCore(bool value)
        {
            if (_startHiddenPending)
            {
                if (!IsHandleCreated)
                {
                    CreateHandle();
                }
                value = false;
            }
            base.SetVisibleCore(value);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_powerNotifyHandle != IntPtr.Zero)
            {
                NativeMethods.UnregisterPowerSettingNotification(_powerNotifyHandle);
                _powerNotifyHandle = IntPtr.Zero;
            }

            Guid guid = NativeMethods.GUID_CONSOLE_DISPLAY_STATE;
            _powerNotifyHandle = NativeMethods.RegisterPowerSettingNotification(
                Handle,
                ref guid,
                NativeMethods.DEVICE_NOTIFY_WINDOW_HANDLE);

            UpdateHotkeysRegistration();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            UnregisterHotKeys();
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY)
            {
                int hotkeyId = m.WParam.ToInt32();
                if (hotkeyId == HotkeyIdScreenOff)
                {
                    if (_blackoutManager.IsActive)
                    {
                        _blackoutManager.StopBlackout();
                    }
                    else
                    {
                        ScheduleScreenOff();
                    }
                    return;
                }
                if (hotkeyId == HotkeyIdMute)
                {
                    ToggleAudioMute();
                    return;
                }
            }

            if (m.Msg == NativeMethods.WM_POWERBROADCAST &&
                m.WParam == (IntPtr)NativeMethods.PBT_POWERSETTINGCHANGE &&
                m.LParam != IntPtr.Zero)
            {
                var setting = (NativeMethods.POWERBROADCAST_SETTING)Marshal.PtrToStructure(
                    m.LParam,
                    typeof(NativeMethods.POWERBROADCAST_SETTING));

                if (setting.PowerSetting == NativeMethods.GUID_CONSOLE_DISPLAY_STATE && setting.DataLength >= 1)
                {
                    if (setting.Data == 0)
                    {
                        if (_waitingForDisplayOff)
                        {
                            _displayTurnedOff = true;
                            _waitingForDisplayOff = false;
                        }
                    }
                    else if (setting.Data == 1)
                    {
                        if (_displayTurnedOff)
                        {
                            _displayTurnedOff = false;
                            _sleepInhibitor.Disable();
                        }
                    }
                }
            }

            base.WndProc(ref m);
        }

        private void SetScreenOffMode(ScreenOffMode mode)
        {
            if (_currentMode == mode)
            {
                return;
            }

            _currentMode = mode;
            _hasExplicitMode = true;
            SaveSettings();
            ApplyModeToUi();
        }

        private void ToggleLanguage()
        {
            _language = _language == AppLanguage.Japanese ? AppLanguage.English : AppLanguage.Japanese;
            _hasExplicitLanguage = true;
            SaveSettings();
            ApplyLanguageToUi();
        }

        private void SaveSettings()
        {
            SettingsStore.Save(new AppSettings
            {
                HasMode = _hasExplicitMode,
                Mode = _currentMode,
                HotkeyEnabled = _hotkeyEnabled,
                HasLanguage = _hasExplicitLanguage,
                Language = _language
            });
        }

        private bool IsEnglish
        {
            get { return _language == AppLanguage.English; }
        }

        private void ApplyLanguageToUi()
        {
            bool isEn = IsEnglish;
            if (_langButton != null)
            {
                _langButton.Text = isEn ? "JP" : "EN";
            }

            _keepAliveRadio.Text = isEn ? "Keep Awake" : "作業を止めない";
            _hardwareOffRadio.Text = isEn ? "Power Off" : "画面を完全に消す";

            _screenOffMenuItem.Text = isEn ? "Turn Screen OFF" : "画面をOFFにする";
            _muteMenuItem.Text = isEn ? "Mute Audio" : "音量をミュートする";
            _keepAliveMenuItem.Text = isEn ? "Mode: Keep Awake (Blackout)" : "モード：作業を止めない（暗転カバー）";
            _hardwareOffMenuItem.Text = isEn ? "Mode: Power Off Display" : "モード：画面を完全に消す（電源OFF）";
            if (StartupManager.IsPackagedApp())
            {
                _startupMenuItem.Text = isEn ? "Open Startup Settings (Windows)" : "スタートアップ設定を開く（Windows設定）";
            }
            else
            {
                _startupMenuItem.Text = isEn ? "Start with Windows" : "Windows起動時に自動起動";
            }
            _langMenuItem.Text = isEn ? "言語：日本語に切替" : "Language: English に切替";
            _exitMenuItem.Text = isEn ? "Exit" : "終了";

            ApplyModeToUi();
            ApplyAudioStateToUi();
            UpdateTrayMenuLabels();
        }

        private void UpdateHotkeysRegistration()
        {
            UnregisterHotKeys();
            if (!_hotkeyEnabled || !IsHandleCreated)
            {
                UpdateHotkeyUi();
                return;
            }

            uint modifiers = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT;
            _screenOffHotkeyRegistered = NativeMethods.RegisterHotKey(Handle, HotkeyIdScreenOff, modifiers, (uint)Keys.O);
            _muteHotkeyRegistered = NativeMethods.RegisterHotKey(Handle, HotkeyIdMute, modifiers, (uint)Keys.M);
            UpdateHotkeyUi();
        }

        private void UnregisterHotKeys()
        {
            if (IsHandleCreated)
            {
                if (_screenOffHotkeyRegistered)
                {
                    NativeMethods.UnregisterHotKey(Handle, HotkeyIdScreenOff);
                }
                if (_muteHotkeyRegistered)
                {
                    NativeMethods.UnregisterHotKey(Handle, HotkeyIdMute);
                }
            }
            _screenOffHotkeyRegistered = false;
            _muteHotkeyRegistered = false;
        }

        private void ToggleHotkeysEnabled()
        {
            _hotkeyEnabled = !_hotkeyEnabled;
            SaveSettings();
            UpdateHotkeysRegistration();
        }

        private void ToggleStartupRegistration()
        {
            if (StartupManager.IsPackagedApp())
            {
                StartupManager.OpenWindowsStartupSettings();
                UpdateTrayMenuLabels();
                return;
            }

            bool target = !StartupManager.IsEnabled();
            StartupManager.SetEnabled(target);
            UpdateTrayMenuLabels();
        }

        private void UpdateHotkeyUi()
        {
            if (_hotkeyMenuItem == null)
            {
                return;
            }

            bool isEn = IsEnglish;
            _hotkeyMenuItem.Checked = _hotkeyEnabled;
            if (!_hotkeyEnabled)
            {
                _hotkeyMenuItem.Text = isEn ? "Hotkeys Enabled (Ctrl+Alt+O / M)" : "ショートカットキー有効（Ctrl+Alt+O / M）";
            }
            else if (_screenOffHotkeyRegistered && _muteHotkeyRegistered)
            {
                _hotkeyMenuItem.Text = isEn ? "Hotkeys Enabled (Ctrl+Alt+O / M)" : "ショートカットキー有効（Ctrl+Alt+O / M）";
            }
            else if (_screenOffHotkeyRegistered || _muteHotkeyRegistered)
            {
                _hotkeyMenuItem.Text = isEn ? "Hotkeys Enabled (Partial Conflict)" : "ショートカットキー有効（一部競合）";
            }
            else
            {
                _hotkeyMenuItem.Text = isEn ? "Hotkeys Enabled (Conflict)" : "ショートカットキー有効（競合あり）";
            }

            UpdateTooltips();
        }

        private void UpdateTooltips()
        {
            if (_toolTip == null || _powerButton == null || _muteButton == null)
            {
                return;
            }

            bool isEn = IsEnglish;
            string powerTip;
            if (_currentMode == ScreenOffMode.KeepAliveBlackout)
            {
                powerTip = isEn
                    ? "Blacks out monitors without stopping background tasks"
                    : "画面を暗く黒で覆います（通信や裏の作業を止めません）";
            }
            else
            {
                powerTip = isEn
                    ? "Turns off monitor power (may trigger sleep on some PCs)"
                    : "モニターの電源をOFFにします（PCによってはスリープになります）";
            }
            if (_hotkeyEnabled && _screenOffHotkeyRegistered)
            {
                powerTip += isEn ? " (Ctrl+Alt+O)" : "（Ctrl+Alt+O）";
            }
            _toolTip.SetToolTip(_powerButton, powerTip);

            string muteTip = isEn
                ? "Click to mute / unmute system audio"
                : "クリックでPC音量をミュート／解除します";
            if (_hotkeyEnabled && _muteHotkeyRegistered)
            {
                muteTip += isEn ? " (Ctrl+Alt+M)" : "（Ctrl+Alt+M）";
            }
            _toolTip.SetToolTip(_muteButton, muteTip);

            if (_langButton != null)
            {
                _toolTip.SetToolTip(
                    _langButton,
                    isEn ? "Switch language (日本語 / English)" : "言語を切り替え（日本語 / English）");
            }
        }

        private void ApplyModeToUi()
        {
            _updatingModeUi = true;
            try
            {
                bool isEn = IsEnglish;
                bool isKeepAlive = _currentMode == ScreenOffMode.KeepAliveBlackout;
                _keepAliveRadio.Checked = isKeepAlive;
                _hardwareOffRadio.Checked = !isKeepAlive;
                _keepAliveMenuItem.Checked = isKeepAlive;
                _hardwareOffMenuItem.Checked = !isKeepAlive;

                Color selectedBack = Color.FromArgb(0x15, 0x65, 0xC0);
                Color selectedBorder = Color.FromArgb(0x42, 0xA5, 0xF5);
                Color unselectedBack = Color.FromArgb(0x2A, 0x30, 0x3C);
                Color unselectedBorder = Color.FromArgb(0x3F, 0x47, 0x56);

                _keepAliveRadio.BackColor = isKeepAlive ? selectedBack : unselectedBack;
                _keepAliveRadio.ForeColor = isKeepAlive ? Color.White : Color.FromArgb(0xB8, 0xC2, 0xD0);
                _keepAliveRadio.FlatAppearance.BorderColor = isKeepAlive ? selectedBorder : unselectedBorder;

                _hardwareOffRadio.BackColor = !isKeepAlive ? selectedBack : unselectedBack;
                _hardwareOffRadio.ForeColor = !isKeepAlive ? Color.White : Color.FromArgb(0xB8, 0xC2, 0xD0);
                _hardwareOffRadio.FlatAppearance.BorderColor = !isKeepAlive ? selectedBorder : unselectedBorder;

                _powerLabel.Text = isEn ? "Screen OFF" : "画面 OFF";
                UpdateHotkeyUi();

                if (_powerModeInfo.IsModernStandby)
                {
                    if (isKeepAlive)
                    {
                        _modeStatusLabel.Text = isEn ? "Recommended: Keep Awake" : "このPCのおすすめ：作業を止めない";
                        _modeStatusLabel.ForeColor = Color.FromArgb(0x7F, 0xD8, 0xBE);
                    }
                    else
                    {
                        _modeStatusLabel.Text = isEn ? "Note: Enters sleep on this PC" : "※このPCではスリープ状態になります";
                        _modeStatusLabel.ForeColor = Color.FromArgb(0xFF, 0xB7, 0x4D);
                    }
                }
                else
                {
                    if (!isKeepAlive)
                    {
                        _modeStatusLabel.Text = isEn ? "Recommended: Power Off" : "このPCのおすすめ：画面を完全に消す";
                        _modeStatusLabel.ForeColor = Color.FromArgb(0x7F, 0xD8, 0xBE);
                    }
                    else
                    {
                        _modeStatusLabel.Text = isEn ? "Hides screen while tasks keep running" : "通信・作業を止めずに画面を隠します";
                        _modeStatusLabel.ForeColor = Color.FromArgb(0xB8, 0xC2, 0xD0);
                    }
                }
            }
            finally
            {
                _updatingModeUi = false;
            }
        }

        private void ScheduleScreenOff()
        {
            _monitorOffTimer.Stop();
            _monitorOffTimer.Interval = _currentMode == ScreenOffMode.KeepAliveBlackout ? 200 : 450;
            _monitorOffTimer.Start();
        }

        private void MonitorOffTimer_Tick(object sender, EventArgs e)
        {
            _monitorOffTimer.Stop();

            if (_currentMode == ScreenOffMode.KeepAliveBlackout)
            {
                _sleepInhibitor.Enable(true);
                string hint = IsEnglish ? "Click or press any key to wake" : "クリック または キー入力で復帰";
                _blackoutManager.StartBlackout(() => _sleepInhibitor.Disable(), hint);
                return;
            }

            _sleepInhibitor.Enable(false);
            _waitingForDisplayOff = true;
            _displayTurnedOff = false;
            NativeMethods.PostMessage(
                Handle,
                NativeMethods.WM_SYSCOMMAND,
                (IntPtr)NativeMethods.SC_MONITORPOWER,
                (IntPtr)NativeMethods.MONITOR_OFF);
        }

        private void ToggleAudioMute()
        {
            bool newMuted;
            if (AudioController.TryToggleMute(out newMuted))
            {
                _audioAvailable = true;
                _isMuted = newMuted;
                ApplyAudioStateToUi();
            }
            else
            {
                _audioAvailable = false;
                _isMuted = false;
                ApplyAudioStateToUi();
            }
        }

        private void RefreshAudioStatus()
        {
            bool currentMuted;
            bool ok = AudioController.TryGetMute(out currentMuted);
            if (ok != _audioAvailable || (ok && currentMuted != _isMuted))
            {
                _audioAvailable = ok;
                _isMuted = currentMuted;
                ApplyAudioStateToUi();
            }
        }

        private void ApplyAudioStateToUi()
        {
            bool isEn = IsEnglish;
            if (!_audioAvailable)
            {
                _muteButton.IconKind = ButtonIconKind.SpeakerUnavailable;
                _muteLabel.Text = isEn ? "No Audio" : "音声なし";
                _muteLabel.ForeColor = Color.FromArgb(0x9A, 0xA2, 0xAE);
                _muteMenuItem.Enabled = false;
                _muteMenuItem.Checked = false;
                _notifyIcon.Text = isEn ? "ZeLux (No Audio)" : "ZeLux（音声なし）";
                return;
            }

            _muteMenuItem.Enabled = true;
            _muteMenuItem.Checked = _isMuted;

            if (_isMuted)
            {
                _muteButton.IconKind = ButtonIconKind.SpeakerMuted;
                _muteLabel.Text = isEn ? "Muted" : "消音中";
                _muteLabel.ForeColor = Color.FromArgb(0xFF, 0x8A, 0x80);
                _notifyIcon.Text = isEn ? "ZeLux (Muted)" : "ZeLux（消音中）";
            }
            else
            {
                _muteButton.IconKind = ButtonIconKind.SpeakerOn;
                _muteLabel.Text = isEn ? "Audio ON" : "音声 ON";
                _muteLabel.ForeColor = Color.FromArgb(0xD8, 0xE2, 0xEE);
                _notifyIcon.Text = isEn ? "ZeLux (Audio ON)" : "ZeLux（音声 ON）";
            }
        }

        private void NotifyIcon_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ToggleWindowVisibility();
            }
        }

        private void ToggleWindowVisibility()
        {
            if (Visible && WindowState != FormWindowState.Minimized)
            {
                HideToTray();
            }
            else
            {
                ShowFromTray();
            }
        }

        private void ShowFromTray()
        {
            _startHiddenPending = false;
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            UpdateTrayMenuLabels();
        }

        private void HideToTray()
        {
            Hide();
            UpdateTrayMenuLabels();

            if (!_balloonShown)
            {
                _balloonShown = true;
                _notifyIcon.ShowBalloonTip(
                    2000,
                    "ZeLux",
                    IsEnglish
                        ? "Minimized to system tray. Click the tray icon to reopen."
                        : "タスクトレイに格納しました。アイコンクリックで再表示できます。",
                    ToolTipIcon.Info);
            }
        }

        private void UpdateTrayMenuLabels()
        {
            bool isEn = IsEnglish;
            bool isShown = Visible && WindowState != FormWindowState.Minimized;
            _toggleWindowMenuItem.Text = isShown
                ? (isEn ? "Hide Window" : "ウィンドウを隠す")
                : (isEn ? "Show Window" : "ウィンドウを表示");
            _startupMenuItem.Checked = !StartupManager.IsPackagedApp() && StartupManager.IsEnabled();
        }

        private void SwitchForm_Resize(object sender, EventArgs e)
        {
            if (WindowState == FormWindowState.Minimized)
            {
                HideToTray();
            }
        }

        private void SwitchForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_allowClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideToTray();
            }
        }

        private void ExitApplication()
        {
            _allowClose = true;
            _notifyIcon.Visible = false;
            Close();
        }

        internal bool VerifyLayout(out string report)
        {
            var errors = new List<string>();
            ScreenOffMode originalMode = _currentMode;
            AppLanguage originalLanguage = _language;

            try
            {
                foreach (AppLanguage lang in new[] { AppLanguage.Japanese, AppLanguage.English })
                {
                    _language = lang;
                    ApplyLanguageToUi();

                    if (_langButton != null)
                    {
                        CheckControlFit(_langButton, _langButton.Text, 4, errors);
                    }

                    foreach (ScreenOffMode mode in new[] { ScreenOffMode.KeepAliveBlackout, ScreenOffMode.HardwareMonitorOff })
                    {
                        _currentMode = mode;
                        ApplyModeToUi();

                        CheckControlFit(_powerLabel, _powerLabel.Text, 4, errors);
                        CheckControlFit(_keepAliveRadio, _keepAliveRadio.Text, 12, errors);
                        CheckControlFit(_hardwareOffRadio, _hardwareOffRadio.Text, 12, errors);
                    }

                    string[] statusList = lang == AppLanguage.English
                        ? new[]
                        {
                            "Recommended: Keep Awake",
                            "Note: Enters sleep on this PC",
                            "Recommended: Power Off",
                            "Hides screen while tasks keep running"
                        }
                        : new[]
                        {
                            "このPCのおすすめ：作業を止めない",
                            "※このPCではスリープ状態になります",
                            "このPCのおすすめ：画面を完全に消す",
                            "通信・作業を止めずに画面を隠します"
                        };
                    foreach (string statusText in statusList)
                    {
                        CheckControlFit(_modeStatusLabel, statusText, 4, errors);
                    }

                    string[] muteList = lang == AppLanguage.English
                        ? new[] { "Audio ON", "Muted", "No Audio" }
                        : new[] { "音声 ON", "消音中", "音声なし" };
                    foreach (string muteText in muteList)
                    {
                        CheckControlFit(_muteLabel, muteText, 4, errors);
                    }
                }
            }
            finally
            {
                _currentMode = originalMode;
                _language = originalLanguage;
                ApplyLanguageToUi();
            }

            if (errors.Count == 0)
            {
                report = string.Format("LAYOUT_OK;Client={0}x{1}", ClientSize.Width, ClientSize.Height);
                return true;
            }

            report = "LAYOUT_OVERFLOW:" + string.Join("|", errors.ToArray());
            return false;
        }

        private static void CheckControlFit(Control ctrl, string text, int marginPx, List<string> errors)
        {
            Size measured = TextRenderer.MeasureText(
                text,
                ctrl.Font,
                new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.SingleLine);
            int availableWidth = ctrl.ClientSize.Width - marginPx;
            if (measured.Width > availableWidth)
            {
                errors.Add(string.Format("{0}({1}>{2})", text, measured.Width, availableWidth));
            }
        }

        protected override void Dispose(bool disposing)
        {
            UnregisterHotKeys();

            if (_powerNotifyHandle != IntPtr.Zero)
            {
                NativeMethods.UnregisterPowerSettingNotification(_powerNotifyHandle);
                _powerNotifyHandle = IntPtr.Zero;
            }

            if (disposing)
            {
                _blackoutManager.Dispose();
                _sleepInhibitor.Dispose();
                _audioPollTimer.Stop();
                _audioPollTimer.Dispose();
                _monitorOffTimer.Stop();
                _monitorOffTimer.Dispose();
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
                _trayMenu.Dispose();
                _toolTip.Dispose();
                _appIcon.Dispose();
                Font.Dispose();
            }
            base.Dispose(disposing);
        }

        private static Icon CreatePowerTrayIcon(int size)
        {
            using (var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);

                var rect = new RectangleF(1.0f, 1.0f, size - 2.0f, size - 2.0f);
                using (var brush = new LinearGradientBrush(
                    rect,
                    Color.FromArgb(0x00, 0x89, 0x7B),
                    Color.FromArgb(0x0A, 0x4D, 0xA2),
                    LinearGradientMode.Vertical))
                {
                    g.FillEllipse(brush, rect);
                }

                CircleIconButton.DrawPowerGlyph(g, rect);

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }
    }

    internal static class Program
    {
        private static void EnsureConsoleAttached()
        {
            if (!Console.IsOutputRedirected)
            {
                try
                {
                    NativeMethods.AttachConsole(NativeMethods.ATTACH_PARENT_PROCESS);
                }
                catch
                {
                }
            }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Length > 0)
            {
                string firstArg = args[0];

                if (firstArg.StartsWith("--check-", StringComparison.OrdinalIgnoreCase))
                {
                    EnsureConsoleAttached();
                    try
                    {
                        if (string.Equals(firstArg, "--check-audio", StringComparison.OrdinalIgnoreCase))
                        {
                            bool isMuted;
                            if (AudioController.TryGetMute(out isMuted))
                            {
                                Console.WriteLine("MUTE=" + isMuted);
                                return isMuted ? 1 : 0;
                            }

                            Console.WriteLine("MUTE=ERROR");
                            return 2;
                        }

                        if (string.Equals(firstArg, "--check-sleep-inhibit", StringComparison.OrdinalIgnoreCase))
                        {
                            using (var inhibitor = new SleepInhibitor())
                            {
                                bool sysOk = inhibitor.Enable(false);
                                inhibitor.Disable();
                                bool dispOk = inhibitor.Enable(true);
                                inhibitor.Disable();
                                bool ok = sysOk && dispOk && !inhibitor.IsActive;
                                Console.WriteLine(string.Format(
                                    "SLEEP_INHIBIT={0};SYS={1};DISPLAY={2};CLEAN={3}",
                                    ok ? "OK" : "ERROR",
                                    sysOk,
                                    dispOk,
                                    !inhibitor.IsActive));
                                return ok ? 0 : 2;
                            }
                        }

                        if (string.Equals(firstArg, "--check-power-mode", StringComparison.OrdinalIgnoreCase))
                        {
                            PowerModeInfo info = PowerModeDetector.Detect();
                            byte brightness;
                            bool hasBrightness = BrightnessController.TryGetBrightness(out brightness);
                            Console.WriteLine(string.Format(
                                "DETECTED={0};S0={1};S3={2};DEFAULT={3};BRIGHTNESS={4}",
                                info.Detected,
                                info.IsModernStandby,
                                info.SupportsS3,
                                info.DefaultMode,
                                hasBrightness ? brightness.ToString() : "N/A"));
                            return info.Detected ? 0 : 2;
                        }

                        if (string.Equals(firstArg, "--check-brightness", StringComparison.OrdinalIgnoreCase))
                        {
                            bool wmiOk;
                            byte wmiBrightness;
                            int ddcciTotal;
                            int ddcciSupported;
                            BrightnessController.CheckBrightness(out wmiOk, out wmiBrightness, out ddcciTotal, out ddcciSupported);
                            Console.WriteLine(string.Format(
                                "WMI={0};DDCCI_MONITORS={1};DDCCI_SUPPORTED={2}",
                                wmiOk ? "OK(" + wmiBrightness + ")" : "N/A",
                                ddcciTotal,
                                ddcciSupported));
                            return 0;
                        }

                        if (string.Equals(firstArg, "--check-settings", StringComparison.OrdinalIgnoreCase))
                        {
                            string tempPath = Path.Combine(
                                Path.GetTempPath(),
                                "ZeLux_SettingsTest_" + Guid.NewGuid().ToString("N") + ".ini");
                            try
                            {
                                var sample = new AppSettings
                                {
                                    HasMode = true,
                                    Mode = ScreenOffMode.HardwareMonitorOff,
                                    HotkeyEnabled = false,
                                    HasLanguage = true,
                                    Language = AppLanguage.English
                                };

                                bool saved = SettingsStore.Save(sample, tempPath);
                                AppSettings loaded = SettingsStore.Load(tempPath);
                                bool matched = saved &&
                                    loaded.HasMode &&
                                    loaded.Mode == ScreenOffMode.HardwareMonitorOff &&
                                    loaded.HotkeyEnabled == false &&
                                    loaded.HasLanguage &&
                                    loaded.Language == AppLanguage.English;

                                Console.WriteLine(matched ? "SETTINGS_OK" : "SETTINGS_ERROR");
                                return matched ? 0 : 2;
                            }
                            finally
                            {
                                try
                                {
                                    if (File.Exists(tempPath))
                                    {
                                        File.Delete(tempPath);
                                    }
                                }
                                catch
                                {
                                }
                            }
                        }

                        if (string.Equals(firstArg, "--check-hotkeys", StringComparison.OrdinalIgnoreCase))
                        {
                            Application.EnableVisualStyles();
                            Application.SetCompatibleTextRenderingDefault(false);
                            using (var testForm = new Form())
                            {
                                testForm.CreateControl();
                                uint modifiers = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT;
                                bool regO = NativeMethods.RegisterHotKey(testForm.Handle, 901, modifiers, (uint)Keys.O);
                                bool unregO = regO && NativeMethods.UnregisterHotKey(testForm.Handle, 901);
                                bool regM = NativeMethods.RegisterHotKey(testForm.Handle, 902, modifiers, (uint)Keys.M);
                                bool unregM = regM && NativeMethods.UnregisterHotKey(testForm.Handle, 902);
                                Console.WriteLine(string.Format(
                                    "HOTKEY_SCREEN_OFF={0};HOTKEY_MUTE={1}",
                                    regO ? (unregO ? "OK" : "UNREG_ERR") : "CONFLICT",
                                    regM ? (unregM ? "OK" : "UNREG_ERR") : "CONFLICT"));
                                return (regO && !unregO) || (regM && !unregM) ? 2 : 0;
                            }
                        }

                        if (string.Equals(firstArg, "--check-layout", StringComparison.OrdinalIgnoreCase))
                        {
                            try
                            {
                                NativeMethods.SetProcessDPIAware();
                            }
                            catch
                            {
                            }

                            Application.EnableVisualStyles();
                            Application.SetCompatibleTextRenderingDefault(false);
                            using (var form = new SwitchForm(false))
                            {
                                string report;
                                bool ok = form.VerifyLayout(out report);
                                Console.WriteLine(report);
                                return ok ? 0 : 2;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("ERROR=" + ex.Message);
                        return 2;
                    }
                }
            }

            BrightnessController.RestorePendingIfAny();

            bool startMinimized = false;
            if (args != null)
            {
                foreach (string arg in args)
                {
                    if (string.Equals(arg, "--minimized", StringComparison.OrdinalIgnoreCase))
                    {
                        startMinimized = true;
                        break;
                    }
                }
            }

            bool createdNew;
            using (var mutex = new Mutex(true, "Local\\NEXSPACE_ZeLux_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    AppSettings existingSettings = SettingsStore.Load();
                    AppLanguage msgLang = existingSettings.HasLanguage
                        ? existingSettings.Language
                        : AppSettings.GetSystemDefaultLanguage();
                    MessageBox.Show(
                        msgLang == AppLanguage.English
                            ? "ZeLux is already running in the system tray."
                            : "既にタスクトレイで起動中です。",
                        "ZeLux",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return 0;
                }

                try
                {
                    NativeMethods.SetProcessDPIAware();
                }
                catch
                {
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new SwitchForm(startMinimized));
            }

            return 0;
        }
    }
}
