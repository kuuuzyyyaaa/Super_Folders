using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Shell;
using System.Windows.Threading;
using System.Xml.Serialization;
using Microsoft.Win32;

using WpfApplication = System.Windows.Application;
using WpfBrushes = System.Windows.Media.Brushes;
using WpfColor = System.Windows.Media.Color;
using WpfColorConverter = System.Windows.Media.ColorConverter;
using WpfPoint = System.Windows.Point;
using WpfOrientation = System.Windows.Controls.Orientation;
using WpfHorizontalAlignment = System.Windows.HorizontalAlignment;
using WpfVerticalAlignment = System.Windows.VerticalAlignment;
using WpfDataFormats = System.Windows.DataFormats;
using WpfDataObject = System.Windows.DataObject;
using WpfDragEventArgs = System.Windows.DragEventArgs;
using WpfDragDropEffects = System.Windows.DragDropEffects;
using WpfCursors = System.Windows.Input.Cursors;
using WpfMessageBox = System.Windows.MessageBox;
using WpfFontFamily = System.Windows.Media.FontFamily;
using WinForms = System.Windows.Forms;
using IOPath = System.IO.Path;

namespace GlassFolders
{
    // ==================== DATA MODELS ====================

    public class AppConfig
    {
        public GlobalSettings Settings { get; set; }
        public List<FolderData> Folders { get; set; }

        public AppConfig()
        {
            Settings = new GlobalSettings();
            Folders = new List<FolderData>();
        }
    }

    public class GlobalSettings
    {
        public string ThemeId { get; set; }
        public string BgHex { get; set; }
        public string PopupBgHex { get; set; }
        // 0% = matte/solid, 100% = ultra-transparent (barely visible glass)
        public int BgTransparencyPct { get; set; }
        public int PopupTransparencyPct { get; set; }
        public string BorderHex { get; set; }
        public double BorderThickness { get; set; }
        public string AccentHex { get; set; }
        public string TextHex { get; set; }
        public int CornerRadius { get; set; }

        // Icon-count based sizing (ZERO empty gaps!)
        public int ClosedCols { get; set; }     // 2..6 icons wide
        public int ClosedRows { get; set; }     // 2..6 icons tall
        public int ClosedCellPx { get; set; }   // 22..44 px per mini-icon cell
        public int OpenCols { get; set; }       // 2..7 icons wide
        public int OpenRows { get; set; }       // 1..5 icons tall
        public int IconSize { get; set; }       // 30..50 px inside open folder

        public int LabelFontSize { get; set; }
        public bool ShowLabel { get; set; }
        public bool LabelBackdrop { get; set; }

        // Liquid Glass, Cursor Glow & Jelly Physics
        public bool LiquidGlassEnabled { get; set; }
        public int LiquidSheenPct { get; set; }
        public bool CursorGlowEnabled { get; set; }
        public int CursorGlowIntensityPct { get; set; }
        public int CursorGlowRadius { get; set; }
        public string CursorGlowHex { get; set; }
        public bool IconHoverZoom { get; set; }
        public bool TileHoverZoom { get; set; }
        public bool JellyEffectEnabled { get; set; }

        // Animation & Behavior
        public string AnimStyle { get; set; } // "smooth", "slide", "none"
        public string OpenPosition { get; set; } // "bottom", "top", "left", "right", "center"
        public int AnimDurationMs { get; set; }
        public bool OpenOnHover { get; set; }
        public int HoverDelayMs { get; set; }
        public string SnapMode { get; set; } // "desktop", "off"
        public bool FreeModeEdgeFade { get; set; }
        public bool LockPositions { get; set; }
        public bool LaunchAtStartup { get; set; }
        public string TrashZonePosition { get; set; } // top, bottom, left, right, topleft, topright, bottomleft, bottomright
        public int TrashZoneScalePct { get; set; }      // 70..150
        public List<string> RecentBgColors { get; set; }
        public List<string> RecentBorderColors { get; set; }
        public List<string> RecentTextColors { get; set; }
        public List<string> RecentGlowColors { get; set; }

        public GlobalSettings()
        {
            ThemeId = "obsidian";
            BgHex = "#111114";
            PopupBgHex = "#141418";
            BgTransparencyPct = 30;
            PopupTransparencyPct = 20;
            BorderHex = "#FFFFFF";
            BorderThickness = 1.0;
            AccentHex = "#FFFFFF";
            TextHex = "#F8FAFC";
            CornerRadius = 15;

            ClosedCols = 2;
            ClosedRows = 2;
            ClosedCellPx = 25;
            OpenCols = 4;
            OpenRows = 3;
            IconSize = 40;

            LabelFontSize = 11;
            ShowLabel = true;
            LabelBackdrop = false;

            LiquidGlassEnabled = true;
            LiquidSheenPct = 70;
            CursorGlowEnabled = false;
            CursorGlowIntensityPct = 40;
            CursorGlowRadius = 180;
            CursorGlowHex = "#FFFFFF";
            IconHoverZoom = true;
            TileHoverZoom = true;
            JellyEffectEnabled = false;

            AnimStyle = "smooth";
            OpenPosition = "bottom";
            AnimDurationMs = 200;
            OpenOnHover = false;
            HoverDelayMs = 600;
            SnapMode = "desktop";
            FreeModeEdgeFade = false;
            LockPositions = false;
            LaunchAtStartup = true;
            TrashZonePosition = "top";
            TrashZoneScalePct = 100;
            RecentBgColors = new List<string>();
            RecentBorderColors = new List<string>();
            RecentTextColors = new List<string>();
            RecentGlowColors = new List<string>();
        }
    }

    public class FolderData
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string StorageFolderName { get; set; }
        public double X { get; set; }
        public double Y { get; set; }

        // Optional per-folder overrides (<=0 or empty = use global)
        public int CustomClosedCols { get; set; }
        public int CustomClosedRows { get; set; }
        public int CustomClosedCellPx { get; set; }
        public int CustomOpenCols { get; set; }
        public int CustomOpenRows { get; set; }
        public int CustomCornerRadius { get; set; }
        public string CustomBgHex { get; set; }
        public string CustomAccentHex { get; set; }
        public string CustomTextHex { get; set; }
        public string CustomThemeId { get; set; }
        public int CustomBgTransparencyPct { get; set; }
        public int CustomPopupTransparencyPct { get; set; }

        public bool IsNested { get; set; }
        public string ParentFolderId { get; set; }
        public string SortMode { get; set; } // "manual", "az", "za", "date", "size"
        public List<AppEntry> Items { get; set; }

        public FolderData()
        {
            Id = Guid.NewGuid().ToString("N").Substring(0, 8);
            Name = "SFolder";
            StorageFolderName = "";
            X = 32;
            Y = 32;
            CustomClosedCols = 0;
            CustomClosedRows = 0;
            CustomClosedCellPx = 0;
            CustomOpenCols = 0;
            CustomOpenRows = 0;
            CustomCornerRadius = -1;
            CustomBgHex = "";
            CustomAccentHex = "";
            CustomTextHex = "";
            CustomThemeId = "";
            CustomBgTransparencyPct = -1;
            CustomPopupTransparencyPct = -1;
            IsNested = false;
            ParentFolderId = "";
            SortMode = "manual";
            Items = new List<AppEntry>();
        }
    }

    public class AppEntry
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Target { get; set; }
        public bool IsUrl { get; set; }
        public bool StoredInVault { get; set; }
        public bool IsDirectory { get; set; }
        public string OriginalDir { get; set; }
        public int OrigDesktopX { get; set; }
        public int OrigDesktopY { get; set; }
        public bool HasOrigDesktopPos { get; set; }
        public bool IsSubFolder { get; set; }
        public string SubFolderId { get; set; }

        public AppEntry()
        {
            Id = Guid.NewGuid().ToString("N").Substring(0, 8);
            Name = "";
            Target = "";
            IsUrl = false;
            StoredInVault = false;
            IsDirectory = false;
            OriginalDir = "";
        }
    }

    public class ThemePreset
    {
        public string Id;
        public string Name;
        public string Desc;
        public string BgHex;
        public string PopupBgHex;
        public int BgTransparencyPct;
        public int PopupTransparencyPct;
        public string AccentHex;
        public string TextHex;
        public bool DisableLiquidGlass;
    }

    // ==================== WIN32 HELPERS ====================

    public static class Win32Native
    {
        public static readonly IntPtr HWND_BOTTOM = new IntPtr(1);
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const int WM_WINDOWPOSCHANGING = 0x0046;

        [StructLayout(LayoutKind.Sequential)]
        public struct WINDOWPOS
        {
            public IntPtr hwnd;
            public IntPtr hwndInsertAfter;
            public int x;
            public int y;
            public int cx;
            public int cy;
            public uint flags;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("kernel32.dll", EntryPoint = "SetProcessWorkingSetSize", ExactSpelling = true, CharSet = CharSet.Ansi, SetLastError = true)]
        public static extern bool SetProcessWorkingSetSize(IntPtr process, IntPtr minimumWorkingSetSize, IntPtr maximumWorkingSetSize);

        private const uint SHGFI_ICON = 0x000000100;
        private const uint SHGFI_LARGEICON = 0x000000000;
        private const uint SHGFI_USEFILEATTRIBUTES = 0x000000010;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private const uint FO_DELETE = 0x0003;
        private const ushort FOF_SILENT = 0x0004;
        private const ushort FOF_NOCONFIRMATION = 0x0010;
        private const ushort FOF_ALLOWUNDO = 0x0040;
        private const ushort FOF_NOERRORUI = 0x0400;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHFILEOPSTRUCT
        {
            public IntPtr hwnd;
            public uint wFunc;
            public string pFrom;
            public string pTo;
            public ushort fFlags;
            [MarshalAs(UnmanagedType.Bool)]
            public bool fAnyOperationsAborted;
            public IntPtr hNameMappings;
            public string lpszProgressTitle;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHFileOperation(ref SHFILEOPSTRUCT FileOp);

        public static bool SendToRecycleBin(string path)
        {
            try
            {
                SHFILEOPSTRUCT op = new SHFILEOPSTRUCT();
                op.wFunc = FO_DELETE;
                op.pFrom = path + "\0\0";
                op.fFlags = (ushort)(FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT | FOF_NOERRORUI);
                return SHFileOperation(ref op) == 0;
            }
            catch { return false; }
        }

        private static readonly Dictionary<string, ImageSource> IconCache = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);

        private static readonly IntPtr HWND_TOPMOST_PTR = new IntPtr(-1);

        public static void SendToDesktopLayer(Window win)
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(win).Handle;
                if (hwnd != IntPtr.Zero) SetWindowPos(hwnd, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            }
            catch { }
        }

        public static void BringWindowTopmost(Window win)
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(win).Handle;
                if (hwnd != IntPtr.Zero) SetWindowPos(hwnd, HWND_TOPMOST_PTR, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            }
            catch { }
        }

        public static void MoveWindowTopmostPx(Window win, int pxX, int pxY)
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(win).Handle;
                if (hwnd != IntPtr.Zero) SetWindowPos(hwnd, HWND_TOPMOST_PTR, pxX, pxY, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE);
            }
            catch { }
        }

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        public static void MakeWindowClickThrough(Window win)
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(win).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    int ex = GetWindowLong(hwnd, -20); // GWL_EXSTYLE
                    SetWindowLong(hwnd, -20, ex | 0x00000020 | 0x00000080 | 0x08000000); // WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE
                }
            }
            catch { }
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, [MarshalAs(UnmanagedType.Bool)] bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true, ExactSpelling = true)]
        private static extern IntPtr VirtualAllocEx(IntPtr hProcess, IntPtr lpAddress, uint dwSize, uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll", SetLastError = true, ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool VirtualFreeEx(IntPtr hProcess, IntPtr lpAddress, uint dwSize, uint dwFreeType);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool WriteProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, IntPtr lpBuffer, uint nSize, out IntPtr lpNumberOfBytesWritten);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, IntPtr lpBuffer, uint nSize, out IntPtr lpNumberOfBytesRead);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ClientToScreen(IntPtr hWnd, ref LVPOINT lpPoint);

        [StructLayout(LayoutKind.Sequential)]
        private struct LVPOINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LVRECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LVITEMW
        {
            public uint mask;
            public int iItem;
            public int iSubItem;
            public uint state;
            public uint stateMask;
            public IntPtr pszText;
            public int cchTextMax;
            public int iImage;
            public IntPtr lParam;
            public int iIndent;
            public int iGroupId;
            public uint cColumns;
            public IntPtr puColumns;
            public IntPtr piColFmt;
            public int iGroup;
        }

        public static IntPtr GetDesktopListViewHandle()
        {
            try
            {
                IntPtr progman = FindWindow("Progman", null);
                IntPtr defView = progman != IntPtr.Zero ? FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null) : IntPtr.Zero;
                if (defView == IntPtr.Zero)
                {
                    EnumWindows(delegate(IntPtr topHandle, IntPtr lParam)
                    {
                        IntPtr p = FindWindowEx(topHandle, IntPtr.Zero, "SHELLDLL_DefView", null);
                        if (p != IntPtr.Zero) { defView = p; return false; }
                        return true;
                    }, IntPtr.Zero);
                }
                if (defView == IntPtr.Zero) return IntPtr.Zero;
                IntPtr lv = FindWindowEx(defView, IntPtr.Zero, "SysListView32", "FolderView");
                if (lv == IntPtr.Zero) lv = FindWindowEx(defView, IntPtr.Zero, "SysListView32", null);
                return lv;
            }
            catch { return IntPtr.Zero; }
        }

        public static void GetDesktopDpiScale(out double dpiX, out double dpiY)
        {
            dpiX = 1.0; dpiY = 1.0;
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    if (g.DpiX > 0) dpiX = g.DpiX / 96.0;
                    if (g.DpiY > 0) dpiY = g.DpiY / 96.0;
                }
            }
            catch { }
        }

        public static Dictionary<string, WpfPoint> GetDesktopIconPositions()
        {
            Dictionary<string, WpfPoint> result = new Dictionary<string, WpfPoint>(StringComparer.OrdinalIgnoreCase);
            IntPtr lv = GetDesktopListViewHandle();
            if (lv == IntPtr.Zero) return result;

            int count = (int)SendMessage(lv, 0x1004, IntPtr.Zero, IntPtr.Zero).ToInt64(); // LVM_GETITEMCOUNT
            if (count <= 0 || count > 2000) return result;

            uint pid;
            GetWindowThreadProcessId(lv, out pid);
            if (pid == 0) return result;

            IntPtr hProc = OpenProcess(0x0008 | 0x0010 | 0x0020, false, pid); // VM_OPERATION | VM_READ | VM_WRITE
            if (hProc == IntPtr.Zero) return result;

            double dpiX, dpiY;
            GetDesktopDpiScale(out dpiX, out dpiY);

            int rcSize = Marshal.SizeOf(typeof(LVRECT));
            int lviSize = Marshal.SizeOf(typeof(LVITEMW));
            int textChars = 260;
            int textBytes = textChars * 2;
            uint totalAlloc = (uint)(rcSize + lviSize + textBytes + 32);

            IntPtr remoteMem = IntPtr.Zero;
            IntPtr localRc = IntPtr.Zero;
            IntPtr localLvi = IntPtr.Zero;
            IntPtr localText = IntPtr.Zero;

            try
            {
                remoteMem = VirtualAllocEx(hProc, IntPtr.Zero, totalAlloc, 0x1000 | 0x2000, 0x04);
                if (remoteMem == IntPtr.Zero) return result;

                IntPtr remoteRc = remoteMem;
                IntPtr remoteLvi = new IntPtr(remoteMem.ToInt64() + rcSize + 8);
                IntPtr remoteText = new IntPtr(remoteLvi.ToInt64() + lviSize + 8);

                localRc = Marshal.AllocHGlobal(rcSize);
                localLvi = Marshal.AllocHGlobal(lviSize);
                localText = Marshal.AllocHGlobal(textBytes);

                for (int i = 0; i < count; i++)
                {
                    IntPtr bytesIO;
                    LVITEMW lvi = new LVITEMW();
                    lvi.mask = 0x0001; // LVIF_TEXT
                    lvi.iItem = i;
                    lvi.iSubItem = 0;
                    lvi.pszText = remoteText;
                    lvi.cchTextMax = textChars;

                    Marshal.StructureToPtr(lvi, localLvi, false);
                    WriteProcessMemory(hProc, remoteLvi, localLvi, (uint)lviSize, out bytesIO);

                    int len = (int)SendMessage(lv, 0x1073, new IntPtr(i), remoteLvi).ToInt64(); // LVM_GETITEMTEXTW
                    if (len <= 0) continue;

                    if (!ReadProcessMemory(hProc, remoteText, localText, (uint)textBytes, out bytesIO)) continue;
                    string name = Marshal.PtrToStringUni(localText);
                    if (string.IsNullOrWhiteSpace(name)) continue;

                    LVRECT reqRc = new LVRECT { Left = 1, Top = 0, Right = 0, Bottom = 0 }; // LVIR_ICON = 1
                    Marshal.StructureToPtr(reqRc, localRc, false);
                    WriteProcessMemory(hProc, remoteRc, localRc, (uint)rcSize, out bytesIO);

                    IntPtr ok = SendMessage(lv, 0x100E, new IntPtr(i), remoteRc); // LVM_GETITEMRECT
                    if (ok == IntPtr.Zero) continue;
                    if (!ReadProcessMemory(hProc, remoteRc, localRc, (uint)rcSize, out bytesIO)) continue;
                    LVRECT rc = (LVRECT)Marshal.PtrToStructure(localRc, typeof(LVRECT));

                    LVPOINT tl = new LVPOINT { X = rc.Left, Y = rc.Top };
                    LVPOINT br = new LVPOINT { X = rc.Right, Y = rc.Bottom };
                    ClientToScreen(lv, ref tl);
                    ClientToScreen(lv, ref br);

                    double centerX = ((tl.X + br.X) / 2.0) / dpiX;
                    double topY = tl.Y / dpiY;

                    if (!result.ContainsKey(name))
                    {
                        result[name] = new WpfPoint(centerX, topY);
                    }
                }
            }
            catch { }
            finally
            {
                if (localRc != IntPtr.Zero) Marshal.FreeHGlobal(localRc);
                if (localLvi != IntPtr.Zero) Marshal.FreeHGlobal(localLvi);
                if (localText != IntPtr.Zero) Marshal.FreeHGlobal(localText);
                if (remoteMem != IntPtr.Zero) VirtualFreeEx(hProc, remoteMem, 0, 0x8000);
                CloseHandle(hProc);
            }
            return result;
        }

        private static double _cachedDeskCellW = 0;
        private static double _cachedDeskCellH = 0;
        private static double _cachedDeskOffX = 0;
        private static double _cachedDeskOffY = 0;
        private static DateTime _deskGridLastRead = DateTime.MinValue;

        public static void GetDesktopGridMetrics(out double cellW, out double cellH, out double offX, out double offY)
        {
            if (_cachedDeskCellW > 20 && (DateTime.UtcNow - _deskGridLastRead).TotalSeconds < 10)
            {
                cellW = _cachedDeskCellW; cellH = _cachedDeskCellH; offX = _cachedDeskOffX; offY = _cachedDeskOffY;
                return;
            }

            double dpiX, dpiY;
            GetDesktopDpiScale(out dpiX, out dpiY);

            double cw = 75.0, ch = 100.0;
            try
            {
                IntPtr lv = GetDesktopListViewHandle();
                if (lv != IntPtr.Zero)
                {
                    long sp = SendMessage(lv, 0x1033, IntPtr.Zero, IntPtr.Zero).ToInt64(); // LVM_GETITEMSPACING
                    int pxW = (int)(sp & 0xFFFF);
                    int pxH = (int)((sp >> 16) & 0xFFFF);
                    if (pxW >= 32 && pxW <= 400) cw = pxW / dpiX;
                    if (pxH >= 32 && pxH <= 400) ch = pxH / dpiY;
                }
                else
                {
                    int smW = GetSystemMetrics(38); // SM_CXICONSPACING
                    int smH = GetSystemMetrics(39); // SM_CYICONSPACING
                    if (smW >= 32 && smW <= 400) cw = smW / dpiX;
                    if (smH >= 32 && smH <= 400) ch = smH / dpiY;
                }
            }
            catch { }

            double ox = cw / 2.0, oy = 8.0;
            try
            {
                Dictionary<string, WpfPoint> icons = GetDesktopIconPositions();
                if (icons.Count > 0)
                {
                    List<double> xs = new List<double>();
                    List<double> ys = new List<double>();
                    foreach (WpfPoint p in icons.Values)
                    {
                        if (p.X > 0 && p.Y >= 0 && p.X < 6000 && p.Y < 4000)
                        {
                            xs.Add(p.X);
                            ys.Add(p.Y);
                        }
                    }
                    xs.Sort();
                    ys.Sort();

                    double minDx = double.MaxValue;
                    for (int i = 1; i < xs.Count; i++)
                    {
                        double d = xs[i] - xs[i - 1];
                        if (d >= 42.0 && d < minDx) minDx = d;
                    }
                    if (minDx < 400.0) cw = minDx;

                    double minDy = double.MaxValue;
                    for (int i = 1; i < ys.Count; i++)
                    {
                        double d = ys[i] - ys[i - 1];
                        if (d >= 52.0 && d < minDy) minDy = d;
                    }
                    if (minDy < 400.0) ch = minDy;

                    if (xs.Count > 0 && ys.Count > 0)
                    {
                        ox = ((xs[0] % cw) + cw) % cw;
                        oy = ((ys[0] % ch) + ch) % ch;
                    }
                }
            }
            catch { }

            _cachedDeskCellW = cw; _cachedDeskCellH = ch;
            _cachedDeskOffX = ox; _cachedDeskOffY = oy;
            _deskGridLastRead = DateTime.UtcNow;

            cellW = cw; cellH = ch; offX = ox; offY = oy;
        }

        public static Dictionary<string, System.Drawing.Point> SnapshotDesktopRawPositions()
        {
            Dictionary<string, System.Drawing.Point> result = new Dictionary<string, System.Drawing.Point>(StringComparer.OrdinalIgnoreCase);
            IntPtr lv = GetDesktopListViewHandle();
            if (lv == IntPtr.Zero) return result;

            int count = (int)SendMessage(lv, 0x1004, IntPtr.Zero, IntPtr.Zero).ToInt64(); // LVM_GETITEMCOUNT
            if (count <= 0 || count > 2000) return result;

            uint pid;
            GetWindowThreadProcessId(lv, out pid);
            if (pid == 0) return result;

            IntPtr hProc = OpenProcess(0x0008 | 0x0010 | 0x0020, false, pid);
            if (hProc == IntPtr.Zero) return result;

            int ptSize = Marshal.SizeOf(typeof(LVPOINT));
            int lviSize = Marshal.SizeOf(typeof(LVITEMW));
            int textChars = 260;
            int textBytes = textChars * 2;
            uint totalAlloc = (uint)(ptSize + lviSize + textBytes + 32);

            IntPtr remoteMem = IntPtr.Zero;
            IntPtr localPt = IntPtr.Zero;
            IntPtr localLvi = IntPtr.Zero;
            IntPtr localText = IntPtr.Zero;

            try
            {
                remoteMem = VirtualAllocEx(hProc, IntPtr.Zero, totalAlloc, 0x1000 | 0x2000, 0x04);
                if (remoteMem == IntPtr.Zero) return result;

                IntPtr remotePt = remoteMem;
                IntPtr remoteLvi = new IntPtr(remoteMem.ToInt64() + ptSize + 8);
                IntPtr remoteText = new IntPtr(remoteLvi.ToInt64() + lviSize + 8);

                localPt = Marshal.AllocHGlobal(ptSize);
                localLvi = Marshal.AllocHGlobal(lviSize);
                localText = Marshal.AllocHGlobal(textBytes);

                for (int i = 0; i < count; i++)
                {
                    IntPtr bytesIO;
                    LVITEMW lvi = new LVITEMW();
                    lvi.mask = 0x0001;
                    lvi.iItem = i;
                    lvi.iSubItem = 0;
                    lvi.pszText = remoteText;
                    lvi.cchTextMax = textChars;

                    Marshal.StructureToPtr(lvi, localLvi, false);
                    WriteProcessMemory(hProc, remoteLvi, localLvi, (uint)lviSize, out bytesIO);

                    int len = (int)SendMessage(lv, 0x1073, new IntPtr(i), remoteLvi).ToInt64();
                    if (len <= 0) continue;

                    if (!ReadProcessMemory(hProc, remoteText, localText, (uint)textBytes, out bytesIO)) continue;
                    string name = Marshal.PtrToStringUni(localText);
                    if (string.IsNullOrWhiteSpace(name)) continue;

                    SendMessage(lv, 0x1010, new IntPtr(i), remotePt); // LVM_GETITEMPOSITION
                    if (!ReadProcessMemory(hProc, remotePt, localPt, (uint)ptSize, out bytesIO)) continue;
                    LVPOINT pt = (LVPOINT)Marshal.PtrToStructure(localPt, typeof(LVPOINT));

                    if (!result.ContainsKey(name))
                    {
                        result[name] = new System.Drawing.Point(pt.X, pt.Y);
                    }
                }
            }
            catch { }
            finally
            {
                if (localPt != IntPtr.Zero) Marshal.FreeHGlobal(localPt);
                if (localLvi != IntPtr.Zero) Marshal.FreeHGlobal(localLvi);
                if (localText != IntPtr.Zero) Marshal.FreeHGlobal(localText);
                if (remoteMem != IntPtr.Zero) VirtualFreeEx(hProc, remoteMem, 0, 0x8000);
                CloseHandle(hProc);
            }
            return result;
        }

        public static void PreserveAndRestoreDesktopIcons(
            Dictionary<string, System.Drawing.Point> beforeSnapshot,
            Dictionary<string, System.Drawing.Point> preferredPositions,
            int expectedAddedCount)
        {
            if (beforeSnapshot == null || expectedAddedCount <= 0) return;
            IntPtr lv = GetDesktopListViewHandle();
            if (lv == IntPtr.Zero) return;

            int targetCount = beforeSnapshot.Count + expectedAddedCount;
            int count = 0;
            for (int w = 0; w < 14; w++)
            {
                Thread.Sleep(85);
                count = (int)SendMessage(lv, 0x1004, IntPtr.Zero, IntPtr.Zero).ToInt64();
                if (count >= targetCount) break;
            }
            Thread.Sleep(160);
            count = (int)SendMessage(lv, 0x1004, IntPtr.Zero, IntPtr.Zero).ToInt64();
            if (count <= 0 || count > 2000) return;

            // Measure physical-pixel cell step & grid origin from existing icons
            int cellW = 75, cellH = 100;
            try
            {
                long sp = SendMessage(lv, 0x1033, IntPtr.Zero, IntPtr.Zero).ToInt64();
                int sw = (int)(sp & 0xFFFF);
                int sh = (int)((sp >> 16) & 0xFFFF);
                if (sw >= 32 && sw <= 400) cellW = sw;
                if (sh >= 32 && sh <= 400) cellH = sh;
            }
            catch { }

            List<int> xs = new List<int>();
            List<int> ys = new List<int>();
            foreach (System.Drawing.Point p in beforeSnapshot.Values)
            {
                if (p.X >= 0 && p.Y >= 0 && p.X < 6000 && p.Y < 4000)
                {
                    xs.Add(p.X); ys.Add(p.Y);
                }
            }
            xs.Sort(); ys.Sort();
            int minDx = int.MaxValue;
            for (int i = 1; i < xs.Count; i++) { int d = xs[i] - xs[i - 1]; if (d >= 42 && d < minDx) minDx = d; }
            if (minDx < 400) cellW = minDx;

            int minDy = int.MaxValue;
            for (int i = 1; i < ys.Count; i++) { int d = ys[i] - ys[i - 1]; if (d >= 52 && d < minDy) minDy = d; }
            if (minDy < 400) cellH = minDy;

            int ox = xs.Count > 0 ? ((xs[0] % cellW) + cellW) % cellW : 2;
            int oy = ys.Count > 0 ? ((ys[0] % cellH) + cellH) % cellH : 2;

            // Strict visible screen working-area bounds — NEVER place any icon off-screen!
            System.Drawing.Rectangle wa = WinForms.Screen.PrimaryScreen.WorkingArea;
            int maxCols = Math.Max(2, (wa.Width - ox - 16) / cellW);
            int maxRows = Math.Max(2, (wa.Height - oy - 16) / cellH);

            HashSet<long> occupied = new HashSet<long>();
            foreach (System.Drawing.Point p in beforeSnapshot.Values)
            {
                if (p.X < 0 || p.Y < 0) continue;
                int col = (int)Math.Round((double)(p.X - ox) / cellW);
                int row = (int)Math.Round((double)(p.Y - oy) / cellH);
                if (col >= 0 && row >= 0) occupied.Add(((long)col << 16) | (uint)row);
            }

            uint pid;
            GetWindowThreadProcessId(lv, out pid);
            if (pid == 0) return;

            IntPtr hProc = OpenProcess(0x0008 | 0x0010 | 0x0020, false, pid);
            if (hProc == IntPtr.Zero) return;

            int ptSize = Marshal.SizeOf(typeof(LVPOINT));
            int lviSize = Marshal.SizeOf(typeof(LVITEMW));
            int textChars = 260;
            int textBytes = textChars * 2;
            uint totalAlloc = (uint)(ptSize + lviSize + textBytes + 32);

            IntPtr remoteMem = IntPtr.Zero;
            IntPtr localPt = IntPtr.Zero;
            IntPtr localLvi = IntPtr.Zero;
            IntPtr localText = IntPtr.Zero;

            try
            {
                remoteMem = VirtualAllocEx(hProc, IntPtr.Zero, totalAlloc, 0x1000 | 0x2000, 0x04);
                if (remoteMem == IntPtr.Zero) return;

                IntPtr remotePt = remoteMem;
                IntPtr remoteLvi = new IntPtr(remoteMem.ToInt64() + ptSize + 8);
                IntPtr remoteText = new IntPtr(remoteLvi.ToInt64() + lviSize + 8);

                localPt = Marshal.AllocHGlobal(ptSize);
                localLvi = Marshal.AllocHGlobal(lviSize);
                localText = Marshal.AllocHGlobal(textBytes);

                List<KeyValuePair<int, string>> newIcons = new List<KeyValuePair<int, string>>();
                Dictionary<int, System.Drawing.Point> pinBack = new Dictionary<int, System.Drawing.Point>();

                for (int i = 0; i < count; i++)
                {
                    IntPtr bytesIO;
                    LVITEMW lvi = new LVITEMW();
                    lvi.mask = 0x0001;
                    lvi.iItem = i;
                    lvi.iSubItem = 0;
                    lvi.pszText = remoteText;
                    lvi.cchTextMax = textChars;

                    Marshal.StructureToPtr(lvi, localLvi, false);
                    WriteProcessMemory(hProc, remoteLvi, localLvi, (uint)lviSize, out bytesIO);

                    int len = (int)SendMessage(lv, 0x1073, new IntPtr(i), remoteLvi).ToInt64();
                    if (len <= 0) continue;

                    if (!ReadProcessMemory(hProc, remoteText, localText, (uint)textBytes, out bytesIO)) continue;
                    string name = Marshal.PtrToStringUni(localText);
                    if (string.IsNullOrWhiteSpace(name)) continue;

                    System.Drawing.Point origPt;
                    if (beforeSnapshot.TryGetValue(name, out origPt))
                    {
                        pinBack[i] = origPt;
                    }
                    else
                    {
                        newIcons.Add(new KeyValuePair<int, string>(i, name));
                    }
                }

                // 1) Place each newly restored icon back on its exact original Desktop spot (if saved & free),
                //    otherwise in the first free cell strictly INSIDE the visible screen!
                int scanCol = 0, scanRow = 0;
                foreach (KeyValuePair<int, string> item in newIcons)
                {
                    int targetX = -1, targetY = -1;
                    System.Drawing.Point pref;
                    if (preferredPositions != null && preferredPositions.TryGetValue(item.Value, out pref))
                    {
                        if (pref.X >= wa.Left && pref.X <= wa.Right - cellW && pref.Y >= wa.Top && pref.Y <= wa.Bottom - cellH)
                        {
                            int pCol = Math.Max(0, (int)Math.Round((double)(pref.X - ox) / cellW));
                            int pRow = Math.Max(0, (int)Math.Round((double)(pref.Y - oy) / cellH));
                            long pKey = ((long)pCol << 16) | (uint)pRow;
                            if (!occupied.Contains(pKey))
                            {
                                occupied.Add(pKey);
                                targetX = pref.X;
                                targetY = pref.Y;
                            }
                        }
                    }

                    if (targetX < 0)
                    {
                        bool found = false;
                        while (scanCol < maxCols)
                        {
                            long key = ((long)scanCol << 16) | (uint)scanRow;
                            if (!occupied.Contains(key))
                            {
                                occupied.Add(key);
                                targetX = ox + scanCol * cellW;
                                targetY = oy + scanRow * cellH;
                                found = true;
                                break;
                            }
                            scanRow++;
                            if (scanRow >= maxRows) { scanRow = 0; scanCol++; }
                        }
                        if (!found)
                        {
                            targetX = ox;
                            targetY = oy;
                        }
                    }

                    // Hard safety clamp strictly inside PrimaryScreen.WorkingArea
                    targetX = Math.Max(wa.Left + 2, Math.Min(targetX, wa.Right - cellW));
                    targetY = Math.Max(wa.Top + 2, Math.Min(targetY, wa.Bottom - cellH));

                    LVPOINT pt = new LVPOINT { X = targetX, Y = targetY };
                    IntPtr bytesIO;
                    Marshal.StructureToPtr(pt, localPt, false);
                    WriteProcessMemory(hProc, remotePt, localPt, (uint)ptSize, out bytesIO);
                    SendMessage(lv, 0x1031, new IntPtr(item.Key), remotePt); // LVM_SETITEMPOSITION32
                }

                // 2) Pin every original existing icon back to its EXACT original spot!
                foreach (KeyValuePair<int, System.Drawing.Point> kv in pinBack)
                {
                    LVPOINT pt = new LVPOINT { X = kv.Value.X, Y = kv.Value.Y };
                    IntPtr bytesIO;
                    Marshal.StructureToPtr(pt, localPt, false);
                    WriteProcessMemory(hProc, remotePt, localPt, (uint)ptSize, out bytesIO);
                    SendMessage(lv, 0x1031, new IntPtr(kv.Key), remotePt); // LVM_SETITEMPOSITION32
                }
            }
            catch { }
            finally
            {
                if (localPt != IntPtr.Zero) Marshal.FreeHGlobal(localPt);
                if (localLvi != IntPtr.Zero) Marshal.FreeHGlobal(localLvi);
                if (localText != IntPtr.Zero) Marshal.FreeHGlobal(localText);
                if (remoteMem != IntPtr.Zero) VirtualFreeEx(hProc, remoteMem, 0, 0x8000);
                CloseHandle(hProc);
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHELLEXECUTEINFO
        {
            public int cbSize;
            public uint fMask;
            public IntPtr hwnd;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string lpVerb;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string lpFile;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string lpParameters;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string lpDirectory;
            public int nShow;
            public IntPtr hInstApp;
            public IntPtr lpIDList;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string lpClass;
            public IntPtr hkeyClass;
            public uint dwHotKey;
            public IntPtr hIcon;
            public IntPtr hProcess;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ShellExecuteEx(ref SHELLEXECUTEINFO lpExecInfo);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(LVPOINT pt);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        public static bool IsForegroundExternalApp()
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero) return false;
                uint pid;
                GetWindowThreadProcessId(fg, out pid);
                if (pid == 0 || (int)pid == Process.GetCurrentProcess().Id) return false;

                StringBuilder sb = new StringBuilder(128);
                GetClassName(fg, sb, sb.Capacity);
                string cls = sb.ToString();
                // Desktop, Taskbar, Shell menus do not count as switching to an external app window
                if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd" || cls == "NotifyIconOverflowWindow" || cls == "TopLevelWindowForOverflowXamlIsland")
                    return false;
                // Allow dragging files from an open Explorer window into an open Super Folder without closing it mid-drag!
                if (cls == "CabinetWClass" && ((GetAsyncKeyState(0x01) & 0x8000) != 0))
                    return false;
                return true;
            }
            catch { return false; }
        }

        public static bool IsPointOnDesktopWallpaper(System.Drawing.Point screenPt)
        {
            try
            {
                IntPtr hw = WindowFromPoint(new LVPOINT { X = screenPt.X, Y = screenPt.Y });
                if (hw == IntPtr.Zero) return false;
                StringBuilder sb = new StringBuilder(128);
                GetClassName(hw, sb, sb.Capacity);
                string cls = sb.ToString();
                return cls == "SysListView32" || cls == "SHELLDLL_DefView" || cls == "Progman" || cls == "WorkerW";
            }
            catch { return false; }
        }

        public static void ShowFileProperties(string targetPath)
        {
            if (string.IsNullOrWhiteSpace(targetPath)) return;
            try
            {
                SHELLEXECUTEINFO info = new SHELLEXECUTEINFO();
                info.cbSize = Marshal.SizeOf(info);
                info.lpVerb = "properties";
                info.lpFile = targetPath;
                info.nShow = 5; // SW_SHOW
                info.fMask = 0x0000000C; // SEE_MASK_INVOKEIDLIST
                ShellExecuteEx(ref info);
            }
            catch { }
        }

        public static void ParkDesktopIconsOffscreen(HashSet<string> hiddenNames)
        {
            if (hiddenNames == null || hiddenNames.Count == 0) return;
            IntPtr lv = GetDesktopListViewHandle();
            if (lv == IntPtr.Zero) return;

            int count = (int)SendMessage(lv, 0x1004, IntPtr.Zero, IntPtr.Zero).ToInt64();
            if (count <= 0 || count > 2000) return;

            uint pid;
            GetWindowThreadProcessId(lv, out pid);
            if (pid == 0) return;

            IntPtr hProc = OpenProcess(0x0008 | 0x0010 | 0x0020, false, pid);
            if (hProc == IntPtr.Zero) return;

            int ptSize = Marshal.SizeOf(typeof(LVPOINT));
            int lviSize = Marshal.SizeOf(typeof(LVITEMW));
            int textChars = 260;
            int textBytes = textChars * 2;
            uint totalAlloc = (uint)(ptSize + lviSize + textBytes + 32);

            IntPtr remoteMem = IntPtr.Zero, localPt = IntPtr.Zero, localLvi = IntPtr.Zero, localText = IntPtr.Zero;
            try
            {
                remoteMem = VirtualAllocEx(hProc, IntPtr.Zero, totalAlloc, 0x1000 | 0x2000, 0x04);
                if (remoteMem == IntPtr.Zero) return;

                IntPtr remotePt = remoteMem;
                IntPtr remoteLvi = new IntPtr(remoteMem.ToInt64() + ptSize + 8);
                IntPtr remoteText = new IntPtr(remoteLvi.ToInt64() + lviSize + 8);
                localPt = Marshal.AllocHGlobal(ptSize);
                localLvi = Marshal.AllocHGlobal(lviSize);
                localText = Marshal.AllocHGlobal(textBytes);

                for (int i = 0; i < count; i++)
                {
                    IntPtr bytesIO;
                    LVITEMW lvi = new LVITEMW { mask = 0x0001, iItem = i, iSubItem = 0, pszText = remoteText, cchTextMax = textChars };
                    Marshal.StructureToPtr(lvi, localLvi, false);
                    WriteProcessMemory(hProc, remoteLvi, localLvi, (uint)lviSize, out bytesIO);

                    int len = (int)SendMessage(lv, 0x1073, new IntPtr(i), remoteLvi).ToInt64();
                    if (len <= 0) continue;
                    if (!ReadProcessMemory(hProc, remoteText, localText, (uint)textBytes, out bytesIO)) continue;
                    string name = Marshal.PtrToStringUni(localText);
                    if (string.IsNullOrWhiteSpace(name) || !hiddenNames.Contains(name)) continue;

                    SendMessage(lv, 0x1010, new IntPtr(i), remotePt);
                    if (ReadProcessMemory(hProc, remotePt, localPt, (uint)ptSize, out bytesIO))
                    {
                        LVPOINT cur = (LVPOINT)Marshal.PtrToStructure(localPt, typeof(LVPOINT));
                        if (cur.X <= -10000 && cur.Y <= -10000) continue; // Already parked!
                    }

                    LVPOINT parkPt = new LVPOINT { X = -32000, Y = -32000 };
                    Marshal.StructureToPtr(parkPt, localPt, false);
                    WriteProcessMemory(hProc, remotePt, localPt, (uint)ptSize, out bytesIO);
                    SendMessage(lv, 0x1031, new IntPtr(i), remotePt); // LVM_SETITEMPOSITION32
                }
            }
            catch { }
            finally
            {
                if (localPt != IntPtr.Zero) Marshal.FreeHGlobal(localPt);
                if (localLvi != IntPtr.Zero) Marshal.FreeHGlobal(localLvi);
                if (localText != IntPtr.Zero) Marshal.FreeHGlobal(localText);
                if (remoteMem != IntPtr.Zero) VirtualFreeEx(hProc, remoteMem, 0, 0x8000);
                CloseHandle(hProc);
            }
        }

        public static void UnparkDesktopIconTo(string folderName, int targetPxX, int targetPxY)
        {
            if (string.IsNullOrWhiteSpace(folderName)) return;
            IntPtr lv = GetDesktopListViewHandle();
            if (lv == IntPtr.Zero) return;

            int count = (int)SendMessage(lv, 0x1004, IntPtr.Zero, IntPtr.Zero).ToInt64();
            if (count <= 0 || count > 2000) return;

            uint pid;
            GetWindowThreadProcessId(lv, out pid);
            if (pid == 0) return;

            IntPtr hProc = OpenProcess(0x0008 | 0x0010 | 0x0020, false, pid);
            if (hProc == IntPtr.Zero) return;

            int ptSize = Marshal.SizeOf(typeof(LVPOINT));
            int lviSize = Marshal.SizeOf(typeof(LVITEMW));
            int textChars = 260;
            int textBytes = textChars * 2;
            uint totalAlloc = (uint)(ptSize + lviSize + textBytes + 32);

            IntPtr remoteMem = IntPtr.Zero, localPt = IntPtr.Zero, localLvi = IntPtr.Zero, localText = IntPtr.Zero;
            try
            {
                remoteMem = VirtualAllocEx(hProc, IntPtr.Zero, totalAlloc, 0x1000 | 0x2000, 0x04);
                if (remoteMem == IntPtr.Zero) return;

                IntPtr remotePt = remoteMem;
                IntPtr remoteLvi = new IntPtr(remoteMem.ToInt64() + ptSize + 8);
                IntPtr remoteText = new IntPtr(remoteLvi.ToInt64() + lviSize + 8);
                localPt = Marshal.AllocHGlobal(ptSize);
                localLvi = Marshal.AllocHGlobal(lviSize);
                localText = Marshal.AllocHGlobal(textBytes);

                System.Drawing.Rectangle wa = WinForms.Screen.PrimaryScreen.WorkingArea;
                int safeX = Math.Max(wa.Left + 8, Math.Min(targetPxX, wa.Right - 96));
                int safeY = Math.Max(wa.Top + 8, Math.Min(targetPxY, wa.Bottom - 110));

                for (int i = 0; i < count; i++)
                {
                    IntPtr bytesIO;
                    LVITEMW lvi = new LVITEMW { mask = 0x0001, iItem = i, iSubItem = 0, pszText = remoteText, cchTextMax = textChars };
                    Marshal.StructureToPtr(lvi, localLvi, false);
                    WriteProcessMemory(hProc, remoteLvi, localLvi, (uint)lviSize, out bytesIO);

                    int len = (int)SendMessage(lv, 0x1073, new IntPtr(i), remoteLvi).ToInt64();
                    if (len <= 0) continue;
                    if (!ReadProcessMemory(hProc, remoteText, localText, (uint)textBytes, out bytesIO)) continue;
                    string name = Marshal.PtrToStringUni(localText);
                    if (!string.Equals(name, folderName, StringComparison.OrdinalIgnoreCase)) continue;

                    LVPOINT pt = new LVPOINT { X = safeX, Y = safeY };
                    Marshal.StructureToPtr(pt, localPt, false);
                    WriteProcessMemory(hProc, remotePt, localPt, (uint)ptSize, out bytesIO);
                    SendMessage(lv, 0x1031, new IntPtr(i), remotePt);
                    break;
                }
            }
            catch { }
            finally
            {
                if (localPt != IntPtr.Zero) Marshal.FreeHGlobal(localPt);
                if (localLvi != IntPtr.Zero) Marshal.FreeHGlobal(localLvi);
                if (localText != IntPtr.Zero) Marshal.FreeHGlobal(localText);
                if (remoteMem != IntPtr.Zero) VirtualFreeEx(hProc, remoteMem, 0, 0x8000);
                CloseHandle(hProc);
            }
        }

        public static void TrimMemory()
        {
            try
            {
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Optimized, false);
                GC.WaitForPendingFinalizers();
                SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, new IntPtr(-1), new IntPtr(-1));
            }
            catch { }
        }

        public static ImageSource GetIconForTarget(string target, bool isUrl)
        {
            if (isUrl || string.IsNullOrWhiteSpace(target)) return null;
            ImageSource cached;
            if (IconCache.TryGetValue(target, out cached)) return cached;

            try
            {
                SHFILEINFO shinfo = new SHFILEINFO();
                uint flags = SHGFI_ICON | SHGFI_LARGEICON;
                if (!File.Exists(target) && !Directory.Exists(target)) flags |= SHGFI_USEFILEATTRIBUTES;

                IntPtr res = SHGetFileInfo(target, 0, ref shinfo, (uint)Marshal.SizeOf(shinfo), flags);
                if (res != IntPtr.Zero && shinfo.hIcon != IntPtr.Zero)
                {
                    try
                    {
                        BitmapSource bmp = Imaging.CreateBitmapSourceFromHIcon(shinfo.hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                        bmp.Freeze();
                        IconCache[target] = bmp;
                        return bmp;
                    }
                    finally { DestroyIcon(shinfo.hIcon); }
                }
            }
            catch { }
            return null;
        }

        public static Icon CreateTrayIcon()
        {
            try
            {
                string icoPath = IOPath.Combine(AppDomain.CurrentDomain.BaseDirectory, "Super Folders.ico");
                if (File.Exists(icoPath)) return new Icon(icoPath, 32, 32);
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                Icon extracted = Icon.ExtractAssociatedIcon(exePath);
                if (extracted != null) return extracted;
            }
            catch { }

            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(System.Drawing.Color.Transparent);
                using (SolidBrush b = new SolidBrush(System.Drawing.Color.FromArgb(245, 22, 32, 58))) g.FillEllipse(b, 2, 2, 28, 28);
            }
            IntPtr hIcon = bmp.GetHicon();
            try { return (Icon)Icon.FromHandle(hIcon).Clone(); }
            finally { DestroyIcon(hIcon); bmp.Dispose(); }
        }
    }

    // ==================== CLEAN DESKTOP VAULT (INSTANT REFRESH, HUMAN-READABLE NAME + APP ICON) ====================

    public static class DesktopVault
    {
        private const int SHCNE_DELETE = 0x00000004;
        private const int SHCNE_RMDIR = 0x00000010;
        private const int SHCNE_UPDATEDIR = 0x00001000;
        private const uint SHCNF_PATHW = 0x0005;
        private const uint SHCNF_FLUSH = 0x1000;

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern void SHChangeNotify(int wEventId, uint uFlags, string dwItem1, IntPtr dwItem2);

        public static string DesktopDir { get { return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory); } }
        public static string CommonDesktopDir { get { return Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory); } }

        // Single visible container folder on Desktop: C:\Users\<User>\Desktop\SFolders\<НазваниеПапки>\
        public static string VaultRoot { get { return IOPath.Combine(DesktopDir, "SFolders"); } }
        private static string LegacyVaultRoot0 { get { return IOPath.Combine(DesktopDir, "GlassFolders"); } }
        private static string LegacyVaultRoot1 { get { return IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".GlassFoldersVault"); } }
        private static string LegacyVaultRoot2 { get { return IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Super Folders"); } }
        private static string LegacyVaultRoot3 { get { return IOPath.Combine(DesktopDir, "Super Folders"); } }

        public static string SanitizeFolderName(string name)
        {
            string s = (name ?? "SFolder").Trim();
            foreach (char c in IOPath.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            s = s.Trim('.', ' ');
            return string.IsNullOrEmpty(s) ? "SFolder" : s;
        }

        public static string GetFolderStorageDir(FolderData folder)
        {
            List<FolderData> all = (AppController.Instance != null && AppController.Instance.Config != null) ? AppController.Instance.Config.Folders : null;
            return GetFolderStorageDir(folder, all);
        }

        public static string GetFolderStorageDir(FolderData folder, List<FolderData> allFolders)
        {
            return GetFolderStorageDirInternal(folder, allFolders, new HashSet<string>());
        }

        private static string GetFolderStorageDirInternal(FolderData folder, List<FolderData> allFolders, HashSet<string> visited)
        {
            if (folder == null) return VaultRoot;
            if (string.IsNullOrWhiteSpace(folder.StorageFolderName))
            {
                string candidate = SanitizeFolderName(folder.Name);
                if (allFolders != null)
                {
                    bool taken = false;
                    foreach (FolderData other in allFolders)
                    {
                        if (other == folder || other.Id == folder.Id) continue;
                        if ((other.ParentFolderId ?? "") != (folder.ParentFolderId ?? "")) continue;
                        string otherSt = !string.IsNullOrWhiteSpace(other.StorageFolderName) ? other.StorageFolderName : SanitizeFolderName(other.Name);
                        if (string.Equals(otherSt, candidate, StringComparison.OrdinalIgnoreCase)) { taken = true; break; }
                    }
                    if (taken) candidate = candidate + "_" + folder.Id;
                }
                folder.StorageFolderName = candidate;
            }

            if (folder.IsNested && !string.IsNullOrEmpty(folder.ParentFolderId) && allFolders != null && !visited.Contains(folder.Id))
            {
                visited.Add(folder.Id);
                FolderData parent = allFolders.FirstOrDefault(p => p.Id == folder.ParentFolderId);
                if (parent != null)
                {
                    return IOPath.Combine(GetFolderStorageDirInternal(parent, allFolders, visited), folder.StorageFolderName);
                }
            }
            return IOPath.Combine(VaultRoot, folder.StorageFolderName);
        }

        public static void UpdateDescendantTargetsPrefix(FolderData rootFolder, string oldDir, string newDir, List<FolderData> allFolders)
        {
            if (rootFolder == null || string.IsNullOrWhiteSpace(oldDir) || string.IsNullOrWhiteSpace(newDir)) return;
            string oldP = oldDir.TrimEnd('\\') + "\\";
            string newP = newDir.TrimEnd('\\') + "\\";
            UpdateDescendantTargetsPrefixInternal(rootFolder, oldP, newP, allFolders, new HashSet<string>());
        }

        private static void UpdateDescendantTargetsPrefixInternal(FolderData folder, string oldPrefix, string newPrefix, List<FolderData> allFolders, HashSet<string> visited)
        {
            if (folder == null || visited.Contains(folder.Id)) return;
            visited.Add(folder.Id);
            if (folder.Items != null)
            {
                foreach (AppEntry item in folder.Items)
                {
                    if (item.IsSubFolder && !string.IsNullOrEmpty(item.SubFolderId) && allFolders != null)
                    {
                        FolderData child = allFolders.FirstOrDefault(x => x.Id == item.SubFolderId);
                        if (child != null) UpdateDescendantTargetsPrefixInternal(child, oldPrefix, newPrefix, allFolders, visited);
                    }
                    else if (!item.IsUrl && !string.IsNullOrWhiteSpace(item.Target) && item.Target.StartsWith(oldPrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        item.Target = newPrefix + item.Target.Substring(oldPrefix.Length);
                    }
                }
            }
        }

        public static void RelocateFolderTreeOnDisk(FolderData folder, string oldDir, List<FolderData> allFolders)
        {
            if (folder == null) return;
            try
            {
                EnsureVaultRootExists();
                string newDir = GetFolderStorageDir(folder, allFolders);
                string cleanOld = string.IsNullOrWhiteSpace(oldDir) ? "" : oldDir.TrimEnd('\\');
                string cleanNew = newDir.TrimEnd('\\');

                if (string.Equals(cleanOld, cleanNew, StringComparison.OrdinalIgnoreCase))
                {
                    if (!Directory.Exists(cleanNew)) Directory.CreateDirectory(cleanNew);
                    ApplyCustomFolderIcon(cleanNew);
                    return;
                }

                string parentOfNew = IOPath.GetDirectoryName(cleanNew);
                if (!string.IsNullOrEmpty(parentOfNew) && !Directory.Exists(parentOfNew))
                {
                    Directory.CreateDirectory(parentOfNew);
                }

                if (!string.IsNullOrEmpty(cleanOld) && Directory.Exists(cleanOld))
                {
                    if (Directory.Exists(cleanNew))
                    {
                        string uniqueNew = GetUniquePath(parentOfNew ?? VaultRoot, folder.StorageFolderName, true);
                        folder.StorageFolderName = IOPath.GetFileName(uniqueNew.TrimEnd('\\'));
                        cleanNew = uniqueNew.TrimEnd('\\');
                    }
                    try { File.SetAttributes(cleanOld, FileAttributes.Normal); } catch { }
                    if (MoveFileOrDirRobust(cleanOld, cleanNew, true))
                    {
                        ApplyCustomFolderIcon(cleanNew);
                        UpdateDescendantTargetsPrefix(folder, cleanOld, cleanNew, allFolders);
                    }
                }
                else
                {
                    if (!Directory.Exists(cleanNew)) Directory.CreateDirectory(cleanNew);
                    ApplyCustomFolderIcon(cleanNew);
                }
            }
            catch { }
        }

        private static void ApplyCustomFolderIcon(string dirPath)
        {
            try
            {
                if (string.Equals(dirPath.TrimEnd('\\'), DesktopDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return;
                string icoPath = IOPath.Combine(AppDomain.CurrentDomain.BaseDirectory, "Super Folders.ico");
                if (File.Exists(icoPath))
                {
                    string iniPath = IOPath.Combine(dirPath, "desktop.ini");
                    if (File.Exists(iniPath)) File.SetAttributes(iniPath, FileAttributes.Normal);
                    File.WriteAllText(iniPath, "[.ShellClassInfo]\r\nIconResource=" + icoPath + ",0\r\n", Encoding.Unicode);
                    File.SetAttributes(iniPath, FileAttributes.Hidden | FileAttributes.System);
                }
                // Keep SFolders and subfolders 100% visible in Explorer & on Desktop (ReadOnly enables desktop.ini custom icon!)
                File.SetAttributes(dirPath, FileAttributes.Directory | FileAttributes.ReadOnly);
            }
            catch { }
        }

        public static void EnsureVaultRootExists()
        {
            try
            {
                if (!Directory.Exists(VaultRoot))
                {
                    Directory.CreateDirectory(VaultRoot);
                    ApplyCustomFolderIcon(VaultRoot);
                }
            }
            catch { }
        }

        public static void PinVaultToQuickAccessOnce()
        {
            try
            {
                string marker = IOPath.Combine(AppDomain.CurrentDomain.BaseDirectory, ".qa_pinned");
                if (File.Exists(marker)) return;
                EnsureVaultRootExists();
                Thread t = new Thread(delegate()
                {
                    try
                    {
                        Type shellType = Type.GetTypeFromProgID("Shell.Application");
                        if (shellType == null) return;
                        object shell = Activator.CreateInstance(shellType);
                        object ns = shellType.InvokeMember("Namespace", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { VaultRoot });
                        if (ns != null)
                        {
                            object self = ns.GetType().InvokeMember("Self", System.Reflection.BindingFlags.GetProperty, null, ns, null);
                            if (self != null)
                            {
                                self.GetType().InvokeMember("InvokeVerb", System.Reflection.BindingFlags.InvokeMethod, null, self, new object[] { "pintohome" });
                                try { File.WriteAllText(marker, "1"); } catch { }
                            }
                        }
                    }
                    catch { }
                });
                t.SetApartmentState(ApartmentState.STA);
                t.IsBackground = true;
                t.Start();
            }
            catch { }
        }

        public static void UnpinVaultFromQuickAccess()
        {
            try
            {
                string marker = IOPath.Combine(AppDomain.CurrentDomain.BaseDirectory, ".qa_pinned");
                if (File.Exists(marker)) { try { File.Delete(marker); } catch { } }
                if (!Directory.Exists(VaultRoot)) return;
                Thread t = new Thread(delegate()
                {
                    try
                    {
                        Type shellType = Type.GetTypeFromProgID("Shell.Application");
                        if (shellType == null) return;
                        object shell = Activator.CreateInstance(shellType);
                        object ns = shellType.InvokeMember("Namespace", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { VaultRoot });
                        if (ns != null)
                        {
                            object self = ns.GetType().InvokeMember("Self", System.Reflection.BindingFlags.GetProperty, null, ns, null);
                            if (self != null)
                            {
                                self.GetType().InvokeMember("InvokeVerb", System.Reflection.BindingFlags.InvokeMethod, null, self, new object[] { "unpinfromhome" });
                            }
                        }
                    }
                    catch { }
                });
                t.SetApartmentState(ApartmentState.STA);
                t.IsBackground = true;
                t.Start();
                t.Join(1200);
            }
            catch { }
        }

        public static string EnsureFolderDirExists(FolderData folder)
        {
            EnsureVaultRootExists();
            string dir = GetFolderStorageDir(folder);
            try
            {
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                ApplyCustomFolderIcon(dir);
            }
            catch { }
            return dir;
        }

        public static bool MoveFolderToVault(string srcDir, string dstDir)
        {
            if (string.IsNullOrWhiteSpace(srcDir) || string.IsNullOrWhiteSpace(dstDir)) return false;
            try
            {
                EnsureVaultRootExists();
                string cleanSrc = srcDir.TrimEnd('\\');
                string cleanDst = dstDir.TrimEnd('\\');
                if (!Directory.Exists(cleanSrc)) return false;
                if (string.Equals(cleanSrc, cleanDst, StringComparison.OrdinalIgnoreCase)) return true;
                if (MoveFileOrDirRobust(cleanSrc, cleanDst, true))
                {
                    ApplyCustomFolderIcon(cleanDst);
                    return true;
                }
            }
            catch { }
            return false;
        }

        public static bool MigrateDesktopSuperFoldersToVault(List<FolderData> folders)
        {
            if (folders == null || folders.Count == 0) return false;
            bool migratedAny = false;
            try
            {
                // Process top-level folders first, then nested folders by depth so parent folders exist before children move in!
                List<FolderData> ordered = new List<FolderData>(folders);
                ordered.Sort(delegate(FolderData a, FolderData b)
                {
                    int da = 0, db = 0;
                    string pa = a.ParentFolderId; int ga = 0;
                    while (!string.IsNullOrEmpty(pa) && ga++ < 20) { da++; FolderData p = folders.FirstOrDefault(x => x.Id == pa); pa = p != null ? p.ParentFolderId : null; }
                    string pb = b.ParentFolderId; int gb = 0;
                    while (!string.IsNullOrEmpty(pb) && gb++ < 20) { db++; FolderData p = folders.FirstOrDefault(x => x.Id == pb); pb = p != null ? p.ParentFolderId : null; }
                    return da.CompareTo(db);
                });

                foreach (FolderData f in ordered)
                {
                    if (f == null || string.IsNullOrWhiteSpace(f.StorageFolderName)) continue;
                    string newVaultDir = GetFolderStorageDir(f, folders);
                    string[] candidateOlds = new string[] {
                        IOPath.Combine(VaultRoot, f.StorageFolderName),
                        IOPath.Combine(LegacyVaultRoot3, f.StorageFolderName),
                        IOPath.Combine(DesktopDir, f.StorageFolderName),
                        IOPath.Combine(LegacyVaultRoot2, f.StorageFolderName)
                    };
                    string oldDeskDir = null;
                    foreach (string cand in candidateOlds)
                    {
                        if (Directory.Exists(cand) && !string.Equals(cand.TrimEnd('\\'), newVaultDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                        {
                            oldDeskDir = cand;
                            break;
                        }
                    }
                    if (oldDeskDir == null) continue;
                    string parentOfNew = IOPath.GetDirectoryName(newVaultDir.TrimEnd('\\'));
                    if (!string.IsNullOrEmpty(parentOfNew) && !Directory.Exists(parentOfNew)) Directory.CreateDirectory(parentOfNew);
                    if (string.Equals(oldDeskDir.TrimEnd('\\'), newVaultDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) continue;

                    EnsureVaultRootExists();
                    bool movedOk = false;
                    if (!Directory.Exists(newVaultDir))
                    {
                        movedOk = MoveFileOrDirRobust(oldDeskDir, newVaultDir, true);
                    }
                    else
                    {
                        try
                        {
                            bool contentsMoved = true;
                            foreach (string file in Directory.GetFiles(oldDeskDir))
                            {
                                if (string.Equals(IOPath.GetFileName(file), "desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                                if (!MoveFileOrDirRobust(file, GetUniquePath(newVaultDir, IOPath.GetFileName(file), false), false))
                                    contentsMoved = false;
                            }
                            foreach (string sub in Directory.GetDirectories(oldDeskDir))
                            {
                                if (!MoveFileOrDirRobust(sub, GetUniquePath(newVaultDir, IOPath.GetFileName(sub.TrimEnd('\\')), true), true))
                                    contentsMoved = false;
                            }

                            // Commit the migration only when every item has moved and the old directory is empty.
                            if (contentsMoved)
                            {
                                string ini = IOPath.Combine(oldDeskDir, "desktop.ini");
                                if (File.Exists(ini))
                                {
                                    try { File.SetAttributes(ini, FileAttributes.Normal); File.Delete(ini); }
                                    catch { contentsMoved = false; }
                                }
                                if (contentsMoved && Directory.GetFileSystemEntries(oldDeskDir).Length == 0)
                                {
                                    File.SetAttributes(oldDeskDir, FileAttributes.Normal);
                                    Directory.Delete(oldDeskDir, false);
                                    movedOk = true;
                                }
                            }
                        }
                        catch { }
                    }

                    if (movedOk)
                    {
                        ApplyCustomFolderIcon(newVaultDir);
                        UpdateDescendantTargetsPrefix(f, oldDeskDir, newVaultDir, folders);
                        NotifyDesktopInstant(oldDeskDir, true);
                        migratedAny = true;
                    }
                }
                if (Directory.Exists(LegacyVaultRoot3))
                {
                    try
                    {
                        string oldIni = IOPath.Combine(LegacyVaultRoot3, "desktop.ini");
                        int entries = Directory.GetFileSystemEntries(LegacyVaultRoot3).Length;
                        if (entries == 0 || (entries == 1 && File.Exists(oldIni)))
                        {
                            if (File.Exists(oldIni)) { File.SetAttributes(oldIni, FileAttributes.Normal); File.Delete(oldIni); }
                            File.SetAttributes(LegacyVaultRoot3, FileAttributes.Normal);
                            if (Directory.GetFileSystemEntries(LegacyVaultRoot3).Length == 0)
                            {
                                Directory.Delete(LegacyVaultRoot3, false);
                                NotifyDesktopInstant(LegacyVaultRoot3, true);
                            }
                        }
                    }
                    catch { }
                }
            }
            catch { }
            return migratedAny;
        }

        public static string ConvertFolderTreeToNormalOnDisk(FolderData folder, string targetParentDir, List<FolderData> allFolders)
        {
            if (folder == null) return null;
            string finalDir = null;
            try
            {
                string alreadyInside = (!string.IsNullOrEmpty(targetParentDir) && !string.IsNullOrWhiteSpace(folder.StorageFolderName))
                    ? IOPath.Combine(targetParentDir, folder.StorageFolderName) : null;
                string curDir = (!string.IsNullOrEmpty(alreadyInside) && Directory.Exists(alreadyInside))
                    ? alreadyInside : GetFolderStorageDir(folder, allFolders);
                if (!Directory.Exists(curDir)) Directory.CreateDirectory(curDir);
                string iniPath = IOPath.Combine(curDir, "desktop.ini");
                if (File.Exists(iniPath))
                {
                    try { File.SetAttributes(iniPath, FileAttributes.Normal); File.Delete(iniPath); } catch { }
                }
                File.SetAttributes(curDir, FileAttributes.Normal);

                finalDir = curDir;
                string destParent = string.IsNullOrEmpty(targetParentDir) ? DesktopDir : targetParentDir;
                string desiredName = SanitizeFolderName(folder.Name);
                string dst = GetUniquePath(destParent, desiredName, true);
                if (!string.Equals(curDir.TrimEnd('\\'), dst.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                {
                    if (MoveFileOrDirRobust(curDir, dst, true)) finalDir = dst;
                }

                // Recursively move every nested child Super Folder INSIDE finalDir as a normal subfolder!
                if (folder.Items != null && allFolders != null)
                {
                    foreach (AppEntry it in new List<AppEntry>(folder.Items))
                    {
                        if (it.IsSubFolder && !string.IsNullOrEmpty(it.SubFolderId))
                        {
                            FolderData child = allFolders.FirstOrDefault(x => x.Id == it.SubFolderId);
                            if (child != null)
                            {
                                ConvertFolderTreeToNormalOnDisk(child, finalDir, allFolders);
                            }
                        }
                    }
                }
            }
            catch { }
            return finalDir;
        }

        public static bool UnhideFolderAsNormalDesktopFolder(FolderData folder)
        {
            if (folder == null) return false;
            try
            {
                string dir = GetFolderStorageDir(folder);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string iniPath = IOPath.Combine(dir, "desktop.ini");
                if (File.Exists(iniPath))
                {
                    try { File.SetAttributes(iniPath, FileAttributes.Normal); File.Delete(iniPath); } catch { }
                }
                File.SetAttributes(dir, FileAttributes.Normal);
                NotifyDesktopInstant(null, false);
                return true;
            }
            catch { return false; }
        }

        private static void CopyDirectoryRecursive(string src, string dst)
        {
            Directory.CreateDirectory(dst);
            foreach (string file in Directory.GetFiles(src))
            {
                File.Copy(file, IOPath.Combine(dst, IOPath.GetFileName(file)), true);
            }
            foreach (string sub in Directory.GetDirectories(src))
            {
                CopyDirectoryRecursive(sub, IOPath.Combine(dst, IOPath.GetFileName(sub)));
            }
        }

        private static bool MoveFileOrDirRobust(string src, string dst, bool isDir)
        {
            try
            {
                if (isDir) Directory.Move(src, dst);
                else File.Move(src, dst);
                return true;
            }
            catch (IOException)
            {
                // Cross-drive move fallback (e.g. D:\ -> C:\Desktop\Folder)
                try
                {
                    if (isDir)
                    {
                        CopyDirectoryRecursive(src, dst);
                        Directory.Delete(src, true);
                    }
                    else
                    {
                        File.Copy(src, dst, true);
                        File.Delete(src);
                    }
                    return true;
                }
                catch { return TryElevatedMove(src, dst); }
            }
            catch (UnauthorizedAccessException)
            {
                return TryElevatedMove(src, dst);
            }
            catch { return false; }
        }

        public static void NotifyDesktopInstant(string removedPath, bool isDir)
        {
            try
            {
                if (!string.IsNullOrEmpty(removedPath))
                {
                    SHChangeNotify(isDir ? SHCNE_RMDIR : SHCNE_DELETE, SHCNF_PATHW | SHCNF_FLUSH, removedPath, IntPtr.Zero);
                }
                SHChangeNotify(SHCNE_UPDATEDIR, SHCNF_PATHW | SHCNF_FLUSH, DesktopDir, IntPtr.Zero);
            }
            catch { }
        }

        public static void RenameFolderStorage(FolderData folder, string oldName, string newName)
        {
            if (folder == null) return;
            try
            {
                string oldDir = GetFolderStorageDir(folder);
                string parentDir = IOPath.GetDirectoryName(oldDir.TrimEnd('\\')) ?? VaultRoot;
                string oldStorage = !string.IsNullOrWhiteSpace(folder.StorageFolderName) ? folder.StorageFolderName : SanitizeFolderName(oldName);
                string newStorage = SanitizeFolderName(newName);
                string newDir = IOPath.Combine(parentDir, newStorage);

                if (string.Equals(oldDir, newDir, StringComparison.OrdinalIgnoreCase))
                {
                    folder.StorageFolderName = newStorage;
                    return;
                }

                // If target directory already exists on disk, NEVER merge or orphan!
                if (Directory.Exists(newDir))
                {
                    if (Directory.Exists(oldDir))
                    {
                        folder.StorageFolderName = oldStorage;
                        return;
                    }
                    newStorage = newStorage + "_" + folder.Id;
                    newDir = IOPath.Combine(parentDir, newStorage);
                }

                if (!Directory.Exists(oldDir))
                {
                    folder.StorageFolderName = newStorage;
                    return;
                }

                // Clear ReadOnly/System before move so Windows never blocks Directory.Move!
                try { File.SetAttributes(oldDir, FileAttributes.Normal); } catch { }
                Directory.Move(oldDir, newDir);
                folder.StorageFolderName = newStorage;
                ApplyCustomFolderIcon(newDir);

                List<FolderData> allF = (AppController.Instance != null && AppController.Instance.Config != null) ? AppController.Instance.Config.Folders : null;
                UpdateDescendantTargetsPrefix(folder, oldDir, newDir, allF);
            }
            catch
            {
                // Move failed (e.g. file locked by another app) — keep folder.StorageFolderName on oldDir so zero files are ever lost!
            }
        }

        public static bool IsOnAnyDesktop(string fullPath)
        {
            try
            {
                string clean = IOPath.GetFullPath(fullPath).TrimEnd('\\');
                string parent = IOPath.GetDirectoryName(clean);
                if (parent == null) return false;
                string p = parent.TrimEnd('\\');
                string userDesk = IOPath.GetFullPath(DesktopDir).TrimEnd('\\');
                string pubDesk = IOPath.GetFullPath(CommonDesktopDir).TrimEnd('\\');
                return string.Equals(p, userDesk, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(p, pubDesk, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private static bool TryElevatedMove(string src, string dst)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", string.Format("/c move /y \"{0}\" \"{1}\"", src, dst));
                psi.Verb = "runas";
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.CreateNoWindow = true;
                psi.UseShellExecute = true;
                Process proc = Process.Start(psi);
                if (proc != null)
                {
                    proc.WaitForExit(10000);
                    return File.Exists(dst) || Directory.Exists(dst);
                }
            }
            catch { }
            return false;
        }

        public static AppEntry IngestPath(FolderData folder, string sourcePath)
        {
            string cleanSource = sourcePath.TrimEnd('\\');
            bool isDir = Directory.Exists(cleanSource);
            bool isFile = File.Exists(cleanSource);
            if (!isDir && !isFile) return null;

            // Never allow dropping a GlassFolder's own Desktop storage directory into itself
            string fullSrc = IOPath.GetFullPath(cleanSource).TrimEnd('\\');
            string ownDir = IOPath.GetFullPath(GetFolderStorageDir(folder)).TrimEnd('\\');
            if (string.Equals(fullSrc, ownDir, StringComparison.OrdinalIgnoreCase)) return null;
            if (isDir && ownDir.StartsWith(fullSrc + "\\", StringComparison.OrdinalIgnoreCase)) return null;

            string rawName = IOPath.GetFileName(cleanSource);
            foreach (AppEntry existing in folder.Items)
            {
                if (string.Equals((existing.Target ?? "").TrimEnd('\\'), cleanSource, StringComparison.OrdinalIgnoreCase)) return null;
            }

            string displayName = isDir ? rawName : IOPath.GetFileNameWithoutExtension(cleanSource);
            if (string.IsNullOrEmpty(displayName)) displayName = rawName;

            string origDir = "";
            try { origDir = IOPath.GetDirectoryName(IOPath.GetFullPath(cleanSource)) ?? ""; } catch { }

            AppEntry entry = new AppEntry
            {
                Name = displayName,
                Target = cleanSource,
                IsUrl = false,
                IsDirectory = isDir,
                StoredInVault = false,
                OriginalDir = origDir
            };

            bool fromDesk = IsOnAnyDesktop(cleanSource);
            if (fromDesk)
            {
                try
                {
                    Dictionary<string, System.Drawing.Point> snap = Win32Native.SnapshotDesktopRawPositions();
                    System.Drawing.Point origPt;
                    if (snap.TryGetValue(displayName, out origPt) || snap.TryGetValue(rawName, out origPt))
                    {
                        entry.OrigDesktopX = origPt.X;
                        entry.OrigDesktopY = origPt.Y;
                        entry.HasOrigDesktopPos = true;
                    }
                }
                catch { }
            }

            try
            {
                string folderVault = EnsureFolderDirExists(folder);
                string cleanVault = IOPath.GetFullPath(folderVault).TrimEnd('\\');
                // Don't move if already inside this exact folder!
                if (string.Equals((origDir ?? "").TrimEnd('\\'), cleanVault, StringComparison.OrdinalIgnoreCase))
                {
                    entry.Target = cleanSource;
                    entry.StoredInVault = true;
                    return entry;
                }

                // If dragged from ANOTHER Super Folder, remove it from that source Super Folder cleanly!
                if (AppController.Instance != null && AppController.Instance.Config != null)
                {
                    foreach (FolderData otherF in AppController.Instance.Config.Folders)
                    {
                        if (otherF.Id == folder.Id) continue;
                        string otherDir = IOPath.GetFullPath(GetFolderStorageDir(otherF)).TrimEnd('\\');
                        if (string.Equals((origDir ?? "").TrimEnd('\\'), otherDir, StringComparison.OrdinalIgnoreCase))
                        {
                            for (int oi = otherF.Items.Count - 1; oi >= 0; oi--)
                            {
                                if (string.Equals((otherF.Items[oi].Target ?? "").TrimEnd('\\'), cleanSource, StringComparison.OrdinalIgnoreCase))
                                {
                                    otherF.Items.RemoveAt(oi);
                                }
                            }
                            AppController.Instance.RefreshTileById(otherF.Id);
                            AppController.Instance.RefreshOpenPopupById(otherF.Id);
                        }
                    }
                }

                string dest = GetUniquePath(folderVault, rawName, isDir);
                bool moved = MoveFileOrDirRobust(cleanSource, dest, isDir);
                if (moved)
                {
                    entry.Target = dest;
                    entry.StoredInVault = true;
                    if (fromDesk) NotifyDesktopInstant(cleanSource, isDir);
                    else if (!string.IsNullOrEmpty(origDir) && Directory.Exists(origDir))
                    {
                        try { SHChangeNotify(SHCNE_UPDATEDIR, SHCNF_PATHW | SHCNF_FLUSH, origDir, IntPtr.Zero); } catch { }
                    }
                }
            }
            catch { entry.Target = cleanSource; entry.StoredInVault = false; }

            return entry;
        }

        public static bool MovePathIntoNormalDir(string targetDir, string sourcePath)
        {
            if (string.IsNullOrWhiteSpace(targetDir) || string.IsNullOrWhiteSpace(sourcePath)) return false;
            string cleanTarget = targetDir.TrimEnd('\\');
            string cleanSource = sourcePath.TrimEnd('\\');
            if (!Directory.Exists(cleanTarget)) return false;
            bool isDir = Directory.Exists(cleanSource);
            bool isFile = File.Exists(cleanSource);
            if (!isDir && !isFile) return false;

            string fullTarget = IOPath.GetFullPath(cleanTarget).TrimEnd('\\');
            string fullSrc = IOPath.GetFullPath(cleanSource).TrimEnd('\\');
            if (string.Equals(fullSrc, fullTarget, StringComparison.OrdinalIgnoreCase)) return false;
            if (isDir && fullTarget.StartsWith(fullSrc + "\\", StringComparison.OrdinalIgnoreCase)) return false;

            string origDir = "";
            try { origDir = (IOPath.GetDirectoryName(fullSrc) ?? "").TrimEnd('\\'); } catch { }
            if (string.Equals(origDir, fullTarget, StringComparison.OrdinalIgnoreCase)) return false;

            bool fromDesk = IsOnAnyDesktop(cleanSource);
            string rawName = IOPath.GetFileName(cleanSource);
            if (string.IsNullOrEmpty(rawName)) return false;

            string dest = GetUniquePath(fullTarget, rawName, isDir);
            bool moved = MoveFileOrDirRobust(cleanSource, dest, isDir);
            if (!moved) return false;

            if (AppController.Instance != null && AppController.Instance.Config != null)
            {
                foreach (FolderData otherF in AppController.Instance.Config.Folders)
                {
                    bool removedAny = false;
                    for (int oi = otherF.Items.Count - 1; oi >= 0; oi--)
                    {
                        string itemTarget = (otherF.Items[oi].Target ?? "").TrimEnd('\\');
                        if (!string.IsNullOrEmpty(itemTarget) && string.Equals(itemTarget, cleanSource, StringComparison.OrdinalIgnoreCase))
                        {
                            otherF.Items.RemoveAt(oi);
                            removedAny = true;
                        }
                    }
                    if (removedAny)
                    {
                        AppController.Instance.RefreshTileById(otherF.Id);
                        AppController.Instance.RefreshOpenPopupById(otherF.Id);
                    }
                }
            }

            if (fromDesk) NotifyDesktopInstant(cleanSource, isDir);
            else if (!string.IsNullOrEmpty(origDir) && Directory.Exists(origDir))
            {
                try { SHChangeNotify(SHCNE_UPDATEDIR, SHCNF_PATHW | SHCNF_FLUSH, origDir, IntPtr.Zero); } catch { }
            }
            try { SHChangeNotify(SHCNE_UPDATEDIR, SHCNF_PATHW | SHCNF_FLUSH, fullTarget, IntPtr.Zero); } catch { }
            return true;
        }

        public static void RestoreEntryToDesktop(AppEntry entry)
        {
            if (entry == null || !entry.StoredInVault || string.IsNullOrWhiteSpace(entry.Target)) return;
            try
            {
                string cleanTarget = entry.Target.TrimEnd('\\');
                bool isDir = Directory.Exists(cleanTarget);
                bool isFile = File.Exists(cleanTarget);
                if (!isDir && !isFile)
                {
                    entry.StoredInVault = false;
                    return;
                }

                string dest = GetUniquePath(DesktopDir, IOPath.GetFileName(cleanTarget), isDir);
                if (isDir) Directory.Move(cleanTarget, dest);
                else File.Move(cleanTarget, dest);

                entry.Target = dest;
                entry.StoredInVault = false;
                NotifyDesktopInstant(null, false);
            }
            catch { }
        }

        public static void PermanentlyDeleteVaultEntry(AppEntry entry)
        {
            if (entry == null || !entry.StoredInVault || string.IsNullOrWhiteSpace(entry.Target)) return;
            try
            {
                string cleanTarget = entry.Target.TrimEnd('\\');
                if (Directory.Exists(cleanTarget)) Directory.Delete(cleanTarget, true);
                else if (File.Exists(cleanTarget)) File.Delete(cleanTarget);
            }
            catch { }
        }

        public static void MergeFolderContentsOnDisk(FolderData srcFolder, FolderData dstFolder)
        {
            if (srcFolder == null || dstFolder == null || srcFolder.Id == dstFolder.Id) return;
            try
            {
                if (!Directory.Exists(VaultRoot))
                {
                    Directory.CreateDirectory(VaultRoot);
                    ApplyCustomFolderIcon(VaultRoot);
                }
                string dstDir = GetFolderStorageDir(dstFolder);
                if (!Directory.Exists(dstDir))
                {
                    Directory.CreateDirectory(dstDir);
                    ApplyCustomFolderIcon(dstDir);
                }

                List<AppEntry> itemsCopy = new List<AppEntry>(srcFolder.Items);
                foreach (AppEntry item in itemsCopy)
                {
                    if (item.IsSubFolder)
                    {
                        FolderData childF = AppController.Instance.GetFolderById(item.SubFolderId);
                        if (childF != null)
                        {
                            string oldChildDir = GetFolderStorageDir(childF);
                            childF.ParentFolderId = dstFolder.Id;
                            RelocateFolderTreeOnDisk(childF, oldChildDir, AppController.Instance.Config.Folders);
                        }
                        dstFolder.Items.Add(item);
                        continue;
                    }
                    if (item.IsUrl || !item.StoredInVault)
                    {
                        dstFolder.Items.Add(item);
                        continue;
                    }
                    if (!string.IsNullOrWhiteSpace(item.Target) && (File.Exists(item.Target) || Directory.Exists(item.Target)))
                    {
                        bool isDir = Directory.Exists(item.Target);
                        string fname = IOPath.GetFileName(item.Target.TrimEnd('\\'));
                        string newPath = GetUniquePath(dstDir, fname, isDir);
                        try
                        {
                            if (isDir) Directory.Move(item.Target, newPath);
                            else File.Move(item.Target, newPath);
                            item.Target = newPath;
                            dstFolder.Items.Add(item);
                        }
                        catch
                        {
                            // Keep item with its existing valid path if move was locked so zero files are ever lost
                            dstFolder.Items.Add(item);
                        }
                    }
                }
                srcFolder.Items.Clear();
                CleanEmptyFolderStorage(srcFolder);
            }
            catch { }
        }

        public static void CleanEmptyFolderStorage(FolderData folder)
        {
            try
            {
                string dir = GetFolderStorageDir(folder);
                if (Directory.Exists(dir))
                {
                    string ini = IOPath.Combine(dir, "desktop.ini");
                    if (File.Exists(ini)) { File.SetAttributes(ini, FileAttributes.Normal); File.Delete(ini); }
                    if (Directory.GetFileSystemEntries(dir).Length == 0)
                    {
                        File.SetAttributes(dir, FileAttributes.Normal);
                        Directory.Delete(dir, false);
                    }
                }
            }
            catch { }
        }

        private static void RescueRoot(string rootDir)
        {
            if (!Directory.Exists(rootDir)) return;
            try
            {
                // Rescue each managed directory only after every item has been moved successfully.
                // Never recursively delete a source that may still contain locked or inaccessible files.
                foreach (string sub in Directory.GetDirectories(rootDir))
                {
                    bool allMoved = true;

                    foreach (string file in Directory.GetFiles(sub))
                    {
                        if (string.Equals(IOPath.GetFileName(file), "desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                        try
                        {
                            string destination = GetUniquePath(DesktopDir, IOPath.GetFileName(file), false);
                            File.Move(file, destination);
                        }
                        catch { allMoved = false; }
                    }

                    foreach (string dir in Directory.GetDirectories(sub))
                    {
                        try
                        {
                            string destination = GetUniquePath(DesktopDir, IOPath.GetFileName(dir.TrimEnd('\\')), true);
                            Directory.Move(dir, destination);
                        }
                        catch { allMoved = false; }
                    }

                    if (allMoved)
                    {
                        try
                        {
                            string ini = IOPath.Combine(sub, "desktop.ini");
                            if (File.Exists(ini))
                            {
                                File.SetAttributes(ini, FileAttributes.Normal);
                                File.Delete(ini);
                            }
                            File.SetAttributes(sub, FileAttributes.Normal);
                            if (Directory.GetFileSystemEntries(sub).Length == 0) Directory.Delete(sub, false);
                            else allMoved = false;
                        }
                        catch { allMoved = false; }
                    }
                }

                // Remove the root only when it is truly empty; otherwise leave recoverable data in place.
                try
                {
                    string rootIni = IOPath.Combine(rootDir, "desktop.ini");
                    if (File.Exists(rootIni))
                    {
                        File.SetAttributes(rootIni, FileAttributes.Normal);
                        File.Delete(rootIni);
                    }
                    File.SetAttributes(rootDir, FileAttributes.Normal);
                    if (Directory.GetFileSystemEntries(rootDir).Length == 0) Directory.Delete(rootDir, false);
                }
                catch { }
            }
            catch { }
        }

        public static void RestoreEntireVaultToDesktop()
        {
            Dictionary<string, System.Drawing.Point> beforeSnap = Win32Native.SnapshotDesktopRawPositions();
            Dictionary<string, System.Drawing.Point> prefPos = new Dictionary<string, System.Drawing.Point>(StringComparer.OrdinalIgnoreCase);
            int restoredCount = 0;
            try
            {
                string cfgPath = IOPath.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.xml");
                if (File.Exists(cfgPath))
                {
                    XmlSerializer xs = new XmlSerializer(typeof(AppConfig));
                    using (FileStream fs = File.OpenRead(cfgPath))
                    {
                        AppConfig cfg = xs.Deserialize(fs) as AppConfig;
                        if (cfg != null && cfg.Folders != null)
                        {
                            double dpiX, dpiY;
                            Win32Native.GetDesktopDpiScale(out dpiX, out dpiY);
                            foreach (FolderData f in cfg.Folders)
                            {
                                if (!f.IsNested)
                                {
                                    string finalDir = ConvertFolderTreeToNormalOnDisk(f, null, cfg.Folders);
                                    System.Drawing.Point targetPt = new System.Drawing.Point((int)Math.Round((f.X + 16) * dpiX), (int)Math.Round((f.Y + 8) * dpiY));
                                    if (!string.IsNullOrEmpty(finalDir))
                                    {
                                        string fn = IOPath.GetFileName(finalDir.TrimEnd('\\'));
                                        if (!string.IsNullOrEmpty(fn)) prefPos[fn] = targetPt;
                                    }
                                    if (!string.IsNullOrEmpty(f.Name)) prefPos[f.Name] = targetPt;
                                    restoredCount++;
                                }
                            }
                        }
                    }
                }
            }
            catch { }

            UnpinVaultFromQuickAccess();
            RescueRoot(VaultRoot);
            RescueRoot(LegacyVaultRoot3);
            RescueRoot(LegacyVaultRoot2);
            RescueRoot(LegacyVaultRoot0);
            RescueRoot(LegacyVaultRoot1);
            
            NotifyDesktopInstant(null, false);
            Win32Native.PreserveAndRestoreDesktopIcons(beforeSnap, prefPos, Math.Max(1, restoredCount));
        }

        public static List<string> ListDesktopNormalFolders()
        {
            List<string> result = new List<string>();
            try
            {
                if (Directory.Exists(DesktopDir))
                {
                    foreach (string dir in Directory.GetDirectories(DesktopDir))
                    {
                        try
                        {
                            FileAttributes attr = File.GetAttributes(dir);
                            if ((attr & FileAttributes.Hidden) != 0 || (attr & FileAttributes.System) != 0) continue;
                            if (string.Equals(dir.TrimEnd('\\'), VaultRoot.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) continue;
                            string dName = IOPath.GetFileName(dir.TrimEnd('\\'));
                            bool isManaged = false;
                            if (AppController.Instance != null && AppController.Instance.Config != null && AppController.Instance.Config.Folders != null)
                            {
                                foreach (FolderData mf in AppController.Instance.Config.Folders)
                                {
                                    if (string.Equals(mf.StorageFolderName, dName, StringComparison.OrdinalIgnoreCase) || string.Equals(mf.Name, dName, StringComparison.OrdinalIgnoreCase))
                                    { isManaged = true; break; }
                                }
                            }
                            if (isManaged) continue;
                            result.Add(dir);
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return result;
        }

        public static bool MoveAllContentsIntoNormalDir(string srcDir, string dstDir)
        {
            if (string.IsNullOrWhiteSpace(srcDir) || string.IsNullOrWhiteSpace(dstDir)) return false;
            string cleanSrc = srcDir.TrimEnd('\\');
            string cleanDst = dstDir.TrimEnd('\\');
            if (!Directory.Exists(cleanSrc) || !Directory.Exists(cleanDst)) return false;
            string fullSrc = IOPath.GetFullPath(cleanSrc).TrimEnd('\\');
            string fullDst = IOPath.GetFullPath(cleanDst).TrimEnd('\\');
            if (string.Equals(fullSrc, fullDst, StringComparison.OrdinalIgnoreCase)) return false;
            if (fullDst.StartsWith(fullSrc + "\\", StringComparison.OrdinalIgnoreCase)) return false;

            bool allMoved = true;
            try
            {
                foreach (string file in Directory.GetFiles(fullSrc))
                {
                    if (string.Equals(IOPath.GetFileName(file), "desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!MovePathIntoNormalDir(fullDst, file)) allMoved = false;
                }
                foreach (string sub in Directory.GetDirectories(fullSrc))
                {
                    if (!MovePathIntoNormalDir(fullDst, sub)) allMoved = false;
                }
                if (allMoved)
                {
                    try
                    {
                        string ini = IOPath.Combine(fullSrc, "desktop.ini");
                        if (File.Exists(ini)) { File.SetAttributes(ini, FileAttributes.Normal); File.Delete(ini); }
                        File.SetAttributes(fullSrc, FileAttributes.Normal);
                        if (Directory.GetFileSystemEntries(fullSrc).Length == 0)
                        {
                            Directory.Delete(fullSrc, false);
                            NotifyDesktopInstant(fullSrc, true);
                        }
                    }
                    catch { }
                }
            }
            catch { return false; }
            return true;
        }

        public static bool MoveAllContentsIntoFolder(string oldDesktopDir, FolderData newFolder)
        {
            if (!Directory.Exists(oldDesktopDir) || newFolder == null) return false;
            try
            {
                if (!Directory.Exists(VaultRoot))
                {
                    Directory.CreateDirectory(VaultRoot);
                    ApplyCustomFolderIcon(VaultRoot);
                }
                string destDir = GetFolderStorageDir(newFolder);
                if (!Directory.Exists(destDir))
                {
                    Directory.CreateDirectory(destDir);
                    ApplyCustomFolderIcon(destDir);
                }

                bool allMoved = true;

                foreach (string file in Directory.GetFiles(oldDesktopDir))
                {
                    string fname = IOPath.GetFileName(file);
                    if (string.Equals(fname, "desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                    try
                    {
                        string target = GetUniquePath(destDir, fname, false);
                        File.Move(file, target);
                        string disp = IOPath.GetFileNameWithoutExtension(fname);
                        if (string.IsNullOrEmpty(disp)) disp = fname;
                        newFolder.Items.Add(new AppEntry
                        {
                            Name = disp,
                            Target = target,
                            IsUrl = false,
                            IsDirectory = false,
                            StoredInVault = true,
                            OriginalDir = DesktopDir
                        });
                    }
                    catch { allMoved = false; }
                }

                foreach (string sub in Directory.GetDirectories(oldDesktopDir))
                {
                    string dname = IOPath.GetFileName(sub.TrimEnd('\\'));
                    try
                    {
                        string target = GetUniquePath(destDir, dname, true);
                        Directory.Move(sub, target);
                        newFolder.Items.Add(new AppEntry
                        {
                            Name = dname,
                            Target = target,
                            IsUrl = false,
                            IsDirectory = true,
                            StoredInVault = true,
                            OriginalDir = DesktopDir
                        });
                    }
                    catch { allMoved = false; }
                }

                // Only move the old folder to Recycle Bin if all contents transferred safely!
                if (allMoved)
                {
                    Win32Native.SendToRecycleBin(oldDesktopDir);
                    NotifyDesktopInstant(oldDesktopDir, true);
                }
                return true;
            }
            catch { return false; }
        }

        // Live 2-way sync: removes items deleted/moved out via Explorer and adds new files placed in Explorer!
        public static bool SyncFolderWithDisk(FolderData folder)
        {
            if (folder == null || folder.Items == null) return false;
            bool changed = false;

            // 1. Remove any non-URL item that no longer exists on disk (e.g. moved out in Explorer!)
            for (int i = folder.Items.Count - 1; i >= 0; i--)
            {
                AppEntry it = folder.Items[i];
                if (it.IsSubFolder)
                {
                    if (AppController.Instance != null && AppController.Instance.GetFolderById(it.SubFolderId) == null)
                    {
                        folder.Items.RemoveAt(i);
                        changed = true;
                    }
                }
                else if (!it.IsUrl && !string.IsNullOrWhiteSpace(it.Target))
                {
                    if (!File.Exists(it.Target) && !Directory.Exists(it.Target))
                    {
                        folder.Items.RemoveAt(i);
                        changed = true;
                    }
                }
            }

            // 2. Add any new file/folder dropped directly into this folder via Windows Explorer
            string storageDir = GetFolderStorageDir(folder);
            if (Directory.Exists(storageDir))
            {
                try
                {
                    HashSet<string> childSuperDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    if (AppController.Instance != null && AppController.Instance.Config != null && AppController.Instance.Config.Folders != null)
                    {
                        foreach (AppEntry subIt in folder.Items)
                        {
                            if (subIt.IsSubFolder && !string.IsNullOrEmpty(subIt.SubFolderId))
                            {
                                FolderData cf = AppController.Instance.GetFolderById(subIt.SubFolderId);
                                if (cf != null) childSuperDirs.Add(GetFolderStorageDir(cf).TrimEnd('\\'));
                            }
                        }
                    }
                    foreach (string entryPath in Directory.GetFileSystemEntries(storageDir))
                    {
                        string fname = IOPath.GetFileName(entryPath);
                        if (string.Equals(fname, "desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                        if (childSuperDirs.Contains(entryPath.TrimEnd('\\'))) continue;

                        bool exists = false;
                        foreach (AppEntry existing in folder.Items)
                        {
                            if (string.Equals((existing.Target ?? "").TrimEnd('\\'), entryPath.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                            {
                                exists = true;
                                break;
                            }
                        }
                        if (!exists)
                        {
                            bool isDir = Directory.Exists(entryPath);
                            string disp = isDir ? fname : IOPath.GetFileNameWithoutExtension(entryPath);
                            if (string.IsNullOrEmpty(disp)) disp = fname;
                            folder.Items.Add(new AppEntry
                            {
                                Name = disp,
                                Target = entryPath,
                                IsUrl = false,
                                IsDirectory = isDir,
                                StoredInVault = true
                            });
                            changed = true;
                        }
                    }
                }
                catch { }
            }

            return changed;
        }

        public static string GetUniquePath(string dir, string name, bool isDir)
        {
            string candidate = IOPath.Combine(dir, name);
            if (!File.Exists(candidate) && !Directory.Exists(candidate)) return candidate;
            string baseName = isDir ? name : IOPath.GetFileNameWithoutExtension(name);
            string ext = isDir ? "" : IOPath.GetExtension(name);
            int n = 2;
            while (true)
            {
                candidate = IOPath.Combine(dir, string.Format("{0} ({1}){2}", baseName, n, ext));
                if (!File.Exists(candidate) && !Directory.Exists(candidate)) return candidate;
                n++;
            }
        }
    }

    // ==================== LIQUID GLASS & MODERN UI FACTORY ====================

    public static class StyleUtil
    {
        public static readonly WpfFontFamily AppFont = new WpfFontFamily("Segoe UI Variable Display, Segoe UI Variable Text, Segoe UI");

        public const string GearSvg = "M19.14,12.94c0.04-0.3,0.06-0.61,0.06-0.94c0-0.32-0.02-0.64-0.07-0.94l2.03-1.58c0.18-0.14,0.23-0.41,0.12-0.61l-1.92-3.32c-0.12-0.22-0.37-0.29-0.59-0.22l-2.39,0.96c-0.5-0.38-1.03-0.7-1.62-0.94L14.4,2.81c-0.04-0.24-0.24-0.41-0.48-0.41h-3.84c-0.24,0-0.43,0.17-0.47,0.41L9.25,5.35C8.66,5.59,8.12,5.92,7.63,6.29L5.24,5.33c-0.22-0.08-0.47,0-0.59,0.22L2.74,8.87C2.62,9.08,2.66,9.34,2.86,9.48l2.03,1.58C4.84,11.36,4.8,11.69,4.8,12s0.02,0.64,0.07,0.94l-2.03,1.58c-0.18,0.14-0.23,0.41-0.12,0.61l1.92,3.32c0.12,0.22,0.37,0.29,0.59,0.22l2.39-0.96c0.5,0.38,1.03,0.7,1.62,0.94l0.36,2.54c0.05,0.24,0.24,0.41,0.48,0.41h3.84c0.24,0,0.44-0.17,0.47-0.41l0.36-2.54c0.59-0.24,1.13-0.56,1.62-0.94l2.39,0.96c0.22,0.08,0.47,0,0.59-0.22l1.92-3.32c0.12-0.22,0.07-0.47-0.12-0.61L19.14,12.94z M12,15.6c-1.98,0-3.6-1.62-3.6-3.6s1.62-3.6,3.6-3.6s3.6,1.62,3.6,3.6S13.98,15.6,12,15.6z";
        public const string CloseSvg = "M19,6.41L17.59,5L12,10.59L6.41,5L5,6.41L10.59,12L5,17.59L6.41,19L12,13.41L17.59,19L19,17.59L13.41,12L19,6.41Z";
        public const string MinSvg = "M19,13H5V11H19V13Z";
        public const string MaxSvg = "M4,4H20V20H4V4M6,6V18H18V6H6Z";
        public const string SortSvg = "M3,18H9V16H3V18M3,6V8H21V6H3M3,13H15V11H3V13Z";

        public static readonly string[] CompactPalette = new string[]
        {
            "#111625", "#F8FAFC", "#3B82F6", "#38BDF8", "#A855F7",
            "#EC4899", "#EF4444", "#FB923C", "#FACC15", "#22C55E"
        };

        // Themes NEVER touch corner radius or shape! Ordered in 2 clean rainbow columns
        public static readonly List<ThemePreset> Themes = new List<ThemePreset>()
        {
            new ThemePreset { Id = "win11", Name = "Стиль Windows 11", Desc = "Тёмно-серый без стекла", BgHex = "#222428", PopupBgHex = "#26282D", BgTransparencyPct = 22, PopupTransparencyPct = 16, AccentHex = "#64748B", TextHex = "#FFFFFF", DisableLiquidGlass = true },
            new ThemePreset { Id = "win11Light", Name = "Windows 11 Светлая", Desc = "Светлый без стекла", BgHex = "#F1F3F6", PopupBgHex = "#F7F8FA", BgTransparencyPct = 20, PopupTransparencyPct = 15, AccentHex = "#8E8E93", TextHex = "#1A1A1A", DisableLiquidGlass = true },
            new ThemePreset { Id = "obsidian", Name = "Liquid Obsidian", Desc = "Тёмное стекло, белая рамка", BgHex = "#10131C", PopupBgHex = "#131722", BgTransparencyPct = 30, PopupTransparencyPct = 20, AccentHex = "#FFFFFF", TextHex = "#F8FAFC", DisableLiquidGlass = false },
            new ThemePreset { Id = "frostedLight", Name = "Crystal Light", Desc = "Объёмное светлое стекло", BgHex = "#E4EBF5", PopupBgHex = "#EDF2F9", BgTransparencyPct = 58, PopupTransparencyPct = 40, AccentHex = "#475569", TextHex = "#0F172A", DisableLiquidGlass = false },
            new ThemePreset { Id = "crimsonGlass", Name = "Crimson Glass", Desc = "Красное стекло", BgHex = "#260E14", PopupBgHex = "#2D1118", BgTransparencyPct = 30, PopupTransparencyPct = 20, AccentHex = "#EF4444", TextHex = "#FEF2F2", DisableLiquidGlass = false },
            new ThemePreset { Id = "orangeGlass", Name = "Amber Orange", Desc = "Оранжевое стекло", BgHex = "#26160B", PopupBgHex = "#2E1B0E", BgTransparencyPct = 30, PopupTransparencyPct = 20, AccentHex = "#FB923C", TextHex = "#FFF7ED", DisableLiquidGlass = false },
            new ThemePreset { Id = "goldenAmber", Name = "Golden Glass", Desc = "Жёлтое стекло", BgHex = "#211B0C", PopupBgHex = "#261F0E", BgTransparencyPct = 30, PopupTransparencyPct = 20, AccentHex = "#FACC15", TextHex = "#FEFCE8", DisableLiquidGlass = false },
            new ThemePreset { Id = "emeraldGlass", Name = "Emerald Liquid", Desc = "Зелёное стекло", BgHex = "#0A201B", PopupBgHex = "#0D2620", BgTransparencyPct = 30, PopupTransparencyPct = 20, AccentHex = "#4ADE80", TextHex = "#ECFDF5", DisableLiquidGlass = false },
            new ThemePreset { Id = "minimalClear", Name = "Pure Water", Desc = "Синее стекло", BgHex = "#0F172A", PopupBgHex = "#0F172A", BgTransparencyPct = 65, PopupTransparencyPct = 35, AccentHex = "#60A5FA", TextHex = "#FFFFFF", DisableLiquidGlass = false },
            new ThemePreset { Id = "cyberNeon", Name = "Cyber Violet", Desc = "Фиолетовое стекло", BgHex = "#120B24", PopupBgHex = "#160E2C", BgTransparencyPct = 25, PopupTransparencyPct = 15, AccentHex = "#C084FC", TextHex = "#F5F3FF", DisableLiquidGlass = false }
        };

        public static double TransparencyToAlpha(int transparencyPct)
        {
            int clamped = Math.Max(0, Math.Min(100, transparencyPct));
            return 1.0 - (clamped / 100.0) * 0.92;
        }

        public static int ComputeClosedWidth(int cols, int cellPx)
        {
            return Math.Max(50, Math.Min(250, cols * cellPx + 12));
        }

        public static int ComputeClosedHeight(int rows, int cellPx)
        {
            return Math.Max(50, Math.Min(250, rows * cellPx + 12));
        }

        public static int ComputeOpenWidth(int cols, int iconSize)
        {
            int cardW = iconSize + 44;
            return Math.Max(220, Math.Min(780, cols * cardW + 44));
        }

        public static int ComputeOpenHeight(int rows, int iconSize)
        {
            int cardH = iconSize + 52;
            return Math.Max(170, Math.Min(640, rows * cardH + 88));
        }

        private static Style _modernSliderStyle;

        public static void RegisterGlobalModernScrollBarStyle()
        {
            string xaml =
                "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>" +
                "<Setter Property='Width' Value='7'/>" +
                "<Setter Property='MinWidth' Value='7'/>" +
                "<Setter Property='Background' Value='Transparent'/>" +
                "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>" +
                "<Grid Background='Transparent' Margin='1,4,1,4'>" +
                "<Track x:Name='PART_Track' IsDirectionReversed='True'>" +
                "<Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/></Track.DecreaseRepeatButton>" +
                "<Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/></Track.IncreaseRepeatButton>" +
                "<Track.Thumb><Thumb Cursor='Hand'>" +
                "<Thumb.Template><ControlTemplate TargetType='Thumb'>" +
                "<Border x:Name='bar' CornerRadius='3.5' Background='#5594A3B8'/>" +
                "<ControlTemplate.Triggers>" +
                "<Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bar' Property='Background' Value='#AA60A5FA'/></Trigger>" +
                "<Trigger Property='IsDragging' Value='True'><Setter TargetName='bar' Property='Background' Value='#EE60A5FA'/></Trigger>" +
                "</ControlTemplate.Triggers>" +
                "</ControlTemplate></Thumb.Template></Thumb></Track.Thumb>" +
                "</Track></Grid></ControlTemplate></Setter.Value></Setter></Style>";
            WpfApplication.Current.Resources[typeof(ScrollBar)] = (Style)XamlReader.Parse(xaml);

            // Global monochrome Obsidian ContextMenu & MenuItem styles (with full submenu PART_Popup support!)
            string cmXaml =
                "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ContextMenu'>" +
                "<Setter Property='HasDropShadow' Value='False'/>" +
                "<Setter Property='SnapsToDevicePixels' Value='True'/>" +
                "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ContextMenu'>" +
                "<Border Background='#F5101014' BorderBrush='#33FFFFFF' BorderThickness='1' CornerRadius='12' Padding='5'>" +
                "<StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/>" +
                "</Border></ControlTemplate></Setter.Value></Setter></Style>";
            WpfApplication.Current.Resources[typeof(ContextMenu)] = (Style)XamlReader.Parse(cmXaml);

            string miXaml =
                "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='MenuItem'>" +
                "<Setter Property='Foreground' Value='#F4F4F5'/>" +
                "<Setter Property='FontFamily' Value='Segoe UI Variable Text, Segoe UI'/>" +
                "<Setter Property='FontSize' Value='12.5'/>" +
                "<Setter Property='Cursor' Value='Hand'/>" +
                "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='MenuItem'>" +
                "<Grid>" +
                "<Border x:Name='bg' CornerRadius='8' Background='Transparent' Padding='12,7,14,7' Margin='1'>" +
                "<Grid>" +
                "<Grid.ColumnDefinitions><ColumnDefinition Width='*'/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>" +
                "<ContentPresenter Grid.Column='0' ContentSource='Header' VerticalAlignment='Center'/>" +
                "<TextBlock x:Name='arrow' Grid.Column='1' Text='▸' Foreground='#A1A1AA' FontSize='11' Margin='14,0,0,0' VerticalAlignment='Center' Visibility='Collapsed'/>" +
                "</Grid></Border>" +
                "<Popup x:Name='PART_Popup' Placement='Right' HorizontalOffset='4' VerticalOffset='-5' IsOpen='{TemplateBinding IsSubmenuOpen}' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>" +
                "<Border Background='#F5101014' BorderBrush='#33FFFFFF' BorderThickness='1' CornerRadius='12' Padding='5'>" +
                "<StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/>" +
                "</Border></Popup>" +
                "</Grid>" +
                "<ControlTemplate.Triggers>" +
                "<Trigger Property='HasItems' Value='True'><Setter TargetName='arrow' Property='Visibility' Value='Visible'/></Trigger>" +
                "<Trigger Property='IsHighlighted' Value='True'><Setter TargetName='bg' Property='Background' Value='#26FFFFFF'/></Trigger>" +
                "</ControlTemplate.Triggers>" +
                "</ControlTemplate></Setter.Value></Setter></Style>";
            WpfApplication.Current.Resources[typeof(MenuItem)] = (Style)XamlReader.Parse(miXaml);

            string sepXaml =
                "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Separator'>" +
                "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Separator'>" +
                "<Border Height='1' Background='#1FFFFFFF' Margin='8,4,8,4'/>" +
                "</ControlTemplate></Setter.Value></Setter></Style>";
            WpfApplication.Current.Resources[typeof(Separator)] = (Style)XamlReader.Parse(sepXaml);
        }

        private static ImageSource _cachedAppIcoSource;
        public static ImageSource GetAppIconSmall()
        {
            if (_cachedAppIcoSource != null) return _cachedAppIcoSource;
            try
            {
                string icoPath = IOPath.Combine(AppDomain.CurrentDomain.BaseDirectory, "Super Folders.ico");
                if (File.Exists(icoPath))
                {
                    BitmapImage bi = new BitmapImage();
                    bi.BeginInit();
                    bi.UriSource = new Uri(icoPath, UriKind.Absolute);
                    bi.DecodePixelWidth = 18;
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.EndInit();
                    bi.Freeze();
                    _cachedAppIcoSource = bi;
                    return bi;
                }
            }
            catch { }
            return null;
        }

        public static ContextMenu CreateThemedContextMenu(FolderData folder)
        {
            GlobalSettings gs = AppController.Instance.Config.Settings;
            string bgHex = (folder != null && !string.IsNullOrWhiteSpace(folder.CustomBgHex)) ? folder.CustomBgHex : gs.PopupBgHex;
            string borderHex = (folder != null && !string.IsNullOrWhiteSpace(folder.CustomAccentHex)) ? folder.CustomAccentHex : gs.BorderHex;
            string textHex = (folder != null && !string.IsNullOrWhiteSpace(folder.CustomTextHex)) ? folder.CustomTextHex : gs.TextHex;
            bool isLight = IsLightColor(bgHex);

            WpfColor bgCol = ParseColor(bgHex, 1.0);
            WpfColor brdCol = ParseColor(borderHex, 1.0);
            WpfColor txtCol = ParseColor(textHex, 1.0);

            int transPct = (folder != null && folder.CustomPopupTransparencyPct >= 0) ? folder.CustomPopupTransparencyPct : gs.PopupTransparencyPct;
            byte bgAlpha = (byte)Math.Max(220, Math.Min(250, (int)((1.0 - (transPct / 100.0) * 0.35) * 255.0)));
            string bgStr = string.Format("#{0:X2}{1:X2}{2:X2}{3:X2}", bgAlpha, bgCol.R, bgCol.G, bgCol.B);
            string brdStr = string.Format("#{0:X2}{1:X2}{2:X2}{3:X2}", (byte)(isLight ? 90 : 75), brdCol.R, brdCol.G, brdCol.B);
            string txtStr = string.Format("#FF{0:X2}{1:X2}{2:X2}", txtCol.R, txtCol.G, txtCol.B);
            string hovStr = isLight ? "#22000000" : "#26FFFFFF";
            string sepStr = isLight ? "#22000000" : "#1FFFFFFF";
            string arrStr = isLight ? "#88000000" : "#A1A1AA";

            ContextMenu cm = new ContextMenu { FontFamily = AppFont, Foreground = MakeBrush(textHex, 1.0) };

            string cmXaml =
                "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ContextMenu'>" +
                "<Setter Property='HasDropShadow' Value='False'/>" +
                "<Setter Property='SnapsToDevicePixels' Value='True'/>" +
                "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ContextMenu'>" +
                "<Border Background='" + bgStr + "' BorderBrush='" + brdStr + "' BorderThickness='1.1' CornerRadius='12' Padding='5'>" +
                "<StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/>" +
                "</Border></ControlTemplate></Setter.Value></Setter></Style>";
            cm.Style = (Style)XamlReader.Parse(cmXaml);

            string miXaml =
                "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='MenuItem'>" +
                "<Setter Property='Foreground' Value='" + txtStr + "'/>" +
                "<Setter Property='FontFamily' Value='Segoe UI Variable Text, Segoe UI'/>" +
                "<Setter Property='FontSize' Value='12.5'/>" +
                "<Setter Property='Cursor' Value='Hand'/>" +
                "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='MenuItem'>" +
                "<Grid>" +
                "<Border x:Name='bg' CornerRadius='8' Background='Transparent' Padding='10,6,12,6' Margin='1'>" +
                "<Grid>" +
                "<Grid.ColumnDefinitions><ColumnDefinition Width='*'/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>" +
                "<ContentPresenter Grid.Column='0' ContentSource='Header' VerticalAlignment='Center'/>" +
                "<TextBlock x:Name='arrow' Grid.Column='1' Text='▸' Foreground='" + arrStr + "' FontSize='11' Margin='14,0,0,0' VerticalAlignment='Center' Visibility='Collapsed'/>" +
                "</Grid></Border>" +
                "<Popup x:Name='PART_Popup' Placement='Right' HorizontalOffset='4' VerticalOffset='-5' IsOpen='{TemplateBinding IsSubmenuOpen}' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>" +
                "<Border Background='" + bgStr + "' BorderBrush='" + brdStr + "' BorderThickness='1.1' CornerRadius='12' Padding='5'>" +
                "<StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/>" +
                "</Border></Popup>" +
                "</Grid>" +
                "<ControlTemplate.Triggers>" +
                "<Trigger Property='HasItems' Value='True'><Setter TargetName='arrow' Property='Visibility' Value='Visible'/></Trigger>" +
                "<Trigger Property='IsHighlighted' Value='True'><Setter TargetName='bg' Property='Background' Value='" + hovStr + "'/></Trigger>" +
                "</ControlTemplate.Triggers>" +
                "</ControlTemplate></Setter.Value></Setter></Style>";
            cm.Resources[typeof(MenuItem)] = (Style)XamlReader.Parse(miXaml);

            string sepXaml =
                "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Separator'>" +
                "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Separator'>" +
                "<Border Height='1' Background='" + sepStr + "' Margin='8,4,8,4'/>" +
                "</ControlTemplate></Setter.Value></Setter></Style>";
            cm.Resources[typeof(Separator)] = (Style)XamlReader.Parse(sepXaml);

            cm.Opened += delegate
            {
                cm.Opacity = 0.0;
                DoubleAnimation fade = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(135)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                Timeline.SetDesiredFrameRate(fade, 120);
                cm.BeginAnimation(UIElement.OpacityProperty, fade);
            };
            return cm;
        }

        public static void AttachSubmenuGraceTimer(ContextMenu cm, MenuItem parentItem, int graceMs)
        {
            if (cm == null || parentItem == null) return;
            parentItem.StaysOpenOnClick = true;
            DateTime lastHover = DateTime.MinValue;
            bool forceClosing = false;
            DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };

            Action touch = delegate
            {
                lastHover = DateTime.UtcNow;
                if (!parentItem.IsSubmenuOpen && cm.IsOpen) parentItem.IsSubmenuOpen = true;
                if (!timer.IsEnabled) timer.Start();
            };

            parentItem.MouseEnter += delegate { touch(); };
            parentItem.MouseMove += delegate { lastHover = DateTime.UtcNow; };
            foreach (object obj in parentItem.Items)
            {
                UIElement childEl = obj as UIElement;
                if (childEl != null)
                {
                    childEl.MouseEnter += delegate { lastHover = DateTime.UtcNow; };
                    childEl.MouseMove += delegate { lastHover = DateTime.UtcNow; };
                }
            }
            parentItem.SubmenuClosed += delegate
            {
                if (!forceClosing && cm.IsOpen && (DateTime.UtcNow - lastHover).TotalMilliseconds < graceMs)
                {
                    bool otherHovered = false;
                    foreach (object obj in cm.Items)
                    {
                        MenuItem mi = obj as MenuItem;
                        if (mi != null && mi != parentItem && mi.IsMouseOver) { otherHovered = true; break; }
                    }
                    if (!otherHovered)
                    {
                        cm.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate
                        {
                            if (cm.IsOpen && !forceClosing && (DateTime.UtcNow - lastHover).TotalMilliseconds < graceMs)
                                parentItem.IsSubmenuOpen = true;
                        }));
                    }
                }
            };
            timer.Tick += delegate
            {
                if (!cm.IsOpen) { timer.Stop(); return; }
                bool anyHover = parentItem.IsMouseOver;
                if (!anyHover)
                {
                    foreach (object obj in parentItem.Items)
                    {
                        UIElement childEl = obj as UIElement;
                        if (childEl != null && childEl.IsMouseOver) { anyHover = true; break; }
                    }
                }
                if (anyHover) { lastHover = DateTime.UtcNow; return; }
                if ((DateTime.UtcNow - lastHover).TotalMilliseconds >= graceMs)
                {
                    timer.Stop();
                    forceClosing = true;
                    parentItem.IsSubmenuOpen = false;
                    forceClosing = false;
                }
            };
            cm.Closed += delegate { timer.Stop(); };
        }

        public static Style GetModernSliderStyle()
        {
            if (_modernSliderStyle != null) return _modernSliderStyle;
            string xaml =
                "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Slider'>" +
                "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'>" +
                "<Grid VerticalAlignment='Center' Height='22'>" +
                "<Border Height='5' CornerRadius='2.5' Background='#253047' VerticalAlignment='Center'/>" +
                "<Track x:Name='PART_Track'>" +
                "<Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge' IsTabStop='False'>" +
                "<RepeatButton.Template><ControlTemplate TargetType='RepeatButton'>" +
                "<Border Height='5' CornerRadius='2.5' Background='#E4E4E7'/>" +
                "</ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>" +
                "<Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' IsTabStop='False'>" +
                "<RepeatButton.Template><ControlTemplate TargetType='RepeatButton'>" +
                "<Border Height='5' Background='Transparent'/>" +
                "</ControlTemplate></RepeatButton.Template></RepeatButton></Track.IncreaseRepeatButton>" +
                "<Track.Thumb><Thumb Width='16' Height='16' Cursor='Hand'>" +
                "<Thumb.Template><ControlTemplate TargetType='Thumb'>" +
                "<Ellipse Fill='#FFFFFF' Stroke='#18181B' StrokeThickness='2.0'/>" +
                "</ControlTemplate></Thumb.Template></Thumb></Track.Thumb>" +
                "</Track></Grid></ControlTemplate></Setter.Value></Setter></Style>";
            _modernSliderStyle = (Style)XamlReader.Parse(xaml);
            return _modernSliderStyle;
        }

        public static WpfColor ParseColor(string hex, double opacity)
        {
            try
            {
                object converted = WpfColorConverter.ConvertFromString(string.IsNullOrWhiteSpace(hex) ? "#121622" : hex);
                if (converted is WpfColor)
                {
                    WpfColor c = (WpfColor)converted;
                    byte a = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(opacity * 255.0)));
                    return WpfColor.FromArgb(a, c.R, c.G, c.B);
                }
            }
            catch { }
            return WpfColor.FromArgb((byte)(opacity * 255), 18, 22, 34);
        }

        public static WpfColor HsvToColor(double h, double s, double v)
        {
            double c = v * s;
            double x = c * (1.0 - Math.Abs((h / 60.0) % 2.0 - 1.0));
            double m = v - c;
            double r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; }
            else if (h < 120) { r = x; g = c; }
            else if (h < 180) { g = c; b = x; }
            else if (h < 240) { g = x; b = c; }
            else if (h < 300) { r = x; b = c; }
            else { r = c; b = x; }
            return WpfColor.FromRgb((byte)Math.Round((r + m) * 255), (byte)Math.Round((g + m) * 255), (byte)Math.Round((b + m) * 255));
        }

        public static string WpfColorToHex(WpfColor c)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }

        public static SolidColorBrush MakeBrush(string hex, double opacity)
        {
            SolidColorBrush b = new SolidColorBrush(ParseColor(hex, opacity));
            b.Freeze();
            return b;
        }

        public static bool IsLightColor(string hex)
        {
            WpfColor c = ParseColor(hex, 1.0);
            double lum = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
            return lum > 0.68;
        }

        public static System.Windows.Media.LinearGradientBrush MakeLiquidSheenBrush(double intensity, bool isLightBg)
        {
            double k = Math.Max(0.0, Math.Min(1.0, intensity));
            System.Windows.Media.LinearGradientBrush g = new System.Windows.Media.LinearGradientBrush { StartPoint = new WpfPoint(0.0, 0.0), EndPoint = new WpfPoint(1.0, 1.0) };
            if (isLightBg)
            {
                // On light glass: bright specular top-left + subtle cool slate 3D depth shading bottom-right!
                g.GradientStops.Add(new GradientStop(WpfColor.FromArgb((byte)(140 * k), 255, 255, 255), 0.0));
                g.GradientStops.Add(new GradientStop(WpfColor.FromArgb((byte)(25 * k), 255, 255, 255), 0.35));
                g.GradientStops.Add(new GradientStop(WpfColor.FromArgb((byte)(22 * k), 30, 41, 59), 0.72));
                g.GradientStops.Add(new GradientStop(WpfColor.FromArgb((byte)(58 * k), 15, 23, 42), 1.0));
            }
            else
            {
                g.GradientStops.Add(new GradientStop(WpfColor.FromArgb((byte)(92 * k), 255, 255, 255), 0.0));
                g.GradientStops.Add(new GradientStop(WpfColor.FromArgb((byte)(30 * k), 255, 255, 255), 0.28));
                g.GradientStops.Add(new GradientStop(WpfColor.FromArgb(0, 255, 255, 255), 0.56));
                g.GradientStops.Add(new GradientStop(WpfColor.FromArgb((byte)(28 * k), 255, 255, 255), 1.0));
            }
            g.Freeze();
            return g;
        }

        public static System.Windows.Media.LinearGradientBrush MakeLiquidRimBrush(string accentHex, double intensity)
        {
            double k = Math.Max(0.15, Math.Min(1.0, intensity));
            WpfColor ac = ParseColor(accentHex, 1.0);
            System.Windows.Media.LinearGradientBrush g = new System.Windows.Media.LinearGradientBrush { StartPoint = new WpfPoint(0.15, 0.0), EndPoint = new WpfPoint(0.85, 1.0) };
            g.GradientStops.Add(new GradientStop(WpfColor.FromArgb((byte)(175 * k), 255, 255, 255), 0.0));
            g.GradientStops.Add(new GradientStop(WpfColor.FromArgb((byte)(70 * k), ac.R, ac.G, ac.B), 0.48));
            g.GradientStops.Add(new GradientStop(WpfColor.FromArgb((byte)(115 * k), 255, 255, 255), 1.0));
            g.Freeze();
            return g;
        }

        // Play a subtle tactile jelly wobble on any ScaleTransform!
        public static void PlayJellyWobble(ScaleTransform scale)
        {
            if (scale == null) return;
            DoubleAnimationUsingKeyFrames ax = new DoubleAnimationUsingKeyFrames();
            ax.KeyFrames.Add(new EasingDoubleKeyFrame(1.13, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(75)), new CubicEase { EasingMode = EasingMode.EaseOut }));
            ax.KeyFrames.Add(new EasingDoubleKeyFrame(0.93, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(165)), new CubicEase { EasingMode = EasingMode.EaseInOut }));
            ax.KeyFrames.Add(new EasingDoubleKeyFrame(1.04, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(250)), new CubicEase { EasingMode = EasingMode.EaseInOut }));
            ax.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(330)), new CubicEase { EasingMode = EasingMode.EaseOut }));
            Timeline.SetDesiredFrameRate(ax, 120);

            DoubleAnimationUsingKeyFrames ay = new DoubleAnimationUsingKeyFrames();
            ay.KeyFrames.Add(new EasingDoubleKeyFrame(0.89, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(75)), new CubicEase { EasingMode = EasingMode.EaseOut }));
            ay.KeyFrames.Add(new EasingDoubleKeyFrame(1.08, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(165)), new CubicEase { EasingMode = EasingMode.EaseInOut }));
            ay.KeyFrames.Add(new EasingDoubleKeyFrame(0.97, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(250)), new CubicEase { EasingMode = EasingMode.EaseInOut }));
            ay.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(330)), new CubicEase { EasingMode = EasingMode.EaseOut }));
            Timeline.SetDesiredFrameRate(ay, 120);

            scale.BeginAnimation(ScaleTransform.ScaleXProperty, ax);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, ay);
        }

        public static Border MakeVectorIconButton(string pathData, string tooltip, double size, string hoverHex, Action onClick)
        {
            Border btn = new Border
            {
                Width = size, Height = size, CornerRadius = new CornerRadius(size / 2.0),
                Background = MakeBrush("#FFFFFF", 0.09), Cursor = WpfCursors.Hand, ToolTip = tooltip, Margin = new Thickness(4, 0, 0, 0)
            };
            WindowChrome.SetIsHitTestVisibleInChrome(btn, true);

            System.Windows.Shapes.Path icon = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(pathData), Fill = MakeBrush("#E2E8F0", 0.92), Stretch = Stretch.Uniform,
                Width = size * 0.44, Height = size * 0.44, HorizontalAlignment = WpfHorizontalAlignment.Center, VerticalAlignment = WpfVerticalAlignment.Center
            };
            btn.Child = icon;
            btn.MouseEnter += delegate { btn.Background = MakeBrush(hoverHex, 0.92); icon.Fill = WpfBrushes.White; };
            btn.MouseLeave += delegate { btn.Background = MakeBrush("#FFFFFF", 0.09); icon.Fill = MakeBrush("#E2E8F0", 0.92); };
            btn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            btn.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; if (onClick != null) onClick(); };
            return btn;
        }

        public static Border MakePillButton(string text, string bgHex, string hoverHex, Action onClick)
        {
            Border b = new Border
            {
                CornerRadius = new CornerRadius(10), Background = MakeBrush(bgHex, 1.0),
                BorderBrush = MakeBrush("#FFFFFF", 0.12), BorderThickness = new Thickness(1),
                Padding = new Thickness(14, 8, 14, 8), Cursor = WpfCursors.Hand, Margin = new Thickness(0, 0, 8, 6)
            };
            b.Child = new TextBlock
            {
                Text = text, FontFamily = AppFont, FontSize = 12.5, FontWeight = FontWeights.SemiBold,
                Foreground = WpfBrushes.White, HorizontalAlignment = WpfHorizontalAlignment.Center, VerticalAlignment = WpfVerticalAlignment.Center
            };
            b.MouseEnter += delegate { b.Background = MakeBrush(hoverHex, 1.0); };
            b.MouseLeave += delegate { b.Background = MakeBrush(bgHex, 1.0); };
            b.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; if (onClick != null) onClick(); };
            return b;
        }
    }

    // ==================== MODERN FLUENT HSV COLOR PICKER ====================

    public class ModernColorPickerWindow : Window
    {
        public string SelectedHex { get; private set; }
        private double _h = 215, _s = 0.75, _v = 0.95;

        public ModernColorPickerWindow(string initialHex, Action<string> onLivePick)
        {
            Width = 340; Height = 335;
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = WpfBrushes.Transparent;
            WindowStartupLocation = WindowStartupLocation.CenterScreen; Topmost = true; FontFamily = StyleUtil.AppFont;

            Border shell = new Border
            {
                CornerRadius = new CornerRadius(16), Background = StyleUtil.MakeBrush("#101013", 0.98),
                BorderBrush = StyleUtil.MakeLiquidRimBrush("#FFFFFF", 0.28), BorderThickness = new Thickness(1), Padding = new Thickness(18)
            };

            StackPanel sp = new StackPanel();
            DockPanel head = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            Border closeBtn = StyleUtil.MakeVectorIconButton(StyleUtil.CloseSvg, "Закрыть", 26, "#EF4444", delegate { Close(); });
            DockPanel.SetDock(closeBtn, Dock.Right);
            head.Children.Add(closeBtn);
            head.Children.Add(new TextBlock { Text = "Выбор любого цвета", FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = WpfBrushes.White, VerticalAlignment = WpfVerticalAlignment.Center });
            head.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (e.LeftButton == MouseButtonState.Pressed) DragMove(); };
            sp.Children.Add(head);

            DockPanel previewRow = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            Border previewDot = new Border
            {
                Width = 42, Height = 42, CornerRadius = new CornerRadius(12),
                Background = StyleUtil.MakeBrush(string.IsNullOrWhiteSpace(initialHex) ? "#3B82F6" : initialHex, 1.0),
                BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.35), BorderThickness = new Thickness(1.5), Margin = new Thickness(0, 0, 12, 0)
            };
            DockPanel.SetDock(previewDot, Dock.Left);
            previewRow.Children.Add(previewDot);

            TextBox hexBox = new TextBox
            {
                Text = string.IsNullOrWhiteSpace(initialHex) ? "#3B82F6" : initialHex.ToUpper(),
                Background = StyleUtil.MakeBrush("#1A1A1F", 1.0), Foreground = WpfBrushes.White,
                BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.16), BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 9, 10, 9), FontSize = 14, CaretBrush = WpfBrushes.White, VerticalContentAlignment = WpfVerticalAlignment.Center
            };
            previewRow.Children.Add(hexBox);
            sp.Children.Add(previewRow);

            Action applyHsv = delegate
            {
                WpfColor c = StyleUtil.HsvToColor(_h, _s, _v);
                SelectedHex = StyleUtil.WpfColorToHex(c);
                previewDot.Background = new SolidColorBrush(c);
                if (!hexBox.IsFocused) hexBox.Text = SelectedHex;
                if (onLivePick != null) onLivePick(SelectedHex);
            };

            hexBox.TextChanged += delegate
            {
                string t = (hexBox.Text ?? "").Trim();
                if (t.StartsWith("#") && t.Length == 7)
                {
                    try
                    {
                        WpfColor c = StyleUtil.ParseColor(t, 1.0);
                        SelectedHex = StyleUtil.WpfColorToHex(c);
                        previewDot.Background = new SolidColorBrush(c);
                        if (onLivePick != null) onLivePick(SelectedHex);
                    }
                    catch { }
                }
            };

            Border rainbow = new Border { Height = 8, CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 2, 0, 2) };
            System.Windows.Media.LinearGradientBrush rb = new System.Windows.Media.LinearGradientBrush { StartPoint = new WpfPoint(0, 0.5), EndPoint = new WpfPoint(1, 0.5) };
            rb.GradientStops.Add(new GradientStop(Colors.Red, 0.0));
            rb.GradientStops.Add(new GradientStop(Colors.Yellow, 0.17));
            rb.GradientStops.Add(new GradientStop(Colors.Lime, 0.33));
            rb.GradientStops.Add(new GradientStop(Colors.Cyan, 0.50));
            rb.GradientStops.Add(new GradientStop(Colors.Blue, 0.67));
            rb.GradientStops.Add(new GradientStop(Colors.Magenta, 0.83));
            rb.GradientStops.Add(new GradientStop(Colors.Red, 1.0));
            rainbow.Background = rb;

            sp.Children.Add(new TextBlock { Text = "Оттенок", Foreground = StyleUtil.MakeBrush("#8E8E93", 1.0), FontSize = 12 });
            sp.Children.Add(rainbow);
            Slider slH = new Slider { Style = StyleUtil.GetModernSliderStyle(), Minimum = 0, Maximum = 359, Value = _h, IsMoveToPointEnabled = true, Margin = new Thickness(0, 0, 0, 8) };
            slH.ValueChanged += delegate { _h = slH.Value; applyHsv(); };
            sp.Children.Add(slH);

            sp.Children.Add(new TextBlock { Text = "Насыщенность", Foreground = StyleUtil.MakeBrush("#8E8E93", 1.0), FontSize = 12 });
            Slider slS = new Slider { Style = StyleUtil.GetModernSliderStyle(), Minimum = 0, Maximum = 100, Value = _s * 100, IsMoveToPointEnabled = true, Margin = new Thickness(0, 2, 0, 8) };
            slS.ValueChanged += delegate { _s = slS.Value / 100.0; applyHsv(); };
            sp.Children.Add(slS);

            sp.Children.Add(new TextBlock { Text = "Яркость", Foreground = StyleUtil.MakeBrush("#8E8E93", 1.0), FontSize = 12 });
            Slider slV = new Slider { Style = StyleUtil.GetModernSliderStyle(), Minimum = 5, Maximum = 100, Value = _v * 100, IsMoveToPointEnabled = true, Margin = new Thickness(0, 2, 0, 14) };
            slV.ValueChanged += delegate { _v = slV.Value / 100.0; applyHsv(); };
            sp.Children.Add(slV);

            Border okBtn = StyleUtil.MakePillButton("Готово", "#3A3A42", "#52525B", delegate { Close(); });
            okBtn.Margin = new Thickness(0);
            sp.Children.Add(okBtn);

            shell.Child = sp;
            Content = shell;
        }
    }

    // ==================== FLOATING DRAG-TO-TRASH ZONE (APPEARS WHILE DRAGGING A FOLDER) ====================

    public class TrashDropZoneWindow : Window
    {
        private readonly Border _pill;
        private readonly TextBlock _label;

        public TrashDropZoneWindow()
        {
            Width = 280;
            Height = 56;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = WpfBrushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            FontFamily = StyleUtil.AppFont;

            _pill = new Border
            {
                CornerRadius = new CornerRadius(24),
                Background = StyleUtil.MakeBrush("#1A0F14", 0.90),
                BorderBrush = StyleUtil.MakeBrush("#EF4444", 0.65),
                BorderThickness = new Thickness(1.5),
                Padding = new Thickness(18, 10, 18, 10),
                VerticalAlignment = WpfVerticalAlignment.Center,
                HorizontalAlignment = WpfHorizontalAlignment.Center
            };

            _label = new TextBlock
            {
                Text = "🗑  Перетащи сюда, чтобы удалить",
                Foreground = StyleUtil.MakeBrush("#FCA5A5", 1.0),
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = WpfVerticalAlignment.Center
            };
            _pill.Child = _label;
            Content = _pill;
        }

        public void ShowAtConfiguredPosition()
        {
            GlobalSettings gs = AppController.Instance.Config.Settings;
            double scale = Math.Max(0.7, Math.Min(1.5, (gs.TrashZoneScalePct > 0 ? gs.TrashZoneScalePct : 100) / 100.0));
            Width = Math.Round(270 * scale);
            Height = Math.Round(52 * scale);
            _label.FontSize = Math.Round(12.5 * Math.Min(1.25, scale), 1);

            double dpiX = 1.0, dpiY = 1.0;
            try { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) { dpiX = g.DpiX / 96.0; dpiY = g.DpiY / 96.0; } } catch { }
            System.Drawing.Rectangle wa = WinForms.Screen.PrimaryScreen.WorkingArea;
            double waL = wa.Left / dpiX, waT = wa.Top / dpiY;
            double waW = wa.Width / dpiX, waH = wa.Height / dpiY;

            string pos = gs.TrashZonePosition ?? "top";
            if (pos == "bottom") { Left = waL + (waW - Width) / 2.0; Top = waT + waH - Height - 16; }
            else if (pos == "left") { Left = waL + 16; Top = waT + (waH - Height) / 2.0; }
            else if (pos == "right") { Left = waL + waW - Width - 16; Top = waT + (waH - Height) / 2.0; }
            else if (pos == "topleft") { Left = waL + 16; Top = waT + 16; }
            else if (pos == "topright") { Left = waL + waW - Width - 16; Top = waT + 16; }
            else if (pos == "bottomleft") { Left = waL + 16; Top = waT + waH - Height - 16; }
            else if (pos == "bottomright") { Left = waL + waW - Width - 16; Top = waT + waH - Height - 16; }
            else { Left = waL + (waW - Width) / 2.0; Top = waT + 16; }

            SetHighlighted(false);
            Show();
        }

        public bool IsPointOver(System.Drawing.Point screenPx)
        {
            double dpiX = 1.0, dpiY = 1.0;
            PresentationSource psrc = PresentationSource.FromVisual(this);
            if (psrc != null && psrc.CompositionTarget != null) { dpiX = psrc.CompositionTarget.TransformToDevice.M11; dpiY = psrc.CompositionTarget.TransformToDevice.M22; }
            double x = screenPx.X / dpiX, y = screenPx.Y / dpiY;
            return x >= Left - 16 && x <= Left + Width + 16 && y >= Top - 14 && y <= Top + Height + 16;
        }

        public void SetHighlighted(bool hot)
        {
            _pill.Background = StyleUtil.MakeBrush(hot ? "#DC2626" : "#1A0F14", hot ? 0.96 : 0.90);
            _label.Foreground = hot ? WpfBrushes.White : StyleUtil.MakeBrush("#FCA5A5", 1.0);
            _label.Text = hot ? "🗑  Отпусти, чтобы удалить папку!" : "🗑  Перетащи сюда, чтобы удалить";
        }
    }

    // ==================== CONVERT DESKTOP FOLDERS DIALOG ====================

    public class ConvertFoldersDialog : Window
    {
        public List<string> SelectedDirs { get; private set; }
        private readonly Dictionary<string, CheckBox> _checks = new Dictionary<string, CheckBox>();

        public ConvertFoldersDialog(List<string> desktopDirs)
        {
            SelectedDirs = new List<string>();
            Width = 460;
            Height = 420;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = WpfBrushes.Transparent;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Topmost = true;
            FontFamily = StyleUtil.AppFont;

            Border shell = new Border
            {
                CornerRadius = new CornerRadius(16),
                Background = StyleUtil.MakeBrush("#101013", 0.98),
                BorderBrush = StyleUtil.MakeLiquidRimBrush("#FFFFFF", 0.26),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(20)
            };

            DockPanel dock = new DockPanel();

            DockPanel head = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            Border closeBtn = StyleUtil.MakeVectorIconButton(StyleUtil.CloseSvg, "Закрыть", 26, "#EF4444", delegate { Close(); });
            DockPanel.SetDock(closeBtn, Dock.Right);
            head.Children.Add(closeBtn);
            head.Children.Add(new TextBlock { Text = "Импорт папок с рабочего стола", FontSize = 15.5, FontWeight = FontWeights.Bold, Foreground = WpfBrushes.White, VerticalAlignment = WpfVerticalAlignment.Center });
            head.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (e.LeftButton == MouseButtonState.Pressed) DragMove(); };
            DockPanel.SetDock(head, Dock.Top);
            dock.Children.Add(head);

            TextBlock sub = new TextBlock
            {
                Text = "Отметь обычные папки со стола — их содержимое перенесётся в новые Super Folders, а пустые старые папки безопасно отправятся в Корзину Windows.",
                FontSize = 12,
                Foreground = StyleUtil.MakeBrush("#8E8E93", 1.0),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12)
            };
            DockPanel.SetDock(sub, Dock.Top);
            dock.Children.Add(sub);

            StackPanel footer = new StackPanel { Orientation = WpfOrientation.Horizontal, HorizontalAlignment = WpfHorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            DockPanel.SetDock(footer, Dock.Bottom);
            footer.Children.Add(StyleUtil.MakePillButton("Отмена", "#1E1E24", "#2E2E36", delegate { SelectedDirs.Clear(); Close(); }));
            Border goBtn = StyleUtil.MakePillButton("✨ Превратить в Super Folders", "#3A3A42", "#52525B", delegate
            {
                SelectedDirs.Clear();
                foreach (KeyValuePair<string, CheckBox> kv in _checks)
                {
                    if (kv.Value.IsChecked == true) SelectedDirs.Add(kv.Key);
                }
                Close();
            });
            goBtn.Margin = new Thickness(0);
            footer.Children.Add(goBtn);
            dock.Children.Add(footer);

            Border listFrame = new Border
            {
                CornerRadius = new CornerRadius(12),
                Background = StyleUtil.MakeBrush("#17171B", 1.0),
                BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.08),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10)
            };
            StackPanel listStack = new StackPanel();

            if (desktopDirs.Count == 0)
            {
                listStack.Children.Add(new TextBlock
                {
                    Text = "На рабочем столе сейчас нет обычных папок для импорта.",
                    Foreground = StyleUtil.MakeBrush("#8E8E93", 1.0),
                    FontSize = 12.5,
                    Margin = new Thickness(6, 12, 6, 12)
                });
            }
            else
            {
                foreach (string dir in desktopDirs)
                {
                    string dPath = dir;
                    string dName = IOPath.GetFileName(dPath.TrimEnd('\\'));
                    int cnt = 0;
                    try { cnt = Directory.GetFileSystemEntries(dPath).Length; } catch { }

                    Border row = new Border
                    {
                        CornerRadius = new CornerRadius(9),
                        Background = StyleUtil.MakeBrush("#FFFFFF", 0.04),
                        Padding = new Thickness(10, 8, 10, 8),
                        Margin = new Thickness(0, 0, 0, 6),
                        Cursor = WpfCursors.Hand
                    };
                    CheckBox cb = new CheckBox
                    {
                        Content = string.Format("📁  {0}  (элементов: {1})", dName, cnt),
                        Foreground = WpfBrushes.White,
                        FontSize = 13,
                        IsChecked = false
                    };
                    _checks[dPath] = cb;
                    row.Child = cb;
                    row.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
                    {
                        if (e.OriginalSource != cb) cb.IsChecked = !(cb.IsChecked == true);
                    };
                    listStack.Children.Add(row);
                }
            }

            listFrame.Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = listStack };
            dock.Children.Add(listFrame);

            shell.Child = dock;
            Content = shell;
        }
    }

    // ==================== DELETE CONFIRMATION DIALOG ====================

    public enum FolderMergeChoice { Cancel, MergeFiles, NestFolder }
    public enum DropOverlayMode { SuperFolder, ExternalFolder, FilesOnly }

    public class FolderDropOverlayWindow : Window
    {
        private class DropTargetChip
        {
            public bool IsSuperFolder;
            public string FolderId;
            public string DirPath;
            public string DisplayName;
            public int Depth;
            public Border ChipBorder;
            public ScaleTransform Scale;
            public Rect ScreenRect;
        }

        private readonly Canvas _canvas;
        private readonly Border _cardMerge;
        private readonly Border _cardNest;
        private readonly ScaleTransform _scMerge;
        private readonly ScaleTransform _scNest;
        private readonly TranslateTransform _trMerge;
        private readonly TranslateTransform _trNest;
        private readonly List<DropTargetChip> _subChips = new List<DropTargetChip>();
        private Rect _mergeRect;
        private Rect _nestRect;
        private Rect _rootTileRect;
        private double _waL, _waT, _waR, _waB;
        private double _winMinX, _winMinY;
        private FolderTileWindow _anchorTile;
        private DispatcherTimer _extWatchTimer;
        private DateTime _extOutsideSince = DateTime.MaxValue;
        private DateTime _extLmbUpSince = DateTime.MaxValue;

        public DropOverlayMode Mode { get; private set; }
        public FolderMergeChoice HoveredChoice { get; private set; }
        public string RootTargetFolderId { get; private set; }
        public string ActiveTargetFolderId { get; private set; }
        public string ActiveTargetNormalDir { get; private set; }
        public bool IsExternalDrag { get { return Mode == DropOverlayMode.ExternalFolder || Mode == DropOverlayMode.FilesOnly; } }

        public FolderDropOverlayWindow()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = WpfBrushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            IsHitTestVisible = false;
            AllowDrop = false;
            FontFamily = StyleUtil.AppFont;

            _canvas = new Canvas();
            _scMerge = new ScaleTransform(1.0, 1.0);
            _trMerge = new TranslateTransform(0, 0);
            TransformGroup tgM = new TransformGroup();
            tgM.Children.Add(_scMerge);
            tgM.Children.Add(_trMerge);
            _cardMerge = MakeZoneCard("💧 Только файлы", "Перенести сюда,\r\nпапку удалить", tgM);

            _scNest = new ScaleTransform(1.0, 1.0);
            _trNest = new TranslateTransform(0, 0);
            TransformGroup tgN = new TransformGroup();
            tgN.Children.Add(_scNest);
            tgN.Children.Add(_trNest);
            _cardNest = MakeZoneCard("📂 Вся папка", "Вложить папку\r\nцеликом внутрь", tgN);

            _canvas.Children.Add(_cardMerge);
            _canvas.Children.Add(_cardNest);
            Content = _canvas;
            Opacity = 0.0;

            DragOver += delegate(object s, WpfDragEventArgs e)
            {
                if (!IsExternalDrag) return;
                _extOutsideSince = DateTime.MaxValue;
                HitTestCursor(WinForms.Cursor.Position);
                e.Effects = e.Data.GetDataPresent(WpfDataFormats.FileDrop) ? WpfDragDropEffects.Move : WpfDragDropEffects.None;
                e.Handled = true;
            };
            Drop += delegate(object s, WpfDragEventArgs e)
            {
                if (!IsExternalDrag) return;
                DropOverlayMode curMode = Mode;
                FolderMergeChoice ch = HitTestCursor(WinForms.Cursor.Position);
                string dstId = !string.IsNullOrEmpty(ActiveTargetFolderId) ? ActiveTargetFolderId : RootTargetFolderId;
                string dstNormalDir = ActiveTargetNormalDir;
                FolderTileWindow tileRef = _anchorTile;
                HideOverlay();

                AppController.LastDragHandledInternally = true;
                e.Effects = WpfDragDropEffects.None;
                e.Handled = true;

                string[] paths = e.Data.GetData(WpfDataFormats.FileDrop) as string[];
                if (paths == null || paths.Length == 0) return;

                if (curMode == DropOverlayMode.FilesOnly)
                {
                    bool changed = false;
                    if (!string.IsNullOrEmpty(dstNormalDir) && Directory.Exists(dstNormalDir))
                    {
                        foreach (string p in paths)
                        {
                            if (!string.IsNullOrWhiteSpace(p) && DesktopVault.MovePathIntoNormalDir(dstNormalDir, p)) changed = true;
                        }
                    }
                    else
                    {
                        FolderData dstFolder = AppController.Instance.GetFolderById(dstId);
                        if (dstFolder != null)
                        {
                            foreach (string p in paths)
                            {
                                if (string.IsNullOrWhiteSpace(p)) continue;
                                AppEntry added = DesktopVault.IngestPath(dstFolder, p);
                                if (added != null) { dstFolder.Items.Add(added); changed = true; }
                            }
                        }
                    }
                    if (changed)
                    {
                        AppController.Instance.SaveConfigImmediate();
                        if (!string.IsNullOrEmpty(dstId)) { AppController.Instance.RefreshTileById(dstId); AppController.Instance.RefreshOpenPopupById(dstId); }
                        if (tileRef != null) { AppController.Instance.RefreshTileById(tileRef.FolderId); AppController.Instance.RefreshOpenPopupById(tileRef.FolderId); tileRef.PlayJelly(); }
                    }
                    return;
                }

                // ExternalFolder mode: must pick MergeFiles or NestFolder
                if (ch == FolderMergeChoice.Cancel) return;
                if (paths.Length != 1 || string.IsNullOrWhiteSpace(paths[0]) || !Directory.Exists(paths[0])) return;
                string dirPath = paths[0].TrimEnd('\\');
                if (string.Equals(dirPath, DesktopVault.VaultRoot.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return;

                bool ok = false;
                if (!string.IsNullOrEmpty(dstNormalDir) && Directory.Exists(dstNormalDir))
                {
                    if (ch == FolderMergeChoice.MergeFiles) ok = DesktopVault.MoveAllContentsIntoNormalDir(dirPath, dstNormalDir);
                    else if (ch == FolderMergeChoice.NestFolder) ok = DesktopVault.MovePathIntoNormalDir(dstNormalDir, dirPath);
                }
                else
                {
                    FolderData dstFolder = AppController.Instance.GetFolderById(dstId);
                    if (dstFolder != null)
                    {
                        if (ch == FolderMergeChoice.MergeFiles)
                        {
                            ok = DesktopVault.MoveAllContentsIntoFolder(dirPath, dstFolder);
                        }
                        else if (ch == FolderMergeChoice.NestFolder)
                        {
                            AppEntry added = DesktopVault.IngestPath(dstFolder, dirPath);
                            if (added != null) { dstFolder.Items.Add(added); ok = true; }
                        }
                    }
                }
                if (ok)
                {
                    AppController.Instance.SaveConfigImmediate();
                    if (!string.IsNullOrEmpty(dstId)) { AppController.Instance.RefreshTileById(dstId); AppController.Instance.RefreshOpenPopupById(dstId); }
                    if (tileRef != null) { AppController.Instance.RefreshTileById(tileRef.FolderId); AppController.Instance.RefreshOpenPopupById(tileRef.FolderId); tileRef.PlayJelly(); }
                }
            };
        }

        private Border MakeZoneCard(string title, string sub, Transform tf)
        {
            Border b = new Border
            {
                Width = 128, Height = 64, CornerRadius = new CornerRadius(14),
                Background = StyleUtil.MakeBrush("#101013", 0.96),
                BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.30),
                BorderThickness = new Thickness(1.3),
                Padding = new Thickness(8, 6, 8, 6),
                RenderTransformOrigin = new WpfPoint(0.5, 0.5),
                RenderTransform = tf
            };
            StackPanel sp = new StackPanel { VerticalAlignment = WpfVerticalAlignment.Center };
            sp.Children.Add(new TextBlock { Text = title, FontSize = 11.5, FontWeight = FontWeights.Bold, Foreground = WpfBrushes.White, HorizontalAlignment = WpfHorizontalAlignment.Center });
            sp.Children.Add(new TextBlock { Text = sub, FontSize = 9.5, Foreground = StyleUtil.MakeBrush("#A1A1AA", 1.0), TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 2, 0, 0) });
            b.Child = sp;
            return b;
        }

        private List<DropTargetChip> CollectInnerTargets(FolderData rootFolder, string excludeId, string excludeDirPath)
        {
            List<DropTargetChip> list = new List<DropTargetChip>();
            if (rootFolder == null || rootFolder.Items == null) return list;
            string cleanExclDir = string.IsNullOrWhiteSpace(excludeDirPath) ? "" : excludeDirPath.TrimEnd('\\');

            // BFS over both nested Super Folders AND stock Windows folders (up to 12 neat chips!)
            Queue<Tuple<FolderData, int>> sfQueue = new Queue<Tuple<FolderData, int>>();
            HashSet<string> seenIds = new HashSet<string>();
            HashSet<string> seenDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            seenIds.Add(rootFolder.Id);
            sfQueue.Enqueue(Tuple.Create(rootFolder, 0));

            while (sfQueue.Count > 0 && list.Count < 12)
            {
                Tuple<FolderData, int> curPair = sfQueue.Dequeue();
                FolderData cur = curPair.Item1;
                int depth = curPair.Item2;
                if (cur.Items == null) continue;

                // 1) Nested Super Folders inside cur
                foreach (AppEntry it in cur.Items)
                {
                    if (list.Count >= 12) break;
                    if (!it.IsSubFolder || string.IsNullOrEmpty(it.SubFolderId)) continue;
                    if (it.SubFolderId == excludeId || seenIds.Contains(it.SubFolderId)) continue;
                    FolderData child = AppController.Instance.GetFolderById(it.SubFolderId);
                    if (child == null) continue;
                    seenIds.Add(child.Id);
                    string childDir = DesktopVault.GetFolderStorageDir(child).TrimEnd('\\');
                    seenDirs.Add(childDir);
                    list.Add(new DropTargetChip
                    {
                        IsSuperFolder = true,
                        FolderId = child.Id,
                        DirPath = childDir,
                        DisplayName = (depth > 0 ? "↳ " : "") + (child.Name ?? "SFolder"),
                        Depth = depth + 1
                    });
                    if (depth < 3) sfQueue.Enqueue(Tuple.Create(child, depth + 1));
                }

                // 2) Stock Windows folders inside cur (and 1 level of normal subfolders inside them!)
                foreach (AppEntry it in cur.Items)
                {
                    if (list.Count >= 12) break;
                    if (it.IsSubFolder || it.IsUrl || string.IsNullOrWhiteSpace(it.Target)) continue;
                    string cleanDir = it.Target.TrimEnd('\\');
                    if (!Directory.Exists(cleanDir) || seenDirs.Contains(cleanDir)) continue;
                    if (!string.IsNullOrEmpty(cleanExclDir) && (string.Equals(cleanDir, cleanExclDir, StringComparison.OrdinalIgnoreCase) || cleanDir.StartsWith(cleanExclDir + "\\", StringComparison.OrdinalIgnoreCase))) continue;
                    seenDirs.Add(cleanDir);
                    string dName = IOPath.GetFileName(cleanDir);
                    if (string.IsNullOrEmpty(dName)) dName = it.Name;
                    list.Add(new DropTargetChip
                    {
                        IsSuperFolder = false,
                        FolderId = null,
                        DirPath = cleanDir,
                        DisplayName = (depth > 0 ? "↳ " : "") + dName,
                        Depth = depth + 1
                    });

                    // Also include immediate stock subfolders inside this stock folder if room remains
                    try
                    {
                        foreach (string subDir in Directory.GetDirectories(cleanDir))
                        {
                            if (list.Count >= 12) break;
                            string cs = subDir.TrimEnd('\\');
                            if (seenDirs.Contains(cs)) continue;
                            FileAttributes fa = File.GetAttributes(cs);
                            if ((fa & FileAttributes.Hidden) != 0 || (fa & FileAttributes.System) != 0) continue;
                            seenDirs.Add(cs);
                            list.Add(new DropTargetChip
                            {
                                IsSuperFolder = false,
                                FolderId = null,
                                DirPath = cs,
                                DisplayName = "↳ " + IOPath.GetFileName(cs),
                                Depth = depth + 2
                            });
                        }
                    }
                    catch { }
                }
            }
            return list;
        }

        public bool ShowNearTile(FolderTileWindow targetTile, string excludeDraggingId, DropOverlayMode mode, string excludeDirPath)
        {
            if (targetTile == null) return false;
            FolderData rootData = AppController.Instance.GetFolderById(targetTile.FolderId);
            List<DropTargetChip> innerTargets = CollectInnerTargets(rootData, excludeDraggingId, excludeDirPath);

            // In FilesOnly mode, ONLY show overlay when there is at least 1 inner folder to choose from!
            if (mode == DropOverlayMode.FilesOnly && innerTargets.Count == 0)
            {
                HideOverlay();
                return false;
            }

            _anchorTile = targetTile;
            Mode = mode;
            RootTargetFolderId = targetTile.FolderId;
            ActiveTargetFolderId = targetTile.FolderId;
            ActiveTargetNormalDir = null;
            bool extDrag = (mode == DropOverlayMode.ExternalFolder || mode == DropOverlayMode.FilesOnly);
            IsHitTestVisible = extDrag;
            AllowDrop = extDrag;
            _canvas.Background = extDrag ? StyleUtil.MakeBrush("#000000", 0.01) : WpfBrushes.Transparent;

            bool showChoiceCards = (mode != DropOverlayMode.FilesOnly);
            _cardMerge.Visibility = showChoiceCards ? Visibility.Visible : Visibility.Collapsed;
            _cardNest.Visibility = showChoiceCards ? Visibility.Visible : Visibility.Collapsed;

            foreach (DropTargetChip ci in _subChips) _canvas.Children.Remove(ci.ChipBorder);
            _subChips.Clear();

            double dpiX = 1.0, dpiY = 1.0;
            PresentationSource psrc = PresentationSource.FromVisual(targetTile);
            if (psrc != null && psrc.CompositionTarget != null) { dpiX = psrc.CompositionTarget.TransformToDevice.M11; dpiY = psrc.CompositionTarget.TransformToDevice.M22; }
            double cx = targetTile.Left + targetTile.Width / 2.0;
            double cy = targetTile.Top + targetTile.Height / 2.0;
            WinForms.Screen scr = WinForms.Screen.FromPoint(new System.Drawing.Point((int)(cx * dpiX), (int)(cy * dpiY)));
            _waL = scr.WorkingArea.Left / dpiX; _waT = scr.WorkingArea.Top / dpiY;
            _waR = scr.WorkingArea.Right / dpiX; _waB = scr.WorkingArea.Bottom / dpiY;
            _rootTileRect = new Rect(targetTile.Left, targetTile.Top, targetTile.Width, targetTile.Height);

            // Multi-row chip layout (max 4 chips per row, neatly stacked above tile or below if near screen top!)
            double chipH = 30.0, chipGapX = 6.0, chipGapY = 6.0;
            int maxPerRow = 4;
            int rowCount = innerTargets.Count > 0 ? (int)Math.Ceiling((double)innerTargets.Count / maxPerRow) : 0;
            double totalChipsH = rowCount > 0 ? (rowCount * chipH + (rowCount - 1) * chipGapY) : 0;
            bool chipsAbove = (targetTile.Top - totalChipsH - 14) >= (_waT + 12);

            double cardW = 128, cardH = 64, gap = 12;
            double minX = targetTile.Left - (showChoiceCards ? (gap + cardW + 14) : 14);
            double maxX = targetTile.Left + targetTile.Width + (showChoiceCards ? (gap + cardW + 14) : 14);
            double minY = targetTile.Top - 16;
            double maxY = targetTile.Top + targetTile.Height + 16;

            // Compute exact screen Rects for every chip across all rows
            List<Rect> chipRects = new List<Rect>();
            for (int r = 0; r < rowCount; r++)
            {
                int startI = r * maxPerRow;
                int cnt = Math.Min(maxPerRow, innerTargets.Count - startI);
                double rowW = 0;
                double[] widths = new double[cnt];
                for (int k = 0; k < cnt; k++)
                {
                    double w = Math.Max(82, Math.Min(138, 36 + (innerTargets[startI + k].DisplayName ?? "").Length * 7.0));
                    widths[k] = w;
                    rowW += w;
                }
                if (cnt > 1) rowW += (cnt - 1) * chipGapX;

                double sidePad = showChoiceCards ? (cardW + gap + 10) : 12;
                double rowX = Math.Max(_waL + sidePad, Math.Min(cx - rowW / 2.0, _waR - rowW - sidePad));
                double rowY = chipsAbove
                    ? (targetTile.Top - 12 - (r + 1) * chipH - r * chipGapY)
                    : (targetTile.Top + targetTile.Height + 12 + r * (chipH + chipGapY));

                double curX = rowX;
                for (int k = 0; k < cnt; k++)
                {
                    Rect cr = new Rect(curX, rowY, widths[k], chipH);
                    chipRects.Add(cr);
                    minX = Math.Min(minX, cr.Left - (showChoiceCards ? (cardW + gap + 12) : 10));
                    maxX = Math.Max(maxX, cr.Right + (showChoiceCards ? (cardW + gap + 12) : 10));
                    minY = Math.Min(minY, cr.Top - (showChoiceCards ? (cardH / 2.0 + 10) : 10));
                    maxY = Math.Max(maxY, cr.Bottom + (showChoiceCards ? (cardH / 2.0 + 10) : 10));
                    curX += widths[k] + chipGapX;
                }
            }

            minX = Math.Max(_waL, minX);
            minY = Math.Max(_waT, minY);
            maxX = Math.Min(_waR, maxX);
            maxY = Math.Min(_waB, maxY);

            _winMinX = minX; _winMinY = minY;
            Left = minX; Top = minY;
            Width = Math.Max(180, maxX - minX);
            Height = Math.Max(110, maxY - minY);

            for (int i = 0; i < innerTargets.Count; i++)
            {
                DropTargetChip item = innerTargets[i];
                Rect cr = chipRects[i];
                ScaleTransform sc = new ScaleTransform(0.75, 0.75);
                string prefixIcon = item.IsSuperFolder ? "⊞ " : "📁 ";
                Border chip = new Border
                {
                    Width = cr.Width, Height = cr.Height, CornerRadius = new CornerRadius(10),
                    Background = StyleUtil.MakeBrush("#101013", 0.94),
                    BorderBrush = StyleUtil.MakeBrush(item.IsSuperFolder ? "#FFFFFF" : "#D4D4D8", item.IsSuperFolder ? 0.30 : 0.24),
                    BorderThickness = new Thickness(1.2),
                    Padding = new Thickness(8, 0, 8, 0),
                    RenderTransformOrigin = new WpfPoint(0.5, 0.5),
                    RenderTransform = sc,
                    Child = new TextBlock
                    {
                        Text = prefixIcon + item.DisplayName, FontSize = 11, FontWeight = FontWeights.SemiBold,
                        Foreground = WpfBrushes.White, VerticalAlignment = WpfVerticalAlignment.Center,
                        HorizontalAlignment = WpfHorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis
                    }
                };
                Canvas.SetLeft(chip, cr.Left - _winMinX);
                Canvas.SetTop(chip, cr.Top - _winMinY);
                Panel.SetZIndex(chip, 5);
                _canvas.Children.Add(chip);
                item.ChipBorder = chip;
                item.Scale = sc;
                item.ScreenRect = cr;
                _subChips.Add(item);

                BackEase ce = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.25 };
                DoubleAnimation csx = new DoubleAnimation(0.65, 1.0, TimeSpan.FromMilliseconds(170 + Math.Min(i, 6) * 20)) { EasingFunction = ce };
                DoubleAnimation csy = new DoubleAnimation(0.65, 1.0, TimeSpan.FromMilliseconds(170 + Math.Min(i, 6) * 20)) { EasingFunction = ce };
                Timeline.SetDesiredFrameRate(csx, 120); Timeline.SetDesiredFrameRate(csy, 120);
                sc.BeginAnimation(ScaleTransform.ScaleXProperty, csx);
                sc.BeginAnimation(ScaleTransform.ScaleYProperty, csy);
            }

            HoveredChoice = FolderMergeChoice.Cancel;
            UpdateHighlight(FolderMergeChoice.Cancel);
            if (!IsVisible) Show();
            BeginAnimation(Window.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(140)));
            if (showChoiceCards) PlaceAndAnimateChoiceCards(_rootTileRect);
            else { _mergeRect = Rect.Empty; _nestRect = Rect.Empty; }

            if (extDrag)
            {
                _extOutsideSince = DateTime.MaxValue;
                _extLmbUpSince = DateTime.MaxValue;
                if (_extWatchTimer == null)
                {
                    _extWatchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };
                    _extWatchTimer.Tick += delegate
                    {
                        if (!IsExternalDrag || !IsVisible) { _extWatchTimer.Stop(); return; }
                        bool lmb = (Win32Native.GetAsyncKeyState(0x01) & 0x8000) != 0;
                        if (!lmb)
                        {
                            if (_extLmbUpSince == DateTime.MaxValue) _extLmbUpSince = DateTime.UtcNow;
                            else if ((DateTime.UtcNow - _extLmbUpSince).TotalMilliseconds > 350) HideOverlay();
                            return;
                        }
                        _extLmbUpSince = DateTime.MaxValue;
                        System.Drawing.Point cp = WinForms.Cursor.Position;
                        if (!IsCursorWithinZone(cp))
                        {
                            if (_extOutsideSince == DateTime.MaxValue) _extOutsideSince = DateTime.UtcNow;
                            else if ((DateTime.UtcNow - _extOutsideSince).TotalMilliseconds > 350) HideOverlay();
                        }
                        else _extOutsideSince = DateTime.MaxValue;
                    };
                }
                _extWatchTimer.Start();
            }
            return true;
        }

        private void PlaceAndAnimateChoiceCards(Rect anchor)
        {
            double cardW = 128, cardH = 64, gap = 12;
            double acx = anchor.Left + anchor.Width / 2.0;
            double acy = anchor.Top + anchor.Height / 2.0;
            bool canLeft = (anchor.Left - gap - cardW) >= (_waL + 6);
            bool canRight = (anchor.Left + anchor.Width + gap + cardW) <= (_waR - 6);

            double mx, my, nx, ny;
            if (canLeft && canRight)
            {
                mx = anchor.Left - gap - cardW;
                my = acy - cardH / 2.0;
                nx = anchor.Left + anchor.Width + gap;
                ny = acy - cardH / 2.0;
            }
            else if (canRight)
            {
                mx = anchor.Left + anchor.Width + gap;
                my = Math.Max(_waT + 6, acy - cardH - 4);
                nx = mx;
                ny = my + cardH + 8;
            }
            else
            {
                mx = anchor.Left - gap - cardW;
                my = Math.Max(_waT + 6, acy - cardH - 4);
                nx = mx;
                ny = my + cardH + 8;
            }

            my = Math.Max(_waT + 6, Math.Min(my, _waB - cardH - 6));
            ny = Math.Max(_waT + 6, Math.Min(ny, _waB - cardH - 6));

            Canvas.SetLeft(_cardMerge, mx - _winMinX);
            Canvas.SetTop(_cardMerge, my - _winMinY);
            Canvas.SetLeft(_cardNest, nx - _winMinX);
            Canvas.SetTop(_cardNest, ny - _winMinY);
            Panel.SetZIndex(_cardMerge, 20);
            Panel.SetZIndex(_cardNest, 20);

            _mergeRect = new Rect(mx, my, cardW, cardH);
            _nestRect = new Rect(nx, ny, cardW, cardH);

            double startMx = (acx - cardW / 2.0) - mx;
            double startMy = (acy - cardH / 2.0) - my;
            double startNx = (acx - cardW / 2.0) - nx;
            double startNy = (acy - cardH / 2.0) - ny;

            BackEase flyEase = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.28 };
            TimeSpan dur = TimeSpan.FromMilliseconds(210);

            DoubleAnimation amx = new DoubleAnimation(startMx, 0.0, dur) { EasingFunction = flyEase };
            DoubleAnimation amy = new DoubleAnimation(startMy, 0.0, dur) { EasingFunction = flyEase };
            DoubleAnimation anx = new DoubleAnimation(startNx, 0.0, dur) { EasingFunction = flyEase };
            DoubleAnimation any = new DoubleAnimation(startNy, 0.0, dur) { EasingFunction = flyEase };
            DoubleAnimation smx = new DoubleAnimation(0.35, 1.0, dur) { EasingFunction = flyEase };
            DoubleAnimation smy = new DoubleAnimation(0.35, 1.0, dur) { EasingFunction = flyEase };
            DoubleAnimation snx = new DoubleAnimation(0.35, 1.0, dur) { EasingFunction = flyEase };
            DoubleAnimation sny = new DoubleAnimation(0.35, 1.0, dur) { EasingFunction = flyEase };
            Timeline.SetDesiredFrameRate(amx, 120); Timeline.SetDesiredFrameRate(anx, 120);
            Timeline.SetDesiredFrameRate(smx, 120); Timeline.SetDesiredFrameRate(snx, 120);

            _trMerge.BeginAnimation(TranslateTransform.XProperty, amx);
            _trMerge.BeginAnimation(TranslateTransform.YProperty, amy);
            _trNest.BeginAnimation(TranslateTransform.XProperty, anx);
            _trNest.BeginAnimation(TranslateTransform.YProperty, any);
            _scMerge.BeginAnimation(ScaleTransform.ScaleXProperty, smx);
            _scMerge.BeginAnimation(ScaleTransform.ScaleYProperty, smy);
            _scNest.BeginAnimation(ScaleTransform.ScaleXProperty, snx);
            _scNest.BeginAnimation(ScaleTransform.ScaleYProperty, sny);
        }

        private void UpdateChipHighlights()
        {
            bool anyChipActive = (!string.IsNullOrEmpty(ActiveTargetNormalDir)) || (ActiveTargetFolderId != RootTargetFolderId);
            foreach (DropTargetChip ci in _subChips)
            {
                bool active = ci.IsSuperFolder
                    ? (string.IsNullOrEmpty(ActiveTargetNormalDir) && ci.FolderId == ActiveTargetFolderId)
                    : (!string.IsNullOrEmpty(ActiveTargetNormalDir) && string.Equals(ci.DirPath, ActiveTargetNormalDir, StringComparison.OrdinalIgnoreCase));
                ci.ChipBorder.Background = active ? StyleUtil.MakeBrush("#F4F4F5", 0.96) : StyleUtil.MakeBrush("#101013", 0.94);
                ci.ChipBorder.BorderBrush = active ? WpfBrushes.White : StyleUtil.MakeBrush("#FFFFFF", 0.28);
                ci.ChipBorder.Opacity = (anyChipActive && !active && Mode != DropOverlayMode.FilesOnly) ? 0.45 : 1.0;
                Panel.SetZIndex(ci.ChipBorder, active ? 15 : 5);
                TextBlock tb = ci.ChipBorder.Child as TextBlock;
                if (tb != null) tb.Foreground = active ? StyleUtil.MakeBrush("#09090B", 1.0) : WpfBrushes.White;
                DoubleAnimation sa = new DoubleAnimation(active ? 1.07 : 1.0, TimeSpan.FromMilliseconds(120)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                Timeline.SetDesiredFrameRate(sa, 120);
                ci.Scale.BeginAnimation(ScaleTransform.ScaleXProperty, sa);
                ci.Scale.BeginAnimation(ScaleTransform.ScaleYProperty, sa);
            }
        }

        public bool IsCursorWithinZone(System.Drawing.Point screenPx)
        {
            if (!IsVisible) return false;
            double dpiX = 1.0, dpiY = 1.0;
            PresentationSource psrc = PresentationSource.FromVisual(this);
            if (psrc != null && psrc.CompositionTarget != null) { dpiX = psrc.CompositionTarget.TransformToDevice.M11; dpiY = psrc.CompositionTarget.TransformToDevice.M22; }
            double x = screenPx.X / dpiX;
            double y = screenPx.Y / dpiY;
            return x >= (Left - 24) && x <= (Left + Width + 24) && y >= (Top - 24) && y <= (Top + Height + 24);
        }

        public FolderMergeChoice HitTestCursor(System.Drawing.Point screenPx)
        {
            if (!IsVisible) return FolderMergeChoice.Cancel;
            double dpiX = 1.0, dpiY = 1.0;
            PresentationSource psrc = PresentationSource.FromVisual(this);
            if (psrc != null && psrc.CompositionTarget != null) { dpiX = psrc.CompositionTarget.TransformToDevice.M11; dpiY = psrc.CompositionTarget.TransformToDevice.M22; }
            double x = screenPx.X / dpiX;
            double y = screenPx.Y / dpiY;

            bool showCards = (Mode != DropOverlayMode.FilesOnly);
            FolderMergeChoice hit = FolderMergeChoice.Cancel;
            if (showCards)
            {
                if (x >= _mergeRect.Left - 8 && x <= _mergeRect.Right + 8 && y >= _mergeRect.Top - 8 && y <= _mergeRect.Bottom + 8)
                    hit = FolderMergeChoice.MergeFiles;
                else if (x >= _nestRect.Left - 8 && x <= _nestRect.Right + 8 && y >= _nestRect.Top - 8 && y <= _nestRect.Bottom + 8)
                    hit = FolderMergeChoice.NestFolder;
            }

            if (hit == FolderMergeChoice.Cancel)
            {
                bool hoveredChip = false;
                foreach (DropTargetChip ci in _subChips)
                {
                    if (x >= ci.ScreenRect.Left - 4 && x <= ci.ScreenRect.Right + 4 && y >= ci.ScreenRect.Top - 4 && y <= ci.ScreenRect.Bottom + 4)
                    {
                        hoveredChip = true;
                        bool changed = ci.IsSuperFolder
                            ? (!string.IsNullOrEmpty(ActiveTargetNormalDir) || ActiveTargetFolderId != ci.FolderId)
                            : (!string.Equals(ActiveTargetNormalDir ?? "", ci.DirPath, StringComparison.OrdinalIgnoreCase));
                        if (changed)
                        {
                            if (ci.IsSuperFolder) { ActiveTargetFolderId = ci.FolderId; ActiveTargetNormalDir = null; }
                            else { ActiveTargetFolderId = null; ActiveTargetNormalDir = ci.DirPath; }
                            UpdateChipHighlights();
                            if (showCards) PlaceAndAnimateChoiceCards(ci.ScreenRect);
                        }
                        break;
                    }
                }
                if (!hoveredChip && x >= _rootTileRect.Left - 4 && x <= _rootTileRect.Right + 4 && y >= _rootTileRect.Top - 4 && y <= _rootTileRect.Bottom + 4)
                {
                    if (!string.IsNullOrEmpty(ActiveTargetNormalDir) || ActiveTargetFolderId != RootTargetFolderId)
                    {
                        ActiveTargetFolderId = RootTargetFolderId;
                        ActiveTargetNormalDir = null;
                        UpdateChipHighlights();
                        if (showCards) PlaceAndAnimateChoiceCards(_rootTileRect);
                    }
                }
            }

            if (hit != HoveredChoice)
            {
                HoveredChoice = hit;
                UpdateHighlight(hit);
            }
            return hit;
        }

        private void UpdateHighlight(FolderMergeChoice c)
        {
            ApplyCardState(_cardMerge, _scMerge, c == FolderMergeChoice.MergeFiles);
            ApplyCardState(_cardNest, _scNest, c == FolderMergeChoice.NestFolder);
        }

        private void ApplyCardState(Border b, ScaleTransform sc, bool active)
        {
            b.Background = active ? StyleUtil.MakeBrush("#F4F4F5", 0.96) : StyleUtil.MakeBrush("#101013", 0.96);
            b.BorderBrush = active ? StyleUtil.MakeBrush("#FFFFFF", 1.0) : StyleUtil.MakeBrush("#FFFFFF", 0.30);
            StackPanel sp = b.Child as StackPanel;
            if (sp != null && sp.Children.Count >= 2)
            {
                TextBlock t1 = sp.Children[0] as TextBlock;
                TextBlock t2 = sp.Children[1] as TextBlock;
                if (t1 != null) t1.Foreground = active ? StyleUtil.MakeBrush("#09090B", 1.0) : WpfBrushes.White;
                if (t2 != null) t2.Foreground = active ? StyleUtil.MakeBrush("#3F3F46", 1.0) : StyleUtil.MakeBrush("#A1A1AA", 1.0);
            }
            DoubleAnimation sa = new DoubleAnimation(active ? 1.09 : 1.0, TimeSpan.FromMilliseconds(120)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            Timeline.SetDesiredFrameRate(sa, 120);
            sc.BeginAnimation(ScaleTransform.ScaleXProperty, sa);
            sc.BeginAnimation(ScaleTransform.ScaleYProperty, sa);
        }

        public void HideOverlay()
        {
            if (_extWatchTimer != null) _extWatchTimer.Stop();
            Mode = DropOverlayMode.SuperFolder;
            IsHitTestVisible = false;
            AllowDrop = false;
            HoveredChoice = FolderMergeChoice.Cancel;
            ActiveTargetNormalDir = null;
            if (IsVisible) Hide();
        }
    }

    public enum DeleteChoice { Cancel, RestoreToDesktop, DeleteEverything }

    public class DeleteFolderDialog : Window
    {
        public DeleteChoice Choice { get; private set; }

        public DeleteFolderDialog(string folderName, int itemCount)
        {
            Choice = DeleteChoice.Cancel;
            Width = 420; Height = 235;
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = WpfBrushes.Transparent;
            WindowStartupLocation = WindowStartupLocation.CenterScreen; Topmost = true; FontFamily = StyleUtil.AppFont;

            Border shell = new Border
            {
                CornerRadius = new CornerRadius(16), Background = StyleUtil.MakeBrush("#101013", 0.98),
                BorderBrush = StyleUtil.MakeLiquidRimBrush("#EF4444", 0.55), BorderThickness = new Thickness(1), Padding = new Thickness(20)
            };

            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = string.Format("Удалить папку «{0}»?", folderName), FontSize = 16, FontWeight = FontWeights.Bold, Foreground = WpfBrushes.White, Margin = new Thickness(0, 0, 0, 8) });
            sp.Children.Add(new TextBlock
            {
                Text = itemCount > 0 ? string.Format("Внутри находится объектов: {0}. Выбери, что сделать с файлами и ярлыками:", itemCount) : "Папка пуста. Удалить её с рабочего стола?",
                FontSize = 12.5, Foreground = StyleUtil.MakeBrush("#8E8E93", 1.0), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 16)
            });

            StackPanel btns = new StackPanel();
            Border btnRestore = StyleUtil.MakePillButton("↩ Удалить папку и вернуть ярлыки на стол", "#3A3A42", "#52525B", delegate { Choice = DeleteChoice.RestoreToDesktop; Close(); });
            btnRestore.Margin = new Thickness(0, 0, 0, 8);
            btns.Children.Add(btnRestore);

            if (itemCount > 0)
            {
                Border btnNuke = StyleUtil.MakePillButton("🗑 Удалить папку вместе со всеми файлами внутри", "#991B1B", "#DC2626", delegate { Choice = DeleteChoice.DeleteEverything; Close(); });
                btnNuke.Margin = new Thickness(0, 0, 0, 8);
                btns.Children.Add(btnNuke);
            }

            Border btnCancel = StyleUtil.MakePillButton("Отмена", "#1E1E24", "#2E2E36", delegate { Choice = DeleteChoice.Cancel; Close(); });
            btnCancel.Margin = new Thickness(0);
            btns.Children.Add(btnCancel);

            sp.Children.Add(btns);
            shell.Child = sp;
            Content = shell;
        }
    }

    // ==================== MAIN APP CONTROLLER ====================

    public class AppController
    {
        public static AppController Instance;
        public const string PipeName = "GlassFoldersWin11Pipe";

        public AppConfig Config { get; private set; }
        public string BaseDir { get; private set; }
        public string ConfigPath { get; private set; }

        private readonly Dictionary<string, FolderTileWindow> _tiles = new Dictionary<string, FolderTileWindow>();
        public static bool LastDragHandledInternally;
        public static bool IsFileDragInProgress;
        public static DateTime SuppressAutoCloseUntil = DateTime.MinValue;
        private readonly Dictionary<string, FolderPopupWindow> _openPopups = new Dictionary<string, FolderPopupWindow>();
        private FolderDropOverlayWindow _dropOverlay;
        private DispatcherTimer _desktopClickTimer;
        private bool _wasLmbDown;
        private bool _deskClickPending;
        private System.Drawing.Point _deskClickDownPt;
        private TrashDropZoneWindow _trashZone;
        private SettingsWindow _settingsWindow;
        private WinForms.NotifyIcon _trayIcon;
        private DispatcherTimer _saveDebounce;
        private bool _isShuttingDown;
        private DispatcherTimer _rmbTrackerTimer;
        private bool _wasRmbDown;
        private System.Drawing.Point _lastDesktopRmbPt;
        private DateTime _lastDesktopRmbTime = DateTime.MinValue;

        public AppController()
        {
            Instance = this;
            BaseDir = AppDomain.CurrentDomain.BaseDirectory;
            ConfigPath = IOPath.Combine(BaseDir, "settings.xml");
            LoadConfig();
        }

        public void Start(bool createFolderAtCursor)
        {
            StyleUtil.RegisterGlobalModernScrollBarStyle();

            _saveDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(260) };
            _saveDebounce.Tick += delegate { _saveDebounce.Stop(); SaveConfigImmediate(); };

            _dropOverlay = new FolderDropOverlayWindow();
            _desktopClickTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(35) };
            _desktopClickTimer.Tick += delegate
            {
                if (_openPopups.Count == 0) { _desktopClickTimer.Stop(); _wasLmbDown = false; return; }
                if (!IsFileDragInProgress && DateTime.UtcNow > SuppressAutoCloseUntil && Win32Native.IsForegroundExternalApp())
                {
                    CloseAllPopups();
                    return;
                }
                bool lmb = (Win32Native.GetAsyncKeyState(0x01) & 0x8000) != 0;
                if (lmb && !_wasLmbDown)
                {
                    System.Drawing.Point pt = WinForms.Cursor.Position;
                    if (Win32Native.IsPointOnDesktopWallpaper(pt))
                    {
                        _deskClickPending = true;
                        _deskClickDownPt = pt;
                    }
                    else
                    {
                        _deskClickPending = false;
                    }
                }
                else if (!lmb && _wasLmbDown)
                {
                    if (_deskClickPending)
                    {
                        _deskClickPending = false;
                        System.Drawing.Point upPt = WinForms.Cursor.Position;
                        double dist = Math.Sqrt(Math.Pow(upPt.X - _deskClickDownPt.X, 2) + Math.Pow(upPt.Y - _deskClickDownPt.Y, 2));
                        if (dist < 8.0 && Win32Native.IsPointOnDesktopWallpaper(upPt))
                        {
                            CloseAllPopups();
                        }
                    }
                }
                _wasLmbDown = lmb;
            };
            _rmbTrackerTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(45) };
            _rmbTrackerTimer.Tick += delegate
            {
                bool rmb = (Win32Native.GetAsyncKeyState(0x02) & 0x8000) != 0;
                if (rmb && !_wasRmbDown)
                {
                    System.Drawing.Point pt = WinForms.Cursor.Position;
                    if (Win32Native.IsPointOnDesktopWallpaper(pt))
                    {
                        _lastDesktopRmbPt = pt;
                        _lastDesktopRmbTime = DateTime.UtcNow;
                    }
                }
                _wasRmbDown = rmb;
            };
            _rmbTrackerTimer.Start();

            _trashZone = new TrashDropZoneWindow();
            SetupTray();
            StartPipeServer();

            foreach (FolderData f in Config.Folders) { if (!f.IsNested) CreateTileWindow(f); }
            if (createFolderAtCursor) CreateFolderAtMouseCursor();

            ApplyAutostart();
            DesktopVault.EnsureVaultRootExists();

            DispatcherTimer trimTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            trimTimer.Tick += delegate { trimTimer.Stop(); Win32Native.TrimMemory(); };
            trimTimer.Start();

            // Live 2-way sync with Explorer every 1.5s so moving/deleting files in Explorer immediately updates glass folders!
            DispatcherTimer syncTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
            syncTimer.Tick += delegate
            {
                bool anyChanged = false;
                foreach (FolderData f in Config.Folders)
                {
                    if (DesktopVault.SyncFolderWithDisk(f))
                    {
                        anyChanged = true;
                        RefreshTileById(f.Id);
                    }
                }
                    if (anyChanged)
                {
                    SaveConfig();
                    foreach (FolderPopupWindow pw in new List<FolderPopupWindow>(_openPopups.Values)) { if (pw.IsOpen) pw.RefreshCurrentView(); }
                }
            };
            syncTimer.Start();
        }

        private void StartPipeServer()
        {
            Thread t = new Thread(delegate()
            {
                while (!_isShuttingDown)
                {
                    try
                    {
                        using (NamedPipeServerStream server = new NamedPipeServerStream(PipeName, PipeDirection.In))
                        {
                            server.WaitForConnection();
                            using (StreamReader sr = new StreamReader(server, Encoding.UTF8))
                            {
                                string cmd = (sr.ReadLine() ?? "").Trim();
                                if (cmd == "NEW_FOLDER") WpfApplication.Current.Dispatcher.BeginInvoke(new Action(delegate { CreateFolderAtMouseCursor(); }));
                                else if (cmd == "OPEN_SETTINGS") WpfApplication.Current.Dispatcher.BeginInvoke(new Action(delegate { OpenSettings(null); }));
                                else if (cmd.StartsWith("CONVERT_FOLDER|"))
                                {
                                    string targetDir = cmd.Substring("CONVERT_FOLDER|".Length).Trim();
                                    WpfApplication.Current.Dispatcher.BeginInvoke(new Action(delegate { ConvertSingleDesktopFolderToSuper(targetDir); }));
                                }
                            }
                        }
                    }
                    catch { Thread.Sleep(200); }
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        public void CreateFolderAtMouseCursor()
        {
            System.Drawing.Point pt = WinForms.Cursor.Position;
            if ((DateTime.UtcNow - _lastDesktopRmbTime).TotalSeconds < 12.0)
            {
                pt = _lastDesktopRmbPt;
                _lastDesktopRmbTime = DateTime.MinValue;
            }
            double dpiX = 1.0, dpiY = 1.0;
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) { dpiX = g.DpiX / 96.0; dpiY = g.DpiY / 96.0; }
            }
            catch { }

            int tileW = StyleUtil.ComputeClosedWidth(Config.Settings.ClosedCols, Config.Settings.ClosedCellPx);
            int tileH = StyleUtil.ComputeClosedHeight(Config.Settings.ClosedRows, Config.Settings.ClosedCellPx);
            double winW = Math.Max(tileW + 24, 80);
            double winH = tileH + (Config.Settings.ShowLabel ? 36 : 22);
            double x = Math.Max(4, (pt.X / dpiX) - (winW / 2.0));
            double y = Math.Max(4, (pt.Y / dpiY) - (winH / 2.0));
            WpfPoint snapped = ResolveNoOverlap("", x, y, winW, winH);
            AddNewFolder(null, snapped.X, snapped.Y);
        }

        public void SetAllPopupsTopmost(bool topmost)
        {
            foreach (FolderPopupWindow pw in new List<FolderPopupWindow>(_openPopups.Values))
            {
                if (pw != null && pw.IsOpen) { try { pw.Topmost = topmost; } catch { } }
            }
        }

        public void NotifyDragStart()
        {
            SetAllPopupsTopmost(false);
            if (_trashZone != null) _trashZone.ShowAtConfiguredPosition();
        }

        private string _hoveredMergeTargetId;

        public void ParkManagedDesktopIcons()
        {
            if (Config == null || Config.Folders == null || Config.Folders.Count == 0) return;
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (FolderData f in Config.Folders)
            {
                if (!string.IsNullOrWhiteSpace(f.StorageFolderName)) names.Add(f.StorageFolderName);
                if (!string.IsNullOrWhiteSpace(f.Name)) names.Add(f.Name);
            }
            Win32Native.ParkDesktopIconsOffscreen(names);
        }

        public FolderData GetFolderById(string id)
        {
            if (string.IsNullOrEmpty(id) || Config == null || Config.Folders == null) return null;
            return Config.Folders.FirstOrDefault(f => f.Id == id);
        }

        private bool IsDescendantOf(string candidateId, string ancestorId)
        {
            string cur = candidateId;
            int guard = 0;
            while (!string.IsNullOrEmpty(cur) && guard++ < 20)
            {
                if (cur == ancestorId) return true;
                FolderData f = GetFolderById(cur);
                cur = f != null ? f.ParentFolderId : null;
            }
            return false;
        }

        private FolderTileWindow FindMergeTargetTile(string draggingId)
        {
            FolderTileWindow src;
            if (!_tiles.TryGetValue(draggingId, out src)) return null;
            double cx = src.Left + src.Width / 2.0;
            double cy = src.Top + src.Height / 2.0;
            foreach (KeyValuePair<string, FolderTileWindow> kv in _tiles)
            {
                if (kv.Key == draggingId) continue;
                if (IsDescendantOf(kv.Key, draggingId)) continue;
                FolderTileWindow t = kv.Value;
                if (cx >= t.Left + 4 && cx <= t.Left + t.Width - 4 && cy >= t.Top + 4 && cy <= t.Top + t.Height - 4)
                {
                    return t;
                }
            }
            return null;
        }

        public void ShowExternalFolderDropOverlay(FolderTileWindow tile, string draggedDirPath)
        {
            if (tile == null || _dropOverlay == null) return;
            if (_dropOverlay.IsVisible && _dropOverlay.Mode == DropOverlayMode.ExternalFolder && _dropOverlay.RootTargetFolderId == tile.FolderId)
            {
                _dropOverlay.HitTestCursor(WinForms.Cursor.Position);
                return;
            }
            _dropOverlay.ShowNearTile(tile, null, DropOverlayMode.ExternalFolder, draggedDirPath);
        }

        public void ShowExternalFilesDropOverlay(FolderTileWindow tile)
        {
            if (tile == null || _dropOverlay == null) return;
            if (_dropOverlay.IsVisible && _dropOverlay.Mode == DropOverlayMode.FilesOnly && _dropOverlay.RootTargetFolderId == tile.FolderId)
            {
                _dropOverlay.HitTestCursor(WinForms.Cursor.Position);
                return;
            }
            _dropOverlay.ShowNearTile(tile, null, DropOverlayMode.FilesOnly, null);
        }

        public void HideExternalFolderDropOverlay()
        {
            if (_dropOverlay != null && _dropOverlay.IsExternalDrag) _dropOverlay.HideOverlay();
        }

        public void ClearMergeHover()
        {
            if (!string.IsNullOrEmpty(_hoveredMergeTargetId))
            {
                FolderTileWindow prev;
                if (_tiles.TryGetValue(_hoveredMergeTargetId, out prev)) prev.SetDropTargetHighlight(false);
                _hoveredMergeTargetId = null;
            }
            if (_dropOverlay != null) _dropOverlay.HideOverlay();
        }

        public void NotifyDragMove(string draggingId)
        {
            bool overTrash = false;
            if (_trashZone != null && _trashZone.IsVisible)
            {
                overTrash = _trashZone.IsPointOver(WinForms.Cursor.Position);
                _trashZone.SetHighlighted(overTrash);
            }
            if (overTrash) { ClearMergeHover(); return; }

            if (_dropOverlay != null && _dropOverlay.IsVisible && !string.IsNullOrEmpty(_hoveredMergeTargetId))
            {
                System.Drawing.Point curPt = WinForms.Cursor.Position;
                _dropOverlay.HitTestCursor(curPt);
                if (_dropOverlay.IsCursorWithinZone(curPt)) return;
            }

            FolderTileWindow hit = FindMergeTargetTile(draggingId);
            string hitId = hit != null ? hit.FolderId : null;
            if (hitId != _hoveredMergeTargetId)
            {
                ClearMergeHover();
                if (hit != null)
                {
                    _hoveredMergeTargetId = hitId;
                    hit.SetDropTargetHighlight(true);
                    if (_dropOverlay != null) _dropOverlay.ShowNearTile(hit, draggingId, DropOverlayMode.SuperFolder, null);
                }
            }
        }

        public bool CheckAndHandleFolderMergeDrop(string draggingId, double origLeft, double origTop)
        {
            FolderMergeChoice overlayChoice = (_dropOverlay != null && _dropOverlay.IsVisible) ? _dropOverlay.HitTestCursor(WinForms.Cursor.Position) : FolderMergeChoice.Cancel;

            // Check if dropped directly into any OPEN Super Folder popup (main pane or attached right sub-pane)!
            if (overlayChoice == FolderMergeChoice.Cancel)
            {
                System.Drawing.Point curPt = WinForms.Cursor.Position;
                double dpiX, dpiY;
                Win32Native.GetDesktopDpiScale(out dpiX, out dpiY);
                double cx = curPt.X / dpiX, cy = curPt.Y / dpiY;
                foreach (KeyValuePair<string, FolderPopupWindow> kv in _openPopups)
                {
                    FolderPopupWindow pw = kv.Value;
                    if (!pw.IsOpen || pw.CurrentFolder == null) continue;
                    if (cx >= pw.Left && cx <= pw.Left + pw.Width && cy >= pw.Top && cy <= pw.Top + pw.Height)
                    {
                        FolderData dstPane = pw.GetTargetFolderAtScreenX(cx);
                        if (dstPane != null && dstPane.Id != draggingId && !IsDescendantOf(dstPane.Id, draggingId))
                        {
                            ClearMergeHover();
                            ClosePopupIfShowing(draggingId);
                            if (MoveSubFolderIntoFolder(draggingId, dstPane)) return true;
                        }
                    }
                }
            }
            string activeTileId = _hoveredMergeTargetId;
            string overlayDestFolderId = (_dropOverlay != null && !string.IsNullOrEmpty(_dropOverlay.ActiveTargetFolderId)) ? _dropOverlay.ActiveTargetFolderId : activeTileId;
            string overlayDestNormalDir = (_dropOverlay != null) ? _dropOverlay.ActiveTargetNormalDir : null;
            FolderTileWindow targetTile = null;
            if (!string.IsNullOrEmpty(activeTileId))
            {
                _tiles.TryGetValue(activeTileId, out targetTile);
            }
            if (targetTile == null) targetTile = FindMergeTargetTile(draggingId);
            ClearMergeHover();
            if (targetTile == null) return false;

            FolderData srcFolder = GetFolderById(draggingId);
            FolderTileWindow srcTile;
            if (srcFolder == null || !_tiles.TryGetValue(draggingId, out srcTile)) return false;

            // Dropped Super Folder onto a stock Windows folder chip inside targetTile!
            if (!string.IsNullOrEmpty(overlayDestNormalDir) && Directory.Exists(overlayDestNormalDir))
            {
                if (overlayChoice == FolderMergeChoice.Cancel)
                {
                    srcTile.Left = origLeft; srcTile.Top = origTop;
                    srcFolder.X = origLeft; srcFolder.Y = origTop;
                    return true;
                }
                ClosePopupIfShowing(srcFolder.Id);
                ClosePopupIfShowing(targetTile.FolderId);
                srcTile.PlayAbsorbInto(targetTile, delegate
                {
                    targetTile.PlayLiquidPulse();
                    if (overlayChoice == FolderMergeChoice.MergeFiles)
                    {
                        string srcDir = DesktopVault.GetFolderStorageDir(srcFolder);
                        DesktopVault.MoveAllContentsIntoNormalDir(srcDir, overlayDestNormalDir);
                        RemoveFolderTreeFromConfig(srcFolder);
                    }
                    else if (overlayChoice == FolderMergeChoice.NestFolder)
                    {
                        DesktopVault.ConvertFolderTreeToNormalOnDisk(srcFolder, overlayDestNormalDir, Config.Folders);
                        RemoveFolderTreeFromConfig(srcFolder);
                    }
                    SaveConfigImmediate();
                    RefreshTileById(targetTile.FolderId);
                    if (_settingsWindow != null) _settingsWindow.RefreshFolderSelector();
                    UpdateTrayMenu();
                    Win32Native.TrimMemory();
                });
                return true;
            }

            FolderData dstFolder = GetFolderById(!string.IsNullOrEmpty(overlayDestFolderId) ? overlayDestFolderId : targetTile.FolderId);
            if (dstFolder == null) return false;

            // If user did NOT choose either flyout card (or target is invalid) -> smoothly return folder to original position (no modal dialog!)
            FolderMergeChoice choice = overlayChoice;
            if (choice == FolderMergeChoice.Cancel || dstFolder.Id == srcFolder.Id || IsDescendantOf(dstFolder.Id, srcFolder.Id))
            {
                srcTile.Left = origLeft;
                srcTile.Top = origTop;
                srcFolder.X = origLeft;
                srcFolder.Y = origTop;
                return true;
            }
            ClosePopupIfShowing(srcFolder.Id);
            ClosePopupIfShowing(dstFolder.Id);
            ClosePopupIfShowing(targetTile.FolderId);

            // Play liquid droplet absorption animation!
            srcTile.PlayAbsorbInto(targetTile, delegate
            {
                targetTile.PlayLiquidPulse();
                if (choice == FolderMergeChoice.MergeFiles)
                {
                    DesktopVault.MergeFolderContentsOnDisk(srcFolder, dstFolder);
                    Config.Folders.Remove(srcFolder);
                    _tiles.Remove(srcFolder.Id);
                    try { srcTile.Close(); } catch { }
                }
                else if (choice == FolderMergeChoice.NestFolder)
                {
                    string oldSrcDir = DesktopVault.GetFolderStorageDir(srcFolder);
                    srcFolder.IsNested = true;
                    srcFolder.ParentFolderId = dstFolder.Id;
                    DesktopVault.RelocateFolderTreeOnDisk(srcFolder, oldSrcDir, Config.Folders);
                    dstFolder.Items.Add(new AppEntry
                    {
                        Name = srcFolder.Name,
                        Target = "",
                        IsUrl = false,
                        IsDirectory = false,
                        StoredInVault = false,
                        IsSubFolder = true,
                        SubFolderId = srcFolder.Id
                    });
                    _tiles.Remove(srcFolder.Id);
                    try { srcTile.Close(); } catch { }
                }

                SaveConfigImmediate();
                RefreshTileById(dstFolder.Id);
                RefreshTileById(targetTile.FolderId);
                if (_settingsWindow != null) _settingsWindow.RefreshFolderSelector();
                UpdateTrayMenu();
                Win32Native.TrimMemory();
            });
            return true;
        }

        public ICollection<FolderTileWindow> GetAllTileWindows()
        {
            return _tiles.Values;
        }

        public bool TryHandleInternalFileDropAtCursor(FolderData srcFolder, AppEntry entry)
        {
            if (srcFolder == null || entry == null || string.IsNullOrWhiteSpace(entry.Target)) return false;
            System.Drawing.Point pt = WinForms.Cursor.Position;
            double dpiX, dpiY;
            Win32Native.GetDesktopDpiScale(out dpiX, out dpiY);
            double cx = pt.X / dpiX, cy = pt.Y / dpiY;

            foreach (KeyValuePair<string, FolderPopupWindow> kv in _openPopups)
            {
                FolderPopupWindow pw = kv.Value;
                if (!pw.IsOpen || pw.CurrentFolder == null) continue;
                if (cx >= pw.Left && cx <= pw.Left + pw.Width && cy >= pw.Top && cy <= pw.Top + pw.Height)
                {
                    FolderData targetF = pw.GetTargetFolderAtScreenX(cx);
                    if (targetF == null || targetF.Id == srcFolder.Id) continue;
                    AppEntry moved = DesktopVault.IngestPath(targetF, entry.Target);
                    if (moved != null)
                    {
                        targetF.Items.Add(moved);
                        SaveConfigImmediate();
                        RefreshTileById(srcFolder.Id);
                        RefreshTileById(targetF.Id);
                        RefreshTileById(pw.CurrentFolder.Id);
                        RefreshOpenPopupById(srcFolder.Id);
                        pw.RefreshCurrentView();
                        pw.RefreshSubPaneIfOpen();
                        TriggerTileJelly(pw.CurrentFolder.Id);
                        return true;
                    }
                }
            }

            foreach (KeyValuePair<string, FolderTileWindow> kv in _tiles)
            {
                if (kv.Key == srcFolder.Id) continue;
                FolderTileWindow tile = kv.Value;
                if (cx >= tile.Left && cx <= tile.Left + tile.Width && cy >= tile.Top && cy <= tile.Top + tile.Height)
                {
                    FolderData dstF = GetFolderById(kv.Key);
                    if (dstF == null) continue;
                    AppEntry moved = DesktopVault.IngestPath(dstF, entry.Target);
                    if (moved != null)
                    {
                        dstF.Items.Add(moved);
                        SaveConfigImmediate();
                        RefreshTileById(srcFolder.Id);
                        RefreshTileById(dstF.Id);
                        RefreshOpenPopupById(srcFolder.Id);
                        RefreshOpenPopupById(dstF.Id);
                        tile.PlayJelly();
                        return true;
                    }
                }
            }
            return false;
        }

        public bool MoveSubFolderIntoFolder(string subFolderId, FolderData dstFolder)
        {
            if (string.IsNullOrEmpty(subFolderId) || dstFolder == null) return false;
            FolderData child = GetFolderById(subFolderId);
            if (child == null || child.Id == dstFolder.Id) return false;
            if (IsDescendantOf(dstFolder.Id, child.Id)) return false;
            if (child.IsNested && child.ParentFolderId == dstFolder.Id) return false;

            string oldDir = DesktopVault.GetFolderStorageDir(child);
            FolderData oldParent = (!string.IsNullOrEmpty(child.ParentFolderId)) ? GetFolderById(child.ParentFolderId) : null;
            AppEntry movedEntry = null;
            if (oldParent != null)
            {
                for (int i = oldParent.Items.Count - 1; i >= 0; i--)
                {
                    if (oldParent.Items[i].IsSubFolder && oldParent.Items[i].SubFolderId == child.Id)
                    {
                        movedEntry = oldParent.Items[i];
                        oldParent.Items.RemoveAt(i);
                    }
                }
            }
            if (movedEntry == null)
            {
                movedEntry = new AppEntry
                {
                    Name = child.Name, Target = "", IsUrl = false, IsDirectory = false,
                    StoredInVault = false, IsSubFolder = true, SubFolderId = child.Id
                };
            }
            movedEntry.Name = child.Name;

            child.IsNested = true;
            child.ParentFolderId = dstFolder.Id;
            DesktopVault.RelocateFolderTreeOnDisk(child, oldDir, Config.Folders);
            dstFolder.Items.Add(movedEntry);

            FolderTileWindow childTile;
            if (_tiles.TryGetValue(child.Id, out childTile))
            {
                _tiles.Remove(child.Id);
                try { childTile.Close(); } catch { }
            }

            SaveConfigImmediate();
            if (oldParent != null) { RefreshTileById(oldParent.Id); RefreshOpenPopupById(oldParent.Id); }
            RefreshTileById(dstFolder.Id);
            RefreshOpenPopupById(dstFolder.Id);
            foreach (FolderPopupWindow pw in new List<FolderPopupWindow>(_openPopups.Values))
            {
                if (pw.IsOpen) { pw.RefreshCurrentView(); pw.RefreshSubPaneIfOpen(); }
            }
            if (_settingsWindow != null) _settingsWindow.RefreshFolderSelector();
            UpdateTrayMenu();
            return true;
        }

        public void UnnestFolderToDesktopAt(FolderData parentFolder, AppEntry subEntry, System.Drawing.Point cursorScreenPx)
        {
            if (parentFolder == null || subEntry == null || !subEntry.IsSubFolder) return;
            FolderData child = GetFolderById(subEntry.SubFolderId);
            if (child == null) { parentFolder.Items.Remove(subEntry); SaveConfigImmediate(); return; }

            double dpiX, dpiY;
            Win32Native.GetDesktopDpiScale(out dpiX, out dpiY);
            double cx = cursorScreenPx.X / dpiX, cy = cursorScreenPx.Y / dpiY;

            foreach (KeyValuePair<string, FolderPopupWindow> kv in _openPopups)
            {
                FolderPopupWindow pw = kv.Value;
                if (!pw.IsOpen || pw.CurrentFolder == null || pw.CurrentFolder.Id == parentFolder.Id || pw.CurrentFolder.Id == child.Id) continue;
                if (IsDescendantOf(pw.CurrentFolder.Id, child.Id)) continue;
                if (cx >= pw.Left && cx <= pw.Left + pw.Width && cy >= pw.Top && cy <= pw.Top + pw.Height)
                {
                    string oldChildDir = DesktopVault.GetFolderStorageDir(child);
                    parentFolder.Items.Remove(subEntry);
                    child.IsNested = true;
                    child.ParentFolderId = pw.CurrentFolder.Id;
                    DesktopVault.RelocateFolderTreeOnDisk(child, oldChildDir, Config.Folders);
                    pw.CurrentFolder.Items.Add(subEntry);
                    SaveConfigImmediate();
                    RefreshTileById(parentFolder.Id);
                    RefreshTileById(pw.CurrentFolder.Id);
                    pw.RefreshCurrentView();
                    return;
                }
            }
            foreach (KeyValuePair<string, FolderTileWindow> kv in _tiles)
            {
                if (kv.Key == parentFolder.Id || kv.Key == child.Id || IsDescendantOf(kv.Key, child.Id)) continue;
                FolderTileWindow tile = kv.Value;
                if (cx >= tile.Left && cx <= tile.Left + tile.Width && cy >= tile.Top && cy <= tile.Top + tile.Height)
                {
                    FolderData dstF = GetFolderById(kv.Key);
                    if (dstF != null)
                    {
                        string oldChildDir = DesktopVault.GetFolderStorageDir(child);
                        parentFolder.Items.Remove(subEntry);
                        child.IsNested = true;
                        child.ParentFolderId = dstF.Id;
                        DesktopVault.RelocateFolderTreeOnDisk(child, oldChildDir, Config.Folders);
                        dstF.Items.Add(subEntry);
                        SaveConfigImmediate();
                        RefreshTileById(parentFolder.Id);
                        RefreshTileById(dstF.Id);
                        tile.PlayJelly();
                        return;
                    }
                }
            }

            string oldChildDirDesk = DesktopVault.GetFolderStorageDir(child);
            parentFolder.Items.Remove(subEntry);
            child.IsNested = false;
            child.ParentFolderId = "";
            DesktopVault.RelocateFolderTreeOnDisk(child, oldChildDirDesk, Config.Folders);
            int tileW = StyleUtil.ComputeClosedWidth(Config.Settings.ClosedCols, Config.Settings.ClosedCellPx);
            int tileH = StyleUtil.ComputeClosedHeight(Config.Settings.ClosedRows, Config.Settings.ClosedCellPx);
            double winW = Math.Max(tileW + 24, 80);
            double winH = tileH + (Config.Settings.ShowLabel ? 36 : 22);
            WpfPoint safe = ResolveNoOverlap(child.Id, cx - winW / 2.0, cy - winH / 2.0, winW, winH);
            child.X = safe.X;
            child.Y = safe.Y;
            if (!_tiles.ContainsKey(child.Id)) CreateTileWindow(child);
            SaveConfigImmediate();
            RefreshTileById(parentFolder.Id);
            if (_settingsWindow != null) _settingsWindow.RefreshFolderSelector();
            UpdateTrayMenu();
        }

        public void UnnestFolderToDesktop(FolderData parentFolder, AppEntry subEntry)
        {
            if (parentFolder == null || subEntry == null || !subEntry.IsSubFolder) return;
            FolderData child = GetFolderById(subEntry.SubFolderId);
            parentFolder.Items.Remove(subEntry);
            if (child != null)
            {
                string oldChildDirBtn = DesktopVault.GetFolderStorageDir(child);
                child.IsNested = false;
                child.ParentFolderId = "";
                DesktopVault.RelocateFolderTreeOnDisk(child, oldChildDirBtn, Config.Folders);
                int tileW = StyleUtil.ComputeClosedWidth(Config.Settings.ClosedCols, Config.Settings.ClosedCellPx);
                int tileH = StyleUtil.ComputeClosedHeight(Config.Settings.ClosedRows, Config.Settings.ClosedCellPx);
                double winW = Math.Max(tileW + 24, 80);
                double winH = tileH + (Config.Settings.ShowLabel ? 36 : 22);
                WpfPoint safe = ResolveNoOverlap(child.Id, parentFolder.X + winW + 12, parentFolder.Y, winW, winH);
                child.X = safe.X;
                child.Y = safe.Y;
                if (!_tiles.ContainsKey(child.Id)) CreateTileWindow(child);
            }
            SaveConfigImmediate();
            RefreshTileById(parentFolder.Id);
            if (_settingsWindow != null) _settingsWindow.RefreshFolderSelector();
            UpdateTrayMenu();
        }

        public bool NotifyDragEndAndCheckTrash(string folderId)
        {
            bool droppedOnTrash = false;
            if (_trashZone != null && _trashZone.IsVisible)
            {
                droppedOnTrash = _trashZone.IsPointOver(WinForms.Cursor.Position);
                _trashZone.Hide();
            }
            if (droppedOnTrash)
            {
                RequestDeleteFolder(folderId);
                return true;
            }
            return false;
        }

        public WpfPoint SnapPosition(double x, double y, double winW, double winH)
        {
            string mode = Config.Settings.SnapMode ?? "desktop";
            if (mode == "desktop")
            {
                double cw, ch, ox, oy;
                Win32Native.GetDesktopGridMetrics(out cw, out ch, out ox, out oy);
                double topPad = Config.Settings.ShowLabel ? 8.0 : 11.0;
                // Anchor the TOP-LEFT standard 2x2 icon slot to the desktop grid so larger folders extend right & down without shifting left!
                double std2x2W = StyleUtil.ComputeClosedWidth(2, Config.Settings.ClosedCellPx);
                double anchorOffsetX = 12.0 + std2x2W / 2.0;
                double visAnchorX = x + anchorOffsetX;
                double visTopY = y + topPad;
                double snappedAnchorX = ox + Math.Round((visAnchorX - ox) / cw) * cw;
                double snappedTopY = oy + Math.Round((visTopY - oy) / ch) * ch;
                return new WpfPoint(Math.Round(snappedAnchorX - anchorOffsetX), Math.Round(snappedTopY - topPad));
            }
            return new WpfPoint(Math.Round(x), Math.Round(y));
        }

        // Prevent two GlassFolders from stacking directly on top of each other
        public WpfPoint ResolveNoOverlap(string movingFolderId, double x, double y, double w, double h)
        {
            WpfPoint p = SnapPosition(x, y, w, h);
            for (int tries = 0; tries < 24; tries++)
            {
                bool hit = false;
                foreach (KeyValuePair<string, FolderTileWindow> kv in _tiles)
                {
                    if (kv.Key == movingFolderId) continue;
                    FolderTileWindow other = kv.Value;
                    bool overlapX = p.X < (other.Left + other.Width - 14) && (p.X + w - 14) > other.Left;
                    bool overlapY = p.Y < (other.Top + other.Height - 14) && (p.Y + h - 14) > other.Top;
                    if (overlapX && overlapY) { hit = true; break; }
                }
                if (!hit) break;
                double stepY = 32.0;
                if ((Config.Settings.SnapMode ?? "desktop") == "desktop")
                {
                    double cw, ch, ox, oy;
                    Win32Native.GetDesktopGridMetrics(out cw, out ch, out ox, out oy);
                    if (ch >= 32.0) stepY = ch;
                }
                p = new WpfPoint(p.X, p.Y + stepY);
            }
            return p;
        }

        public void LoadConfig()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    XmlSerializer xs = new XmlSerializer(typeof(AppConfig));
                    using (FileStream fs = File.OpenRead(ConfigPath))
                    {
                        AppConfig loaded = xs.Deserialize(fs) as AppConfig;
                        if (loaded != null && loaded.Folders != null)
                        {
                            if (loaded.Settings == null) loaded.Settings = new GlobalSettings();
                            if (loaded.Settings.ClosedCols < 2) loaded.Settings.ClosedCols = 2;
                            if (loaded.Settings.ClosedRows < 2) loaded.Settings.ClosedRows = 2;
                            if (loaded.Settings.ClosedCellPx < 22) loaded.Settings.ClosedCellPx = 25;
                            if (loaded.Settings.OpenCols < 2) loaded.Settings.OpenCols = 4;
                            if (loaded.Settings.OpenRows < 1) loaded.Settings.OpenRows = 3;
                            if (loaded.Settings.IconSize < 30 || loaded.Settings.IconSize > 50) loaded.Settings.IconSize = 40;
                            if (loaded.Settings.SnapMode != "desktop" && loaded.Settings.SnapMode != "off") loaded.Settings.SnapMode = "desktop";

                            // Startup self-healing: ensure unique names, non-empty StorageFolderName, and no orphaned IsNested folders
                            HashSet<string> usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                            HashSet<string> usedStorage = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                            foreach (FolderData fl in loaded.Folders)
                            {
                                string baseN = string.IsNullOrWhiteSpace(fl.Name) ? "SFolder" : fl.Name.Trim();
                                if (usedNames.Contains(baseN))
                                {
                                    int k = 2;
                                    while (usedNames.Contains(string.Format("{0} ({1})", baseN, k))) k++;
                                    fl.Name = string.Format("{0} ({1})", baseN, k);
                                }
                                usedNames.Add(fl.Name);

                                if (string.IsNullOrWhiteSpace(fl.StorageFolderName))
                                    fl.StorageFolderName = DesktopVault.SanitizeFolderName(fl.Name);
                                if (usedStorage.Contains(fl.StorageFolderName))
                                    fl.StorageFolderName = fl.StorageFolderName + "_" + fl.Id;
                                usedStorage.Add(fl.StorageFolderName);

                                if (fl.IsNested && (string.IsNullOrEmpty(fl.ParentFolderId) || !loaded.Folders.Any(p => p.Id == fl.ParentFolderId)))
                                {
                                    fl.IsNested = false;
                                    fl.ParentFolderId = "";
                                }
                            }
                            Config = loaded;
                            if (DesktopVault.MigrateDesktopSuperFoldersToVault(Config.Folders))
                            {
                                SaveConfigImmediate();
                            }
                            return;
                        }
                    }
                }
            }
            catch { }

            Config = new AppConfig();
            SaveConfigImmediate();
        }

        public void SaveConfig()
        {
            if (_saveDebounce != null) { _saveDebounce.Stop(); _saveDebounce.Start(); }
            else SaveConfigImmediate();
        }

        public void SaveConfigImmediate()
        {
            try
            {
                XmlSerializer xs = new XmlSerializer(typeof(AppConfig));
                using (StreamWriter sw = new StreamWriter(ConfigPath, false, Encoding.UTF8)) xs.Serialize(sw, Config);
            }
            catch { }
        }

        public void CreateTileWindow(FolderData folder)
        {
            if (_tiles.ContainsKey(folder.Id)) return;
            FolderTileWindow win = new FolderTileWindow(folder);
            _tiles[folder.Id] = win;
            win.Show();
        }

        public bool IsFolderNameTaken(string candidateName, string excludeFolderId)
        {
            if (string.IsNullOrWhiteSpace(candidateName) || Config == null || Config.Folders == null) return false;
            string normName = candidateName.Trim();
            string normSan = DesktopVault.SanitizeFolderName(normName);
            foreach (FolderData other in Config.Folders)
            {
                if (!string.IsNullOrEmpty(excludeFolderId) && other.Id == excludeFolderId) continue;
                if (string.Equals((other.Name ?? "").Trim(), normName, StringComparison.OrdinalIgnoreCase)) return true;
                if (string.Equals(DesktopVault.SanitizeFolderName(other.Name), normSan, StringComparison.OrdinalIgnoreCase)) return true;
                if (!string.IsNullOrWhiteSpace(other.StorageFolderName) && string.Equals(other.StorageFolderName, normSan, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        public string MakeUniqueFolderName(string desiredName)
        {
            if (string.IsNullOrWhiteSpace(desiredName))
            {
                int n = 1;
                while (IsFolderNameTaken(string.Format("SFolder {0}", n), null)) n++;
                return string.Format("SFolder {0}", n);
            }
            string baseName = desiredName.Trim();
            if (!IsFolderNameTaken(baseName, null)) return baseName;
            int k = 2;
            while (IsFolderNameTaken(string.Format("{0} ({1})", baseName, k), null)) k++;
            return string.Format("{0} ({1})", baseName, k);
        }

        public bool TryRenameFolder(FolderData folder, string newRawName, out string errorMsg)
        {
            errorMsg = null;
            if (folder == null) return false;
            string trimmed = (newRawName ?? "").Trim();
            if (string.IsNullOrEmpty(trimmed)) return false;
            if (string.Equals(trimmed, folder.Name, StringComparison.Ordinal)) return true;

            if (IsFolderNameTaken(trimmed, folder.Id))
            {
                errorMsg = string.Format("Папка с названием «{0}» уже существует. Выбери другое имя.", trimmed);
                return false;
            }

            string oldName = folder.Name;
            folder.Name = trimmed;
            DesktopVault.RenameFolderStorage(folder, oldName, trimmed);
            SaveConfigImmediate();
            if (folder.IsNested && !string.IsNullOrEmpty(folder.ParentFolderId))
            {
                FolderData parentF = GetFolderById(folder.ParentFolderId);
                if (parentF != null)
                {
                    foreach (AppEntry pe in parentF.Items) { if (pe.IsSubFolder && pe.SubFolderId == folder.Id) pe.Name = folder.Name; }
                    RefreshTileById(parentF.Id);
                }
            }
            RefreshTileById(folder.Id);
            if (_settingsWindow != null) _settingsWindow.RefreshFolderSelector();
            UpdateTrayMenu();
            return true;
        }

        public FolderData AddNewFolder(string name, double x, double y)
        {
            string uniqueName = MakeUniqueFolderName(name);
            FolderData f = new FolderData
            {
                Name = uniqueName,
                StorageFolderName = DesktopVault.SanitizeFolderName(uniqueName),
                X = x,
                Y = y
            };
            Config.Folders.Add(f);
            DesktopVault.EnsureFolderDirExists(f);
            SaveConfigImmediate();
            CreateTileWindow(f);
            RefreshTilesOnly();
            if (_settingsWindow != null) _settingsWindow.RefreshFolderSelector();
            UpdateTrayMenu();
            return f;
        }

        public void OpenFolderPopup(FolderData folder, FolderTileWindow anchorTile)
        {
            OpenFolderPopup(folder, anchorTile, false);
        }

        public void OpenFolderPopup(FolderData folder, FolderTileWindow anchorTile, bool toggleIfOpen)
        {
            if (folder == null) return;
            FolderPopupWindow existing;
            if (_openPopups.TryGetValue(folder.Id, out existing) && existing.IsOpen)
            {
                if (toggleIfOpen) existing.CloseSmoothly();
                else existing.Activate();
                return;
            }
            FolderPopupWindow pw = new FolderPopupWindow();
            _openPopups[folder.Id] = pw;
            pw.OnClosedCleanup = delegate { _openPopups.Remove(folder.Id); };
            pw.OpenForFolder(folder, anchorTile);
            if (!_desktopClickTimer.IsEnabled) { _wasLmbDown = true; _desktopClickTimer.Start(); }
        }

        public void RefreshOpenPopupById(string folderId)
        {
            FolderPopupWindow pw;
            if (_openPopups.TryGetValue(folderId, out pw) && pw.IsOpen) pw.RefreshCurrentView();
        }

        public void ClosePopupIfShowing(string folderId)
        {
            if (string.IsNullOrEmpty(folderId)) { CloseAllPopups(); return; }
            FolderPopupWindow pw;
            if (_openPopups.TryGetValue(folderId, out pw))
            {
                _openPopups.Remove(folderId);
                if (pw.IsOpen) pw.CloseSmoothly();
            }
        }

        public void CloseAllPopups()
        {
            List<FolderPopupWindow> list = new List<FolderPopupWindow>(_openPopups.Values);
            _openPopups.Clear();
            foreach (FolderPopupWindow pw in list)
            {
                if (pw.IsOpen) pw.CloseSmoothly();
            }
        }

        public void ConvertSingleDesktopFolderToSuper(string dirPath)
        {
            if (string.IsNullOrWhiteSpace(dirPath)) return;
            string clean = dirPath.TrimEnd('\\');
            if (!Directory.Exists(clean)) return;
            if (!DesktopVault.IsOnAnyDesktop(clean))
            {
                WpfMessageBox.Show("В Super Folder можно превращать только папки, расположенные на рабочем столе.", "Super Folders", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (string.Equals(clean, DesktopVault.VaultRoot.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            {
                WpfMessageBox.Show("Это главное хранилище Super Folders — его нельзя превратить в отдельную суперпапку.", "Super Folders", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string folderName = IOPath.GetFileName(clean);
            Dictionary<string, WpfPoint> deskPos = Win32Native.GetDesktopIconPositions();
            int tileW = StyleUtil.ComputeClosedWidth(Config.Settings.ClosedCols, Config.Settings.ClosedCellPx);
            int tileH = StyleUtil.ComputeClosedHeight(Config.Settings.ClosedRows, Config.Settings.ClosedCellPx);
            double winW = Math.Max(tileW + 24, 80);
            double topPad = Config.Settings.ShowLabel ? 8.0 : 11.0;

            WpfPoint pos;
            WpfPoint origPos;
            if (deskPos.TryGetValue(folderName, out origPos))
                pos = new WpfPoint(Math.Max(4, Math.Round(origPos.X - winW / 2.0)), Math.Max(4, Math.Round(origPos.Y - topPad)));
            else
                pos = ResolveNoOverlap("", 60, 60, winW, tileH + 36);

            string uniqueName = MakeUniqueFolderName(folderName);
            DesktopVault.EnsureVaultRootExists();
            string destVaultDir = IOPath.Combine(DesktopVault.VaultRoot, DesktopVault.SanitizeFolderName(folderName));
            if (Directory.Exists(destVaultDir))
            {
                destVaultDir = DesktopVault.GetUniquePath(DesktopVault.VaultRoot, DesktopVault.SanitizeFolderName(folderName), true);
            }
            if (!DesktopVault.MoveFolderToVault(clean, destVaultDir))
            {
                WpfMessageBox.Show("Не удалось перенести папку (возможно, какой-то файл внутри сейчас открыт). Закройте открытые файлы и попробуйте снова.", "Super Folders", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            string actualStorageName = IOPath.GetFileName(destVaultDir.TrimEnd('\\'));
            FolderData newF = new FolderData
            {
                Name = uniqueName,
                StorageFolderName = actualStorageName,
                X = pos.X,
                Y = pos.Y
            };

            DesktopVault.EnsureFolderDirExists(newF);
            DesktopVault.SyncFolderWithDisk(newF);
            DesktopVault.NotifyDesktopInstant(clean, true);

            Config.Folders.Add(newF);
            SaveConfigImmediate();
            CreateTileWindow(newF);
            RefreshTilesOnly();
            if (_settingsWindow != null) _settingsWindow.RefreshFolderSelector();
            UpdateTrayMenu();
        }

        private void RemoveFolderTreeFromConfig(FolderData f)
        {
            if (f == null) return;
            if (f.Items != null)
            {
                foreach (AppEntry it in new List<AppEntry>(f.Items))
                {
                    if (it.IsSubFolder)
                    {
                        FolderData child = GetFolderById(it.SubFolderId);
                        if (child != null) RemoveFolderTreeFromConfig(child);
                    }
                }
            }
            ClosePopupIfShowing(f.Id);
            FolderTileWindow w;
            if (_tiles.TryGetValue(f.Id, out w)) { _tiles.Remove(f.Id); try { w.Close(); } catch { } }
            Config.Folders.Remove(f);
        }

        public void ConvertSuperFolderToNormal(string folderId)
        {
            FolderData target = GetFolderById(folderId);
            if (target == null) return;
            ClosePopupIfShowing(folderId);

            Dictionary<string, System.Drawing.Point> beforeSnap = Win32Native.SnapshotDesktopRawPositions();
            Dictionary<string, System.Drawing.Point> prefPos = new Dictionary<string, System.Drawing.Point>(StringComparer.OrdinalIgnoreCase);
            double dpiX, dpiY;
            Win32Native.GetDesktopDpiScale(out dpiX, out dpiY);
            System.Drawing.Point targetPt = new System.Drawing.Point((int)Math.Round((target.X + 16) * dpiX), (int)Math.Round((target.Y + 8) * dpiY));

            string finalDir = DesktopVault.ConvertFolderTreeToNormalOnDisk(target, null, Config.Folders);
            if (!string.IsNullOrEmpty(finalDir))
            {
                string fn = IOPath.GetFileName(finalDir.TrimEnd('\\'));
                if (!string.IsNullOrEmpty(fn)) prefPos[fn] = targetPt;
            }
            if (!string.IsNullOrEmpty(target.Name)) prefPos[target.Name] = targetPt;

            DesktopVault.NotifyDesktopInstant(null, false);
            RemoveFolderTreeFromConfig(target);
            ThreadPool.QueueUserWorkItem(delegate { Win32Native.PreserveAndRestoreDesktopIcons(beforeSnap, prefPos, 1); });
            SaveConfigImmediate();

            if (_settingsWindow != null) _settingsWindow.HandleFolderDeleted(folderId);
            UpdateTrayMenu();
            Win32Native.TrimMemory();
        }

        private void DeleteFolderSubtreeContentsPermanently(FolderData folder)
        {
            if (folder == null || folder.Items == null) return;
            foreach (AppEntry item in new List<AppEntry>(folder.Items))
            {
                if (item.IsSubFolder)
                {
                    FolderData sub = GetFolderById(item.SubFolderId);
                    if (sub != null)
                    {
                        DeleteFolderSubtreeContentsPermanently(sub);
                        DesktopVault.CleanEmptyFolderStorage(sub);
                        ClosePopupIfShowing(sub.Id);
                        FolderTileWindow sw;
                        if (_tiles.TryGetValue(sub.Id, out sw)) { _tiles.Remove(sub.Id); try { sw.Close(); } catch { } }
                        Config.Folders.Remove(sub);
                    }
                }
                else DesktopVault.PermanentlyDeleteVaultEntry(item);
            }
        }

        public void DeleteFolderWithChoice(string folderId, DeleteChoice choice)
        {
            FolderData target = GetFolderById(folderId);
            if (target == null || choice == DeleteChoice.Cancel) return;
            ClosePopupIfShowing(folderId);

            // If target was nested inside a parent folder, detach its reference from parent cleanly
            if (target.IsNested && !string.IsNullOrEmpty(target.ParentFolderId))
            {
                FolderData parentF = GetFolderById(target.ParentFolderId);
                if (parentF != null)
                {
                    for (int pi = parentF.Items.Count - 1; pi >= 0; pi--)
                    {
                        if (parentF.Items[pi].IsSubFolder && parentF.Items[pi].SubFolderId == target.Id)
                            parentF.Items.RemoveAt(pi);
                    }
                    RefreshTileById(parentF.Id);
                    RefreshOpenPopupById(parentF.Id);
                }
            }

            if (choice == DeleteChoice.DeleteEverything)
            {
                DeleteFolderSubtreeContentsPermanently(target);
            }
            else
            {
                Dictionary<string, System.Drawing.Point> beforeSnap = Win32Native.SnapshotDesktopRawPositions();
                Dictionary<string, System.Drawing.Point> prefPos = new Dictionary<string, System.Drawing.Point>(StringComparer.OrdinalIgnoreCase);
                int restoredCount = 0;
                foreach (AppEntry item in new List<AppEntry>(target.Items))
                {
                    if (item.IsSubFolder) { UnnestFolderToDesktop(target, item); continue; }
                    if (item.HasOrigDesktopPos)
                    {
                        System.Drawing.Point p = new System.Drawing.Point(item.OrigDesktopX, item.OrigDesktopY);
                        if (!string.IsNullOrEmpty(item.Name)) prefPos[item.Name] = p;
                        string fn = IOPath.GetFileName((item.Target ?? "").TrimEnd('\\'));
                        if (!string.IsNullOrEmpty(fn)) prefPos[fn] = p;
                    }
                    if (item.StoredInVault) restoredCount++;
                    DesktopVault.RestoreEntryToDesktop(item);
                }
                if (restoredCount > 0)
                {
                    int rc = restoredCount;
                    ThreadPool.QueueUserWorkItem(delegate { Win32Native.PreserveAndRestoreDesktopIcons(beforeSnap, prefPos, rc); });
                }
            }

            DesktopVault.CleanEmptyFolderStorage(target);
            Config.Folders.Remove(target);
            SaveConfigImmediate();

            FolderTileWindow win;
            if (_tiles.TryGetValue(folderId, out win)) { _tiles.Remove(folderId); win.Close(); }
            if (_settingsWindow != null) _settingsWindow.HandleFolderDeleted(folderId);
            UpdateTrayMenu();
            Win32Native.TrimMemory();
        }

        public void TriggerTileJelly(string folderId)
        {
            FolderTileWindow win;
            if (_tiles.TryGetValue(folderId, out win)) win.PlayJelly();
        }

        public void RequestDeleteFolder(string folderId)
        {
            FolderData target = GetFolderById(folderId);
            if (target == null) return;

            ClosePopupIfShowing(folderId);
            DeleteFolderDialog dlg = new DeleteFolderDialog(target.Name, target.Items.Count);
            dlg.ShowDialog();
            if (dlg.Choice == DeleteChoice.Cancel) return;
            DeleteFolderWithChoice(folderId, dlg.Choice);
        }

        public void RefreshTilesOnly()
        {
            foreach (FolderTileWindow win in _tiles.Values) win.RefreshView();
            foreach (FolderPopupWindow pw in new List<FolderPopupWindow>(_openPopups.Values)) { if (pw.IsOpen) pw.RefreshCurrentView(); }
            if (_settingsWindow != null) _settingsWindow.UpdateLivePreview();
        }

        public void RefreshTileById(string folderId)
        {
            FolderTileWindow win;
            if (_tiles.TryGetValue(folderId, out win)) win.RefreshView();
            if (_settingsWindow != null) _settingsWindow.UpdateLivePreview();
        }

        public void OpenConvertFoldersDialog()
        {
            List<string> dirs = DesktopVault.ListDesktopNormalFolders();
            ConvertFoldersDialog dlg = new ConvertFoldersDialog(dirs);
            dlg.ShowDialog();
            if (dlg.SelectedDirs == null || dlg.SelectedDirs.Count == 0) return;

            foreach (string oldDir in dlg.SelectedDirs)
            {
                ConvertSingleDesktopFolderToSuper(oldDir);
            }

            if (_settingsWindow != null) _settingsWindow.RefreshFolderSelector();
        }

        public void OpenSettings(string focusFolderId)
        {
            if (_settingsWindow == null)
            {
                _settingsWindow = new SettingsWindow(focusFolderId);
                _settingsWindow.Closed += delegate
                {
                    if (_settingsWindow != null) _settingsWindow.Content = null;
                    _settingsWindow = null;
                    Win32Native.TrimMemory();
                };
                _settingsWindow.Show();
            }
            else
            {
                _settingsWindow.SelectTargetFolder(focusFolderId);
                if (_settingsWindow.WindowState == WindowState.Minimized) _settingsWindow.WindowState = WindowState.Normal;
                _settingsWindow.Activate();
            }
        }

        public void ApplyAutostart()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key == null) return;
                    if (Config.Settings.LaunchAtStartup)
                    {
                        string exePath = Process.GetCurrentProcess().MainModule.FileName;
                        key.SetValue("Super Folders", "\"" + exePath + "\"");
                    }
                    else
                    {
                        if (key.GetValue("Super Folders") != null) key.DeleteValue("Super Folders", false);
                    }
                }
            }
            catch { }
        }

        private void SetupTray()
        {
            _trayIcon = new WinForms.NotifyIcon();
            _trayIcon.Icon = Win32Native.CreateTrayIcon();
            _trayIcon.Text = "Super Folders — Умные папки рабочего стола";
            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += delegate { WpfApplication.Current.Dispatcher.BeginInvoke(new Action(delegate { OpenSettings(null); })); };
            UpdateTrayMenu();
        }

        public void UpdateTrayMenu()
        {
            if (_trayIcon == null) return;
            WinForms.ContextMenuStrip menu = new WinForms.ContextMenuStrip();

            menu.Items.Add("➕ Создать новую папку", null, delegate { CreateFolderAtMouseCursor(); });
            menu.Items.Add("🎨 Настройки и дизайн", null, delegate { OpenSettings(null); });
            menu.Items.Add(new WinForms.ToolStripSeparator());

            WinForms.ToolStripMenuItem hoverItem = new WinForms.ToolStripMenuItem("👆 Открывать при наведении");
            hoverItem.Checked = Config.Settings.OpenOnHover;
            hoverItem.Click += delegate { Config.Settings.OpenOnHover = !Config.Settings.OpenOnHover; SaveConfigImmediate(); UpdateTrayMenu(); };
            menu.Items.Add(hoverItem);

            WinForms.ToolStripMenuItem lockItem = new WinForms.ToolStripMenuItem("🔒 Закрепить позиции");
            lockItem.Checked = Config.Settings.LockPositions;
            lockItem.Click += delegate { Config.Settings.LockPositions = !Config.Settings.LockPositions; SaveConfigImmediate(); UpdateTrayMenu(); };
            menu.Items.Add(lockItem);

            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add("📂 Открыть папку программы", null, delegate { Process.Start(new ProcessStartInfo(BaseDir) { UseShellExecute = true }); });
            menu.Items.Add("Выход из Super Folders", null, delegate { ExitApp(); });

            _trayIcon.ContextMenuStrip = menu;
        }

        public void ExitApp()
        {
            if (_isShuttingDown) return;
            _isShuttingDown = true;
            SaveConfigImmediate();
            if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); _trayIcon = null; }
            WpfApplication.Current.Shutdown();
        }
    }

    // ==================== 1) ADAPTIVE LIQUID GLASS TILE WITH JELLY/WAX PHYSICS ====================

    public class FolderTileWindow : Window
    {
        public string FolderId { get { return _folder != null ? _folder.Id : ""; } }
        private readonly FolderData _folder;
        private bool _isDragging;
        private bool _mouseDown;
        private WpfPoint _dragStartScreen;
        private double _startLeft;
        private double _startTop;
        private readonly DispatcherTimer _hoverOpenTimer;

        private readonly StackPanel _tileStack;
        private readonly Grid _tileClipHost;
        private readonly Border _tileBorder;
        private readonly TranslateTransform _labelShift;
        private readonly ScaleTransform _tileScale;
        private readonly SkewTransform _tileSkew;
        private readonly TranslateTransform _tileShift;
        private readonly Border _sheenOverlay;
        private readonly Grid _miniGrid;
        private readonly TextBlock _tileLabel;

        public FolderTileWindow(FolderData folder)
        {
            _folder = folder;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = WpfBrushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = false;
            AllowDrop = true;
            FontFamily = StyleUtil.AppFont;

            _hoverOpenTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
            _hoverOpenTimer.Tick += delegate
            {
                _hoverOpenTimer.Stop();
                if (!_isDragging && !_mouseDown && _tileBorder.IsMouseOver) AppController.Instance.OpenFolderPopup(_folder, this);
            };

            _tileStack = new StackPanel { Orientation = WpfOrientation.Vertical, HorizontalAlignment = WpfHorizontalAlignment.Center, VerticalAlignment = WpfVerticalAlignment.Center };

            _tileScale = new ScaleTransform(1.0, 1.0);
            _tileSkew = new SkewTransform(0.0, 0.0);
            _tileShift = new TranslateTransform(0.0, 0.0);
            TransformGroup tg = new TransformGroup();
            tg.Children.Add(_tileScale);
            tg.Children.Add(_tileSkew);
            tg.Children.Add(_tileShift);

            _tileBorder = new Border { Cursor = WpfCursors.Hand, RenderTransformOrigin = new WpfPoint(0.5, 0.5), RenderTransform = tg };
            Grid tileLayers = new Grid();
            _sheenOverlay = new Border { IsHitTestVisible = false };
            _miniGrid = new Grid { Margin = new Thickness(4) };
            tileLayers.Children.Add(_sheenOverlay);
            tileLayers.Children.Add(_miniGrid);
            _tileBorder.Child = tileLayers;

            _tileClipHost = new Grid { HorizontalAlignment = WpfHorizontalAlignment.Center };
            _tileClipHost.Children.Add(_tileBorder);
            _labelShift = new TranslateTransform(0.0, 0.0);
            _tileLabel = new TextBlock { FontFamily = StyleUtil.AppFont, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 4, 0, 0), FontSize = 11, RenderTransform = _labelShift };

            _tileStack.Children.Add(_tileClipHost);
            _tileStack.Children.Add(_tileLabel);
            Content = _tileStack;

            SourceInitialized += delegate
            {
                HwndSource src = PresentationSource.FromVisual(this) as HwndSource;
                if (src != null) src.AddHook(WndProc);
                Win32Native.SendToDesktopLayer(this);
            };

            BindInteractions();
            BindDragDrop();
            RefreshView();
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == Win32Native.WM_WINDOWPOSCHANGING && !_isDragging)
            {
                Win32Native.WINDOWPOS wp = (Win32Native.WINDOWPOS)Marshal.PtrToStructure(lParam, typeof(Win32Native.WINDOWPOS));
                wp.hwndInsertAfter = Win32Native.HWND_BOTTOM;
                Marshal.StructureToPtr(wp, lParam, true);
            }
            return IntPtr.Zero;
        }

        public void PlayJelly()
        {
            if (AppController.Instance.Config.Settings.JellyEffectEnabled)
            {
                StyleUtil.PlayJellyWobble(_tileScale);
            }
        }

        public void PlayLiquidPulse()
        {
            StyleUtil.PlayJellyWobble(_tileScale);
        }

        public void SetDropTargetHighlight(bool active)
        {
            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            double s = active ? 1.11 : 1.0;
            DoubleAnimation ax = new DoubleAnimation(s, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease };
            DoubleAnimation ay = new DoubleAnimation(s, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease };
            Timeline.SetDesiredFrameRate(ax, 120); Timeline.SetDesiredFrameRate(ay, 120);
            _tileScale.BeginAnimation(ScaleTransform.ScaleXProperty, ax);
            _tileScale.BeginAnimation(ScaleTransform.ScaleYProperty, ay);
            if (active)
            {
                _tileBorder.BorderBrush = WpfBrushes.White;
                _tileBorder.BorderThickness = new Thickness(2.2);
            }
            else
            {
                RefreshView();
            }
        }

        public void PlayAbsorbInto(FolderTileWindow target, Action onDone)
        {
            double destLeft = target.Left + (target.Width - Width) / 2.0;
            double destTop = target.Top + (target.Height - Height) / 2.0;
            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseIn };
            TimeSpan dur = TimeSpan.FromMilliseconds(220);

            DoubleAnimation ax = new DoubleAnimation(Left, destLeft, dur) { EasingFunction = ease };
            DoubleAnimation ay = new DoubleAnimation(Top, destTop, dur) { EasingFunction = ease };
            DoubleAnimation sx = new DoubleAnimation(1.0, 0.16, dur) { EasingFunction = ease };
            DoubleAnimation sy = new DoubleAnimation(1.0, 0.16, dur) { EasingFunction = ease };
            DoubleAnimation op = new DoubleAnimation(1.0, 0.0, dur) { EasingFunction = ease };
            Timeline.SetDesiredFrameRate(ax, 120); Timeline.SetDesiredFrameRate(ay, 120);
            Timeline.SetDesiredFrameRate(sx, 120); Timeline.SetDesiredFrameRate(sy, 120);
            Timeline.SetDesiredFrameRate(op, 120);

            op.Completed += delegate { if (onDone != null) onDone(); };
            BeginAnimation(Window.LeftProperty, ax);
            BeginAnimation(Window.TopProperty, ay);
            _tileScale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
            _tileScale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
            BeginAnimation(Window.OpacityProperty, op);
        }

        private void ResetJellyTilt()
        {
            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            _tileSkew.BeginAnimation(SkewTransform.AngleXProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(200)) { EasingFunction = ease });
            _tileSkew.BeginAnimation(SkewTransform.AngleYProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(200)) { EasingFunction = ease });
            _tileShift.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(200)) { EasingFunction = ease });
            _tileShift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(200)) { EasingFunction = ease });
        }

        private void BindInteractions()
        {
            _tileBorder.MouseEnter += delegate
            {
                GlobalSettings gs = AppController.Instance.Config.Settings;
                if (gs.TileHoverZoom) AnimateScale(1.06, 1.06);
                if (gs.OpenOnHover)
                {
                    _hoverOpenTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(100, gs.HoverDelayMs));
                    _hoverOpenTimer.Start();
                }
            };

            _tileBorder.MouseMove += delegate(object s, System.Windows.Input.MouseEventArgs e)
            {
                if (_mouseDown)
                {
                    if (AppController.Instance.Config.Settings.LockPositions) return;
                    WpfPoint cur = PointToScreen(e.GetPosition(this));
                    double dpiX = 1.0, dpiY = 1.0;
                    PresentationSource psrc = PresentationSource.FromVisual(this);
                    if (psrc != null && psrc.CompositionTarget != null) { dpiX = psrc.CompositionTarget.TransformToDevice.M11; dpiY = psrc.CompositionTarget.TransformToDevice.M22; }
                    double dx = (cur.X - _dragStartScreen.X) / dpiX;
                    double dy = (cur.Y - _dragStartScreen.Y) / dpiY;

                    if (!_isDragging && Math.Sqrt(dx * dx + dy * dy) > 5.0)
                    {
                        _isDragging = true;
                        Topmost = true;
                        Win32Native.BringWindowTopmost(this);
                        _tileBorder.OpacityMask = null;
                        _tileClipHost.OpacityMask = null;
                        _tileStack.OpacityMask = null;
                        _labelShift.X = 0; _labelShift.Y = 0;
                        AppController.Instance.NotifyDragStart();
                    }
                    if (_isDragging)
                    {
                        Left = _startLeft + dx;
                        Top = _startTop + dy;
                        AppController.Instance.NotifyDragMove(_folder.Id);
                    }
                    return;
                }

                // Subtle wax/jelly bulge & tilt following the cursor (when OpenOnHover is OFF)
                GlobalSettings gs = AppController.Instance.Config.Settings;
                if (gs.JellyEffectEnabled && !gs.OpenOnHover && _tileBorder.ActualWidth > 10 && _tileBorder.ActualHeight > 10)
                {
                    WpfPoint p = e.GetPosition(_tileBorder);
                    double nx = (p.X / _tileBorder.ActualWidth - 0.5) * 2.0;  // -1..1
                    double ny = (p.Y / _tileBorder.ActualHeight - 0.5) * 2.0; // -1..1
                    _tileSkew.BeginAnimation(SkewTransform.AngleXProperty, null);
                    _tileSkew.BeginAnimation(SkewTransform.AngleYProperty, null);
                    _tileShift.BeginAnimation(TranslateTransform.XProperty, null);
                    _tileShift.BeginAnimation(TranslateTransform.YProperty, null);

                    _tileSkew.AngleX = -ny * 2.4;
                    _tileSkew.AngleY = nx * 2.4;
                    _tileShift.X = nx * 2.2;
                    _tileShift.Y = ny * 2.2;

                    double baseS = gs.TileHoverZoom ? 1.05 : 1.0;
                    _tileScale.ScaleX = baseS + Math.Abs(nx) * 0.035;
                    _tileScale.ScaleY = baseS + Math.Abs(ny) * 0.035;
                }
            };

            _tileBorder.MouseLeave += delegate
            {
                _hoverOpenTimer.Stop();
                AnimateScale(1.0, 1.0);
                ResetJellyTilt();
            };

            _tileBorder.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                _hoverOpenTimer.Stop();
                ResetJellyTilt();
                _mouseDown = true; _isDragging = false;
                _dragStartScreen = PointToScreen(e.GetPosition(this));
                _startLeft = Left; _startTop = Top;
                _tileBorder.CaptureMouse();
            };

            _tileBorder.MouseLeftButtonUp += delegate
            {
                if (!_mouseDown) return;
                _mouseDown = false;
                _tileBorder.ReleaseMouseCapture();

                if (_isDragging)
                {
                    _isDragging = false;
                    Topmost = false;
                    Win32Native.SendToDesktopLayer(this);
                    AppController.Instance.SetAllPopupsTopmost(true);
                    if (AppController.Instance.NotifyDragEndAndCheckTrash(_folder.Id)) { AppController.Instance.ClearMergeHover(); return; }
                    if (AppController.Instance.CheckAndHandleFolderMergeDrop(_folder.Id, _startLeft, _startTop)) return;
                    WpfPoint safePos = AppController.Instance.ResolveNoOverlap(_folder.Id, Left, Top, Width, Height);
                    Left = safePos.X; Top = safePos.Y;
                    _folder.X = Left; _folder.Y = Top;
                    AppController.Instance.SaveConfig();
                    foreach (FolderTileWindow tw in AppController.Instance.GetAllTileWindows()) tw.UpdateEdgeFadeMask();
                }
                else
                {
                    PlayJelly();
                    AppController.Instance.OpenFolderPopup(_folder, this, true);
                }
            };

            _tileBorder.MouseRightButtonUp += delegate { ShowContextMenu(); };
        }

        private bool IsSingleExternalNormalFolder(WpfDragEventArgs e)
        {
            try
            {
                if (!e.Data.GetDataPresent(WpfDataFormats.FileDrop)) return false;
                string[] paths = e.Data.GetData(WpfDataFormats.FileDrop) as string[];
                if (paths == null || paths.Length != 1 || string.IsNullOrWhiteSpace(paths[0])) return false;
                string clean = paths[0].TrimEnd('\\');
                if (!Directory.Exists(clean)) return false;
                if (string.Equals(clean, DesktopVault.VaultRoot.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return false;
                return true;
            }
            catch { return false; }
        }

        private void BindDragDrop()
        {
            DragOver += delegate(object s, WpfDragEventArgs e)
            {
                bool ok = e.Data.GetDataPresent(WpfDataFormats.FileDrop) || e.Data.GetDataPresent("SuperFolderDragId");
                e.Effects = ok ? WpfDragDropEffects.Move : WpfDragDropEffects.None;
                e.Handled = true;
                if (IsSingleExternalNormalFolder(e))
                {
                    string[] ps = e.Data.GetData(WpfDataFormats.FileDrop) as string[];
                    AppController.Instance.ShowExternalFolderDropOverlay(this, (ps != null && ps.Length > 0) ? ps[0] : null);
                }
                else if (e.Data.GetDataPresent(WpfDataFormats.FileDrop))
                {
                    AppController.Instance.ShowExternalFilesDropOverlay(this);
                }
            };
            Drop += delegate(object s, WpfDragEventArgs e)
            {
                AppController.LastDragHandledInternally = true;
                e.Effects = WpfDragDropEffects.None;
                e.Handled = true;
                if (e.Data.GetDataPresent("SuperFolderDragId"))
                {
                    string dragId = e.Data.GetData("SuperFolderDragId") as string;
                    if (!string.IsNullOrEmpty(dragId) && AppController.Instance.MoveSubFolderIntoFolder(dragId, _folder))
                    {
                        PlayJelly();
                    }
                    return;
                }
                if (IsSingleExternalNormalFolder(e))
                {
                    // Dropped on the tile itself without picking one of the flyout choices -> cancel cleanly!
                    AppController.Instance.HideExternalFolderDropOverlay();
                    return;
                }
                string[] paths = e.Data.GetData(WpfDataFormats.FileDrop) as string[];
                if (paths != null && paths.Length > 0) AddFilePaths(paths);
            };
        }

        public void AddFilePaths(string[] paths)
        {
            bool changed = false;
            foreach (string p in paths)
            {
                if (string.IsNullOrWhiteSpace(p)) continue;
                AppEntry entry = DesktopVault.IngestPath(_folder, p);
                if (entry != null) { _folder.Items.Add(entry); changed = true; }
            }
            if (changed)
            {
                AppController.Instance.SaveConfig();
                RefreshView();
                PlayJelly();
            }
        }

        private void AnimateScale(double tx, double ty)
        {
            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            DoubleAnimation ax = new DoubleAnimation(tx, TimeSpan.FromMilliseconds(150)) { EasingFunction = ease };
            DoubleAnimation ay = new DoubleAnimation(ty, TimeSpan.FromMilliseconds(150)) { EasingFunction = ease };
            Timeline.SetDesiredFrameRate(ax, 120);
            Timeline.SetDesiredFrameRate(ay, 120);
            _tileScale.BeginAnimation(ScaleTransform.ScaleXProperty, ax);
            _tileScale.BeginAnimation(ScaleTransform.ScaleYProperty, ay);
        }

        private void ShowContextMenu()
        {
            ContextMenu cm = StyleUtil.CreateThemedContextMenu(_folder);
            string dir = DesktopVault.EnsureFolderDirExists(_folder);

            MenuItem mNew = new MenuItem { Header = "➕  Создать новую папку" };
            mNew.Click += delegate { AppController.Instance.CreateFolderAtMouseCursor(); };
            cm.Items.Add(mNew);

            MenuItem mStyle = new MenuItem { Header = "🎨  Настроить эту папку" };
            mStyle.Click += delegate { AppController.Instance.OpenSettings(_folder.Id); };
            cm.Items.Add(mStyle);

            MenuItem mLoc = new MenuItem { Header = "📂  Открыть расположение на диске" };
            mLoc.Click += delegate { try { Process.Start("explorer.exe", "\"" + dir + "\""); } catch { } };
            cm.Items.Add(mLoc);

            MenuItem mProps = new MenuItem { Header = "ℹ  Свойства папки" };
            mProps.Click += delegate { Win32Native.ShowFileProperties(dir); };
            cm.Items.Add(mProps);

            cm.Items.Add(new Separator());

            MenuItem mCopy = new MenuItem { Header = "📋  Копировать папку" };
            mCopy.Click += delegate
            {
                try
                {
                    StringCollection sc = new StringCollection(); sc.Add(dir);
                    WpfDataObject dobj = new WpfDataObject(); dobj.SetFileDropList(sc);
                    dobj.SetData("Preferred DropEffect", new MemoryStream(BitConverter.GetBytes(5)));
                    System.Windows.Clipboard.SetDataObject(dobj, true);
                }
                catch { }
            };
            cm.Items.Add(mCopy);

            MenuItem mZip = new MenuItem { Header = "🗜  Сжать в ZIP-архив (на стол)" };
            mZip.Click += delegate
            {
                try
                {
                    string zipPath = DesktopVault.GetUniquePath(DesktopVault.DesktopDir, DesktopVault.SanitizeFolderName(_folder.Name) + ".zip", false);
                    byte[] emptyZip = new byte[] { 80, 75, 5, 6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
                    File.WriteAllBytes(zipPath, emptyZip);
                    Thread t = new Thread(delegate()
                    {
                        try
                        {
                            Type shType = Type.GetTypeFromProgID("Shell.Application");
                            if (shType == null) return;
                            object sh = Activator.CreateInstance(shType);
                            object zipNs = shType.InvokeMember("NameSpace", System.Reflection.BindingFlags.InvokeMethod, null, sh, new object[] { zipPath });
                            if (zipNs != null) zipNs.GetType().InvokeMember("CopyHere", System.Reflection.BindingFlags.InvokeMethod, null, zipNs, new object[] { dir, 16 });
                        }
                        catch { }
                    });
                    t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
                }
                catch { }
            };
            cm.Items.Add(mZip);

            MenuItem mCopyPath = new MenuItem { Header = "🔗  Копировать как путь" };
            mCopyPath.Click += delegate { try { System.Windows.Clipboard.SetText("\"" + dir + "\""); } catch { } };
            cm.Items.Add(mCopyPath);

            MenuItem mNormal = new MenuItem { Header = "📁  Превратить в обычную папку" };
            mNormal.Click += delegate { AppController.Instance.ConvertSuperFolderToNormal(_folder.Id); };
            cm.Items.Add(mNormal);

            cm.Items.Add(new Separator());
            MenuItem mDel = new MenuItem { Header = "🗑  Удалить папку", StaysOpenOnClick = true };

            MenuItem mDelReturn = new MenuItem { Header = "↩  Удалить папку, файлы вернуть на стол" };
            mDelReturn.Click += delegate { cm.IsOpen = false; AppController.Instance.DeleteFolderWithChoice(_folder.Id, DeleteChoice.RestoreToDesktop); };
            mDel.Items.Add(mDelReturn);

            MenuItem mDelAll = new MenuItem { Header = "❌  Удалить папку вместе с файлами" };
            mDelAll.Click += delegate { cm.IsOpen = false; AppController.Instance.DeleteFolderWithChoice(_folder.Id, DeleteChoice.DeleteEverything); };
            mDel.Items.Add(mDelAll);

            StyleUtil.AttachSubmenuGraceTimer(cm, mDel, 1000);

            cm.Items.Add(mDel);
            cm.IsOpen = true;
        }

        public void UpdateEdgeFadeMask()
        {
            _tileStack.OpacityMask = null;
            if (_isDragging)
            {
                _tileBorder.OpacityMask = null;
                _tileClipHost.OpacityMask = null;
                _labelShift.X = 0; _labelShift.Y = 0;
                return;
            }
            try
            {
                GlobalSettings gs = AppController.Instance.Config.Settings;
                bool isDesktopGrid = (gs.SnapMode ?? "desktop") == "desktop";
                int cols = _folder.CustomClosedCols > 0 ? _folder.CustomClosedCols : gs.ClosedCols;
                int rows = _folder.CustomClosedRows > 0 ? _folder.CustomClosedRows : gs.ClosedRows;
                if (!isDesktopGrid || (cols <= 2 && rows <= 2))
                {
                    _tileBorder.OpacityMask = null;
                    _tileClipHost.OpacityMask = null;
                    _labelShift.X = 0; _labelShift.Y = 0;
                    return;
                }

                double tileW = StyleUtil.ComputeClosedWidth(cols, gs.ClosedCellPx);
                double tileH = StyleUtil.ComputeClosedHeight(rows, gs.ClosedCellPx);
                double std2x2W = StyleUtil.ComputeClosedWidth(2, gs.ClosedCellPx);
                double std2x2H = StyleUtil.ComputeClosedHeight(2, gs.ClosedCellPx);
                double topPad = gs.ShowLabel ? 8.0 : 11.0;

                double boxL = Left + Math.Max(0, (Width - tileW) / 2.0);
                double boxT = Top + topPad;
                double boxR = boxL + tileW;
                double boxB = boxT + tileH;
                double extLeftX = boxL + std2x2W - 4.0;
                double extTopY = boxT + std2x2H - 4.0;

                double dpiX = 1.0, dpiY = 1.0;
                PresentationSource psrc = PresentationSource.FromVisual(this);
                if (psrc != null && psrc.CompositionTarget != null) { dpiX = psrc.CompositionTarget.TransformToDevice.M11; dpiY = psrc.CompositionTarget.TransformToDevice.M22; }
                WinForms.Screen scr = WinForms.Screen.FromPoint(new System.Drawing.Point((int)((Left + Width / 2.0) * dpiX), (int)((Top + Height / 2.0) * dpiY)));
                double waR = scr.WorkingArea.Right / dpiX;
                double waB = scr.WorkingArea.Bottom / dpiY;

                bool anyHit = ((cols > 2) && (boxR > waR - 4)) || ((rows > 2) && (boxB + (gs.ShowLabel ? 20 : 2) > waB - 4));

                if (!anyHit)
                {
                    foreach (FolderTileWindow other in AppController.Instance.GetAllTileWindows())
                    {
                        if (other == this || other._isDragging) continue;
                        double oL = other.Left + 8, oR = other.Left + other.Width - 8;
                        double oT = other.Top + 6, oB = other.Top + other.Height - 6;
                        if (cols > 2 && oR > extLeftX && oL < boxR + 6 && oB > boxT + 4 && oT < boxB + 8) { anyHit = true; break; }
                        if (rows > 2 && oB > extTopY && oT < boxB + 26 && oR > boxL + 4 && oL < boxR + 6) { anyHit = true; break; }
                    }
                }

                if (!anyHit)
                {
                    Dictionary<string, WpfPoint> icons = Win32Native.GetDesktopIconPositions();
                    foreach (WpfPoint ic in icons.Values)
                    {
                        if (ic.X < -1000 || ic.Y < -1000) continue;
                        double oL = ic.X - 30, oR = ic.X + 30, oT = ic.Y - 4, oB = ic.Y + 76;
                        if (cols > 2 && oR > extLeftX && oL < boxR + 8 && oB > boxT + 4 && oT < boxB + 10) { anyHit = true; break; }
                        if (rows > 2 && oB > extTopY && oT < boxB + 28 && oR > boxL + 4 && oL < boxR + 8) { anyHit = true; break; }
                    }
                }

                // Synchronized 2-sided fade: when triggered, ALWAYS collapse BOTH width (>2) and height (>2) cleanly to 2x2!
                bool fadeR = anyHit && (cols > 2);
                bool fadeB = anyHit && (rows > 2);
                double visW = fadeR ? std2x2W : tileW;
                double visH = fadeB ? std2x2H : tileH;

                if (fadeR)
                {
                    double cutX = Math.Max(0.16, Math.Min(0.86, (visW - 10.0) / Math.Max(1.0, tileW)));
                    double fadeEndX = Math.Min(1.0, Math.Max(cutX + 0.14, (visW + 6.0) / Math.Max(1.0, tileW)));
                    double midX = (cutX + fadeEndX) / 2.0;
                    System.Windows.Media.LinearGradientBrush hMask = new System.Windows.Media.LinearGradientBrush { StartPoint = new WpfPoint(0, 0.5), EndPoint = new WpfPoint(1, 0.5) };
                    hMask.GradientStops.Add(new GradientStop(WpfColor.FromArgb(255, 0, 0, 0), 0.0));
                    hMask.GradientStops.Add(new GradientStop(WpfColor.FromArgb(255, 0, 0, 0), cutX));
                    hMask.GradientStops.Add(new GradientStop(WpfColor.FromArgb(95, 0, 0, 0), midX));
                    hMask.GradientStops.Add(new GradientStop(WpfColor.FromArgb(0, 0, 0, 0), fadeEndX));
                    if (fadeEndX < 1.0) hMask.GradientStops.Add(new GradientStop(WpfColor.FromArgb(0, 0, 0, 0), 1.0));
                    _tileBorder.OpacityMask = hMask;
                }
                else
                {
                    _tileBorder.OpacityMask = null;
                }

                if (fadeB)
                {
                    double cutY = Math.Max(0.16, Math.Min(0.86, (visH - 10.0) / Math.Max(1.0, tileH)));
                    double fadeEndY = Math.Min(1.0, Math.Max(cutY + 0.14, (visH + 6.0) / Math.Max(1.0, tileH)));
                    double midY = (cutY + fadeEndY) / 2.0;
                    System.Windows.Media.LinearGradientBrush vMask = new System.Windows.Media.LinearGradientBrush { StartPoint = new WpfPoint(0.5, 0), EndPoint = new WpfPoint(0.5, 1) };
                    vMask.GradientStops.Add(new GradientStop(WpfColor.FromArgb(255, 0, 0, 0), 0.0));
                    vMask.GradientStops.Add(new GradientStop(WpfColor.FromArgb(255, 0, 0, 0), cutY));
                    vMask.GradientStops.Add(new GradientStop(WpfColor.FromArgb(95, 0, 0, 0), midY));
                    vMask.GradientStops.Add(new GradientStop(WpfColor.FromArgb(0, 0, 0, 0), fadeEndY));
                    if (fadeEndY < 1.0) vMask.GradientStops.Add(new GradientStop(WpfColor.FromArgb(0, 0, 0, 0), 1.0));
                    _tileClipHost.OpacityMask = vMask;
                }
                else
                {
                    _tileClipHost.OpacityMask = null;
                }

                // Reposition label cleanly right under the visible (visCols x visRows) area!
                _labelShift.X = fadeR ? Math.Round((visW - tileW) / 2.0) : 0.0;
                _labelShift.Y = fadeB ? Math.Round(-(tileH - visH) + 2.0) : 0.0;
            }
            catch { }
        }

        public void RefreshView()
        {
            GlobalSettings gs = AppController.Instance.Config.Settings;
            string bgHex = string.IsNullOrWhiteSpace(_folder.CustomBgHex) ? gs.BgHex : _folder.CustomBgHex;
            string accentHex = string.IsNullOrWhiteSpace(_folder.CustomAccentHex) ? gs.AccentHex : _folder.CustomAccentHex;
            string textHex = string.IsNullOrWhiteSpace(_folder.CustomTextHex) ? gs.TextHex : _folder.CustomTextHex;
            int bgTrans = _folder.CustomBgTransparencyPct >= 0 ? _folder.CustomBgTransparencyPct : gs.BgTransparencyPct;
            double bgAlpha = StyleUtil.TransparencyToAlpha(bgTrans);

            int cols = _folder.CustomClosedCols > 0 ? _folder.CustomClosedCols : gs.ClosedCols;
            int rows = _folder.CustomClosedRows > 0 ? _folder.CustomClosedRows : gs.ClosedRows;
            int cellPx = _folder.CustomClosedCellPx > 0 ? _folder.CustomClosedCellPx : gs.ClosedCellPx;
            int tileW = StyleUtil.ComputeClosedWidth(cols, cellPx);
            int tileH = StyleUtil.ComputeClosedHeight(rows, cellPx);

            int rawRad = _folder.CustomCornerRadius >= 0 ? _folder.CustomCornerRadius : gs.CornerRadius;
            double rad = Math.Min(rawRad, Math.Min(tileW, tileH) / 2.0);

            _tileBorder.Width = tileW;
            _tileBorder.Height = tileH;
            _tileBorder.CornerRadius = new CornerRadius(rad);
            _tileBorder.Background = StyleUtil.MakeBrush(bgHex, bgAlpha);
            _tileBorder.BorderThickness = new Thickness(Math.Max(1.0, gs.BorderThickness));

            if (gs.LiquidGlassEnabled)
            {
                double sheenK = gs.LiquidSheenPct / 100.0;
                _tileBorder.BorderBrush = StyleUtil.MakeLiquidRimBrush(accentHex, Math.Max(0.35, sheenK));
                _sheenOverlay.CornerRadius = new CornerRadius(Math.Max(0, rad - 1));
                _sheenOverlay.Background = StyleUtil.MakeLiquidSheenBrush(sheenK, StyleUtil.IsLightColor(bgHex));
                _sheenOverlay.Visibility = Visibility.Visible;
            }
            else
            {
                _tileBorder.BorderBrush = StyleUtil.MakeBrush(accentHex, 0.35);
                _sheenOverlay.Visibility = Visibility.Collapsed;
            }

            _miniGrid.Margin = new Thickness(cellPx < 26 ? 4 : 5);

            _tileLabel.Text = _folder.Name;
            _tileLabel.FontSize = Math.Max(9, Math.Min(16, gs.LabelFontSize));
            _tileLabel.Foreground = StyleUtil.MakeBrush(textHex, 1.0);
            _tileLabel.MaxWidth = Math.Max(tileW + 14, 72);
            _tileLabel.Visibility = gs.ShowLabel ? Visibility.Visible : Visibility.Collapsed;
            _tileLabel.Background = gs.LabelBackdrop ? StyleUtil.MakeBrush("#000000", 0.42) : WpfBrushes.Transparent;
            _tileLabel.Padding = gs.LabelBackdrop ? new Thickness(5, 1, 5, 1) : new Thickness(0);

            BuildExactMiniGrid(_miniGrid, _folder.Items, cols, rows, textHex, cellPx, false, StyleUtil.IsLightColor(bgHex));

            Width = Math.Max(tileW + 24, 80);
            Height = tileH + (gs.ShowLabel ? 36 : 22);
            Left = _folder.X;
            Top = _folder.Y;
            Win32Native.SendToDesktopLayer(this);
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate { UpdateEdgeFadeMask(); }));
        }

        public static void BuildExactMiniGrid(Grid targetGrid, List<AppEntry> items, int cols, int rows, string textHex, int cellPx, bool previewDemo, bool isLightBg)
        {
            targetGrid.Children.Clear();
            targetGrid.RowDefinitions.Clear();
            targetGrid.ColumnDefinitions.Clear();

            if (!previewDemo && (items == null || items.Count == 0))
            {
                targetGrid.Children.Add(new TextBlock
                {
                    Text = "+", FontSize = cellPx < 28 ? 19 : 24, FontWeight = FontWeights.Light,
                    HorizontalAlignment = WpfHorizontalAlignment.Center, VerticalAlignment = WpfVerticalAlignment.Center,
                    Foreground = StyleUtil.MakeBrush(textHex, 0.7)
                });
                return;
            }

            for (int r = 0; r < rows; r++) targetGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            for (int c = 0; c < cols; c++) targetGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            int maxSlots = cols * rows;
            double m = cellPx < 28 ? 1.2 : 1.8;
            double rad = cellPx < 28 ? 4 : 6;
            string[] demoColors = new string[] { "#60A5FA", "#A855F7", "#22C55E", "#FACC15", "#FB923C", "#EC4899", "#38BDF8", "#EF4444", "#10B981" };

            for (int i = 0; i < maxSlots; i++)
            {
                Border slot = new Border { Margin = new Thickness(m), CornerRadius = new CornerRadius(rad) };
                if (previewDemo)
                {
                    slot.Background = StyleUtil.MakeBrush(demoColors[i % demoColors.Length], 0.85);
                }
                else
                {
                    string slotTint = isLightBg ? "#0F172A" : "#FFFFFF";
                    slot.Background = StyleUtil.MakeBrush(slotTint, i < items.Count ? (isLightBg ? 0.12 : 0.10) : (isLightBg ? 0.05 : 0.03));
                    slot.BorderBrush = StyleUtil.MakeBrush(slotTint, isLightBg ? 0.16 : 0.08);
                    slot.BorderThickness = new Thickness(0.8);
                    if (i < items.Count)
                    {
                        AppEntry entry = items[i];
                        if (entry.IsSubFolder)
                        {
                            slot.Background = StyleUtil.MakeBrush(slotTint, isLightBg ? 0.22 : 0.18);
                            slot.BorderBrush = StyleUtil.MakeBrush(slotTint, isLightBg ? 0.45 : 0.45);
                            slot.Child = new TextBlock { Text = "⊞", FontSize = Math.Max(9, cellPx * 0.48), Foreground = StyleUtil.MakeBrush(textHex, 0.92), HorizontalAlignment = WpfHorizontalAlignment.Center, VerticalAlignment = WpfVerticalAlignment.Center };
                        }
                        else
                        {
                        ImageSource icon = Win32Native.GetIconForTarget(entry.Target, entry.IsUrl);
                        if (icon != null) slot.Child = new System.Windows.Controls.Image { Source = icon, Margin = new Thickness(1.5), Stretch = Stretch.Uniform };
                        else slot.Child = new TextBlock { Text = entry.IsUrl ? "🌐" : "📄", FontSize = Math.Max(8, cellPx * 0.42), HorizontalAlignment = WpfHorizontalAlignment.Center, VerticalAlignment = WpfVerticalAlignment.Center };
                        }
                    }
                }
                Grid.SetRow(slot, i / cols);
                Grid.SetColumn(slot, i % cols);
                targetGrid.Children.Add(slot);
            }
        }
    }

    // ==================== 2) SILKY LIQUID GLASS POPUP (EXACT COLUMN/ROW FIT, ZERO RIGHT GAP) ====================

    public class FolderPopupWindow : Window
    {
        public FolderData CurrentFolder { get; private set; }
        public bool IsOpen { get; private set; }
        public Action OnClosedCleanup;

        private FolderTileWindow _anchorTile;
        private bool _isClosing;
        private bool _showAddBar;
        private int _outsideTicks;
        private readonly DispatcherTimer _hoverWatchTimer;

        private readonly Border _card;
        private readonly Border _liquidSheenLayer;
        private readonly Border _cursorGlowLayer;
        private readonly RadialGradientBrush _cursorGlowBrush;
        private readonly ScaleTransform _scale;
        private readonly TranslateTransform _translate;

        private readonly Border _headerBorder;
        private readonly Border _btnSort;
        private readonly Border _btnGear;
        private readonly Border _btnClose;
        private readonly TextBox _titleBox;
        private readonly TextBlock _countBadge;
        private readonly Border _addBar;
        private readonly StackPanel _urlPanel;
        private readonly TextBox _urlNameBox;
        private readonly TextBox _urlTargetBox;
        private readonly WrapPanel _appsPanel;
        private readonly Grid _splitGrid;
        private readonly ColumnDefinition _mainColDef;
        private readonly Border _subDivider;
        private readonly DockPanel _subPane;
        private readonly Border _subHeaderBorder;
        private readonly Border _subBackBtn;
        private readonly TextBox _subTitleBox;
        private readonly TextBlock _subCountBadge;
        private readonly WrapPanel _subAppsPanel;
        private readonly TranslateTransform _subSlide;
        private FolderData _openSubFolder;
        private double _mainPopW;

        public FolderPopupWindow()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = WpfBrushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            AllowDrop = true;
            FontFamily = StyleUtil.AppFont;

            _hoverWatchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(160) };
            _hoverWatchTimer.Tick += delegate
            {
                if (!IsOpen || _isClosing || !AppController.Instance.Config.Settings.OpenOnHover) { _hoverWatchTimer.Stop(); return; }
                if (_titleBox.IsFocused || _showAddBar) { _outsideTicks = 0; return; }

                bool insidePopup = IsCursorInsideWindow(this, 8);
                bool insideTile = _anchorTile != null && IsCursorInsideWindow(_anchorTile, 6);
                if (insidePopup || insideTile) _outsideTicks = 0;
                else
                {
                    _outsideTicks++;
                    if (_outsideTicks >= 2) { _hoverWatchTimer.Stop(); CloseSmoothly(); }
                }
            };

            _scale = new ScaleTransform(1.0, 1.0);
            _translate = new TranslateTransform(0.0, 0.0);
            TransformGroup tg = new TransformGroup();
            tg.Children.Add(_scale);
            tg.Children.Add(_translate);

            _card = new Border { Margin = new Thickness(10), RenderTransformOrigin = new WpfPoint(0.5, 0.5), RenderTransform = tg, Opacity = 0.0 };

            Grid cardLayers = new Grid();
            _liquidSheenLayer = new Border { IsHitTestVisible = false };
            cardLayers.Children.Add(_liquidSheenLayer);

            _cursorGlowBrush = new RadialGradientBrush { MappingMode = BrushMappingMode.Absolute, RadiusX = 180, RadiusY = 180, Center = new WpfPoint(-500, -500), GradientOrigin = new WpfPoint(-500, -500) };
            _cursorGlowLayer = new Border { IsHitTestVisible = false, Opacity = 0.0, Background = _cursorGlowBrush };
            cardLayers.Children.Add(_cursorGlowLayer);

            _card.MouseEnter += delegate
            {
                _outsideTicks = 0;
                if (AppController.Instance.Config.Settings.CursorGlowEnabled)
                {
                    DoubleAnimation fadeIn = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(160));
                    Timeline.SetDesiredFrameRate(fadeIn, 120);
                    _cursorGlowLayer.BeginAnimation(OpacityProperty, fadeIn);
                }
            };
            _card.MouseMove += delegate(object s, System.Windows.Input.MouseEventArgs e)
            {
                if (!AppController.Instance.Config.Settings.CursorGlowEnabled) return;
                WpfPoint pt = e.GetPosition(_card);
                _cursorGlowBrush.Center = pt;
                _cursorGlowBrush.GradientOrigin = pt;
            };
            _card.MouseLeave += delegate
            {
                DoubleAnimation fadeOut = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(180));
                Timeline.SetDesiredFrameRate(fadeOut, 120);
                _cursorGlowLayer.BeginAnimation(OpacityProperty, fadeOut);
            };

            DockPanel dock = new DockPanel();

            _headerBorder = new Border { Height = 46, Padding = new Thickness(12, 0, 10, 0), Background = WpfBrushes.Transparent, Cursor = WpfCursors.SizeAll, BorderThickness = new Thickness(0, 0, 0, 1), BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.10) };
            _headerBorder.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.LeftButton == MouseButtonState.Pressed && !_titleBox.IsMouseOver)
                {
                    try { DragMove(); } catch { }
                }
            };
            DockPanel.SetDock(_headerBorder, Dock.Top);

            DockPanel hd = new DockPanel();
            StackPanel rightBtns = new StackPanel { Orientation = WpfOrientation.Horizontal, VerticalAlignment = WpfVerticalAlignment.Center };
            DockPanel.SetDock(rightBtns, Dock.Right);

            _btnSort = StyleUtil.MakeVectorIconButton(StyleUtil.SortSvg, "Сортировка файлов", 26, "#52525B", delegate { ShowSortMenu(); });
            _btnGear = StyleUtil.MakeVectorIconButton(StyleUtil.GearSvg, "Настроить эту папку", 26, "#52525B", delegate
            {
                string id = CurrentFolder != null ? CurrentFolder.Id : null;
                CloseSmoothly();
                AppController.Instance.OpenSettings(id);
            });
            _btnClose = StyleUtil.MakeVectorIconButton(StyleUtil.CloseSvg, "Закрыть (Esc)", 26, "#EF4444", delegate { CloseSmoothly(); });
            rightBtns.Children.Add(_btnSort);
            rightBtns.Children.Add(_btnGear);
            rightBtns.Children.Add(_btnClose);
            hd.Children.Add(rightBtns);

            _countBadge = new TextBlock { FontSize = 11, FontWeight = FontWeights.SemiBold, VerticalAlignment = WpfVerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0), Opacity = 0.65 };
            DockPanel.SetDock(_countBadge, Dock.Right);
            hd.Children.Add(_countBadge);

            _titleBox = new TextBox { Background = WpfBrushes.Transparent, BorderThickness = new Thickness(0), FontSize = 14.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = WpfVerticalAlignment.Center, CaretBrush = WpfBrushes.White, ToolTip = "Введи новое имя и нажми Enter (Esc — отмена)" };
            _titleBox.LostFocus += delegate { CommitRename(); };
            _titleBox.KeyDown += delegate(object s, System.Windows.Input.KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    CommitRename();
                    Keyboard.ClearFocus();
                }
                else if (e.Key == Key.Escape)
                {
                    e.Handled = true;
                    _suppressRename = true;
                    if (CurrentFolder != null) _titleBox.Text = CurrentFolder.Name;
                    _suppressRename = false;
                    Keyboard.ClearFocus();
                }
            };
            Border titlePill = new Border
            {
                CornerRadius = new CornerRadius(7),
                Background = StyleUtil.MakeBrush("#000000", 0.24),
                BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.10),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 3, 8, 3),
                HorizontalAlignment = WpfHorizontalAlignment.Left,
                VerticalAlignment = WpfVerticalAlignment.Center,
                MinWidth = 64, MaxWidth = 175,
                Cursor = WpfCursors.IBeam,
                Child = _titleBox
            };
            hd.Children.Add(titlePill);
            _headerBorder.Child = hd;
            dock.Children.Add(_headerBorder);

            _addBar = new Border { Visibility = Visibility.Collapsed, Padding = new Thickness(12, 8, 12, 6), Background = StyleUtil.MakeBrush("#000000", 0.24), BorderThickness = new Thickness(0, 0, 0, 1), BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.08) };
            DockPanel.SetDock(_addBar, Dock.Top);

            StackPanel addStack = new StackPanel();
            WrapPanel addBtns = new WrapPanel();
            addBtns.Children.Add(StyleUtil.MakePillButton("📄 Файл / ярлык", "#1E1E24", "#2E2E36", delegate { PickFiles(); }));
            addBtns.Children.Add(StyleUtil.MakePillButton("📁 Папка Windows", "#1E1E24", "#2E2E36", delegate { PickDirectory(); }));
            addBtns.Children.Add(StyleUtil.MakePillButton("🌐 Сайт / URL", "#1E1E24", "#2E2E36", delegate { _urlPanel.Visibility = _urlPanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible; }));
            addStack.Children.Add(addBtns);

            _urlPanel = new StackPanel { Orientation = WpfOrientation.Horizontal, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 4, 0, 2) };
            _urlNameBox = MakeMiniInput("Название", 100);
            _urlTargetBox = MakeMiniInput("https://...", 145);
            _urlPanel.Children.Add(_urlNameBox);
            _urlPanel.Children.Add(_urlTargetBox);
            _urlPanel.Children.Add(StyleUtil.MakePillButton("Ок", "#3A3A42", "#52525B", delegate { AddUrlFromInputs(); }));
            addStack.Children.Add(_urlPanel);

            _addBar.Child = addStack;
            dock.Children.Add(_addBar);

            ScrollViewer scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Padding = new Thickness(8, 8, 4, 10), Background = WpfBrushes.Transparent };
            _appsPanel = new WrapPanel { Background = WpfBrushes.Transparent };
            scroll.Content = _appsPanel;
            scroll.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { ClearSelection(); Focusable = true; Focus(); };
            scroll.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; if (CurrentFolder != null) ShowPaneBackgroundMenu(CurrentFolder); };
            dock.Children.Add(scroll);

            _splitGrid = new Grid();
            _mainColDef = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) };
            _splitGrid.ColumnDefinitions.Add(_mainColDef);
            _splitGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _splitGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Grid.SetColumn(dock, 0);
            _splitGrid.Children.Add(dock);

            _subDivider = new Border
            {
                Width = 1, Visibility = Visibility.Collapsed,
                Background = StyleUtil.MakeBrush("#FFFFFF", 0.16),
                Margin = new Thickness(0)
            };
            Grid.SetColumn(_subDivider, 1);
            _splitGrid.Children.Add(_subDivider);

            _subSlide = new TranslateTransform(0.0, 0.0);
            _subPane = new DockPanel { Visibility = Visibility.Collapsed, RenderTransform = _subSlide };

            _subHeaderBorder = new Border { Height = 46, Padding = new Thickness(12, 0, 10, 0), Background = WpfBrushes.Transparent, Cursor = WpfCursors.SizeAll, BorderThickness = new Thickness(0, 0, 0, 1), BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.10) };
            DockPanel.SetDock(_subHeaderBorder, Dock.Top);
            DockPanel shd = new DockPanel();
            Border subCloseBtn = StyleUtil.MakeVectorIconButton(StyleUtil.CloseSvg, "Закрыть вложенную папку", 24, "#EF4444", delegate { CloseSubFolderPane(); });
            DockPanel.SetDock(subCloseBtn, Dock.Right);
            shd.Children.Add(subCloseBtn);
            _subCountBadge = new TextBlock { FontSize = 11, FontWeight = FontWeights.SemiBold, VerticalAlignment = WpfVerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0), Opacity = 0.65 };
            DockPanel.SetDock(_subCountBadge, Dock.Right);
            shd.Children.Add(_subCountBadge);
            _subBackBtn = new Border
            {
                Width = 24, Height = 24, CornerRadius = new CornerRadius(12),
                Background = StyleUtil.MakeBrush("#FFFFFF", 0.11),
                Cursor = WpfCursors.Hand, VerticalAlignment = WpfVerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0), ToolTip = "Назад",
                Visibility = Visibility.Collapsed,
                Child = new TextBlock { Text = "←", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = WpfBrushes.White, HorizontalAlignment = WpfHorizontalAlignment.Center, VerticalAlignment = WpfVerticalAlignment.Center, Margin = new Thickness(0, -1, 0, 0) }
            };
            _subBackBtn.MouseEnter += delegate { _subBackBtn.Background = StyleUtil.MakeBrush("#FFFFFF", 0.24); };
            _subBackBtn.MouseLeave += delegate { _subBackBtn.Background = StyleUtil.MakeBrush("#FFFFFF", 0.11); };
            _subBackBtn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            _subBackBtn.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; NavigateSubPaneBack(); };
            DockPanel.SetDock(_subBackBtn, Dock.Left);
            shd.Children.Add(_subBackBtn);

            _subTitleBox = new TextBox { Background = WpfBrushes.Transparent, BorderThickness = new Thickness(0), FontSize = 14, FontWeight = FontWeights.SemiBold, VerticalAlignment = WpfVerticalAlignment.Center, CaretBrush = WpfBrushes.White, ToolTip = "Введи новое имя и нажми Enter (Esc — отмена)" };
            _subTitleBox.LostFocus += delegate { CommitSubRename(); };
            _subTitleBox.KeyDown += delegate(object s, System.Windows.Input.KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    CommitSubRename();
                    Keyboard.ClearFocus();
                }
                else if (e.Key == Key.Escape)
                {
                    e.Handled = true;
                    _suppressRename = true;
                    if (_openSubFolder != null) _subTitleBox.Text = _openSubFolder.Name;
                    _suppressRename = false;
                    Keyboard.ClearFocus();
                }
            };
            Border subTitlePill = new Border
            {
                CornerRadius = new CornerRadius(7),
                Background = StyleUtil.MakeBrush("#000000", 0.24),
                BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.10),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 3, 8, 3),
                HorizontalAlignment = WpfHorizontalAlignment.Left,
                VerticalAlignment = WpfVerticalAlignment.Center,
                MinWidth = 56, MaxWidth = 155,
                Cursor = WpfCursors.IBeam,
                Child = _subTitleBox
            };
            shd.Children.Add(subTitlePill);
            _subHeaderBorder.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.LeftButton == MouseButtonState.Pressed && !_subTitleBox.IsMouseOver && !subTitlePill.IsMouseOver && !_subBackBtn.IsMouseOver && !subCloseBtn.IsMouseOver)
                {
                    try { DragMove(); } catch { }
                }
            };
            _subHeaderBorder.Child = shd;
            _subPane.Children.Add(_subHeaderBorder);

            ScrollViewer subScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Padding = new Thickness(8, 8, 4, 10), Background = WpfBrushes.Transparent };
            _subAppsPanel = new WrapPanel { Background = WpfBrushes.Transparent };
            subScroll.Content = _subAppsPanel;
            subScroll.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { ClearSelection(); Focusable = true; Focus(); };
            subScroll.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; if (_openSubFolder != null) ShowPaneBackgroundMenu(_openSubFolder); };
            _subPane.Children.Add(subScroll);

            Grid.SetColumn(_subPane, 2);
            _splitGrid.Children.Add(_subPane);

            cardLayers.Children.Add(_splitGrid);
            _card.Child = cardLayers;
            Content = _card;

            DragEnter += delegate(object s, WpfDragEventArgs e)
            {
                if (e.Data.GetDataPresent(WpfDataFormats.FileDrop) || e.Data.GetDataPresent("SuperFolderDragId"))
                {
                    Topmost = false;
                    _card.BorderBrush = WpfBrushes.White;
                    _card.BorderThickness = new Thickness(1.8);
                }
            };
            DragLeave += delegate
            {
                Topmost = true;
                RestoreCardBorderVisual();
            };
            DragOver += delegate(object s, WpfDragEventArgs e)
            {
                bool ok = e.Data.GetDataPresent(WpfDataFormats.FileDrop) || e.Data.GetDataPresent("SuperFolderDragId");
                e.Effects = ok ? WpfDragDropEffects.Move : WpfDragDropEffects.None;
                e.Handled = true;
            };
            Drop += delegate(object s, WpfDragEventArgs e)
            {
                Topmost = true;
                RestoreCardBorderVisual();
                AppController.LastDragHandledInternally = true;
                e.Effects = WpfDragDropEffects.None;
                e.Handled = true;
                if (e.Data.GetDataPresent("SuperFolderDragId") && CurrentFolder != null)
                {
                    string dragId = e.Data.GetData("SuperFolderDragId") as string;
                    FolderData dstPaneFolder = (_openSubFolder != null && _subPane.Visibility == Visibility.Visible && e.GetPosition(_splitGrid).X >= (_mainPopW - 16))
                        ? _openSubFolder : CurrentFolder;
                    if (!string.IsNullOrEmpty(dragId) && dstPaneFolder != null)
                    {
                        AppController.Instance.MoveSubFolderIntoFolder(dragId, dstPaneFolder);
                    }
                    return;
                }
                string[] paths = e.Data.GetData(WpfDataFormats.FileDrop) as string[];
                if (paths != null && paths.Length > 0 && CurrentFolder != null)
                {
                    if (_openSubFolder != null && _subPane.Visibility == Visibility.Visible && e.GetPosition(_splitGrid).X >= (_mainPopW - 16))
                    {
                        bool ch = false;
                        foreach (string p in paths)
                        {
                            if (string.IsNullOrWhiteSpace(p)) continue;
                            AppEntry en = DesktopVault.IngestPath(_openSubFolder, p);
                            if (en != null) { _openSubFolder.Items.Add(en); ch = true; }
                        }
                        if (ch)
                        {
                            AppController.Instance.SaveConfig();
                            RefreshSubPaneView();
                            RefreshCurrentView();
                            AppController.Instance.RefreshTileById(CurrentFolder.Id);
                        }
                    }
                    else
                    {
                        AddFilePaths(paths);
                    }
                }
            };

            Activated += delegate { if (IsOpen && !Topmost) Topmost = true; };
            Deactivated += delegate { CommitRename(); CommitSubRename(); };
            PreviewKeyDown += delegate(object s, System.Windows.Input.KeyEventArgs e)
            {
                if (!IsOpen) return;
                if (Keyboard.FocusedElement is TextBox) return;
                ModifierKeys mods = Keyboard.Modifiers;
                if (e.Key == Key.Escape)
                {
                    if (_selectedEntries.Count > 0) { ClearSelection(); e.Handled = true; return; }
                    CloseSmoothly();
                    e.Handled = true;
                    return;
                }
                if ((mods & ModifierKeys.Control) != 0 && (mods & ModifierKeys.Shift) != 0 && e.Key == Key.C)
                {
                    if (_selectedEntries.Count > 0) { CopySelectedPathsToClipboard(); e.Handled = true; }
                    return;
                }
                if ((mods & ModifierKeys.Control) != 0 && e.Key == Key.C)
                {
                    if (_selectedEntries.Count > 0) { PutSelectedFilesOnClipboard(false); e.Handled = true; }
                    return;
                }
                if ((mods & ModifierKeys.Control) != 0 && e.Key == Key.X)
                {
                    if (_selectedEntries.Count > 0) { PutSelectedFilesOnClipboard(true); e.Handled = true; }
                    return;
                }
                if ((mods & ModifierKeys.Control) != 0 && e.Key == Key.V)
                {
                    FolderData dst = (_selectedOwnerFolder != null) ? _selectedOwnerFolder : CurrentFolder;
                    if (dst != null) { PasteFilesFromClipboard(dst); e.Handled = true; }
                    return;
                }
                if (e.Key == Key.F2 && _selectedEntries.Count == 1)
                {
                    AppEntry single = _selectedEntries.First();
                    StartInlineRename(single, _selectedOwnerFolder ?? CurrentFolder);
                    e.Handled = true;
                    return;
                }
                if (e.Key == Key.Delete && _selectedEntries.Count > 0)
                {
                    DeleteSelectedEntriesToRecycleBin();
                    e.Handled = true;
                    return;
                }
                if (e.Key == Key.System && e.SystemKey == Key.Enter && (mods & ModifierKeys.Alt) != 0 && _selectedEntries.Count == 1)
                {
                    ShowPropertiesForEntry(_selectedEntries.First());
                    e.Handled = true;
                    return;
                }
                if (e.Key == Key.Enter && _selectedEntries.Count == 1)
                {
                    AppEntry single = _selectedEntries.First();
                    if (single.IsSubFolder) ToggleSubFolderPane(single.SubFolderId);
                    else LaunchEntry(single);
                    e.Handled = true;
                }
            };
        }

        private bool IsCursorInsideWindow(Window w, double pad)
        {
            try
            {
                System.Drawing.Point pt = WinForms.Cursor.Position;
                double dpiX = 1.0, dpiY = 1.0;
                PresentationSource psrc = PresentationSource.FromVisual(w);
                if (psrc != null && psrc.CompositionTarget != null) { dpiX = psrc.CompositionTarget.TransformToDevice.M11; dpiY = psrc.CompositionTarget.TransformToDevice.M22; }
                double cx = pt.X / dpiX, cy = pt.Y / dpiY;
                return cx >= (w.Left - pad) && cx <= (w.Left + w.Width + pad) && cy >= (w.Top - pad) && cy <= (w.Top + w.Height + pad);
            }
            catch { return false; }
        }

        private TextBox MakeMiniInput(string placeholder, double width)
        {
            TextBox tb = new TextBox
            {
                Width = width, Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(7, 5, 7, 5),
                Background = StyleUtil.MakeBrush("#000000", 0.35), Foreground = WpfBrushes.White,
                BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.2), BorderThickness = new Thickness(1), CaretBrush = WpfBrushes.White, FontSize = 12, Text = placeholder
            };
            tb.GotFocus += delegate { if (tb.Text == placeholder) tb.Text = ""; };
            tb.LostFocus += delegate { if (string.IsNullOrWhiteSpace(tb.Text)) tb.Text = placeholder; };
            return tb;
        }

        private bool _suppressRename;
        private readonly HashSet<AppEntry> _selectedEntries = new HashSet<AppEntry>();
        private FolderData _selectedOwnerFolder;
        private readonly Dictionary<AppEntry, Border> _entryCardBgs = new Dictionary<AppEntry, Border>();
        private readonly Dictionary<AppEntry, Border> _entryIconBoxes = new Dictionary<AppEntry, Border>();
        private readonly Dictionary<AppEntry, TextBlock> _entryLabels = new Dictionary<AppEntry, TextBlock>();
        private readonly Dictionary<AppEntry, TextBox> _entryEditBoxes = new Dictionary<AppEntry, TextBox>();
        private AppEntry _inlineRenamingEntry;

        private void CommitRename()
        {
            if (_suppressRename || CurrentFolder == null) return;
            string trimmed = (_titleBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                _suppressRename = true;
                _titleBox.Text = CurrentFolder.Name;
                _suppressRename = false;
                return;
            }
            if (string.Equals(trimmed, CurrentFolder.Name, StringComparison.Ordinal)) return;

            string err;
            if (!AppController.Instance.TryRenameFolder(CurrentFolder, trimmed, out err))
            {
                _suppressRename = true;
                _titleBox.Text = CurrentFolder.Name;
                _suppressRename = false;
                if (!string.IsNullOrEmpty(err))
                {
                    WpfMessageBox.Show(err, "Super Folders", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private void CommitSubRename()
        {
            if (_suppressRename || _openSubFolder == null) return;
            string trimmed = (_subTitleBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                _suppressRename = true;
                _subTitleBox.Text = _openSubFolder.Name;
                _suppressRename = false;
                return;
            }
            if (string.Equals(trimmed, _openSubFolder.Name, StringComparison.Ordinal)) return;

            string err;
            if (!AppController.Instance.TryRenameFolder(_openSubFolder, trimmed, out err))
            {
                _suppressRename = true;
                _subTitleBox.Text = _openSubFolder.Name;
                _suppressRename = false;
                if (!string.IsNullOrEmpty(err))
                {
                    WpfMessageBox.Show(err, "Super Folders", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            else
            {
                RefreshCurrentView();
                RefreshSubPaneIfOpen();
            }
        }

        public void OpenForFolder(FolderData folder, FolderTileWindow anchorTile)
        {
            // Commit or cancel any active title edit on the PREVIOUS folder BEFORE switching CurrentFolder!
            if (CurrentFolder != null && CurrentFolder != folder)
            {
                CommitRename();
                Keyboard.ClearFocus();
            }

            _hoverWatchTimer.Stop();
            _outsideTicks = 0;
            _anchorTile = anchorTile;
            _isClosing = false;
            if (DesktopVault.SyncFolderWithDisk(folder))
            {
                AppController.Instance.SaveConfig();
                AppController.Instance.RefreshTileById(folder.Id);
            }
            CurrentFolder = folder;
            _suppressRename = true;
            _titleBox.Text = folder.Name;
            _suppressRename = false;
            IsOpen = true;
            _showAddBar = false;
            _addBar.Visibility = Visibility.Collapsed;
            _urlPanel.Visibility = Visibility.Collapsed;

            GlobalSettings gs = AppController.Instance.Config.Settings;
            int openCols = folder.CustomOpenCols > 0 ? folder.CustomOpenCols : gs.OpenCols;
            int openRows = folder.CustomOpenRows > 0 ? folder.CustomOpenRows : gs.OpenRows;
            double popW = StyleUtil.ComputeOpenWidth(openCols, gs.IconSize);
            double popH = StyleUtil.ComputeOpenHeight(openRows, gs.IconSize);

            double centerX = anchorTile.Left + anchorTile.Width / 2.0;
            double centerY = anchorTile.Top + anchorTile.Height / 2.0;

            double dpiX = 1.0, dpiY = 1.0;
            PresentationSource psrc = PresentationSource.FromVisual(anchorTile);
            if (psrc != null && psrc.CompositionTarget != null) { dpiX = psrc.CompositionTarget.TransformToDevice.M11; dpiY = psrc.CompositionTarget.TransformToDevice.M22; }

            WinForms.Screen scr = WinForms.Screen.FromPoint(new System.Drawing.Point((int)(centerX * dpiX), (int)(centerY * dpiY)));
            double waLeft = scr.WorkingArea.Left / dpiX, waTop = scr.WorkingArea.Top / dpiY;
            double waRight = scr.WorkingArea.Right / dpiX, waBottom = scr.WorkingArea.Bottom / dpiY;

            string openPos = gs.OpenPosition ?? "bottom";
            double gap = 6.0;
            double rawX = centerX - popW / 2.0;
            double rawY = centerY - popH / 2.0;

            if (openPos == "bottom")
            {
                rawX = centerX - popW / 2.0;
                rawY = anchorTile.Top + anchorTile.Height + gap;
                if (rawY + popH > waBottom - 10)
                {
                    double altY = anchorTile.Top - popH - gap;
                    if (altY >= waTop + 10) rawY = altY;
                }
            }
            else if (openPos == "top")
            {
                rawX = centerX - popW / 2.0;
                rawY = anchorTile.Top - popH - gap;
                if (rawY < waTop + 10)
                {
                    double altY = anchorTile.Top + anchorTile.Height + gap;
                    if (altY + popH <= waBottom - 10) rawY = altY;
                }
            }
            else if (openPos == "right")
            {
                rawX = anchorTile.Left + anchorTile.Width + gap;
                rawY = centerY - popH / 2.0;
                if (rawX + popW > waRight - 10)
                {
                    double altX = anchorTile.Left - popW - gap;
                    if (altX >= waLeft + 10) rawX = altX;
                }
            }
            else if (openPos == "left")
            {
                rawX = anchorTile.Left - popW - gap;
                rawY = centerY - popH / 2.0;
                if (rawX < waLeft + 10)
                {
                    double altX = anchorTile.Left + anchorTile.Width + gap;
                    if (altX + popW <= waRight - 10) rawX = altX;
                }
            }

            double targetX = Math.Max(waLeft + 10, Math.Min(rawX, waRight - popW - 10));
            double targetY = Math.Max(waTop + 10, Math.Min(rawY, waBottom - popH - 10));

            _card.BeginAnimation(OpacityProperty, null);
            _scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            _scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            _translate.BeginAnimation(TranslateTransform.YProperty, null);

            _openSubFolder = null;
            _subDivider.Visibility = Visibility.Collapsed;
            _subPane.Visibility = Visibility.Collapsed;
            _mainPopW = popW;
            _mainColDef.Width = new GridLength(Math.Max(120, popW - 20), GridUnitType.Pixel);

            Width = popW;
            Height = popH;
            Left = targetX;
            Top = targetY;

            RefreshCurrentView();

            string style = gs.AnimStyle ?? "smooth";
            if (style == "none")
            {
                _card.Opacity = 1.0; _scale.ScaleX = 1.0; _scale.ScaleY = 1.0; _translate.Y = 0.0;
                Show(); Activate();
                if (gs.OpenOnHover) _hoverWatchTimer.Start();
                return;
            }

            double startScale = (style == "smooth") ? 0.86 : 1.0;
            double startY = (style == "slide") ? 18.0 : 0.0;

            _card.Opacity = 0.0; _scale.ScaleX = startScale; _scale.ScaleY = startScale; _translate.Y = startY; _cursorGlowLayer.Opacity = 0.0;

            Show();
            Activate();

            int dur = Math.Max(80, gs.AnimDurationMs);
            Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(delegate
            {
                if (!IsOpen || _isClosing) return;
                CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };

                DoubleAnimation opAnim = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(dur)) { EasingFunction = ease };
                Timeline.SetDesiredFrameRate(opAnim, 120);
                _card.BeginAnimation(OpacityProperty, opAnim);

                if (style == "smooth")
                {
                    DoubleAnimation sx = new DoubleAnimation(startScale, 1.0, TimeSpan.FromMilliseconds(dur)) { EasingFunction = ease };
                    DoubleAnimation sy = new DoubleAnimation(startScale, 1.0, TimeSpan.FromMilliseconds(dur)) { EasingFunction = ease };
                    Timeline.SetDesiredFrameRate(sx, 120); Timeline.SetDesiredFrameRate(sy, 120);
                    _scale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
                    _scale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
                }
                else if (style == "slide")
                {
                    DoubleAnimation ty = new DoubleAnimation(startY, 0.0, TimeSpan.FromMilliseconds(dur)) { EasingFunction = ease };
                    Timeline.SetDesiredFrameRate(ty, 120);
                    _translate.BeginAnimation(TranslateTransform.YProperty, ty);
                }

                if (gs.OpenOnHover) _hoverWatchTimer.Start();
            }));
        }

        public void CloseSmoothly()
        {
            if (!IsOpen || _isClosing) return;
            CommitRename();
            _hoverWatchTimer.Stop();

            string style = AppController.Instance.Config.Settings.AnimStyle ?? "smooth";
            if (style == "none")
            {
                IsOpen = false; _isClosing = false; _appsPanel.Children.Clear(); if (OnClosedCleanup != null) OnClosedCleanup(); try { Close(); } catch { Hide(); } Win32Native.TrimMemory();
                return;
            }

            _isClosing = true;
            int dur = Math.Max(60, (int)(AppController.Instance.Config.Settings.AnimDurationMs * 0.55));
            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseIn };

            DoubleAnimation op = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(dur)) { EasingFunction = ease };
            Timeline.SetDesiredFrameRate(op, 120);
            op.Completed += delegate
            {
                IsOpen = false; _isClosing = false; _appsPanel.Children.Clear(); if (OnClosedCleanup != null) OnClosedCleanup(); try { Close(); } catch { Hide(); } Win32Native.TrimMemory();
            };
            _card.BeginAnimation(OpacityProperty, op);
        }

        public void RefreshCurrentView()
        {
            if (CurrentFolder == null) return;
            GlobalSettings gs = AppController.Instance.Config.Settings;
            string popupHex = string.IsNullOrWhiteSpace(CurrentFolder.CustomBgHex) ? gs.PopupBgHex : CurrentFolder.CustomBgHex;
            string accentHex = string.IsNullOrWhiteSpace(CurrentFolder.CustomAccentHex) ? gs.AccentHex : CurrentFolder.CustomAccentHex;
            string textHex = string.IsNullOrWhiteSpace(CurrentFolder.CustomTextHex) ? gs.TextHex : CurrentFolder.CustomTextHex;
            string glowHex = string.IsNullOrWhiteSpace(gs.CursorGlowHex) ? "#FFFFFF" : gs.CursorGlowHex;
            int popTrans = CurrentFolder.CustomPopupTransparencyPct >= 0 ? CurrentFolder.CustomPopupTransparencyPct : gs.PopupTransparencyPct;
            double popAlpha = StyleUtil.TransparencyToAlpha(popTrans);

            int rawRad = CurrentFolder.CustomCornerRadius >= 0 ? CurrentFolder.CustomCornerRadius : gs.CornerRadius;
            double rad = Math.Max(0, rawRad + 2);

            _card.CornerRadius = new CornerRadius(rad);
            _card.Background = StyleUtil.MakeBrush(popupHex, popAlpha);
            _card.BorderThickness = new Thickness(Math.Max(1.0, gs.BorderThickness));

            if (gs.LiquidGlassEnabled)
            {
                double sheenK = gs.LiquidSheenPct / 100.0;
                _card.BorderBrush = StyleUtil.MakeLiquidRimBrush(accentHex, Math.Max(0.4, sheenK));
                _liquidSheenLayer.CornerRadius = new CornerRadius(Math.Max(0, rad - 1));
                _liquidSheenLayer.Background = StyleUtil.MakeLiquidSheenBrush(sheenK, StyleUtil.IsLightColor(popupHex));
                _liquidSheenLayer.Visibility = Visibility.Visible;
            }
            else
            {
                _card.BorderBrush = StyleUtil.MakeBrush(accentHex, 0.42);
                _liquidSheenLayer.Visibility = Visibility.Collapsed;
            }

            double glowK = Math.Max(0.05, Math.Min(0.85, (gs.CursorGlowIntensityPct / 100.0) * 0.55));
            double glowR = Math.Max(80, Math.Min(320, gs.CursorGlowRadius));
            WpfColor gc = StyleUtil.ParseColor(glowHex, 1.0);
            _cursorGlowLayer.CornerRadius = new CornerRadius(Math.Max(0, rad - 1));
            _cursorGlowBrush.RadiusX = glowR; _cursorGlowBrush.RadiusY = glowR;
            _cursorGlowBrush.GradientStops.Clear();
            _cursorGlowBrush.GradientStops.Add(new GradientStop(WpfColor.FromArgb((byte)(255 * glowK), gc.R, gc.G, gc.B), 0.0));
            _cursorGlowBrush.GradientStops.Add(new GradientStop(WpfColor.FromArgb((byte)(100 * glowK), gc.R, gc.G, gc.B), 0.45));
            _cursorGlowBrush.GradientStops.Add(new GradientStop(WpfColor.FromArgb(0, gc.R, gc.G, gc.B), 1.0));

            bool isLightHdr = StyleUtil.IsLightColor(popupHex);
            _headerBorder.BorderBrush = StyleUtil.MakeBrush(isLightHdr ? "#0F172A" : "#FFFFFF", isLightHdr ? 0.12 : 0.10);
            Border[] hdrBtns = new Border[] { _btnSort, _btnGear, _btnClose };
            foreach (Border hb in hdrBtns)
            {
                hb.Background = StyleUtil.MakeBrush(isLightHdr ? "#0F172A" : "#FFFFFF", isLightHdr ? 0.10 : 0.09);
                System.Windows.Shapes.Path icoP = hb.Child as System.Windows.Shapes.Path;
                if (icoP != null) icoP.Fill = StyleUtil.MakeBrush(isLightHdr ? "#1E293B" : "#E2E8F0", 0.92);
            }
            _titleBox.CaretBrush = StyleUtil.MakeBrush(textHex, 1.0);

            if (!_titleBox.IsFocused) { _suppressRename = true; _titleBox.Text = CurrentFolder.Name; _suppressRename = false; }
            _titleBox.Foreground = StyleUtil.MakeBrush(textHex, 1.0);
            _countBadge.Text = CurrentFolder.Items.Count.ToString();
            _countBadge.Foreground = StyleUtil.MakeBrush(textHex, 0.72);

            _appsPanel.Children.Clear();
            foreach (AppEntry k in new List<AppEntry>(_entryCardBgs.Keys))
            {
                if (CurrentFolder != null && CurrentFolder.Items.Contains(k))
                {
                    _entryCardBgs.Remove(k); _entryIconBoxes.Remove(k); _entryLabels.Remove(k); _entryEditBoxes.Remove(k);
                }
            }
            double iconSize = Math.Max(30, Math.Min(50, gs.IconSize));
            double cardW = iconSize + 36;

            foreach (AppEntry item in CurrentFolder.Items)
            {
                AppEntry captured = item;
                ScaleTransform itemScale = new ScaleTransform(1.0, 1.0);
                TranslateTransform itemShift = new TranslateTransform(0.0, 0.0);
                TransformGroup itemTg = new TransformGroup();
                itemTg.Children.Add(itemScale);
                itemTg.Children.Add(itemShift);
                bool isManualSort = (CurrentFolder.SortMode ?? "manual") == "manual";
                Grid card = new Grid
                {
                    Width = cardW, Margin = new Thickness(4), Cursor = WpfCursors.Hand,
                    ToolTip = captured.Name + (isManualSort ? " (перетащи для смены порядка или наружу на стол)" : " (потяни наружу, чтобы вытащить на стол)"),
                    RenderTransformOrigin = new WpfPoint(0.5, 0.5), RenderTransform = itemTg,
                    Tag = itemShift
                };
                Border bg = new Border { CornerRadius = new CornerRadius(12), Background = WpfBrushes.Transparent, Padding = new Thickness(4, 8, 4, 6) };
                StackPanel sp = new StackPanel { Orientation = WpfOrientation.Vertical };

                bool isLightPop = StyleUtil.IsLightColor(popupHex);
                string cellTint = isLightPop ? "#0F172A" : "#FFFFFF";
                Border iconBox = new Border
                {
                    Width = iconSize + 12, Height = iconSize + 12, CornerRadius = new CornerRadius(13),
                    Background = StyleUtil.MakeBrush(cellTint, isLightPop ? 0.09 : 0.09),
                    BorderBrush = StyleUtil.MakeBrush(cellTint, isLightPop ? 0.18 : 0.14),
                    BorderThickness = new Thickness(1), HorizontalAlignment = WpfHorizontalAlignment.Center
                };

                if (captured.IsSubFolder)
                {
                    FolderData subF = AppController.Instance.GetFolderById(captured.SubFolderId);
                    string sBg = (subF != null && !string.IsNullOrWhiteSpace(subF.CustomBgHex)) ? subF.CustomBgHex : gs.BgHex;
                    string sAc = (subF != null && !string.IsNullOrWhiteSpace(subF.CustomAccentHex)) ? subF.CustomAccentHex : gs.AccentHex;
                    string sTx = (subF != null && !string.IsNullOrWhiteSpace(subF.CustomTextHex)) ? subF.CustomTextHex : gs.TextHex;
                    int sTr = (subF != null && subF.CustomBgTransparencyPct >= 0) ? subF.CustomBgTransparencyPct : gs.BgTransparencyPct;
                    bool isSubOpenNow = _openSubFolder != null && subF != null && _openSubFolder.Id == subF.Id;

                    iconBox.Background = StyleUtil.MakeBrush(sBg, Math.Max(0.35, StyleUtil.TransparencyToAlpha(sTr)));
                    iconBox.BorderBrush = isSubOpenNow ? WpfBrushes.White : StyleUtil.MakeBrush(sAc, 0.72);
                    iconBox.BorderThickness = new Thickness(isSubOpenNow ? 2.0 : 1.2);
                    Grid miniSubGrid = new Grid { Margin = new Thickness(3) };
                    FolderTileWindow.BuildExactMiniGrid(miniSubGrid, subF != null ? subF.Items : null, 2, 2, sTx, (int)Math.Max(14, iconSize * 0.44), false, StyleUtil.IsLightColor(sBg));
                    iconBox.Child = miniSubGrid;
                }
                else
                {
                    ImageSource ico = Win32Native.GetIconForTarget(captured.Target, captured.IsUrl);
                    if (ico != null) iconBox.Child = new System.Windows.Controls.Image { Source = ico, Width = iconSize, Height = iconSize, Stretch = Stretch.Uniform };
                    else iconBox.Child = new TextBlock { Text = captured.IsUrl ? "🌐" : "📄", FontSize = iconSize * 0.55, HorizontalAlignment = WpfHorizontalAlignment.Center, VerticalAlignment = WpfVerticalAlignment.Center };
                }

                TextBlock lbl = new TextBlock
                {
                    Text = captured.Name, Foreground = StyleUtil.MakeBrush(textHex, 1.0), FontSize = 11,
                    TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap,
                    TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 30, Margin = new Thickness(0, 5, 0, 0)
                };

                sp.Children.Add(iconBox);
                sp.Children.Add(lbl);
                bg.Child = sp;
                TextBox inlineEdit = CreateInlineEditBox(captured, CurrentFolder, textHex, cellTint, isLightPop, lbl);
                sp.Children.Add(inlineEdit);
                card.Children.Add(bg);
                _entryCardBgs[captured] = bg; _entryIconBoxes[captured] = iconBox; _entryLabels[captured] = lbl; _entryEditBoxes[captured] = inlineEdit;

                bool itemMouseDown = false;
                bool itemDragged = false;
                bool itemReordering = false;
                bool orderChanged = false;
                int hoverFolderSlotIdx = -1;
                DateTime hoverFolderSince = DateTime.MaxValue;
                WpfPoint itemDownPt = new WpfPoint(0, 0);
                WpfPoint dragAnchorPanel = new WpfPoint(0, 0);

                Action finishReorder = delegate
                {
                    if (!itemReordering) return;
                    int dropIntoIdx = hoverFolderSlotIdx;
                    hoverFolderSlotIdx = -1;
                    hoverFolderSince = DateTime.MaxValue;
                    itemReordering = false;
                    itemMouseDown = false;
                    itemDragged = false;
                    if (card.IsMouseCaptured) card.ReleaseMouseCapture();
                    Panel.SetZIndex(card, 0);
                    card.Opacity = 1.0;
                    if (dropIntoIdx >= 0 && CurrentFolder != null && dropIntoIdx < CurrentFolder.Items.Count && !captured.IsSubFolder && !captured.IsUrl)
                    {
                        AppEntry dstItem = CurrentFolder.Items[dropIntoIdx];
                        if (dstItem != null && dstItem != captured)
                        {
                            if (dstItem.IsSubFolder)
                            {
                                FolderData dstSub = AppController.Instance.GetFolderById(dstItem.SubFolderId);
                                if (dstSub != null)
                                {
                                    AppEntry moved = DesktopVault.IngestPath(dstSub, captured.Target);
                                    if (moved != null)
                                    {
                                        dstSub.Items.Add(moved);
                                        AppController.Instance.SaveConfigImmediate();
                                        RefreshCurrentView();
                                        RefreshSubPaneIfOpen();
                                        AppController.Instance.RefreshTileById(CurrentFolder.Id);
                                        AppController.Instance.RefreshTileById(dstSub.Id);
                                        return;
                                    }
                                }
                            }
                            else if (!dstItem.IsUrl && !string.IsNullOrWhiteSpace(dstItem.Target) && Directory.Exists(dstItem.Target))
                            {
                                if (DesktopVault.MovePathIntoNormalDir(dstItem.Target, captured.Target))
                                {
                                    AppController.Instance.SaveConfigImmediate();
                                    RefreshCurrentView();
                                    RefreshSubPaneIfOpen();
                                    AppController.Instance.RefreshTileById(CurrentFolder.Id);
                                    return;
                                }
                            }
                        }
                    }

                    CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                    DoubleAnimation ax = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(150)) { EasingFunction = ease };
                    DoubleAnimation ay = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(150)) { EasingFunction = ease };
                    DoubleAnimation asx = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(150)) { EasingFunction = ease };
                    DoubleAnimation asy = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(150)) { EasingFunction = ease };
                    Timeline.SetDesiredFrameRate(ax, 120); Timeline.SetDesiredFrameRate(ay, 120);
                    Timeline.SetDesiredFrameRate(asx, 120); Timeline.SetDesiredFrameRate(asy, 120);
                    itemShift.BeginAnimation(TranslateTransform.XProperty, ax);
                    itemShift.BeginAnimation(TranslateTransform.YProperty, ay);
                    itemScale.BeginAnimation(ScaleTransform.ScaleXProperty, asx);
                    itemScale.BeginAnimation(ScaleTransform.ScaleYProperty, asy);

                    if (orderChanged && CurrentFolder != null)
                    {
                        orderChanged = false;
                        AppController.Instance.SaveConfig();
                        AppController.Instance.RefreshTileById(CurrentFolder.Id);
                    }
                };

                card.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
                {
                    if (captured.IsSubFolder)
                    {
                        if (e.ClickCount >= 2)
                        {
                            itemMouseDown = false;
                            itemDragged = false;
                            ToggleSubFolderPane(captured.SubFolderId);
                            e.Handled = true;
                            return;
                        }
                    }
                    else if (e.ClickCount >= 2)
                    {
                        itemMouseDown = false;
                        itemDragged = false;
                        LaunchEntry(captured);
                        e.Handled = true;
                        return;
                    }
                    if (_inlineRenamingEntry == captured) return;
                    e.Handled = true;
                    SelectEntryOnClick(captured, CurrentFolder);
                    itemMouseDown = true;
                    itemDragged = false;
                    itemReordering = false;
                    orderChanged = false;
                    itemDownPt = e.GetPosition(this);
                    dragAnchorPanel = e.GetPosition(_appsPanel);
                };
                card.MouseMove += delegate(object s, System.Windows.Input.MouseEventArgs e)
                {
                    if (e.LeftButton != MouseButtonState.Pressed)
                    {
                        if (itemReordering) finishReorder();
                        return;
                    }

                    if (itemReordering)
                    {
                        // If dragged outside the folder window -> hand off to Drag-Out-to-Desktop!
                        bool overSubPane = (_openSubFolder != null && _subPane.Visibility == Visibility.Visible && e.GetPosition(_splitGrid).X >= (_mainPopW - 14));
                        if (!IsCursorInsideWindow(this, 8) || overSubPane)
                        {
                            itemReordering = false;
                            itemDragged = true;
                            itemMouseDown = false;
                            if (card.IsMouseCaptured) card.ReleaseMouseCapture();
                            Panel.SetZIndex(card, 0);
                            card.Opacity = 1.0;
                            itemShift.BeginAnimation(TranslateTransform.XProperty, null);
                            itemShift.BeginAnimation(TranslateTransform.YProperty, null);
                            itemShift.X = 0; itemShift.Y = 0;
                            itemScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                            itemScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                            itemScale.ScaleX = 1.0; itemScale.ScaleY = 1.0;

                            if (captured.IsSubFolder)
                            {
                                RunSubFolderDrag(card, CurrentFolder, captured);
                                return;
                            }
                            if (!captured.IsUrl && (File.Exists(captured.Target) || Directory.Exists(captured.Target)))
                            {
                                if (captured.StoredInVault)
                                {
                                    RunOutgoingFileDrag(card, CurrentFolder, captured, false);
                                }
                                else
                                {
                                    if (!IsCursorInsideWindow(this, 0)) RemoveEntry(captured, true);
                                }
                            }
                            return;
                        }

                        WpfPoint curPanel = e.GetPosition(_appsPanel);
                        itemShift.BeginAnimation(TranslateTransform.XProperty, null);
                        itemShift.BeginAnimation(TranslateTransform.YProperty, null);
                        itemShift.X = curPanel.X - dragAnchorPanel.X;
                        itemShift.Y = curPanel.Y - dragAnchorPanel.Y;

                        if (CurrentFolder == null) return;
                        int itemCount = CurrentFolder.Items.Count;
                        int curIdx = _appsPanel.Children.IndexOf(card);
                        if (curIdx < 0 || curIdx >= itemCount) return;

                        // Find which item slot the cursor is over (strictly within existing items 0..itemCount-1)
                        int targetIdx = -1;
                        for (int idx = 0; idx < itemCount; idx++)
                        {
                            FrameworkElement fe = _appsPanel.Children[idx] as FrameworkElement;
                            if (fe == null || fe == card) continue;
                            TranslateTransform ntt = fe.Tag as TranslateTransform;
                            WpfPoint feVis = fe.TranslatePoint(new WpfPoint(0, 0), _appsPanel);
                            double slotX = feVis.X - (ntt != null ? ntt.X : 0.0);
                            double slotY = feVis.Y - (ntt != null ? ntt.Y : 0.0);
                            if (curPanel.X >= slotX && curPanel.X <= slotX + fe.ActualWidth &&
                                curPanel.Y >= slotY && curPanel.Y <= slotY + fe.ActualHeight)
                            {
                                targetIdx = idx;
                                break;
                            }
                        }

                        if (targetIdx >= 0 && targetIdx != curIdx)
                        {
                            AppEntry targetEntry = CurrentFolder.Items[targetIdx];
                            bool isTargetFolder = (targetEntry != null) && (targetEntry.IsSubFolder || (!targetEntry.IsUrl && !string.IsNullOrWhiteSpace(targetEntry.Target) && Directory.Exists(targetEntry.Target)));
                            if (isTargetFolder)
                            {
                                if (hoverFolderSlotIdx != targetIdx)
                                {
                                    hoverFolderSlotIdx = targetIdx;
                                    hoverFolderSince = DateTime.UtcNow;
                                    return;
                                }
                                if ((DateTime.UtcNow - hoverFolderSince).TotalMilliseconds < 1500.0)
                                {
                                    return;
                                }
                                hoverFolderSlotIdx = -1;
                                hoverFolderSince = DateTime.MaxValue;
                            }
                            else
                            {
                                hoverFolderSlotIdx = -1;
                                hoverFolderSince = DateTime.MaxValue;
                            }

                            // FLIP step 1: capture visual positions before move
                            Dictionary<FrameworkElement, WpfPoint> oldVis = new Dictionary<FrameworkElement, WpfPoint>();
                            for (int idx = 0; idx < itemCount; idx++)
                            {
                                FrameworkElement fe = _appsPanel.Children[idx] as FrameworkElement;
                                if (fe != null) oldVis[fe] = fe.TranslatePoint(new WpfPoint(0, 0), _appsPanel);
                            }
                            double oldDragSlotX = oldVis[card].X - itemShift.X;
                            double oldDragSlotY = oldVis[card].Y - itemShift.Y;

                            // Reorder data + visual children
                            CurrentFolder.Items.RemoveAt(curIdx);
                            CurrentFolder.Items.Insert(targetIdx, captured);
                            _appsPanel.Children.RemoveAt(curIdx);
                            _appsPanel.Children.Insert(targetIdx, card);
                            orderChanged = true;

                            // Zero transforms temporarily to read exact new layout slots
                            for (int idx = 0; idx < itemCount; idx++)
                            {
                                FrameworkElement fe = _appsPanel.Children[idx] as FrameworkElement;
                                if (fe == null) continue;
                                TranslateTransform ntt = fe.Tag as TranslateTransform;
                                if (ntt != null)
                                {
                                    ntt.BeginAnimation(TranslateTransform.XProperty, null);
                                    ntt.BeginAnimation(TranslateTransform.YProperty, null);
                                    ntt.X = 0; ntt.Y = 0;
                                }
                            }
                            _appsPanel.UpdateLayout();

                            // Keep dragged card glued under cursor without jump
                            WpfPoint newDragSlot = card.TranslatePoint(new WpfPoint(0, 0), _appsPanel);
                            dragAnchorPanel = new WpfPoint(dragAnchorPanel.X + (newDragSlot.X - oldDragSlotX), dragAnchorPanel.Y + (newDragSlot.Y - oldDragSlotY));
                            itemShift.X = curPanel.X - dragAnchorPanel.X;
                            itemShift.Y = curPanel.Y - dragAnchorPanel.Y;

                            // FLIP step 2: animate every shifted neighbor smoothly at 120fps
                            CubicEase slideEase = new CubicEase { EasingMode = EasingMode.EaseOut };
                            for (int idx = 0; idx < itemCount; idx++)
                            {
                                FrameworkElement fe = _appsPanel.Children[idx] as FrameworkElement;
                                if (fe == null || fe == card) continue;
                                WpfPoint ov;
                                if (!oldVis.TryGetValue(fe, out ov)) continue;
                                WpfPoint nv = fe.TranslatePoint(new WpfPoint(0, 0), _appsPanel);
                                double dx = ov.X - nv.X;
                                double dy = ov.Y - nv.Y;
                                TranslateTransform ntt = fe.Tag as TranslateTransform;
                                if (ntt != null && (Math.Abs(dx) > 0.5 || Math.Abs(dy) > 0.5))
                                {
                                    DoubleAnimation sx = new DoubleAnimation(dx, 0.0, TimeSpan.FromMilliseconds(180)) { EasingFunction = slideEase };
                                    DoubleAnimation sy = new DoubleAnimation(dy, 0.0, TimeSpan.FromMilliseconds(180)) { EasingFunction = slideEase };
                                    Timeline.SetDesiredFrameRate(sx, 120); Timeline.SetDesiredFrameRate(sy, 120);
                                    ntt.BeginAnimation(TranslateTransform.XProperty, sx);
                                    ntt.BeginAnimation(TranslateTransform.YProperty, sy);
                                }
                            }
                        }
                        return;
                    }

                    if (!itemMouseDown || itemDragged) return;
                    WpfPoint cur = e.GetPosition(this);
                    if (Math.Sqrt(Math.Pow(cur.X - itemDownPt.X, 2) + Math.Pow(cur.Y - itemDownPt.Y, 2)) > 8.0)
                    {
                        if (CurrentFolder != null && (CurrentFolder.SortMode ?? "manual") == "manual" && !captured.IsSubFolder)
                        {
                            itemReordering = true;
                            itemMouseDown = false;
                            Panel.SetZIndex(card, 999);
                            card.Opacity = 0.92;
                            DoubleAnimation up = new DoubleAnimation(1.08, TimeSpan.FromMilliseconds(110)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                            Timeline.SetDesiredFrameRate(up, 120);
                            itemScale.BeginAnimation(ScaleTransform.ScaleXProperty, up);
                            itemScale.BeginAnimation(ScaleTransform.ScaleYProperty, up);
                            card.CaptureMouse();
                            return;
                        }

                        itemDragged = true; itemMouseDown = false;
                        if (captured.IsSubFolder)
                        {
                            RunSubFolderDrag(card, CurrentFolder, captured);
                            return;
                        }
                        if (!captured.IsUrl && (File.Exists(captured.Target) || Directory.Exists(captured.Target)))
                        {
                            if (captured.StoredInVault)
                            {
                                RunOutgoingFileDrag(card, CurrentFolder, captured, false);
                            }
                            else
                            {
                                // Item already lives at its external path; dragging out simply removes it from folder without cloning
                                if (!IsCursorInsideWindow(this, 0)) RemoveEntry(captured, true);
                            }
                        }
                    }
                };
                card.MouseLeftButtonUp += delegate
                {
                    if (itemReordering) { finishReorder(); return; }
                    itemMouseDown = false;
                    itemDragged = false;
                };
                card.LostMouseCapture += delegate
                {
                    if (itemReordering) finishReorder();
                };

                card.MouseEnter += delegate
                {
                    if (itemReordering) return;
                    bg.Background = StyleUtil.MakeBrush(cellTint, isLightPop ? 0.13 : 0.12);
                    iconBox.BorderBrush = StyleUtil.MakeBrush(accentHex, 0.90);
                    if (gs.IconHoverZoom)
                    {
                        DoubleAnimation z = new DoubleAnimation(1.08, TimeSpan.FromMilliseconds(130)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                        Timeline.SetDesiredFrameRate(z, 120);
                        itemScale.BeginAnimation(ScaleTransform.ScaleXProperty, z); itemScale.BeginAnimation(ScaleTransform.ScaleYProperty, z);
                    }
                };
                card.MouseLeave += delegate
                {
                    if (itemReordering) return;
                    itemMouseDown = false;
                    ApplySelectionStyleToCard(captured, bg, iconBox, cellTint, isLightPop);
                    if (gs.IconHoverZoom)
                    {
                        DoubleAnimation z = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(130)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                        Timeline.SetDesiredFrameRate(z, 120);
                        itemScale.BeginAnimation(ScaleTransform.ScaleXProperty, z); itemScale.BeginAnimation(ScaleTransform.ScaleYProperty, z);
                    }
                };
                ApplySelectionStyleToCard(captured, bg, iconBox, cellTint, isLightPop);
                card.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e)
                {
                    e.Handled = true;
                    if (!_selectedEntries.Contains(captured)) SelectSingleEntry(captured, CurrentFolder);
                    ShowItemMenu(captured, CurrentFolder);
                };
                if (captured.IsSubFolder || (!captured.IsUrl && !string.IsNullOrWhiteSpace(captured.Target) && Directory.Exists(captured.Target)))
                {
                    AttachFolderCardDropHandlers(card, bg, iconBox, captured, accentHex, cellTint, isLightPop);
                }

                _appsPanel.Children.Add(card);
            }

            Border addCard = new Border { Width = cardW, Margin = new Thickness(4), Padding = new Thickness(4, 8, 4, 6), CornerRadius = new CornerRadius(12), Background = WpfBrushes.Transparent, Cursor = WpfCursors.Hand };
            StackPanel addSp = new StackPanel { Orientation = WpfOrientation.Vertical };
            bool isLightAdd = StyleUtil.IsLightColor(popupHex);
            string addTint = isLightAdd ? "#0F172A" : "#FFFFFF";
            addSp.Children.Add(new Border
            {
                Width = iconSize + 12, Height = iconSize + 12, CornerRadius = new CornerRadius(13),
                Background = StyleUtil.MakeBrush(addTint, isLightAdd ? 0.07 : 0.05), BorderBrush = StyleUtil.MakeBrush(addTint, isLightAdd ? 0.28 : 0.25),
                BorderThickness = new Thickness(1), HorizontalAlignment = WpfHorizontalAlignment.Center,
                Child = new TextBlock { Text = "+", FontSize = 22, Foreground = StyleUtil.MakeBrush(textHex, 0.78), HorizontalAlignment = WpfHorizontalAlignment.Center, VerticalAlignment = WpfVerticalAlignment.Center }
            });
            addSp.Children.Add(new TextBlock { Text = "Добавить", Foreground = StyleUtil.MakeBrush(textHex, 0.8), FontSize = 11, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 5, 0, 0) });
            addCard.Child = addSp;
            addCard.MouseEnter += delegate { addCard.Background = StyleUtil.MakeBrush("#FFFFFF", 0.1); };
            addCard.MouseLeave += delegate { addCard.Background = WpfBrushes.Transparent; };
            addCard.MouseLeftButtonUp += delegate { _showAddBar = !_showAddBar; _addBar.Visibility = _showAddBar ? Visibility.Visible : Visibility.Collapsed; };
            _appsPanel.Children.Add(addCard);
        }

        private void AttachFolderCardDropHandlers(FrameworkElement card, Border bg, Border iconBox, AppEntry captured, string accentHex, string cellTint, bool isLightPop)
        {
            card.AllowDrop = true;
            card.DragEnter += delegate(object s, WpfDragEventArgs e)
            {
                if (e.Data.GetDataPresent(WpfDataFormats.FileDrop) || (captured.IsSubFolder && e.Data.GetDataPresent("SuperFolderDragId")))
                {
                    e.Effects = WpfDragDropEffects.Move;
                    bg.Background = StyleUtil.MakeBrush(accentHex, isLightPop ? 0.20 : 0.24);
                    iconBox.BorderBrush = StyleUtil.MakeBrush(accentHex, 1.0);
                }
                else
                {
                    e.Effects = WpfDragDropEffects.None;
                }
                e.Handled = true;
            };
            card.DragOver += delegate(object s, WpfDragEventArgs e)
            {
                if (e.Data.GetDataPresent(WpfDataFormats.FileDrop) || (captured.IsSubFolder && e.Data.GetDataPresent("SuperFolderDragId")))
                {
                    e.Effects = WpfDragDropEffects.Move;
                    bg.Background = StyleUtil.MakeBrush(accentHex, isLightPop ? 0.20 : 0.24);
                    iconBox.BorderBrush = StyleUtil.MakeBrush(accentHex, 1.0);
                }
                else
                {
                    e.Effects = WpfDragDropEffects.None;
                }
                e.Handled = true;
            };
            card.DragLeave += delegate
            {
                bg.Background = WpfBrushes.Transparent;
                iconBox.BorderBrush = StyleUtil.MakeBrush(cellTint, isLightPop ? 0.18 : 0.14);
            };
            card.Drop += delegate(object s, WpfDragEventArgs e)
            {
                bg.Background = WpfBrushes.Transparent;
                iconBox.BorderBrush = StyleUtil.MakeBrush(cellTint, isLightPop ? 0.18 : 0.14);
                if (captured.IsSubFolder && e.Data.GetDataPresent("SuperFolderDragId"))
                {
                    FolderData dstSub = AppController.Instance.GetFolderById(captured.SubFolderId);
                    string dragId = e.Data.GetData("SuperFolderDragId") as string;
                    if (dstSub != null && !string.IsNullOrEmpty(dragId))
                    {
                        AppController.LastDragHandledInternally = true;
                        e.Effects = WpfDragDropEffects.None;
                        e.Handled = true;
                        AppController.Instance.MoveSubFolderIntoFolder(dragId, dstSub);
                    }
                    return;
                }
                string[] paths = e.Data.GetData(WpfDataFormats.FileDrop) as string[];
                if (paths == null || paths.Length == 0) return;

                if (captured.IsSubFolder)
                {
                    FolderData dstSub = AppController.Instance.GetFolderById(captured.SubFolderId);
                    if (dstSub != null)
                    {
                        AppController.LastDragHandledInternally = true;
                        e.Effects = WpfDragDropEffects.None;
                        e.Handled = true;
                        bool ch = false;
                        foreach (string p in paths)
                        {
                            if (string.IsNullOrWhiteSpace(p)) continue;
                            AppEntry en = DesktopVault.IngestPath(dstSub, p);
                            if (en != null) { dstSub.Items.Add(en); ch = true; }
                        }
                        if (ch)
                        {
                            AppController.Instance.SaveConfigImmediate();
                            RefreshCurrentView();
                            RefreshSubPaneIfOpen();
                            if (CurrentFolder != null) AppController.Instance.RefreshTileById(CurrentFolder.Id);
                            if (_openSubFolder != null) AppController.Instance.RefreshTileById(_openSubFolder.Id);
                            AppController.Instance.RefreshTileById(dstSub.Id);
                        }
                    }
                }
                else if (!captured.IsUrl && !string.IsNullOrWhiteSpace(captured.Target) && Directory.Exists(captured.Target))
                {
                    AppController.LastDragHandledInternally = true;
                    e.Effects = WpfDragDropEffects.None;
                    e.Handled = true;
                    bool ch = false;
                    foreach (string p in paths)
                    {
                        if (string.IsNullOrWhiteSpace(p)) continue;
                        if (DesktopVault.MovePathIntoNormalDir(captured.Target, p)) ch = true;
                    }
                    if (ch)
                    {
                        AppController.Instance.SaveConfigImmediate();
                        RefreshCurrentView();
                        RefreshSubPaneIfOpen();
                        if (CurrentFolder != null) AppController.Instance.RefreshTileById(CurrentFolder.Id);
                        if (_openSubFolder != null) AppController.Instance.RefreshTileById(_openSubFolder.Id);
                    }
                }
            };
        }

        public FolderData GetTargetFolderAtScreenX(double screenDipX)
        {
            if (_openSubFolder != null && _subPane.Visibility == Visibility.Visible && screenDipX >= (Left + _mainPopW - 10))
                return _openSubFolder;
            return CurrentFolder;
        }

        public void RefreshSubPaneIfOpen()
        {
            if (_openSubFolder != null && _subPane.Visibility == Visibility.Visible) RefreshSubPaneView();
        }

        private Window _subDragGhost;
        private DispatcherTimer _subDragTimer;

        private FolderData HitTestSubFolderCardAt(System.Drawing.Point cursorScreenPx, string excludeSubId)
        {
            try
            {
                WpfPoint winPt = PointFromScreen(new WpfPoint(cursorScreenPx.X, cursorScreenPx.Y));
                WrapPanel[] panels = new WrapPanel[] { _appsPanel, _subAppsPanel };
                FolderData[] owners = new FolderData[] { CurrentFolder, _openSubFolder };
                for (int pi = 0; pi < panels.Length; pi++)
                {
                    WrapPanel pnl = panels[pi];
                    FolderData own = owners[pi];
                    if (pnl == null || own == null || !pnl.IsVisible) continue;
                    for (int ci = 0; ci < pnl.Children.Count && ci < own.Items.Count; ci++)
                    {
                        AppEntry it = own.Items[ci];
                        if (!it.IsSubFolder || string.IsNullOrEmpty(it.SubFolderId) || it.SubFolderId == excludeSubId) continue;
                        FrameworkElement fe = pnl.Children[ci] as FrameworkElement;
                        if (fe == null || !fe.IsVisible) continue;
                        WpfPoint tl = fe.TranslatePoint(new WpfPoint(0, 0), this);
                        if (winPt.X >= tl.X && winPt.X <= tl.X + fe.ActualWidth && winPt.Y >= tl.Y && winPt.Y <= tl.Y + fe.ActualHeight)
                        {
                            return AppController.Instance.GetFolderById(it.SubFolderId);
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        private void RunSubFolderDrag(FrameworkElement dragSource, FolderData ownerFolder, AppEntry subEntry)
        {
            if (ownerFolder == null || subEntry == null || !subEntry.IsSubFolder || string.IsNullOrEmpty(subEntry.SubFolderId)) return;
            if (_subDragTimer != null) { _subDragTimer.Stop(); _subDragTimer = null; }
            if (_subDragGhost != null) { try { _subDragGhost.Close(); } catch { } _subDragGhost = null; }

            FolderData draggedF = AppController.Instance.GetFolderById(subEntry.SubFolderId);
            if (draggedF == null) return;

            AppController.IsFileDragInProgress = true;

            GlobalSettings gs = AppController.Instance.Config.Settings;
            string bgHex = string.IsNullOrWhiteSpace(draggedF.CustomBgHex) ? gs.PopupBgHex : draggedF.CustomBgHex;
            string textHex = string.IsNullOrWhiteSpace(draggedF.CustomTextHex) ? gs.TextHex : draggedF.CustomTextHex;
            bool isLight = StyleUtil.IsLightColor(bgHex);
            Grid mg = new Grid { Margin = new Thickness(5) };
            FolderTileWindow.BuildExactMiniGrid(mg, draggedF.Items, 2, 2, textHex, 18, false, isLight);
            Border ghostBox = new Border
            {
                Width = 64, Height = 64, CornerRadius = new CornerRadius(15),
                Background = StyleUtil.MakeBrush(bgHex, 0.88),
                BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.45),
                BorderThickness = new Thickness(1.2),
                Child = mg
            };
            StackPanel ghostSp = new StackPanel { Orientation = WpfOrientation.Vertical };
            ghostSp.Children.Add(ghostBox);
            ghostSp.Children.Add(new TextBlock
            {
                Text = draggedF.Name, Foreground = WpfBrushes.White, FontSize = 11, FontWeight = FontWeights.SemiBold,
                TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 3, 0, 0), MaxWidth = 84, TextTrimming = TextTrimming.CharacterEllipsis
            });

            _subDragGhost = new Window
            {
                WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = WpfBrushes.Transparent,
                ShowInTaskbar = false, Topmost = true, IsHitTestVisible = false, ShowActivated = false,
                Width = 90, Height = 90, Content = ghostSp, Opacity = 0.92
            };
            double dpiX = 1.0, dpiY = 1.0;
            Win32Native.GetDesktopDpiScale(out dpiX, out dpiY);
            System.Drawing.Point startPt = WinForms.Cursor.Position;
            _subDragGhost.Left = (startPt.X / dpiX) - 45;
            _subDragGhost.Top = (startPt.Y / dpiY) - 36;
            _subDragGhost.SourceInitialized += delegate { Win32Native.MakeWindowClickThrough(_subDragGhost); };
            _subDragGhost.Show();
            Win32Native.MakeWindowClickThrough(_subDragGhost);

            FolderData capOwner = ownerFolder;
            AppEntry capEntry = subEntry;
            string capSubId = subEntry.SubFolderId;

            int ghostOffX = (int)Math.Round(45 * dpiX);
            int ghostOffY = (int)Math.Round(36 * dpiY);
            EventHandler renderHandler = null;
            renderHandler = delegate
            {
                System.Drawing.Point curPt = WinForms.Cursor.Position;
                bool lmbDown = (Win32Native.GetAsyncKeyState(0x01) & 0x8000) != 0;
                if (lmbDown)
                {
                    if (_subDragGhost != null)
                    {
                        Win32Native.MoveWindowTopmostPx(_subDragGhost, curPt.X - ghostOffX, curPt.Y - ghostOffY);
                    }
                    return;
                }

                CompositionTarget.Rendering -= renderHandler;
                if (_subDragGhost != null) { try { _subDragGhost.Close(); } catch { } _subDragGhost = null; }
                AppController.IsFileDragInProgress = false;

                try
                {
                    double cx = curPt.X / dpiX, cy = curPt.Y / dpiY;

                    // 1) Inside THIS popup window?
                    if (IsOpen && cx >= Left && cx <= Left + Width && cy >= Top && cy <= Top + Height)
                    {
                        FolderData cardTarget = HitTestSubFolderCardAt(curPt, capSubId);
                        if (cardTarget != null && cardTarget.Id != capSubId)
                        {
                            if (_openSubFolder != null && _openSubFolder.Id == capSubId) CloseSubFolderPane();
                            AppController.Instance.MoveSubFolderIntoFolder(capSubId, cardTarget);
                            return;
                        }

                        FolderData paneTarget = GetTargetFolderAtScreenX(cx);
                        if (paneTarget != null && paneTarget.Id != capOwner.Id && paneTarget.Id != capSubId)
                        {
                            if (_openSubFolder != null && _openSubFolder.Id == capSubId) CloseSubFolderPane();
                            AppController.Instance.MoveSubFolderIntoFolder(capSubId, paneTarget);
                            return;
                        }
                        return;
                    }

                    // 2) Released outside this popup -> drop into another open popup, closed Desktop tile, or unnest onto Desktop at EXACT cursor!
                    if (_openSubFolder != null && _openSubFolder.Id == capSubId) CloseSubFolderPane();
                    AppController.Instance.UnnestFolderToDesktopAt(capOwner, capEntry, curPt);
                    RefreshCurrentView();
                    RefreshSubPaneIfOpen();
                }
                catch { }
            };
            CompositionTarget.Rendering += renderHandler;
        }

        private void RunOutgoingFileDrag(FrameworkElement dragSource, FolderData ownerFolder, AppEntry entry, bool fromSubPane)
        {
            if (ownerFolder == null || entry == null || entry.IsUrl) return;
            if (!File.Exists(entry.Target) && !Directory.Exists(entry.Target)) return;

            AppController.IsFileDragInProgress = true;
            AppController.LastDragHandledInternally = false;
            try
            {
                WpfDataObject data = new WpfDataObject(WpfDataFormats.FileDrop, new string[] { entry.Target });
                // Tell Windows Explorer to prefer MOVE (DROPEFFECT_MOVE = 2)
                try
                {
                    MemoryStream ms = new MemoryStream(BitConverter.GetBytes(2));
                    data.SetData("Preferred DropEffect", ms);
                }
                catch { }

                Window fileGhost = null;
                EventHandler fileGhostRender = null;
                try
                {
                    double gdpiX = 1.0, gdpiY = 1.0;
                    Win32Native.GetDesktopDpiScale(out gdpiX, out gdpiY);
                    ImageSource fIco = Win32Native.GetIconForTarget(entry.Target, entry.IsUrl);
                    Border gBox = new Border
                    {
                        Width = 54, Height = 54, CornerRadius = new CornerRadius(13),
                        Background = StyleUtil.MakeBrush("#141418", 0.90),
                        BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.45),
                        BorderThickness = new Thickness(1.2),
                        Child = fIco != null
                            ? (UIElement)new System.Windows.Controls.Image { Source = fIco, Width = 36, Height = 36, Stretch = Stretch.Uniform }
                            : (UIElement)new TextBlock { Text = entry.IsDirectory ? "📁" : "📄", FontSize = 24, HorizontalAlignment = WpfHorizontalAlignment.Center, VerticalAlignment = WpfVerticalAlignment.Center }
                    };
                    StackPanel gSp = new StackPanel { Orientation = WpfOrientation.Vertical };
                    gSp.Children.Add(gBox);
                    gSp.Children.Add(new TextBlock { Text = entry.Name, Foreground = WpfBrushes.White, FontSize = 10.5, FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Center, MaxWidth = 82, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 0) });
                    fileGhost = new Window
                    {
                        WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = WpfBrushes.Transparent,
                        ShowInTaskbar = false, Topmost = true, IsHitTestVisible = false, ShowActivated = false,
                        Width = 86, Height = 80, Content = gSp, Opacity = 0.92
                    };
                    System.Drawing.Point sp0 = WinForms.Cursor.Position;
                    int gox = (int)Math.Round(43 * gdpiX), goy = (int)Math.Round(30 * gdpiY);
                    fileGhost.Left = (sp0.X - gox) / gdpiX;
                    fileGhost.Top = (sp0.Y - goy) / gdpiY;
                    fileGhost.SourceInitialized += delegate { Win32Native.MakeWindowClickThrough(fileGhost); };
                    fileGhost.Show();
                    Win32Native.MakeWindowClickThrough(fileGhost);
                    fileGhostRender = delegate
                    {
                        if (fileGhost != null && fileGhost.IsVisible)
                        {
                            System.Drawing.Point cp = WinForms.Cursor.Position;
                            Win32Native.MoveWindowTopmostPx(fileGhost, cp.X - gox, cp.Y - goy);
                        }
                    };
                    CompositionTarget.Rendering += fileGhostRender;
                }
                catch { }

                Dictionary<string, System.Drawing.Point> deskSnapBefore = Win32Native.SnapshotDesktopRawPositions();
                WpfDragDropEffects res = WpfDragDropEffects.None;
                try
                {
                    res = DragDrop.DoDragDrop(dragSource, data, WpfDragDropEffects.Move | WpfDragDropEffects.Copy);
                }
                finally
                {
                    if (fileGhostRender != null) CompositionTarget.Rendering -= fileGhostRender;
                    if (fileGhost != null) { try { fileGhost.Close(); } catch { } }
                }

                if (AppController.LastDragHandledInternally)
                {
                    RefreshCurrentView();
                    RefreshSubPaneIfOpen();
                    return;
                }

                // Direct check: did user release over ANY Super Folder (open popup, attached sub-pane, or closed tile)?
                if (AppController.Instance.TryHandleInternalFileDropAtCursor(ownerFolder, entry))
                {
                    RefreshCurrentView();
                    RefreshSubPaneIfOpen();
                    return;
                }

                // Did Windows Explorer already move the file on disk (e.g., into a normal folder or Desktop)?
                if (!File.Exists(entry.Target) && !Directory.Exists(entry.Target))
                {
                    System.Drawing.Point dropPt = WinForms.Cursor.Position;
                    if (deskSnapBefore != null && Win32Native.IsPointOnDesktopWallpaper(dropPt))
                    {
                        double dpiX, dpiY;
                        Win32Native.GetDesktopDpiScale(out dpiX, out dpiY);
                        System.Drawing.Point exactCellTopLeft = new System.Drawing.Point(
                            Math.Max(0, dropPt.X - (int)Math.Round(34 * dpiX)),
                            Math.Max(0, dropPt.Y - (int)Math.Round(38 * dpiY)));
                        Dictionary<string, System.Drawing.Point> prefPos = new Dictionary<string, System.Drawing.Point>(StringComparer.OrdinalIgnoreCase);
                        if (!string.IsNullOrEmpty(entry.Name)) prefPos[entry.Name] = exactCellTopLeft;
                        string fn = IOPath.GetFileName((entry.Target ?? "").TrimEnd('\\'));
                        if (!string.IsNullOrEmpty(fn)) prefPos[fn] = exactCellTopLeft;
                        ThreadPool.QueueUserWorkItem(delegate { Win32Native.PreserveAndRestoreDesktopIcons(deskSnapBefore, prefPos, 1); });
                    }
                    ownerFolder.Items.Remove(entry);
                    AppController.Instance.SaveConfigImmediate();
                    AppController.Instance.RefreshTileById(ownerFolder.Id);
                    if (CurrentFolder != null) AppController.Instance.RefreshTileById(CurrentFolder.Id);
                    if (IsOpen) { RefreshCurrentView(); RefreshSubPaneIfOpen(); }
                    return;
                }

                // Cross-drive move where Explorer copied to destination and returned Move: clean up source copy
                if ((res & WpfDragDropEffects.Move) == WpfDragDropEffects.Move && entry.StoredInVault)
                {
                    try
                    {
                        if (Directory.Exists(entry.Target)) Directory.Delete(entry.Target, true);
                        else if (File.Exists(entry.Target)) File.Delete(entry.Target);
                    }
                    catch { }
                    ownerFolder.Items.Remove(entry);
                    AppController.Instance.SaveConfigImmediate();
                    AppController.Instance.RefreshTileById(ownerFolder.Id);
                    if (CurrentFolder != null) AppController.Instance.RefreshTileById(CurrentFolder.Id);
                    if (IsOpen) { RefreshCurrentView(); RefreshSubPaneIfOpen(); }
                    return;
                }

                // Dropped on empty Desktop wallpaper (only if drag wasn't cancelled with Esc) -> restore to Desktop cleanly
                if (res != WpfDragDropEffects.None && !IsCursorInsideWindow(this, 0) && Win32Native.IsPointOnDesktopWallpaper(WinForms.Cursor.Position))
                {
                    if (fromSubPane)
                    {
                        DesktopVault.RestoreEntryToDesktop(entry);
                        ownerFolder.Items.Remove(entry);
                        AppController.Instance.SaveConfigImmediate();
                        if (CurrentFolder != null) AppController.Instance.RefreshTileById(CurrentFolder.Id);
                        RefreshSubPaneIfOpen();
                        RefreshCurrentView();
                    }
                    else
                    {
                        RemoveEntry(entry, true);
                    }
                }
            }
            finally
            {
                AppController.IsFileDragInProgress = false;
            }
        }

        private void ToggleSubFolderPane(string subFolderId)
        {
            if (string.IsNullOrEmpty(subFolderId)) return;
            if (_openSubFolder != null && _openSubFolder.Id == subFolderId && _subPane.Visibility == Visibility.Visible)
            {
                CloseSubFolderPane();
                return;
            }
            FolderData sub = AppController.Instance.GetFolderById(subFolderId);
            if (sub == null) return;
            OpenSubFolderPane(sub);
        }

        private void OpenSubFolderPane(FolderData sub)
        {
            if (sub == null) return;
            if (DesktopVault.SyncFolderWithDisk(sub))
            {
                AppController.Instance.SaveConfig();
            }
            _openSubFolder = sub;

            GlobalSettings gs = AppController.Instance.Config.Settings;
            int subCols = Math.Max(2, Math.Min(4, sub.CustomOpenCols > 0 ? sub.CustomOpenCols : Math.Min(gs.OpenCols, 3)));
            double subW = Math.Max(210, StyleUtil.ComputeOpenWidth(subCols, gs.IconSize) - 20);
            _subPane.Width = subW;
            _subDivider.Visibility = Visibility.Visible;
            _subPane.Visibility = Visibility.Visible;

            double totalW = _mainPopW + subW + 1;
            double dpiX = 1.0, dpiY = 1.0;
            PresentationSource psrc = PresentationSource.FromVisual(this);
            if (psrc != null && psrc.CompositionTarget != null) { dpiX = psrc.CompositionTarget.TransformToDevice.M11; dpiY = psrc.CompositionTarget.TransformToDevice.M22; }
            WinForms.Screen scr = WinForms.Screen.FromPoint(new System.Drawing.Point((int)((Left + Width / 2.0) * dpiX), (int)((Top + Height / 2.0) * dpiY)));
            double waLeft = scr.WorkingArea.Left / dpiX;
            double waRight = scr.WorkingArea.Right / dpiX;

            double maxAllowedW = Math.Max(_mainPopW + 160, waRight - waLeft - 24);
            if (totalW > maxAllowedW)
            {
                subW = Math.Max(160, maxAllowedW - _mainPopW - 1);
                _subPane.Width = subW;
                totalW = _mainPopW + subW + 1;
            }

            Width = totalW;
            if (Left + totalW > waRight - 10)
            {
                Left = Math.Max(waLeft + 10, waRight - totalW - 10);
            }

            RefreshCurrentView();
            RefreshSubPaneView();

            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            DoubleAnimation slide = new DoubleAnimation(-14.0, 0.0, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease };
            DoubleAnimation fade = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease };
            Timeline.SetDesiredFrameRate(slide, 120); Timeline.SetDesiredFrameRate(fade, 120);
            _subSlide.BeginAnimation(TranslateTransform.XProperty, slide);
            _subPane.BeginAnimation(OpacityProperty, fade);
        }

        private void NavigateSubPaneBack()
        {
            if (_openSubFolder == null || CurrentFolder == null) { CloseSubFolderPane(); return; }
            if (string.IsNullOrEmpty(_openSubFolder.ParentFolderId) || _openSubFolder.ParentFolderId == CurrentFolder.Id)
            {
                CloseSubFolderPane();
                return;
            }
            FolderData parent = AppController.Instance.GetFolderById(_openSubFolder.ParentFolderId);
            if (parent != null) OpenSubFolderPane(parent);
            else CloseSubFolderPane();
        }

        private void CloseSubFolderPane()
        {
            _openSubFolder = null;
            _subDivider.Visibility = Visibility.Collapsed;
            _subPane.Visibility = Visibility.Collapsed;
            if (_mainPopW > 100) Width = _mainPopW;
            RefreshCurrentView();
        }

        private void RefreshSubPaneView()
        {
            if (_openSubFolder == null || _subPane.Visibility != Visibility.Visible) return;
            GlobalSettings gs = AppController.Instance.Config.Settings;
            string popupHex = string.IsNullOrWhiteSpace(CurrentFolder.CustomBgHex) ? gs.PopupBgHex : CurrentFolder.CustomBgHex;
            string accentHex = string.IsNullOrWhiteSpace(CurrentFolder.CustomAccentHex) ? gs.AccentHex : CurrentFolder.CustomAccentHex;
            string textHex = string.IsNullOrWhiteSpace(CurrentFolder.CustomTextHex) ? gs.TextHex : CurrentFolder.CustomTextHex;
            bool isLightPop = StyleUtil.IsLightColor(popupHex);
            string cellTint = isLightPop ? "#0F172A" : "#FFFFFF";

            _subDivider.Background = StyleUtil.MakeBrush(cellTint, isLightPop ? 0.16 : 0.18);
            _subHeaderBorder.BorderBrush = StyleUtil.MakeBrush(cellTint, isLightPop ? 0.12 : 0.10);
            _subBackBtn.Visibility = (CurrentFolder != null && !string.IsNullOrEmpty(_openSubFolder.ParentFolderId) && _openSubFolder.ParentFolderId != CurrentFolder.Id) ? Visibility.Visible : Visibility.Collapsed;
            _suppressRename = true;
            _subTitleBox.Text = _openSubFolder.Name;
            _suppressRename = false;
            _subTitleBox.Foreground = StyleUtil.MakeBrush(textHex, 1.0);
            _subTitleBox.CaretBrush = StyleUtil.MakeBrush(textHex, 1.0);
            _subCountBadge.Text = _openSubFolder.Items.Count.ToString();
            _subCountBadge.Foreground = StyleUtil.MakeBrush(textHex, 0.72);

            _subAppsPanel.Children.Clear();
            double iconSize = Math.Max(30, Math.Min(50, gs.IconSize));
            double cardW = iconSize + 34;

            foreach (AppEntry item in _openSubFolder.Items)
            {
                AppEntry captured = item;
                ScaleTransform sc = new ScaleTransform(1.0, 1.0);
                Grid card = new Grid { Width = cardW, Margin = new Thickness(4), Cursor = WpfCursors.Hand, ToolTip = captured.Name, RenderTransformOrigin = new WpfPoint(0.5, 0.5), RenderTransform = sc };
                Border bg = new Border { CornerRadius = new CornerRadius(12), Background = WpfBrushes.Transparent, Padding = new Thickness(4, 8, 4, 6) };
                StackPanel sp = new StackPanel { Orientation = WpfOrientation.Vertical };
                Border iconBox = new Border
                {
                    Width = iconSize + 12, Height = iconSize + 12, CornerRadius = new CornerRadius(13),
                    Background = StyleUtil.MakeBrush(cellTint, 0.09),
                    BorderBrush = StyleUtil.MakeBrush(cellTint, isLightPop ? 0.18 : 0.14),
                    BorderThickness = new Thickness(1), HorizontalAlignment = WpfHorizontalAlignment.Center
                };
                if (captured.IsSubFolder)
                {
                    FolderData deepF = AppController.Instance.GetFolderById(captured.SubFolderId);
                    Grid mg = new Grid { Margin = new Thickness(3) };
                    FolderTileWindow.BuildExactMiniGrid(mg, deepF != null ? deepF.Items : null, 2, 2, textHex, (int)Math.Max(14, iconSize * 0.44), false, isLightPop);
                    iconBox.Child = mg;
                }
                else
                {
                    ImageSource ico = Win32Native.GetIconForTarget(captured.Target, captured.IsUrl);
                    if (ico != null) iconBox.Child = new System.Windows.Controls.Image { Source = ico, Width = iconSize, Height = iconSize, Stretch = Stretch.Uniform };
                    else iconBox.Child = new TextBlock { Text = captured.IsUrl ? "🌐" : "📄", FontSize = iconSize * 0.55, HorizontalAlignment = WpfHorizontalAlignment.Center, VerticalAlignment = WpfVerticalAlignment.Center };
                }
                TextBlock lbl = new TextBlock
                {
                    Text = captured.Name, Foreground = StyleUtil.MakeBrush(textHex, 1.0), FontSize = 11,
                    TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap,
                    TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 30, Margin = new Thickness(0, 5, 0, 0)
                };
                TextBox inlineEdit = CreateInlineEditBox(captured, _openSubFolder, textHex, cellTint, isLightPop, lbl);
                sp.Children.Add(iconBox); sp.Children.Add(lbl); sp.Children.Add(inlineEdit); bg.Child = sp; card.Children.Add(bg);
                _entryCardBgs[captured] = bg; _entryIconBoxes[captured] = iconBox; _entryLabels[captured] = lbl; _entryEditBoxes[captured] = inlineEdit;

                card.MouseEnter += delegate
                {
                    bg.Background = StyleUtil.MakeBrush(cellTint, isLightPop ? 0.13 : 0.12);
                    iconBox.BorderBrush = StyleUtil.MakeBrush(accentHex, 0.90);
                    if (gs.IconHoverZoom)
                    {
                        DoubleAnimation z = new DoubleAnimation(1.08, TimeSpan.FromMilliseconds(130)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                        Timeline.SetDesiredFrameRate(z, 120);
                        sc.BeginAnimation(ScaleTransform.ScaleXProperty, z); sc.BeginAnimation(ScaleTransform.ScaleYProperty, z);
                    }
                };
                card.MouseLeave += delegate
                {
                    ApplySelectionStyleToCard(captured, bg, iconBox, cellTint, isLightPop);
                    if (gs.IconHoverZoom)
                    {
                        DoubleAnimation z = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(130)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                        Timeline.SetDesiredFrameRate(z, 120);
                        sc.BeginAnimation(ScaleTransform.ScaleXProperty, z); sc.BeginAnimation(ScaleTransform.ScaleYProperty, z);
                    }
                };
                bool subDown = false;
                bool subDragged = false;
                WpfPoint subDownPt = new WpfPoint(0, 0);

                card.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
                {
                    if (e.ClickCount >= 2)
                    {
                        subDown = false; subDragged = false;
                        if (captured.IsSubFolder)
                        {
                            FolderData deepF = AppController.Instance.GetFolderById(captured.SubFolderId);
                            if (deepF != null) OpenSubFolderPane(deepF);
                        }
                        else LaunchEntry(captured);
                        e.Handled = true;
                        return;
                    }
                    if (_inlineRenamingEntry == captured) return;
                    e.Handled = true;
                    SelectEntryOnClick(captured, _openSubFolder);
                    subDown = true;
                    subDragged = false;
                    subDownPt = e.GetPosition(this);
                };
                card.MouseMove += delegate(object s, System.Windows.Input.MouseEventArgs e)
                {
                    if (!subDown || subDragged || e.LeftButton != MouseButtonState.Pressed || _openSubFolder == null) return;
                    WpfPoint cur = e.GetPosition(this);
                    if (Math.Sqrt(Math.Pow(cur.X - subDownPt.X, 2) + Math.Pow(cur.Y - subDownPt.Y, 2)) > 8.0)
                    {
                        subDragged = true;
                        subDown = false;
                        if (captured.IsSubFolder)
                        {
                            RunSubFolderDrag(card, _openSubFolder, captured);
                            return;
                        }
                        if (!captured.IsUrl && (File.Exists(captured.Target) || Directory.Exists(captured.Target)))
                        {
                            RunOutgoingFileDrag(card, _openSubFolder, captured, true);
                        }
                    }
                };
                card.MouseLeftButtonUp += delegate
                {
                    subDown = false;
                    subDragged = false;
                };
                ApplySelectionStyleToCard(captured, bg, iconBox, cellTint, isLightPop);
                card.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e)
                {
                    e.Handled = true;
                    if (!_selectedEntries.Contains(captured)) SelectSingleEntry(captured, _openSubFolder);
                    ShowItemMenu(captured, _openSubFolder);
                };
                if (captured.IsSubFolder || (!captured.IsUrl && !string.IsNullOrWhiteSpace(captured.Target) && Directory.Exists(captured.Target)))
                {
                    AttachFolderCardDropHandlers(card, bg, iconBox, captured, accentHex, cellTint, isLightPop);
                }

                _subAppsPanel.Children.Add(card);
            }
        }

        private void RemoveEntry(AppEntry entry)
        {
            RemoveEntry(entry, false);
        }

        private void RemoveEntry(AppEntry entry, bool fromManualDrag)
        {
            if (CurrentFolder == null) return;
            Dictionary<string, System.Drawing.Point> beforeSnap = (!fromManualDrag && entry.StoredInVault) ? Win32Native.SnapshotDesktopRawPositions() : null;
            Dictionary<string, System.Drawing.Point> prefPos = new Dictionary<string, System.Drawing.Point>(StringComparer.OrdinalIgnoreCase);
            if (!fromManualDrag && entry.HasOrigDesktopPos)
            {
                System.Drawing.Point p = new System.Drawing.Point(entry.OrigDesktopX, entry.OrigDesktopY);
                if (!string.IsNullOrEmpty(entry.Name)) prefPos[entry.Name] = p;
                string fn = IOPath.GetFileName((entry.Target ?? "").TrimEnd('\\'));
                if (!string.IsNullOrEmpty(fn)) prefPos[fn] = p;
            }
            DesktopVault.RestoreEntryToDesktop(entry);
            CurrentFolder.Items.Remove(entry);
            if (!fromManualDrag && beforeSnap != null && beforeSnap.Count > 0)
            {
                ThreadPool.QueueUserWorkItem(delegate { Win32Native.PreserveAndRestoreDesktopIcons(beforeSnap, prefPos, 1); });
            }
            AppController.Instance.SaveConfig();
            AppController.Instance.RefreshTileById(CurrentFolder.Id);
            AppController.Instance.TriggerTileJelly(CurrentFolder.Id);
            if (IsOpen) RefreshCurrentView();
        }

        private long GetEntrySizeBytes(AppEntry e)
        {
            if (e.IsUrl || string.IsNullOrWhiteSpace(e.Target)) return 0;
            try
            {
                if (File.Exists(e.Target)) return new FileInfo(e.Target).Length;
                if (Directory.Exists(e.Target))
                {
                    long total = 0;
                    foreach (string f in Directory.GetFiles(e.Target, "*", SearchOption.TopDirectoryOnly))
                    {
                        try { total += new FileInfo(f).Length; } catch { }
                    }
                    return total;
                }
            }
            catch { }
            return 0;
        }

        private DateTime GetEntryDate(AppEntry e)
        {
            if (e.IsUrl || string.IsNullOrWhiteSpace(e.Target)) return DateTime.MinValue;
            try
            {
                if (File.Exists(e.Target)) return File.GetLastWriteTime(e.Target);
                if (Directory.Exists(e.Target)) return Directory.GetLastWriteTime(e.Target);
            }
            catch { }
            return DateTime.MinValue;
        }

        private void SortCurrentFolder(string mode)
        {
            if (CurrentFolder == null || CurrentFolder.Items == null) return;
            CurrentFolder.SortMode = mode;
            if (mode == "az") CurrentFolder.Items.Sort(delegate(AppEntry a, AppEntry b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            else if (mode == "za") CurrentFolder.Items.Sort(delegate(AppEntry a, AppEntry b) { return string.Compare(b.Name, a.Name, StringComparison.CurrentCultureIgnoreCase); });
            else if (mode == "date") CurrentFolder.Items.Sort(delegate(AppEntry a, AppEntry b) { return GetEntryDate(b).CompareTo(GetEntryDate(a)); });
            else if (mode == "size") CurrentFolder.Items.Sort(delegate(AppEntry a, AppEntry b) { return GetEntrySizeBytes(b).CompareTo(GetEntrySizeBytes(a)); });

            AppController.Instance.SaveConfig();
            AppController.Instance.RefreshTileById(CurrentFolder.Id);
            RefreshCurrentView();
        }

        private StackPanel MakeSortMenuHeader(UIElement icon, string text, bool active)
        {
            StackPanel sp = new StackPanel { Orientation = WpfOrientation.Horizontal, VerticalAlignment = WpfVerticalAlignment.Center };
            sp.Children.Add(icon);
            sp.Children.Add(new TextBlock { Text = text, VerticalAlignment = WpfVerticalAlignment.Center });
            if (active)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = "  ✓", FontWeight = FontWeights.Bold, Foreground = WpfBrushes.White,
                    VerticalAlignment = WpfVerticalAlignment.Center
                });
            }
            return sp;
        }

        private Border MakeTextBadgeIcon(string letters, string bgHex)
        {
            return new Border
            {
                Width = 26, Height = 15, CornerRadius = new CornerRadius(4),
                Background = StyleUtil.MakeBrush(bgHex, 0.28),
                BorderBrush = StyleUtil.MakeBrush(bgHex, 0.75),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 7, 0),
                VerticalAlignment = WpfVerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = letters, FontSize = 8.5, FontWeight = FontWeights.Bold,
                    Foreground = WpfBrushes.White,
                    HorizontalAlignment = WpfHorizontalAlignment.Center,
                    VerticalAlignment = WpfVerticalAlignment.Center
                }
            };
        }

        private void ShowSortMenu()
        {
            string curMode = (CurrentFolder != null && !string.IsNullOrEmpty(CurrentFolder.SortMode)) ? CurrentFolder.SortMode : "manual";
            ContextMenu cm = new ContextMenu();

            MenuItem mAz = new MenuItem { Header = MakeSortMenuHeader(MakeTextBadgeIcon("ABC", "#71717A"), "По алфавиту (А → Я)", curMode == "az") };
            mAz.Click += delegate { SortCurrentFolder("az"); };
            cm.Items.Add(mAz);

            MenuItem mZa = new MenuItem { Header = MakeSortMenuHeader(MakeTextBadgeIcon("ZYX", "#52525B"), "По алфавиту (Я → А)", curMode == "za") };
            mZa.Click += delegate { SortCurrentFolder("za"); };
            cm.Items.Add(mZa);

            TextBlock calIco = new TextBlock { Text = "📅", Width = 26, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = WpfVerticalAlignment.Center };
            MenuItem mDate = new MenuItem { Header = MakeSortMenuHeader(calIco, "По дате (сначала новые)", curMode == "date") };
            mDate.Click += delegate { SortCurrentFolder("date"); };
            cm.Items.Add(mDate);

            Canvas kbIcon = new Canvas { Width = 15, Height = 15, HorizontalAlignment = WpfHorizontalAlignment.Center, VerticalAlignment = WpfVerticalAlignment.Center };
            kbIcon.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 4.8,6.2 C 4.8,2.2 10.2,2.2 10.2,6.2"),
                Stroke = StyleUtil.MakeBrush("#E2E8F0", 1.0),
                StrokeThickness = 1.8, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            });
            kbIcon.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 4.2,6.0 C 2.0,7.2 1.6,10.2 2.9,12.5 C 3.6,13.8 4.6,14.4 5.8,14.4 L 9.2,14.4 C 10.4,14.4 11.4,13.8 12.1,12.5 C 13.4,10.2 13.0,7.2 10.8,6.0 Z"),
                Fill = StyleUtil.MakeBrush("#E2E8F0", 1.0)
            });
            Border kbWrap = new Border { Width = 26, Margin = new Thickness(0, 0, 7, 0), Child = kbIcon };
            MenuItem mSize = new MenuItem { Header = MakeSortMenuHeader(kbWrap, "По размеру (сначала большие)", curMode == "size") };
            mSize.Click += delegate { SortCurrentFolder("size"); };
            cm.Items.Add(mSize);

            // 5th mode: Свободный порядок (4-way move arrows icon)
            Canvas moveIcon = new Canvas { Width = 15, Height = 15, HorizontalAlignment = WpfHorizontalAlignment.Center, VerticalAlignment = WpfVerticalAlignment.Center };
            moveIcon.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 7.5,1.5 L 7.5,13.5 M 1.5,7.5 L 13.5,7.5 M 5.2,3.8 L 7.5,1.5 L 9.8,3.8 M 5.2,11.2 L 7.5,13.5 L 9.8,11.2 M 3.8,5.2 L 1.5,7.5 L 3.8,9.8 M 11.2,5.2 L 13.5,7.5 L 11.2,9.8"),
                Stroke = StyleUtil.MakeBrush("#E2E8F0", 1.0),
                StrokeThickness = 1.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round
            });
            Border moveWrap = new Border { Width = 26, Margin = new Thickness(0, 0, 7, 0), Child = moveIcon };
            MenuItem mManual = new MenuItem { Header = MakeSortMenuHeader(moveWrap, "Свободный порядок", curMode == "manual") };
            mManual.Click += delegate { SortCurrentFolder("manual"); };
            cm.Items.Add(mManual);

            cm.IsOpen = true;
        }

        private void RestoreCardBorderVisual()
        {
            if (CurrentFolder == null) return;
            GlobalSettings gs = AppController.Instance.Config.Settings;
            string borderHex = string.IsNullOrWhiteSpace(CurrentFolder.CustomAccentHex) ? gs.BorderHex : CurrentFolder.CustomAccentHex;
            _card.BorderBrush = StyleUtil.MakeBrush(borderHex, 0.36);
            _card.BorderThickness = new Thickness(1);
        }

        private void ClearSelection()
        {
            if (_selectedEntries.Count == 0) return;
            _selectedEntries.Clear();
            RefreshSelectionVisuals();
        }

        private void SelectSingleEntry(AppEntry entry, FolderData owner)
        {
            _selectedEntries.Clear();
            if (entry != null) _selectedEntries.Add(entry);
            _selectedOwnerFolder = owner;
            try { Focusable = true; Focus(); } catch { }
            RefreshSelectionVisuals();
        }

        private void SelectEntryOnClick(AppEntry entry, FolderData owner)
        {
            if (entry == null) return;
            try { Focusable = true; Focus(); } catch { }
            if (_selectedOwnerFolder != owner) _selectedEntries.Clear();
            _selectedOwnerFolder = owner;
            if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
            {
                if (_selectedEntries.Contains(entry)) _selectedEntries.Remove(entry);
                else _selectedEntries.Add(entry);
            }
            else
            {
                _selectedEntries.Clear();
                _selectedEntries.Add(entry);
            }
            RefreshSelectionVisuals();
        }

        private void ApplySelectionStyleToCard(AppEntry entry, Border bg, Border iconBox, string cellTint, bool isLightPop)
        {
            if (bg == null || iconBox == null) return;
            if (_selectedEntries.Contains(entry))
            {
                bg.Background = StyleUtil.MakeBrush(cellTint, isLightPop ? 0.16 : 0.18);
                iconBox.BorderBrush = StyleUtil.MakeBrush(cellTint, isLightPop ? 0.68 : 0.78);
            }
            else
            {
                bg.Background = WpfBrushes.Transparent;
                iconBox.BorderBrush = StyleUtil.MakeBrush(cellTint, isLightPop ? 0.18 : 0.14);
            }
        }

        private void RefreshSelectionVisuals()
        {
            if (CurrentFolder == null) return;
            GlobalSettings gs = AppController.Instance.Config.Settings;
            string popupHex = string.IsNullOrWhiteSpace(CurrentFolder.CustomBgHex) ? gs.PopupBgHex : CurrentFolder.CustomBgHex;
            bool isLightPop = StyleUtil.IsLightColor(popupHex);
            string cellTint = isLightPop ? "#0F172A" : "#FFFFFF";
            foreach (KeyValuePair<AppEntry, Border> kv in _entryCardBgs)
            {
                Border ib;
                _entryIconBoxes.TryGetValue(kv.Key, out ib);
                ApplySelectionStyleToCard(kv.Key, kv.Value, ib, cellTint, isLightPop);
            }
        }

        private TextBox CreateInlineEditBox(AppEntry entry, FolderData ownerFolder, string textHex, string cellTint, bool isLightPop, TextBlock lbl)
        {
            TextBox tb = new TextBox
            {
                Visibility = Visibility.Collapsed,
                FontFamily = StyleUtil.AppFont, FontSize = 11,
                Foreground = StyleUtil.MakeBrush(textHex, 1.0),
                CaretBrush = StyleUtil.MakeBrush(textHex, 1.0),
                Background = StyleUtil.MakeBrush(isLightPop ? "#FFFFFF" : "#0B0B0E", 0.90),
                BorderBrush = StyleUtil.MakeBrush(cellTint, 0.55),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(3, 1, 3, 1),
                Margin = new Thickness(0, 4, 0, 0),
                TextAlignment = TextAlignment.Center
            };
            bool committed = false;
            Action cancelInline = delegate
            {
                committed = true;
                _inlineRenamingEntry = null;
                tb.Visibility = Visibility.Collapsed;
                lbl.Visibility = Visibility.Visible;
            };
            Action commitInline = delegate
            {
                if (committed) return;
                committed = true;
                _inlineRenamingEntry = null;
                string newRaw = (tb.Text ?? "").Trim();
                tb.Visibility = Visibility.Collapsed;
                lbl.Visibility = Visibility.Visible;
                if (!string.IsNullOrEmpty(newRaw)) ApplyInlineRenameOnDisk(entry, ownerFolder, newRaw);
            };
            tb.PreviewKeyDown += delegate(object s, System.Windows.Input.KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { e.Handled = true; commitInline(); }
                else if (e.Key == Key.Escape) { e.Handled = true; cancelInline(); }
            };
            tb.LostFocus += delegate { if (tb.Visibility == Visibility.Visible) commitInline(); };
            tb.IsVisibleChanged += delegate { if (tb.Visibility == Visibility.Visible) committed = false; };
            return tb;
        }

        private void StartInlineRename(AppEntry entry, FolderData ownerFolder)
        {
            if (entry == null) return;
            TextBlock lbl;
            TextBox tb;
            if (!_entryLabels.TryGetValue(entry, out lbl) || !_entryEditBoxes.TryGetValue(entry, out tb)) return;
            _inlineRenamingEntry = entry;

            string initialText = entry.Name ?? "";
            bool isDir = entry.IsSubFolder || entry.IsDirectory;
            if (!entry.IsSubFolder && !entry.IsUrl && !string.IsNullOrWhiteSpace(entry.Target))
            {
                string raw = IOPath.GetFileName(entry.Target.TrimEnd('\\'));
                if (!string.IsNullOrEmpty(raw)) initialText = raw;
                isDir = Directory.Exists(entry.Target.TrimEnd('\\'));
            }

            lbl.Visibility = Visibility.Collapsed;
            tb.Text = initialText;
            tb.Visibility = Visibility.Visible;
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate
            {
                tb.Focus();
                Keyboard.Focus(tb);
                int dot = isDir ? -1 : initialText.LastIndexOf('.');
                if (dot > 0) tb.Select(0, dot);
                else tb.SelectAll();
            }));
        }

        private void ApplyInlineRenameOnDisk(AppEntry entry, FolderData ownerFolder, string newRawName)
        {
            if (entry == null || ownerFolder == null || string.IsNullOrWhiteSpace(newRawName)) return;
            if (entry.IsSubFolder)
            {
                FolderData subF = AppController.Instance.GetFolderById(entry.SubFolderId);
                if (subF == null || string.Equals(subF.Name, newRawName, StringComparison.Ordinal)) return;
                string safeName = AppController.Instance.IsFolderNameTaken(newRawName, subF.Id)
                    ? AppController.Instance.MakeUniqueFolderName(newRawName) : newRawName;
                string err;
                if (AppController.Instance.TryRenameFolder(subF, safeName, out err))
                {
                    RefreshCurrentView();
                    RefreshSubPaneIfOpen();
                }
                return;
            }
            if (entry.IsUrl || string.IsNullOrWhiteSpace(entry.Target)) return;
            string clean = entry.Target.TrimEnd('\\');
            bool isDir = Directory.Exists(clean);
            bool isFile = File.Exists(clean);
            if (!isDir && !isFile) return;

            string curRaw = IOPath.GetFileName(clean);
            if (string.Equals(newRawName, curRaw, StringComparison.Ordinal)) return;

            try
            {
                string parent = IOPath.GetDirectoryName(clean);
                string cleanDesired = newRawName;
                foreach (char bad in IOPath.GetInvalidFileNameChars()) cleanDesired = cleanDesired.Replace(bad, '_');
                cleanDesired = cleanDesired.Trim();
                if (string.IsNullOrEmpty(cleanDesired)) return;

                string candidate = IOPath.Combine(parent, cleanDesired);
                string newPath = (File.Exists(candidate) || Directory.Exists(candidate)) && !string.Equals(candidate, clean, StringComparison.OrdinalIgnoreCase)
                    ? DesktopVault.GetUniquePath(parent, cleanDesired, isDir)
                    : candidate;

                if (isDir) Directory.Move(clean, newPath);
                else File.Move(clean, newPath);

                string finalRaw = IOPath.GetFileName(newPath.TrimEnd('\\'));
                entry.Target = newPath;
                entry.Name = isDir ? finalRaw : IOPath.GetFileNameWithoutExtension(finalRaw);
                if (string.IsNullOrEmpty(entry.Name)) entry.Name = finalRaw;
                AppController.Instance.SaveConfigImmediate();
                AppController.Instance.RefreshTileById(ownerFolder.Id);
                if (CurrentFolder != null) AppController.Instance.RefreshTileById(CurrentFolder.Id);
                RefreshCurrentView();
                RefreshSubPaneIfOpen();
            }
            catch { }
        }

        private string GetEffectivePath(AppEntry entry)
        {
            if (entry == null) return null;
            if (entry.IsSubFolder)
            {
                FolderData sf = AppController.Instance.GetFolderById(entry.SubFolderId);
                return sf != null ? DesktopVault.EnsureFolderDirExists(sf) : null;
            }
            return entry.Target;
        }

        private void ShowPropertiesOnTop(string targetPath)
        {
            if (string.IsNullOrWhiteSpace(targetPath)) return;
            AppController.SuppressAutoCloseUntil = DateTime.UtcNow.AddSeconds(2.5);
            Topmost = false;
            Win32Native.ShowFileProperties(targetPath);
        }

        private void ShowPropertiesForEntry(AppEntry entry)
        {
            string p = GetEffectivePath(entry);
            if (!string.IsNullOrWhiteSpace(p) && (File.Exists(p) || Directory.Exists(p))) ShowPropertiesOnTop(p);
        }

        private void PutSelectedFilesOnClipboard(bool cut)
        {
            try
            {
                StringCollection sc = new StringCollection();
                foreach (AppEntry en in _selectedEntries)
                {
                    string p = GetEffectivePath(en);
                    if (!string.IsNullOrWhiteSpace(p) && (File.Exists(p) || Directory.Exists(p))) sc.Add(p);
                }
                if (sc.Count == 0) return;
                WpfDataObject data = new WpfDataObject();
                data.SetFileDropList(sc);
                byte[] effect = BitConverter.GetBytes(cut ? 2 : 5);
                data.SetData("Preferred DropEffect", new MemoryStream(effect));
                System.Windows.Clipboard.SetDataObject(data, true);
            }
            catch { }
        }

        private void CopySelectedPathsToClipboard()
        {
            try
            {
                List<string> lines = new List<string>();
                foreach (AppEntry en in _selectedEntries)
                {
                    string p = GetEffectivePath(en);
                    if (!string.IsNullOrWhiteSpace(p)) lines.Add("\"" + p + "\"");
                }
                if (lines.Count > 0) System.Windows.Clipboard.SetText(string.Join("\r\n", lines.ToArray()));
            }
            catch { }
        }

        private void PasteFilesFromClipboard(FolderData targetFolder)
        {
            if (targetFolder == null) return;
            try
            {
                if (!System.Windows.Clipboard.ContainsFileDropList()) return;
                StringCollection files = System.Windows.Clipboard.GetFileDropList();
                if (files == null || files.Count == 0) return;

                bool isCut = false;
                try
                {
                    System.Windows.IDataObject dobj = System.Windows.Clipboard.GetDataObject();
                    if (dobj != null && dobj.GetDataPresent("Preferred DropEffect"))
                    {
                        MemoryStream ms = dobj.GetData("Preferred DropEffect") as MemoryStream;
                        if (ms != null && ms.Length >= 4)
                        {
                            byte[] b = ms.ToArray();
                            if ((BitConverter.ToInt32(b, 0) & 2) != 0) isCut = true;
                        }
                    }
                }
                catch { }

                string dstDir = DesktopVault.EnsureFolderDirExists(targetFolder);
                bool changed = false;
                foreach (string src in files)
                {
                    if (string.IsNullOrWhiteSpace(src)) continue;
                    string cleanSrc = src.TrimEnd('\\');
                    bool isDir = Directory.Exists(cleanSrc);
                    bool isFile = File.Exists(cleanSrc);
                    if (!isDir && !isFile) continue;

                    if (isCut)
                    {
                        AppEntry moved = DesktopVault.IngestPath(targetFolder, cleanSrc);
                        if (moved != null) { targetFolder.Items.Add(moved); changed = true; }
                    }
                    else
                    {
                        string rawName = IOPath.GetFileName(cleanSrc);
                        string dstPath = DesktopVault.GetUniquePath(dstDir, rawName, isDir);
                        try
                        {
                            if (isDir) CopyDirForPaste(cleanSrc, dstPath);
                            else File.Copy(cleanSrc, dstPath, false);
                            string disp = isDir ? IOPath.GetFileName(dstPath) : IOPath.GetFileNameWithoutExtension(dstPath);
                            targetFolder.Items.Add(new AppEntry { Name = disp, Target = dstPath, IsUrl = false, IsDirectory = isDir, StoredInVault = true });
                            changed = true;
                        }
                        catch { }
                    }
                }
                if (changed)
                {
                    if (isCut) { try { System.Windows.Clipboard.Clear(); } catch { } }
                    AppController.Instance.SaveConfigImmediate();
                    AppController.Instance.RefreshTileById(targetFolder.Id);
                    if (CurrentFolder != null) AppController.Instance.RefreshTileById(CurrentFolder.Id);
                    RefreshCurrentView();
                    RefreshSubPaneIfOpen();
                }
            }
            catch { }
        }

        private static void CopyDirForPaste(string src, string dst)
        {
            Directory.CreateDirectory(dst);
            foreach (string f in Directory.GetFiles(src))
            {
                if (string.Equals(IOPath.GetFileName(f), "desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                File.Copy(f, IOPath.Combine(dst, IOPath.GetFileName(f)), true);
            }
            foreach (string d in Directory.GetDirectories(src))
            {
                CopyDirForPaste(d, IOPath.Combine(dst, IOPath.GetFileName(d)));
            }
        }

        private void CompressEntriesToZip(List<AppEntry> entries, FolderData ownerFolder)
        {
            if (entries == null || entries.Count == 0 || ownerFolder == null) return;
            try
            {
                string firstPath = GetEffectivePath(entries[0]);
                if (string.IsNullOrWhiteSpace(firstPath)) return;
                string parentDir = DesktopVault.EnsureFolderDirExists(ownerFolder);
                string baseName = IOPath.GetFileNameWithoutExtension(firstPath.TrimEnd('\\'));
                if (string.IsNullOrEmpty(baseName)) baseName = "Archive";
                string zipPath = DesktopVault.GetUniquePath(parentDir, baseName + ".zip", false);

                byte[] emptyZip = new byte[] { 80, 75, 5, 6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
                File.WriteAllBytes(zipPath, emptyZip);

                List<string> toZip = new List<string>();
                foreach (AppEntry en in entries)
                {
                    string p = GetEffectivePath(en);
                    if (!string.IsNullOrWhiteSpace(p) && (File.Exists(p) || Directory.Exists(p))) toZip.Add(p);
                }
                Thread t = new Thread(delegate()
                {
                    try
                    {
                        Type shType = Type.GetTypeFromProgID("Shell.Application");
                        if (shType == null) return;
                        object sh = Activator.CreateInstance(shType);
                        object zipNs = shType.InvokeMember("NameSpace", System.Reflection.BindingFlags.InvokeMethod, null, sh, new object[] { zipPath });
                        if (zipNs != null)
                        {
                            foreach (string p in toZip)
                            {
                                zipNs.GetType().InvokeMember("CopyHere", System.Reflection.BindingFlags.InvokeMethod, null, zipNs, new object[] { p, 16 });
                                Thread.Sleep(250);
                            }
                        }
                        Thread.Sleep(400);
                        Dispatcher.BeginInvoke(new Action(delegate
                        {
                            DesktopVault.SyncFolderWithDisk(ownerFolder);
                            AppController.Instance.SaveConfig();
                            AppController.Instance.RefreshTileById(ownerFolder.Id);
                            if (CurrentFolder != null) AppController.Instance.RefreshTileById(CurrentFolder.Id);
                            RefreshCurrentView();
                            RefreshSubPaneIfOpen();
                        }));
                    }
                    catch { }
                });
                t.SetApartmentState(ApartmentState.STA);
                t.IsBackground = true;
                t.Start();
            }
            catch { }
        }

        private void DeleteSelectedEntriesToRecycleBin()
        {
            FolderData owner = _selectedOwnerFolder ?? CurrentFolder;
            if (owner == null || _selectedEntries.Count == 0) return;
            List<AppEntry> toDel = new List<AppEntry>(_selectedEntries);
            _selectedEntries.Clear();
            bool changed = false;
            foreach (AppEntry en in toDel)
            {
                if (en.IsSubFolder)
                {
                    if (_openSubFolder != null && _openSubFolder.Id == en.SubFolderId) CloseSubFolderPane();
                    AppController.Instance.DeleteFolderWithChoice(en.SubFolderId, DeleteChoice.DeleteEverything);
                    changed = true;
                }
                else
                {
                    if (!en.IsUrl && !string.IsNullOrWhiteSpace(en.Target) && (File.Exists(en.Target) || Directory.Exists(en.Target)))
                    {
                        Win32Native.SendToRecycleBin(en.Target);
                    }
                    owner.Items.Remove(en);
                    changed = true;
                }
            }
            if (changed)
            {
                AppController.Instance.SaveConfigImmediate();
                AppController.Instance.RefreshTileById(owner.Id);
                if (CurrentFolder != null) AppController.Instance.RefreshTileById(CurrentFolder.Id);
                RefreshCurrentView();
                RefreshSubPaneIfOpen();
            }
        }

        private void CreateNewItemInFolder(FolderData folder, string kind)
        {
            if (folder == null) return;
            string dir = DesktopVault.EnsureFolderDirExists(folder);
            AppEntry createdEntry = null;
            try
            {
                if (kind == "superfolder")
                {
                    string name = AppController.Instance.MakeUniqueFolderName(null);
                    FolderData nf = new FolderData
                    {
                        Name = name,
                        StorageFolderName = DesktopVault.SanitizeFolderName(name),
                        IsNested = true,
                        ParentFolderId = folder.Id
                    };
                    AppController.Instance.Config.Folders.Add(nf);
                    DesktopVault.EnsureFolderDirExists(nf);
                    createdEntry = new AppEntry { Name = nf.Name, Target = "", IsUrl = false, IsDirectory = false, StoredInVault = false, IsSubFolder = true, SubFolderId = nf.Id };
                    folder.Items.Add(createdEntry);
                }
                else if (kind == "folder")
                {
                    string p = DesktopVault.GetUniquePath(dir, "Новая папка", true);
                    Directory.CreateDirectory(p);
                    createdEntry = new AppEntry { Name = IOPath.GetFileName(p), Target = p, IsUrl = false, IsDirectory = true, StoredInVault = true };
                    folder.Items.Add(createdEntry);
                }
                else if (kind == "zip")
                {
                    string p = DesktopVault.GetUniquePath(dir, "Сжатая ZIP-папка.zip", false);
                    byte[] emptyZip = new byte[] { 80, 75, 5, 6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
                    File.WriteAllBytes(p, emptyZip);
                    createdEntry = new AppEntry { Name = IOPath.GetFileNameWithoutExtension(p), Target = p, IsUrl = false, IsDirectory = false, StoredInVault = true };
                    folder.Items.Add(createdEntry);
                }
                else
                {
                    string fileName = "Новый текстовый документ.txt";
                    if (kind == "py") fileName = "Новый скрипт.py";
                    else if (kind == "docx") fileName = "Документ Microsoft Word.docx";
                    else if (kind == "pptx") fileName = "Презентация Microsoft PowerPoint.pptx";
                    else if (kind == "xlsx") fileName = "Лист Microsoft Excel.xlsx";
                    else if (kind == "bmp") fileName = "Точечный рисунок.bmp";
                    string p = DesktopVault.GetUniquePath(dir, fileName, false);
                    File.WriteAllBytes(p, new byte[0]);
                    createdEntry = new AppEntry { Name = IOPath.GetFileNameWithoutExtension(p), Target = p, IsUrl = false, IsDirectory = false, StoredInVault = true };
                    folder.Items.Add(createdEntry);
                }
                AppController.Instance.SaveConfigImmediate();
                AppController.Instance.RefreshTileById(folder.Id);
                if (CurrentFolder != null) AppController.Instance.RefreshTileById(CurrentFolder.Id);
                RefreshCurrentView();
                RefreshSubPaneIfOpen();
                if (createdEntry != null)
                {
                    SelectSingleEntry(createdEntry, folder);
                    StartInlineRename(createdEntry, folder);
                }
            }
            catch { }
        }

        private UIElement MakeMenuHeaderWithIcon(ImageSource ico, string label)
        {
            StackPanel sp = new StackPanel { Orientation = WpfOrientation.Horizontal, VerticalAlignment = WpfVerticalAlignment.Center };
            if (ico != null)
            {
                sp.Children.Add(new System.Windows.Controls.Image { Source = ico, Width = 16, Height = 16, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = WpfVerticalAlignment.Center });
            }
            sp.Children.Add(new TextBlock { Text = label, VerticalAlignment = WpfVerticalAlignment.Center });
            return sp;
        }

        private void ShowPaneBackgroundMenu(FolderData targetFolder)
        {
            if (targetFolder == null) return;
            ContextMenu cm = StyleUtil.CreateThemedContextMenu(CurrentFolder);

            bool hasClip = false;
            try { hasClip = System.Windows.Clipboard.ContainsFileDropList(); } catch { }
            if (hasClip)
            {
                MenuItem mPaste = new MenuItem { Header = "📋  Вставить   (Ctrl+V)" };
                mPaste.Click += delegate { PasteFilesFromClipboard(targetFolder); };
                cm.Items.Add(mPaste);
                cm.Items.Add(new Separator());
            }

            if (targetFolder == CurrentFolder)
            {
                MenuItem mSort = new MenuItem { Header = "⇅  Сортировка", StaysOpenOnClick = true };
                Action<string, string> addS = delegate(string lbl, string mode)
                {
                    MenuItem si = new MenuItem { Header = ((CurrentFolder.SortMode ?? "manual") == mode ? "✓ " : "   ") + lbl };
                    si.Click += delegate { SortCurrentFolder(mode); };
                    mSort.Items.Add(si);
                };
                addS("Свободный порядок", "manual");
                addS("По имени (А → Я)", "az");
                addS("По имени (Я → А)", "za");
                addS("По дате изменения", "date");
                addS("По размеру", "size");
                StyleUtil.AttachSubmenuGraceTimer(cm, mSort, 1000);
                cm.Items.Add(mSort);
            }



            MenuItem mNew = new MenuItem { Header = "➕  Создать", StaysOpenOnClick = true };
            MenuItem miSuper = new MenuItem { Header = MakeMenuHeaderWithIcon(StyleUtil.GetAppIconSmall(), "Super Folder") };
            miSuper.Click += delegate { CreateNewItemInFolder(targetFolder, "superfolder"); };
            mNew.Items.Add(miSuper);

            Action<string, string> addNew = delegate(string lbl, string k)
            {
                MenuItem ni = new MenuItem { Header = lbl };
                ni.Click += delegate { CreateNewItemInFolder(targetFolder, k); };
                mNew.Items.Add(ni);
            };
            addNew("📁  Папку", "folder");
            mNew.Items.Add(new Separator());
            addNew("📄  Текстовый документ", "txt");
            addNew("📝  Документ Microsoft Word", "docx");
            addNew("📊  Презентация Microsoft PowerPoint", "pptx");
            addNew("🐍  Исходный файл Python", "py");
            addNew("📈  Лист Microsoft Excel", "xlsx");
            addNew("🖼  Точечный рисунок", "bmp");
            addNew("🗜  Сжатая ZIP-папка", "zip");
            StyleUtil.AttachSubmenuGraceTimer(cm, mNew, 1000);
            cm.Items.Add(mNew);

            cm.Items.Add(new Separator());

            MenuItem mStyle = new MenuItem { Header = "🎨  Настроить эту папку" };
            mStyle.Click += delegate { CloseSmoothly(); AppController.Instance.OpenSettings(targetFolder.Id); };
            cm.Items.Add(mStyle);

            MenuItem mExp = new MenuItem { Header = "📂  Открыть расположение на диске" };
            mExp.Click += delegate
            {
                try { Process.Start("explorer.exe", "\"" + DesktopVault.EnsureFolderDirExists(targetFolder) + "\""); } catch { }
            };
            cm.Items.Add(mExp);

            MenuItem mProps = new MenuItem { Header = "ℹ  Свойства папки" };
            mProps.Click += delegate { ShowPropertiesOnTop(DesktopVault.EnsureFolderDirExists(targetFolder)); };
            cm.Items.Add(mProps);

            if (!targetFolder.IsNested)
            {
                MenuItem mNormal = new MenuItem { Header = "📁  Превратить в обычную папку" };
                mNormal.Click += delegate { AppController.Instance.ConvertSuperFolderToNormal(targetFolder.Id); };
                cm.Items.Add(mNormal);
            }

            cm.IsOpen = true;
        }

        private Border MakeQuickActionBtn(string ico, string lbl, string textHex, bool isLight, Action onClick)
        {
            Border b = new Border
            {
                Width = 56, CornerRadius = new CornerRadius(8), Background = WpfBrushes.Transparent,
                Padding = new Thickness(4, 5, 4, 5), Margin = new Thickness(1, 0, 1, 0), Cursor = WpfCursors.Hand
            };
            StackPanel sp = new StackPanel { HorizontalAlignment = WpfHorizontalAlignment.Center };
            sp.Children.Add(new TextBlock { Text = ico, FontSize = 14, HorizontalAlignment = WpfHorizontalAlignment.Center, Foreground = StyleUtil.MakeBrush(textHex, 0.95) });
            sp.Children.Add(new TextBlock { Text = lbl, FontSize = 9.5, HorizontalAlignment = WpfHorizontalAlignment.Center, Foreground = StyleUtil.MakeBrush(textHex, 0.78), Margin = new Thickness(0, 2, 0, 0) });
            b.Child = sp;
            b.MouseEnter += delegate { b.Background = StyleUtil.MakeBrush(isLight ? "#000000" : "#FFFFFF", isLight ? 0.12 : 0.16); };
            b.MouseLeave += delegate { b.Background = WpfBrushes.Transparent; };
            b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; if (onClick != null) onClick(); };
            return b;
        }

        private void ShowItemMenu(AppEntry entry, FolderData ownerFolder)
        {
            if (entry == null) return;
            FolderData owner = ownerFolder ?? CurrentFolder;
            GlobalSettings gs = AppController.Instance.Config.Settings;
            string bgHex = (CurrentFolder != null && !string.IsNullOrWhiteSpace(CurrentFolder.CustomBgHex)) ? CurrentFolder.CustomBgHex : gs.PopupBgHex;
            string textHex = (CurrentFolder != null && !string.IsNullOrWhiteSpace(CurrentFolder.CustomTextHex)) ? CurrentFolder.CustomTextHex : gs.TextHex;
            bool isLight = StyleUtil.IsLightColor(bgHex);

            ContextMenu cm = StyleUtil.CreateThemedContextMenu(CurrentFolder);
            string path = GetEffectivePath(entry);
            bool isRealFile = !entry.IsSubFolder && !entry.IsUrl && !string.IsNullOrWhiteSpace(path) && File.Exists(path);
            bool isRealDir = !entry.IsUrl && !string.IsNullOrWhiteSpace(path) && Directory.Exists(path);

            StackPanel bar = new StackPanel { Orientation = WpfOrientation.Horizontal, HorizontalAlignment = WpfHorizontalAlignment.Center, Margin = new Thickness(2, 2, 2, 2) };
            if (isRealFile || isRealDir)
            {
                bar.Children.Add(MakeQuickActionBtn("✂", "Вырезать", textHex, isLight, delegate { cm.IsOpen = false; PutSelectedFilesOnClipboard(true); }));
                bar.Children.Add(MakeQuickActionBtn("📋", "Копир.", textHex, isLight, delegate { cm.IsOpen = false; PutSelectedFilesOnClipboard(false); }));
            }
            bar.Children.Add(MakeQuickActionBtn("✏", "Переим.", textHex, isLight, delegate { cm.IsOpen = false; StartInlineRename(entry, owner); }));
            bar.Children.Add(MakeQuickActionBtn("🗑", "Удалить", textHex, isLight, delegate { cm.IsOpen = false; DeleteSelectedEntriesToRecycleBin(); }));
            cm.Items.Add(bar);
            cm.Items.Add(new Separator());

            MenuItem mOpen = new MenuItem { Header = "▶  Открыть   (Enter)" };
            mOpen.Click += delegate
            {
                if (entry.IsSubFolder) ToggleSubFolderPane(entry.SubFolderId);
                else LaunchEntry(entry);
            };
            cm.Items.Add(mOpen);

            if (isRealFile)
            {
                MenuItem mOpenWith = new MenuItem { Header = "🔧  Открыть с помощью..." };
                mOpenWith.Click += delegate
                {
                    AppController.SuppressAutoCloseUntil = DateTime.UtcNow.AddSeconds(2.5);
                    Topmost = false;
                    try { Process.Start("rundll32.exe", "shell32.dll,OpenAs_RunDLL " + path); } catch { }
                };
                cm.Items.Add(mOpenWith);
            }

            if (isRealFile || isRealDir)
            {
                MenuItem mZip = new MenuItem { Header = "🗜  Сжать в ZIP-файл" };
                mZip.Click += delegate
                {
                    List<AppEntry> sel = _selectedEntries.Count > 0 ? new List<AppEntry>(_selectedEntries) : new List<AppEntry> { entry };
                    CompressEntriesToZip(sel, owner);
                };
                cm.Items.Add(mZip);

                MenuItem mCopyPath = new MenuItem { Header = "🔗  Копировать как путь   (Ctrl+Shift+C)" };
                mCopyPath.Click += delegate { CopySelectedPathsToClipboard(); };
                cm.Items.Add(mCopyPath);

                MenuItem mProp = new MenuItem { Header = "ℹ  Свойства   (Alt+Enter)" };
                mProp.Click += delegate { ShowPropertiesOnTop(path); };
                cm.Items.Add(mProp);
            }

            if (isRealFile)
            {
                string ext = (IOPath.GetExtension(path) ?? "").ToLowerInvariant();
                if (ext == ".txt" || ext == ".log" || ext == ".md" || ext == ".json" || ext == ".xml" || ext == ".ini" || ext == ".cfg" || ext == ".py" || ext == ".cs" || ext == ".bat" || ext == ".cmd" || ext == ".csv" || ext == ".html" || ext == ".css" || ext == ".js")
                {
                    cm.Items.Add(new Separator());
                    MenuItem mNote = new MenuItem { Header = "📝  Изменить в Блокноте" };
                    mNote.Click += delegate { try { Process.Start("notepad.exe", "\"" + path + "\""); } catch { } };
                    cm.Items.Add(mNote);
                }
            }

            cm.Items.Add(new Separator());

            if (isRealFile || isRealDir)
            {
                MenuItem mReveal = new MenuItem { Header = "📂  Показать в Проводнике" };
                mReveal.Click += delegate { try { Process.Start("explorer.exe", "/select,\"" + path + "\""); } catch { } };
                cm.Items.Add(mReveal);
            }

            MenuItem mOut = new MenuItem { Header = entry.IsSubFolder ? "↩  Вытащить папку на стол" : (entry.StoredInVault ? "↩  Вернуть на рабочий стол" : "↩  Убрать из папки") };
            mOut.Click += delegate
            {
                if (entry.IsSubFolder)
                {
                    if (_openSubFolder != null && _openSubFolder.Id == entry.SubFolderId) CloseSubFolderPane();
                    AppController.Instance.UnnestFolderToDesktop(owner, entry);
                    RefreshCurrentView(); RefreshSubPaneIfOpen();
                }
                else if (owner == _openSubFolder)
                {
                    DesktopVault.RestoreEntryToDesktop(entry);
                    owner.Items.Remove(entry);
                    AppController.Instance.SaveConfigImmediate();
                    RefreshCurrentView(); RefreshSubPaneIfOpen();
                    if (CurrentFolder != null) AppController.Instance.RefreshTileById(CurrentFolder.Id);
                }
                else RemoveEntry(entry);
            };
            cm.Items.Add(mOut);

            cm.IsOpen = true;
        }

        private void LaunchEntry(AppEntry entry)
        {
            try
            {
                Process.Start(new ProcessStartInfo(entry.Target) { UseShellExecute = true });
                CloseSmoothly();
            }
            catch (Exception ex) { WpfMessageBox.Show("Не удалось открыть: " + ex.Message, "Super Folders", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void PickFiles()
        {
            if (CurrentFolder == null) return;
            WinForms.OpenFileDialog dlg = new WinForms.OpenFileDialog { Title = "Выбрать файлы", Multiselect = true, Filter = "Приложения и ярлыки|*.exe;*.lnk;*.url;*.bat|Все файлы|*.*" };
            if (dlg.ShowDialog() == WinForms.DialogResult.OK) AddFilePaths(dlg.FileNames);
        }

        private void PickDirectory()
        {
            if (CurrentFolder == null) return;
            WinForms.FolderBrowserDialog dlg = new WinForms.FolderBrowserDialog { Description = "Выбери папку Windows" };
            if (dlg.ShowDialog() == WinForms.DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath)) AddFilePaths(new string[] { dlg.SelectedPath });
        }

        private void AddUrlFromInputs()
        {
            if (CurrentFolder == null) return;
            string url = (_urlTargetBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(url) || url == "https://...") return;
            if (!url.Contains("://")) url = "https://" + url;
            string name = (_urlNameBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(name) || name == "Название")
            {
                try { name = new Uri(url).Host.Replace("www.", ""); } catch { name = url; }
            }
            CurrentFolder.Items.Add(new AppEntry { Name = name, Target = url, IsUrl = true });
            AppController.Instance.SaveConfig();
            AppController.Instance.RefreshTileById(CurrentFolder.Id);
            AppController.Instance.TriggerTileJelly(CurrentFolder.Id);
            _urlNameBox.Text = "Название"; _urlTargetBox.Text = "https://...";
            _urlPanel.Visibility = Visibility.Collapsed; _addBar.Visibility = Visibility.Collapsed; _showAddBar = false;
            RefreshCurrentView();
        }

        private void AddFilePaths(string[] paths)
        {
            bool changed = false;
            foreach (string p in paths)
            {
                if (string.IsNullOrWhiteSpace(p)) continue;
                AppEntry entry = DesktopVault.IngestPath(CurrentFolder, p);
                if (entry != null) { CurrentFolder.Items.Add(entry); changed = true; }
            }
            if (changed)
            {
                AppController.Instance.SaveConfig();
                AppController.Instance.RefreshTileById(CurrentFolder.Id);
                AppController.Instance.TriggerTileJelly(CurrentFolder.Id);
                RefreshCurrentView();
                RefreshSubPaneIfOpen();
            }
        }
    }

    // ==================== 3) UNIFIED FLUENT STUDIO (3 CLEAN TABS + FOLDER SELECTOR + LIVE PREVIEW) ====================

    public class SettingsWindow : Window
    {
        private readonly Dictionary<string, Border> _navBtns = new Dictionary<string, Border>();
        private readonly Dictionary<string, UIElement> _pages = new Dictionary<string, UIElement>();
        private readonly Grid _contentHost;

        private Border _pvClosedTile;
        private Border _pvClosedSheen;
        private Grid _pvClosedGrid;
        private TextBlock _pvClosedLabel;
        private Border _pvOpenCard;
        private Border _pvOpenSheen;
        private TextBlock _pvOpenTitle;
        private Grid _pvOpenGrid;

        private readonly WrapPanel _folderSelectorPanel;
        private readonly StackPanel _designBodyPanel;
        private FolderData _targetFolder; // null = All Folders

        public SettingsWindow(string focusFolderId)
        {
            Title = "Super Folders Studio";
            Width = 980;
            Height = 720;
            MinWidth = 760;
            MinHeight = 560;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResize;
            Background = StyleUtil.MakeBrush("#0A0A0C", 1.0);
            FontFamily = StyleUtil.AppFont;

            WindowChrome chrome = new WindowChrome { CaptionHeight = 46, ResizeBorderThickness = new Thickness(6), CornerRadius = new CornerRadius(14), GlassFrameThickness = new Thickness(0) };
            WindowChrome.SetWindowChrome(this, chrome);

            Border shell = new Border { Background = StyleUtil.MakeBrush("#0A0A0C", 1.0), BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.14), BorderThickness = new Thickness(1) };
            DockPanel root = new DockPanel();

            Border titleBar = new Border { Height = 46, Padding = new Thickness(18, 0, 12, 0), BorderThickness = new Thickness(0, 0, 0, 1), BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.08), Background = StyleUtil.MakeBrush("#101013", 1.0) };
            DockPanel.SetDock(titleBar, Dock.Top);

            DockPanel titleDock = new DockPanel();
            StackPanel winBtns = new StackPanel { Orientation = WpfOrientation.Horizontal, VerticalAlignment = WpfVerticalAlignment.Center };
            DockPanel.SetDock(winBtns, Dock.Right);
            winBtns.Children.Add(StyleUtil.MakeVectorIconButton(StyleUtil.MinSvg, "Свернуть", 28, "#2E2E36", delegate { WindowState = WindowState.Minimized; }));
            winBtns.Children.Add(StyleUtil.MakeVectorIconButton(StyleUtil.MaxSvg, "На весь экран / Обычный", 28, "#2E2E36", delegate { WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; }));
            winBtns.Children.Add(StyleUtil.MakeVectorIconButton(StyleUtil.CloseSvg, "Закрыть", 28, "#EF4444", delegate { Close(); }));
            titleDock.Children.Add(winBtns);

            StackPanel brand = new StackPanel { Orientation = WpfOrientation.Horizontal, VerticalAlignment = WpfVerticalAlignment.Center };
            brand.Children.Add(new Border
            {
                Width = 14, Height = 14, CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 0, 10, 0),
                Background = new System.Windows.Media.LinearGradientBrush(StyleUtil.ParseColor("#3A3A42", 1.0), StyleUtil.ParseColor("#141418", 1.0), 45), BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.35), BorderThickness = new Thickness(1)
            });
            brand.Children.Add(new TextBlock { Text = "Super Folders Studio", FontSize = 14.5, FontWeight = FontWeights.SemiBold, Foreground = WpfBrushes.White });
            titleDock.Children.Add(brand);
            titleBar.Child = titleDock;
            root.Children.Add(titleBar);

            DockPanel body = new DockPanel();

            Border sidebar = new Border { Width = 224, Padding = new Thickness(12, 16, 12, 14), Background = StyleUtil.MakeBrush("#101013", 1.0), BorderThickness = new Thickness(0, 0, 1, 0), BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.06) };
            DockPanel.SetDock(sidebar, Dock.Left);

            DockPanel sideDock = new DockPanel();
            StackPanel sideBottom = new StackPanel();
            DockPanel.SetDock(sideBottom, Dock.Bottom);
            sideBottom.Children.Add(StyleUtil.MakePillButton("Создать новую папку", "#3A3A42", "#52525B", delegate
            {
                FolderData f = AppController.Instance.AddNewFolder(null, 80, 80);
                SelectTargetFolder(f.Id);
            }));
            sideBottom.Children.Add(StyleUtil.MakePillButton("✨ Импорт папок со стола", "#1E1E24", "#2E2E36", delegate { AppController.Instance.OpenConvertFoldersDialog(); }));
            sideBottom.Children.Add(StyleUtil.MakePillButton("📂 Папка программы", "#1E1E24", "#2E2E36", delegate { Process.Start(new ProcessStartInfo(AppController.Instance.BaseDir) { UseShellExecute = true }); }));
            sideDock.Children.Add(sideBottom);

            // Clean 3-tab navigation (no redundant "Мои папки" tab!)
            StackPanel navStack = new StackPanel();
            navStack.Children.Add(MakeNavButton("design", "🎨  Темы и цвета"));
            navStack.Children.Add(MakeNavButton("effects", "✨  Стекло и эффекты"));
            navStack.Children.Add(MakeNavButton("system", "⚡  Поведение и сетка"));
            sideDock.Children.Add(navStack);

            sidebar.Child = sideDock;
            body.Children.Add(sidebar);

            DockPanel rightCol = new DockPanel { Margin = new Thickness(20, 14, 20, 14) };
            UIElement previewStage = BuildLivePreviewStage();
            DockPanel.SetDock(previewStage, Dock.Top);
            rightCol.Children.Add(previewStage);

            _contentHost = new Grid { Margin = new Thickness(0, 12, 0, 0) };
            _folderSelectorPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            _designBodyPanel = new StackPanel();

            _pages["design"] = BuildDesignPage();
            _pages["effects"] = BuildEffectsPage();
            _pages["system"] = BuildSystemPage();

            foreach (UIElement p in _pages.Values) { p.Visibility = Visibility.Collapsed; _contentHost.Children.Add(p); }

            rightCol.Children.Add(_contentHost);
            body.Children.Add(rightCol);
            root.Children.Add(body);
            shell.Child = root;
            Content = shell;

            if (!string.IsNullOrEmpty(focusFolderId))
            {
                _targetFolder = AppController.Instance.Config.Folders.FirstOrDefault(f => f.Id == focusFolderId);
            }
            RefreshFolderSelector();
            SwitchTab("design");
            UpdateLivePreview();
        }

        private UIElement BuildLivePreviewStage()
        {
            System.Windows.Media.LinearGradientBrush wpBg = new System.Windows.Media.LinearGradientBrush { StartPoint = new WpfPoint(0, 0), EndPoint = new WpfPoint(1, 1) };
            wpBg.GradientStops.Add(new GradientStop(StyleUtil.ParseColor("#0D0D10", 1.0), 0.0));
            wpBg.GradientStops.Add(new GradientStop(StyleUtil.ParseColor("#1C1C22", 1.0), 0.5));
            wpBg.GradientStops.Add(new GradientStop(StyleUtil.ParseColor("#111115", 1.0), 1.0));

            Border stage = new Border { CornerRadius = new CornerRadius(14), Background = wpBg, BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.10), BorderThickness = new Thickness(1), Padding = new Thickness(16, 12, 16, 12), Height = 160 };

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });

            // Left: Closed Folder Preview
            StackPanel closedBox = new StackPanel { HorizontalAlignment = WpfHorizontalAlignment.Center, VerticalAlignment = WpfVerticalAlignment.Center };
            _pvClosedTile = new Border { Width = 64, Height = 64 };
            Grid clLayers = new Grid();
            _pvClosedSheen = new Border { IsHitTestVisible = false };
            _pvClosedGrid = new Grid { Margin = new Thickness(4) };
            clLayers.Children.Add(_pvClosedSheen);
            clLayers.Children.Add(_pvClosedGrid);
            _pvClosedTile.Child = clLayers;
            _pvClosedLabel = new TextBlock { Text = "Закрытая", FontSize = 11, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
            closedBox.Children.Add(_pvClosedTile);
            closedBox.Children.Add(_pvClosedLabel);
            Grid.SetColumn(closedBox, 0);
            g.Children.Add(closedBox);

            // Right: Open Folder Preview (dynamically reflects exact OpenCols x OpenRows!)
            _pvOpenCard = new Border { Width = 260, Height = 132, VerticalAlignment = WpfVerticalAlignment.Center, HorizontalAlignment = WpfHorizontalAlignment.Center };
            Grid opLayers = new Grid();
            _pvOpenSheen = new Border { IsHitTestVisible = false };
            opLayers.Children.Add(_pvOpenSheen);

            DockPanel opDock = new DockPanel();
            Border opHead = new Border { Padding = new Thickness(10, 5, 8, 5), BorderThickness = new Thickness(0, 0, 0, 1), BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.10) };
            DockPanel.SetDock(opHead, Dock.Top);
            _pvOpenTitle = new TextBlock { Text = "Открытая", FontSize = 11, FontWeight = FontWeights.SemiBold };
            opHead.Child = _pvOpenTitle;
            opDock.Children.Add(opHead);

            _pvOpenGrid = new Grid { Margin = new Thickness(8, 6, 8, 6) };
            opDock.Children.Add(_pvOpenGrid);
            opLayers.Children.Add(opDock);
            _pvOpenCard.Child = opLayers;
            Grid.SetColumn(_pvOpenCard, 1);
            g.Children.Add(_pvOpenCard);

            stage.Child = g;
            return stage;
        }

        public void UpdateLivePreview()
        {
            if (_pvClosedTile == null || _pvOpenCard == null) return;
            GlobalSettings gs = AppController.Instance.Config.Settings;
            FolderData f = _targetFolder;

            string bgHex = (f != null && !string.IsNullOrWhiteSpace(f.CustomBgHex)) ? f.CustomBgHex : gs.BgHex;
            string popHex = (f != null && !string.IsNullOrWhiteSpace(f.CustomBgHex)) ? f.CustomBgHex : gs.PopupBgHex;
            string accentHex = (f != null && !string.IsNullOrWhiteSpace(f.CustomAccentHex)) ? f.CustomAccentHex : gs.AccentHex;
            string textHex = (f != null && !string.IsNullOrWhiteSpace(f.CustomTextHex)) ? f.CustomTextHex : gs.TextHex;
            int bgTrans = (f != null && f.CustomBgTransparencyPct >= 0) ? f.CustomBgTransparencyPct : gs.BgTransparencyPct;
            int popTrans = (f != null && f.CustomPopupTransparencyPct >= 0) ? f.CustomPopupTransparencyPct : gs.PopupTransparencyPct;
            int rawRad = (f != null && f.CustomCornerRadius >= 0) ? f.CustomCornerRadius : gs.CornerRadius;

            int cCols = (f != null && f.CustomClosedCols > 0) ? f.CustomClosedCols : gs.ClosedCols;
            int cRows = (f != null && f.CustomClosedRows > 0) ? f.CustomClosedRows : gs.ClosedRows;
            int cCell = (f != null && f.CustomClosedCellPx > 0) ? f.CustomClosedCellPx : gs.ClosedCellPx;
            int rawW = StyleUtil.ComputeClosedWidth(cCols, cCell);
            int rawH = StyleUtil.ComputeClosedHeight(cRows, cCell);

            double cScale = Math.Min(1.0, Math.Min(136.0 / rawW, 102.0 / rawH));
            int pvW = Math.Max(42, (int)Math.Round(rawW * cScale));
            int pvH = Math.Max(42, (int)Math.Round(rawH * cScale));
            double rad = Math.Min(rawRad, Math.Min(pvW, pvH) / 2.0);

            _pvClosedTile.Width = pvW; _pvClosedTile.Height = pvH;
            _pvClosedTile.CornerRadius = new CornerRadius(rad);
            _pvClosedTile.Background = StyleUtil.MakeBrush(bgHex, StyleUtil.TransparencyToAlpha(bgTrans));
            _pvClosedTile.BorderThickness = new Thickness(1.2);
            _pvClosedTile.BorderBrush = gs.LiquidGlassEnabled ? (System.Windows.Media.Brush)StyleUtil.MakeLiquidRimBrush(accentHex, Math.Max(0.35, gs.LiquidSheenPct / 100.0)) : StyleUtil.MakeBrush(accentHex, 0.4);
            _pvClosedSheen.CornerRadius = new CornerRadius(Math.Max(0, rad - 1));
            _pvClosedSheen.Background = StyleUtil.MakeLiquidSheenBrush(gs.LiquidSheenPct / 100.0, StyleUtil.IsLightColor(bgHex));
            _pvClosedSheen.Visibility = gs.LiquidGlassEnabled ? Visibility.Visible : Visibility.Collapsed;

            FolderTileWindow.BuildExactMiniGrid(_pvClosedGrid, null, cCols, cRows, textHex, Math.Max(16, (int)(cCell * cScale)), true, StyleUtil.IsLightColor(bgHex));

            _pvClosedLabel.Text = f != null ? f.Name : "Закрытая";
            _pvClosedLabel.Foreground = StyleUtil.MakeBrush(textHex, 1.0);
            _pvClosedLabel.Visibility = gs.ShowLabel ? Visibility.Visible : Visibility.Collapsed;
            _pvClosedLabel.Background = gs.LabelBackdrop ? StyleUtil.MakeBrush("#000000", 0.4) : WpfBrushes.Transparent;
            _pvClosedLabel.Padding = gs.LabelBackdrop ? new Thickness(5, 1, 5, 1) : new Thickness(0);

            // Open preview dynamically shows exact OpenCols x OpenRows!
            int oCols = (f != null && f.CustomOpenCols > 0) ? f.CustomOpenCols : gs.OpenCols;
            int oRows = (f != null && f.CustomOpenRows > 0) ? f.CustomOpenRows : gs.OpenRows;
            double realPopW = StyleUtil.ComputeOpenWidth(oCols, gs.IconSize);
            double realPopH = StyleUtil.ComputeOpenHeight(oRows, gs.IconSize);
            double oScale = Math.Min(0.34, Math.Min(330.0 / realPopW, 134.0 / realPopH));
            _pvOpenCard.Width = Math.Max(68, Math.Round(realPopW * oScale));
            _pvOpenCard.Height = Math.Max(56, Math.Round(realPopH * oScale));

            double popRad = Math.Max(0, Math.Min(rawRad + 2, 20));
            _pvOpenCard.CornerRadius = new CornerRadius(popRad);
            _pvOpenCard.Background = StyleUtil.MakeBrush(popHex, StyleUtil.TransparencyToAlpha(popTrans));
            _pvOpenCard.BorderThickness = new Thickness(1.2);
            _pvOpenCard.BorderBrush = gs.LiquidGlassEnabled ? (System.Windows.Media.Brush)StyleUtil.MakeLiquidRimBrush(accentHex, Math.Max(0.4, gs.LiquidSheenPct / 100.0)) : StyleUtil.MakeBrush(accentHex, 0.45);
            _pvOpenSheen.CornerRadius = new CornerRadius(Math.Max(0, popRad - 1));
            _pvOpenSheen.Background = StyleUtil.MakeLiquidSheenBrush(gs.LiquidSheenPct / 100.0, StyleUtil.IsLightColor(popHex));
            _pvOpenSheen.Visibility = gs.LiquidGlassEnabled ? Visibility.Visible : Visibility.Collapsed;
            _pvOpenTitle.Text = string.Format("{0} ({1}×{2})", f != null ? f.Name : "Открытая", oCols, oRows);
            _pvOpenTitle.Foreground = StyleUtil.MakeBrush(textHex, 1.0);

            _pvOpenGrid.Children.Clear();
            _pvOpenGrid.RowDefinitions.Clear();
            _pvOpenGrid.ColumnDefinitions.Clear();
            for (int r = 0; r < oRows; r++) _pvOpenGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            for (int c = 0; c < oCols; c++) _pvOpenGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            string[] cols = new string[] { "#60A5FA", "#A855F7", "#22C55E", "#FACC15", "#FB923C", "#EC4899", "#38BDF8" };
            double maxFit = Math.Min((_pvOpenCard.Width - 18.0) / oCols - 4.0, (_pvOpenCard.Height - 32.0) / oRows - 4.0);
            double cellSide = Math.Max(8.0, Math.Min(maxFit, gs.IconSize * oScale * 1.15));
            for (int i = 0; i < oCols * oRows; i++)
            {
                Border ic = new Border
                {
                    Width = cellSide, Height = cellSide,
                    HorizontalAlignment = WpfHorizontalAlignment.Center,
                    VerticalAlignment = WpfVerticalAlignment.Center,
                    Margin = new Thickness(2),
                    CornerRadius = new CornerRadius(Math.Max(3, cellSide * 0.25)),
                    Background = StyleUtil.MakeBrush(cols[i % cols.Length], 0.82)
                };
                Grid.SetRow(ic, i / oCols); Grid.SetColumn(ic, i % oCols);
                _pvOpenGrid.Children.Add(ic);
            }
        }

        private Border MakeNavButton(string key, string label)
        {
            Border b = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 10, 12, 10), Margin = new Thickness(0, 0, 0, 6), Cursor = WpfCursors.Hand, Background = WpfBrushes.Transparent };
            b.Child = new TextBlock { Text = label, FontSize = 13, FontWeight = FontWeights.Medium, Foreground = StyleUtil.MakeBrush("#8E8E93", 1.0) };
            b.MouseLeftButtonUp += delegate { SwitchTab(key); };
            _navBtns[key] = b;
            return b;
        }

        private ScrollViewer _designScroll;

        private void SwitchTab(string key)
        {
            if (key == "effects" || key == "system")
            {
                UIElement oldPage;
                if (_pages.TryGetValue(key, out oldPage) && oldPage != null) _contentHost.Children.Remove(oldPage);
                UIElement fresh = key == "effects" ? BuildEffectsPage() : BuildSystemPage();
                _pages[key] = fresh;
                _contentHost.Children.Add(fresh);
            }
            else if (key == "design")
            {
                RebuildDesignControls();
            }

            foreach (KeyValuePair<string, Border> kv in _navBtns)
            {
                bool active = kv.Key == key;
                kv.Value.Background = active ? StyleUtil.MakeBrush("#FFFFFF", 0.12) : WpfBrushes.Transparent;
                kv.Value.BorderBrush = active ? StyleUtil.MakeBrush("#FFFFFF", 0.28) : WpfBrushes.Transparent;
                kv.Value.BorderThickness = new Thickness(1);
                TextBlock tb = kv.Value.Child as TextBlock;
                if (tb != null) tb.Foreground = active ? WpfBrushes.White : StyleUtil.MakeBrush("#8E8E93", 1.0);
            }
            foreach (KeyValuePair<string, UIElement> kv in _pages) kv.Value.Visibility = kv.Key == key ? Visibility.Visible : Visibility.Collapsed;
        }

        public void SelectTargetFolder(string folderId)
        {
            _targetFolder = string.IsNullOrEmpty(folderId) ? null : AppController.Instance.Config.Folders.FirstOrDefault(f => f.Id == folderId);
            SwitchTab("design");
            RefreshFolderSelector();
        }

        public void HandleFolderDeleted(string deletedId)
        {
            if (_targetFolder != null && _targetFolder.Id == deletedId) _targetFolder = null;
            RefreshFolderSelector();
        }

        public void RefreshFolderSelector()
        {
            _folderSelectorPanel.Children.Clear();

            // Pill 1: All Folders
            _folderSelectorPanel.Children.Add(MakeSelectorPill("🌐 Все папки", _targetFolder == null, delegate
            {
                _targetFolder = null;
                RefreshFolderSelector();
            }));

            foreach (FolderData f in AppController.Instance.Config.Folders)
            {
                FolderData captured = f;
                bool isSel = _targetFolder != null && _targetFolder.Id == captured.Id;
                _folderSelectorPanel.Children.Add(MakeSelectorPill(string.Format("📁 {0}", captured.Name), isSel, delegate
                {
                    _targetFolder = captured;
                    RefreshFolderSelector();
                }));
            }

            RebuildDesignControls();
            UpdateLivePreview();
        }

        private Border MakeSelectorPill(string text, bool active, Action onClick)
        {
            Border b = new Border
            {
                CornerRadius = new CornerRadius(9), Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(0, 0, 6, 6), Cursor = WpfCursors.Hand,
                Background = active ? StyleUtil.MakeBrush("#F4F4F5", 1.0) : StyleUtil.MakeBrush("#17171B", 1.0),
                BorderBrush = active ? WpfBrushes.White : StyleUtil.MakeBrush("#FFFFFF", 0.10), BorderThickness = new Thickness(1)
            };
            b.Child = new TextBlock { Text = text, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = active ? StyleUtil.MakeBrush("#09090B", 1.0) : StyleUtil.MakeBrush("#C4C4CC", 1.0) };
            b.MouseLeftButtonUp += delegate { onClick(); };
            return b;
        }

        private UIElement BuildDesignPage()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _designScroll = sv;
            StackPanel sp = new StackPanel { Margin = new Thickness(0, 0, 10, 16) };
            sp.Children.Add(MakeSectionHeader("Что настраиваем? (выбери «Все папки» или конкретную папку)"));
            sp.Children.Add(_folderSelectorPanel);
            sp.Children.Add(_designBodyPanel);
            sv.Content = sp;
            return sv;
        }

        private void RebuildDesignControls()
        {
            _designBodyPanel.Children.Clear();
            _colorRowRefreshers.Clear();
            GlobalSettings gs = AppController.Instance.Config.Settings;
            FolderData f = _targetFolder;

            // If a specific folder is selected: show inline rename + reset + delete bar!
            if (f != null)
            {
                Border bar = new Border { CornerRadius = new CornerRadius(12), Background = StyleUtil.MakeBrush("#17171B", 1.0), BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.22), BorderThickness = new Thickness(1), Padding = new Thickness(12, 10, 12, 10), Margin = new Thickness(0, 0, 0, 10) };
                DockPanel dp = new DockPanel();
                StackPanel btns = new StackPanel { Orientation = WpfOrientation.Horizontal };
                DockPanel.SetDock(btns, Dock.Right);
                Border btnReset = StyleUtil.MakePillButton("↺ Сброс", "#222228", "#34343C", delegate
                {
                    f.CustomClosedCols = 0; f.CustomClosedRows = 0; f.CustomClosedCellPx = 0; f.CustomOpenCols = 0; f.CustomOpenRows = 0;
                    f.CustomCornerRadius = -1; f.CustomBgHex = ""; f.CustomAccentHex = ""; f.CustomTextHex = ""; f.CustomThemeId = ""; f.CustomBgTransparencyPct = -1; f.CustomPopupTransparencyPct = -1;
                    AppController.Instance.SaveConfig(); AppController.Instance.RefreshTileById(f.Id); RebuildDesignControls();
                });
                btnReset.Margin = new Thickness(8, 0, 6, 0); btnReset.Padding = new Thickness(10, 6, 10, 6);
                Border btnDel = StyleUtil.MakePillButton("🗑 Удалить", "#991B1B", "#DC2626", delegate { AppController.Instance.RequestDeleteFolder(f.Id); });
                btnDel.Margin = new Thickness(0); btnDel.Padding = new Thickness(10, 6, 10, 6);
                btns.Children.Add(btnReset); btns.Children.Add(btnDel);
                dp.Children.Add(btns);

                Border nameWrap = new Border { CornerRadius = new CornerRadius(8), Background = StyleUtil.MakeBrush("#0A0A0C", 1.0), BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.14), BorderThickness = new Thickness(1), Padding = new Thickness(8, 4, 8, 4) };
                TextBox nameBox = new TextBox { Text = f.Name, Background = WpfBrushes.Transparent, Foreground = WpfBrushes.White, BorderThickness = new Thickness(0), FontSize = 13.5, CaretBrush = WpfBrushes.White, ToolTip = "Введи новое имя и нажми Enter (Esc — отмена)" };
                Action commitStudioRename = delegate
                {
                    string t = (nameBox.Text ?? "").Trim();
                    if (string.IsNullOrEmpty(t)) { nameBox.Text = f.Name; return; }
                    if (string.Equals(t, f.Name, StringComparison.Ordinal)) return;
                    string err;
                    if (!AppController.Instance.TryRenameFolder(f, t, out err))
                    {
                        nameBox.Text = f.Name;
                        if (!string.IsNullOrEmpty(err)) WpfMessageBox.Show(err, "Super Folders", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                };
                nameBox.LostFocus += delegate { commitStudioRename(); };
                nameBox.KeyDown += delegate(object s, System.Windows.Input.KeyEventArgs e)
                {
                    if (e.Key == Key.Enter) { e.Handled = true; commitStudioRename(); Keyboard.ClearFocus(); }
                    else if (e.Key == Key.Escape) { e.Handled = true; nameBox.Text = f.Name; Keyboard.ClearFocus(); }
                };
                nameWrap.Child = nameBox;
                dp.Children.Add(nameWrap);
                bar.Child = dp;
                _designBodyPanel.Children.Add(bar);
            }

            // Current colors (resolved before theme grid so active theme highlight is exact)
            string curBg = (f != null && !string.IsNullOrWhiteSpace(f.CustomBgHex)) ? f.CustomBgHex : gs.BgHex;
            string curAc = (f != null && !string.IsNullOrWhiteSpace(f.CustomAccentHex)) ? f.CustomAccentHex : gs.AccentHex;
            string curTx = (f != null && !string.IsNullOrWhiteSpace(f.CustomTextHex)) ? f.CustomTextHex : gs.TextHex;

            // Theme presets (NEVER change corner radius or size!)
            _designBodyPanel.Children.Add(MakeSectionHeader("Готовые темы (меняют только цвета, не трогают форму)"));
            UniformGrid themeGrid = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, 0, 10) };
            List<Action> themeCardRefreshers = new List<Action>();

            foreach (ThemePreset preset in StyleUtil.Themes)
            {
                ThemePreset p = preset;
                Border card = new Border
                {
                    Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(11, 9, 11, 9),
                    CornerRadius = new CornerRadius(12), Cursor = WpfCursors.Hand
                };
                DockPanel dp = new DockPanel();
                Border orb = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 10, 0), Background = StyleUtil.MakeBrush(p.BgHex, 1.0), BorderBrush = StyleUtil.MakeBrush(p.AccentHex, 0.9), BorderThickness = new Thickness(2) };
                DockPanel.SetDock(orb, Dock.Left); dp.Children.Add(orb);
                StackPanel txt = new StackPanel { VerticalAlignment = WpfVerticalAlignment.Center };
                txt.Children.Add(new TextBlock { Text = p.Name, FontWeight = FontWeights.SemiBold, FontSize = 12, Foreground = WpfBrushes.White });
                txt.Children.Add(new TextBlock { Text = p.Desc, FontSize = 10.5, Foreground = StyleUtil.MakeBrush("#8E8E93", 1.0) });
                dp.Children.Add(txt); card.Child = dp;

                Action refreshThisCard = delegate
                {
                    string liveBg = (f != null && !string.IsNullOrWhiteSpace(f.CustomBgHex)) ? f.CustomBgHex : gs.BgHex;
                    string liveAc = (f != null && !string.IsNullOrWhiteSpace(f.CustomAccentHex)) ? f.CustomAccentHex : gs.AccentHex;
                    string liveTx = (f != null && !string.IsNullOrWhiteSpace(f.CustomTextHex)) ? f.CustomTextHex : gs.TextHex;
                    string liveThemeId = (f != null)
                        ? (!string.IsNullOrEmpty(f.CustomThemeId) ? f.CustomThemeId : gs.ThemeId)
                        : gs.ThemeId;

                    bool anyColorMatch = string.Equals(liveBg, p.BgHex, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(liveAc, p.AccentHex, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(liveTx, p.TextHex, StringComparison.OrdinalIgnoreCase);
                    bool isThemeActive = string.Equals(liveThemeId, p.Id, StringComparison.OrdinalIgnoreCase) && anyColorMatch;

                    card.Background = isThemeActive ? StyleUtil.MakeBrush("#24242A", 1.0) : StyleUtil.MakeBrush("#17171B", 1.0);
                    card.BorderBrush = StyleUtil.MakeBrush(p.AccentHex, isThemeActive ? 0.95 : 0.36);
                    card.BorderThickness = new Thickness(isThemeActive ? 1.8 : 1.0);
                    if (isThemeActive)
                    {
                        orb.Child = new TextBlock
                        {
                            Text = "✓", FontSize = 11, FontWeight = FontWeights.Bold,
                            Foreground = IsLightColor(p.BgHex) ? StyleUtil.MakeBrush("#0F172A", 1.0) : WpfBrushes.White,
                            HorizontalAlignment = WpfHorizontalAlignment.Center, VerticalAlignment = WpfVerticalAlignment.Center
                        };
                    }
                    else
                    {
                        orb.Child = null;
                    }
                };
                refreshThisCard();
                themeCardRefreshers.Add(refreshThisCard);

                card.MouseLeftButtonUp += delegate
                {
                    double savedOffset = _designScroll != null ? _designScroll.VerticalOffset : 0;
                    gs.LiquidGlassEnabled = !p.DisableLiquidGlass;
                    if (p.DisableLiquidGlass) gs.CursorGlowEnabled = false;
                    if (f != null)
                    {
                        f.CustomThemeId = p.Id;
                        f.CustomBgHex = p.BgHex; f.CustomAccentHex = p.AccentHex; f.CustomTextHex = p.TextHex;
                        f.CustomBgTransparencyPct = p.BgTransparencyPct; f.CustomPopupTransparencyPct = p.PopupTransparencyPct;
                    }
                    else
                    {
                        gs.ThemeId = p.Id; gs.BgHex = p.BgHex; gs.PopupBgHex = p.PopupBgHex;
                        gs.BgTransparencyPct = p.BgTransparencyPct; gs.PopupTransparencyPct = p.PopupTransparencyPct;
                        gs.AccentHex = p.AccentHex; gs.TextHex = p.TextHex;
                        foreach (FolderData fl in AppController.Instance.Config.Folders)
                        {
                            fl.CustomThemeId = ""; fl.CustomBgHex = ""; fl.CustomAccentHex = ""; fl.CustomTextHex = ""; fl.CustomBgTransparencyPct = -1; fl.CustomPopupTransparencyPct = -1;
                        }
                    }
                    AppController.Instance.SaveConfig();
                    AppController.Instance.RefreshTilesOnly();
                    RebuildDesignControls();
                    if (_designScroll != null) _designScroll.ScrollToVerticalOffset(savedOffset);
                };
                themeGrid.Children.Add(card);
            }
            _designBodyPanel.Children.Add(themeGrid);

            Action checkThemeDetached = delegate
            {
                string liveBg = (f != null && !string.IsNullOrWhiteSpace(f.CustomBgHex)) ? f.CustomBgHex : gs.BgHex;
                string liveAc = (f != null && !string.IsNullOrWhiteSpace(f.CustomAccentHex)) ? f.CustomAccentHex : gs.AccentHex;
                string liveTx = (f != null && !string.IsNullOrWhiteSpace(f.CustomTextHex)) ? f.CustomTextHex : gs.TextHex;
                string liveThemeId = (f != null)
                    ? (!string.IsNullOrEmpty(f.CustomThemeId) ? f.CustomThemeId : gs.ThemeId)
                    : gs.ThemeId;

                if (!string.IsNullOrEmpty(liveThemeId) && liveThemeId != "custom")
                {
                    ThemePreset activeP = StyleUtil.Themes.FirstOrDefault(tp => string.Equals(tp.Id, liveThemeId, StringComparison.OrdinalIgnoreCase));
                    if (activeP != null)
                    {
                        bool anyM = string.Equals(liveBg, activeP.BgHex, StringComparison.OrdinalIgnoreCase)
                            || string.Equals(liveAc, activeP.AccentHex, StringComparison.OrdinalIgnoreCase)
                            || string.Equals(liveTx, activeP.TextHex, StringComparison.OrdinalIgnoreCase);
                        if (!anyM)
                        {
                            if (f != null) f.CustomThemeId = "custom";
                            else gs.ThemeId = "custom";
                            AppController.Instance.SaveConfig();
                        }
                    }
                }
                foreach (Action tr in themeCardRefreshers) tr();
            };

            if (gs.RecentBgColors == null) gs.RecentBgColors = new List<string>();
            if (gs.RecentBorderColors == null) gs.RecentBorderColors = new List<string>();
            if (gs.RecentTextColors == null) gs.RecentTextColors = new List<string>();
            if (gs.RecentGlowColors == null) gs.RecentGlowColors = new List<string>();

            _designBodyPanel.Children.Add(MakeSectionHeader("Цвета"));
            _designBodyPanel.Children.Add(MakeCompactColorRow("Цвет стекла папки", curBg, gs.RecentBgColors, delegate(string hex)
            {
                if (f != null) f.CustomBgHex = hex;
                else { gs.BgHex = hex; gs.PopupBgHex = hex; foreach (FolderData fl in AppController.Instance.Config.Folders) fl.CustomBgHex = ""; }
                AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly();
                checkThemeDetached();
            }));
            _designBodyPanel.Children.Add(MakeCompactColorRow("Цвет рамки", curAc, gs.RecentBorderColors, delegate(string hex)
            {
                if (f != null) f.CustomAccentHex = hex;
                else { gs.AccentHex = hex; foreach (FolderData fl in AppController.Instance.Config.Folders) fl.CustomAccentHex = ""; }
                AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly();
                checkThemeDetached();
            }));
            _designBodyPanel.Children.Add(MakeCompactColorRow("Цвет текста", curTx, gs.RecentTextColors, delegate(string hex)
            {
                if (f != null) f.CustomTextHex = hex;
                else { gs.TextHex = hex; foreach (FolderData fl in AppController.Instance.Config.Folders) fl.CustomTextHex = ""; }
                AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly();
                checkThemeDetached();
            }));

            // Icon-count based sizing (Step = 1 everywhere!)
            int curCCols = (f != null && f.CustomClosedCols > 0) ? f.CustomClosedCols : gs.ClosedCols;
            int curCRows = (f != null && f.CustomClosedRows > 0) ? f.CustomClosedRows : gs.ClosedRows;
            int curCCell = (f != null && f.CustomClosedCellPx > 0) ? f.CustomClosedCellPx : gs.ClosedCellPx;
            int curOCols = (f != null && f.CustomOpenCols > 0) ? f.CustomOpenCols : gs.OpenCols;
            int curORows = (f != null && f.CustomOpenRows > 0) ? f.CustomOpenRows : gs.OpenRows;
            int curRad = (f != null && f.CustomCornerRadius >= 0) ? f.CustomCornerRadius : gs.CornerRadius;
            int curBgTr = (f != null && f.CustomBgTransparencyPct >= 0) ? f.CustomBgTransparencyPct : gs.BgTransparencyPct;
            int curPopTr = (f != null && f.CustomPopupTransparencyPct >= 0) ? f.CustomPopupTransparencyPct : gs.PopupTransparencyPct;

            _designBodyPanel.Children.Add(MakeSectionHeader("Размеры (в количестве иконок — без пустых дырок)"));
            _designBodyPanel.Children.Add(MakeIntSliderCard("Закрытая папка: иконок в ширину", 2, 6, 1, curCCols, "шт", delegate(int v)
            {
                if (f != null) f.CustomClosedCols = v; else { gs.ClosedCols = v; foreach (FolderData fl in AppController.Instance.Config.Folders) fl.CustomClosedCols = 0; }
                AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly();
            }));
            _designBodyPanel.Children.Add(MakeIntSliderCard("Закрытая папка: иконок в высоту", 2, 6, 1, curCRows, "шт", delegate(int v)
            {
                if (f != null) f.CustomClosedRows = v; else { gs.ClosedRows = v; foreach (FolderData fl in AppController.Instance.Config.Folders) fl.CustomClosedRows = 0; }
                AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly();
            }));
            _designBodyPanel.Children.Add(MakeIntSliderCard("Масштаб ячейки закрытой папки", 22, 44, 1, curCCell, "px", delegate(int v)
            {
                if (f != null) f.CustomClosedCellPx = v; else { gs.ClosedCellPx = v; foreach (FolderData fl in AppController.Instance.Config.Folders) fl.CustomClosedCellPx = 0; }
                AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly();
            }));
            _designBodyPanel.Children.Add(MakeIntSliderCard("Открытая папка: ярлыков в ряд (ширина)", 2, 7, 1, curOCols, "шт", delegate(int v)
            {
                if (f != null) f.CustomOpenCols = v; else { gs.OpenCols = v; foreach (FolderData fl in AppController.Instance.Config.Folders) fl.CustomOpenCols = 0; }
                AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly();
            }));
            _designBodyPanel.Children.Add(MakeIntSliderCard("Открытая папка: ярлыков в столбец (высота)", 1, 5, 1, curORows, "шт", delegate(int v)
            {
                if (f != null) f.CustomOpenRows = v; else { gs.OpenRows = v; foreach (FolderData fl in AppController.Instance.Config.Folders) fl.CustomOpenRows = 0; }
                AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly();
            }));
            _designBodyPanel.Children.Add(MakeIntSliderCard("Размер иконок внутри открытой папки", 30, 50, 1, gs.IconSize, "px", delegate(int v)
            {
                gs.IconSize = v; AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly();
            }));

            _designBodyPanel.Children.Add(MakeSectionHeader("Прозрачность и углы"));
            _designBodyPanel.Children.Add(MakeIntSliderCard("Прозрачность закрытой папки (0% — матовая, 100% — прозрачная)", 0, 100, 1, curBgTr, "%", delegate(int v)
            {
                if (f != null) f.CustomBgTransparencyPct = v; else { gs.BgTransparencyPct = v; foreach (FolderData fl in AppController.Instance.Config.Folders) fl.CustomBgTransparencyPct = -1; }
                AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly();
            }));
            _designBodyPanel.Children.Add(MakeIntSliderCard("Прозрачность открытой папки (0% — матовая, 100% — прозрачная)", 0, 100, 1, curPopTr, "%", delegate(int v)
            {
                if (f != null) f.CustomPopupTransparencyPct = v; else { gs.PopupTransparencyPct = v; foreach (FolderData fl in AppController.Instance.Config.Folders) fl.CustomPopupTransparencyPct = -1; }
                AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly();
            }));
            _designBodyPanel.Children.Add(MakeIntSliderCard("Скругление углов (0 — острые, 32 — круглые)", 0, 32, 1, curRad, "px", delegate(int v)
            {
                if (f != null) f.CustomCornerRadius = v; else { gs.CornerRadius = v; foreach (FolderData fl in AppController.Instance.Config.Folders) fl.CustomCornerRadius = -1; }
                AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly();
            }));

            _designBodyPanel.Children.Add(MakeToggleSwitchCard("Показывать название под папкой", "Выключи для чистого вида как на смартфоне", gs.ShowLabel, delegate(bool v) { gs.ShowLabel = v; AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly(); }));
            _designBodyPanel.Children.Add(MakeToggleSwitchCard("Подложка под текстом названия", "Делает текст читаемым на светлых обоях", gs.LabelBackdrop, delegate(bool v) { gs.LabelBackdrop = v; AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly(); }));
        }

        private UIElement BuildEffectsPage()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel { Margin = new Thickness(0, 0, 10, 16) };
            GlobalSettings s = AppController.Instance.Config.Settings;

            sp.Children.Add(MakeSectionHeader("Эффект «Жидкое стекло» (Liquid Glass)"));
            sp.Children.Add(MakeToggleSwitchCard("Реалистичный блик жидкого стекла", "Добавляет объёмное преломление света и глянцевую грань", s.LiquidGlassEnabled, delegate(bool v) { s.LiquidGlassEnabled = v; AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly(); }));
            sp.Children.Add(MakeIntSliderCard("Интенсивность блика стекла", 0, 100, 1, s.LiquidSheenPct, "%", delegate(int v) { s.LiquidSheenPct = v; AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly(); }));

            sp.Children.Add(MakeSectionHeader("Свечение от курсора внутри папки"));
            sp.Children.Add(MakeToggleSwitchCard("Свечение вслед за курсором", "Стекло мягко подсвечивается под курсором внутри открытой папки", s.CursorGlowEnabled, delegate(bool v) { s.CursorGlowEnabled = v; AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly(); }));
            sp.Children.Add(MakeIntSliderCard("Яркость свечения курсора", 0, 100, 1, s.CursorGlowIntensityPct, "%", delegate(int v) { s.CursorGlowIntensityPct = v; AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly(); }));
            sp.Children.Add(MakeIntSliderCard("Радиус пятна свечения", 80, 300, 1, s.CursorGlowRadius, "px", delegate(int v) { s.CursorGlowRadius = v; AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly(); }));
            if (s.RecentGlowColors == null) s.RecentGlowColors = new List<string>();
            sp.Children.Add(MakeCompactColorRow("Цвет свечения курсора", string.IsNullOrWhiteSpace(s.CursorGlowHex) ? "#FFFFFF" : s.CursorGlowHex, s.RecentGlowColors, delegate(string hex) { s.CursorGlowHex = hex; AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly(); }));

            sp.Children.Add(MakeSectionHeader("Анимации и дополнительная физика"));
            sp.Children.Add(MakeSegmentedCard("Стиль открытия папки",
                new string[] { "Плавная", "Мягкая снизу", "Без анимации" },
                new string[] { "smooth", "slide", "none" },
                s.AnimStyle ?? "smooth",
                delegate(string val) { s.AnimStyle = val; AppController.Instance.SaveConfig(); }));

            sp.Children.Add(MakeIntSliderCard("Длительность анимации", 80, 360, 1, s.AnimDurationMs, "мс", delegate(int v) { s.AnimDurationMs = v; AppController.Instance.SaveConfig(); }));

            sp.Children.Add(MakeToggleSwitchCard("Анимация «Желе»", "Папка мягко колышется от курсора (при выключенном автооткрытии) и вздрагивает как желе при закидывании/вытаскивании файлов и клике", s.JellyEffectEnabled, delegate(bool v)
            {
                s.JellyEffectEnabled = v; AppController.Instance.SaveConfig();
            }));
            sp.Children.Add(MakeToggleSwitchCard("Увеличение иконок при наведении внутри папки", "Иконки мягко приподнимаются под курсором", s.IconHoverZoom, delegate(bool v) { s.IconHoverZoom = v; AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly(); }));
            sp.Children.Add(MakeToggleSwitchCard("Увеличение самой папки при наведении на столе", "Плавный живой отклик при наведении мыши", s.TileHoverZoom, delegate(bool v) { s.TileHoverZoom = v; AppController.Instance.SaveConfig(); }));

            sv.Content = sp;
            return sv;
        }

        private UIElement BuildSystemPage()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel { Margin = new Thickness(0, 0, 10, 16) };
            GlobalSettings s = AppController.Instance.Config.Settings;

            sp.Children.Add(MakeSectionHeader("Поведение и сетка"));
            sp.Children.Add(MakeSegmentedCard("Где раскрывается открытая папка",
                new string[] { "Снизу", "Сверху", "Слева", "Справа", "Поверх" },
                new string[] { "bottom", "top", "left", "right", "center" },
                s.OpenPosition ?? "bottom",
                delegate(string val) { s.OpenPosition = val; AppController.Instance.SaveConfig(); }));
            sp.Children.Add(MakeToggleSwitchCard("Автооткрытие при наведении мыши", "Наведи курсор и подержи — папка сама плавно раскроется", s.OpenOnHover, delegate(bool v) { s.OpenOnHover = v; AppController.Instance.SaveConfig(); AppController.Instance.UpdateTrayMenu(); }));
            sp.Children.Add(MakeIntSliderCard("Задержка перед открытием по наведению (до 2 сек)", 100, 2000, 1, s.HoverDelayMs, "мс", delegate(int v) { s.HoverDelayMs = v; AppController.Instance.SaveConfig(); }));

            sp.Children.Add(MakeSegmentedCard("Привязка к сетке при перетаскивании",
                new string[] { "Сетка стола", "Свободно" },
                new string[] { "desktop", "off" },
                (s.SnapMode == "off") ? "off" : "desktop",
                delegate(string val) { s.SnapMode = val; AppController.Instance.SaveConfig(); AppController.Instance.RefreshTilesOnly(); }));

            sp.Children.Add(MakeToggleSwitchCard("Закрепить позиции папок", "Защита от случайного перетаскивания мышкой", s.LockPositions, delegate(bool v) { s.LockPositions = v; AppController.Instance.SaveConfig(); AppController.Instance.UpdateTrayMenu(); }));
            sp.Children.Add(MakeSectionHeader("Зона удаления папки (при перетаскивании)"));
            sp.Children.Add(MakeSegmentedGridCard("Расположение зоны удаления",
                new string[] { "Сверху", "Снизу", "Слева", "Справа", "↖ Лево-верх", "↗ Право-верх", "↙ Лево-низ", "↘ Право-низ" },
                new string[] { "top", "bottom", "left", "right", "topleft", "topright", "bottomleft", "bottomright" },
                4,
                s.TrashZonePosition ?? "top",
                delegate(string val) { s.TrashZonePosition = val; AppController.Instance.SaveConfig(); }));
            sp.Children.Add(MakeIntSliderCard("Размер зоны удаления", 70, 150, 1, s.TrashZoneScalePct > 0 ? s.TrashZoneScalePct : 100, "%", delegate(int v) { s.TrashZoneScalePct = v; AppController.Instance.SaveConfig(); }));

            sp.Children.Add(MakeToggleSwitchCard("Автозапуск с Windows", "Папки появляются сразу после включения ПК", s.LaunchAtStartup, delegate(bool v) { s.LaunchAtStartup = v; AppController.Instance.SaveConfig(); AppController.Instance.ApplyAutostart(); }));

            sv.Content = sp;
            return sv;
        }

        private TextBlock MakeSectionHeader(string text)
        {
            return new TextBlock { Text = text, FontSize = 13.5, FontWeight = FontWeights.SemiBold, Foreground = StyleUtil.MakeBrush("#D4D4D8", 1.0), Margin = new Thickness(0, 6, 0, 10) };
        }

        private readonly List<Action> _colorRowRefreshers = new List<Action>();

        private static bool IsLightColor(string hex)
        {
            try
            {
                WpfColor c = (WpfColor)WpfColorConverter.ConvertFromString(hex);
                double lum = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
                return lum > 0.62;
            }
            catch { return false; }
        }

        private static void RecordRecentCustomColor(List<string> targetList, string hex)
        {
            if (targetList == null || string.IsNullOrWhiteSpace(hex)) return;
            string norm = hex.Trim().ToUpperInvariant();
            if (!norm.StartsWith("#")) norm = "#" + norm;
            foreach (string std in StyleUtil.CompactPalette)
            {
                if (string.Equals(std, norm, StringComparison.OrdinalIgnoreCase)) return;
            }
            for (int i = targetList.Count - 1; i >= 0; i--)
            {
                if (string.Equals(targetList[i], norm, StringComparison.OrdinalIgnoreCase))
                    targetList.RemoveAt(i);
            }
            targetList.Insert(0, norm);
            while (targetList.Count > 3) targetList.RemoveAt(targetList.Count - 1);
            AppController.Instance.SaveConfig();
        }

        private UIElement MakeCompactColorRow(string label, string currentHex, List<string> customList, Action<string> onPick)
        {
            Border card = new Border { CornerRadius = new CornerRadius(12), Background = StyleUtil.MakeBrush("#17171B", 1.0), BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.07), BorderThickness = new Thickness(1), Padding = new Thickness(14, 10, 14, 10), Margin = new Thickness(0, 0, 0, 8) };
            StackPanel sp = new StackPanel();
            DockPanel top = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            WrapPanel swatches = new WrapPanel();

            string activeHex = string.IsNullOrWhiteSpace(currentHex) ? "" : currentHex.Trim().ToUpperInvariant();
            Action rebuildSwatches = null;

            Func<string, Border> makeSwatch = delegate(string hex)
            {
                string h = hex.Trim().ToUpperInvariant();
                bool isSel = string.Equals(h, activeHex, StringComparison.OrdinalIgnoreCase);
                Border sw = new Border
                {
                    Width = 24, Height = 24, CornerRadius = new CornerRadius(12),
                    Margin = new Thickness(0, 0, 8, 2),
                    Background = StyleUtil.MakeBrush(h, 1.0),
                    BorderBrush = isSel ? WpfBrushes.White : StyleUtil.MakeBrush("#FFFFFF", 0.3),
                    BorderThickness = isSel ? new Thickness(2.2) : new Thickness(1.2),
                    Cursor = WpfCursors.Hand,
                    ToolTip = h
                };
                if (isSel)
                {
                    sw.Child = new TextBlock
                    {
                        Text = "✓", FontSize = 11, FontWeight = FontWeights.Bold,
                        Foreground = IsLightColor(h) ? StyleUtil.MakeBrush("#0F172A", 1.0) : WpfBrushes.White,
                        HorizontalAlignment = WpfHorizontalAlignment.Center,
                        VerticalAlignment = WpfVerticalAlignment.Center
                    };
                }
                sw.MouseLeftButtonUp += delegate
                {
                    activeHex = h;
                    onPick(h);
                    if (rebuildSwatches != null) rebuildSwatches();
                };
                return sw;
            };

            rebuildSwatches = delegate
            {
                swatches.Children.Clear();
                foreach (string hex in StyleUtil.CompactPalette)
                {
                    swatches.Children.Add(makeSwatch(hex));
                }
                List<string> customs = customList;
                if (customs != null && customs.Count > 0)
                {
                    swatches.Children.Add(new Border
                    {
                        Width = 1.5, Height = 18, CornerRadius = new CornerRadius(1),
                        Background = StyleUtil.MakeBrush("#FFFFFF", 0.28),
                        Margin = new Thickness(1, 0, 9, 2),
                        VerticalAlignment = WpfVerticalAlignment.Center
                    });
                    int shown = 0;
                    foreach (string chex in customs)
                    {
                        if (shown >= 3) break;
                        swatches.Children.Add(makeSwatch(chex));
                        shown++;
                    }
                }
            };

            _colorRowRefreshers.Add(rebuildSwatches);

            Border customBtn = StyleUtil.MakePillButton("🎨 Свой цвет", "#222228", "#3A3A42", delegate
            {
                string lastPicked = activeHex;
                ModernColorPickerWindow picker = new ModernColorPickerWindow(activeHex, delegate(string liveHex)
                {
                    lastPicked = liveHex;
                    activeHex = (liveHex ?? "").Trim().ToUpperInvariant();
                    onPick(liveHex);
                });
                picker.ShowDialog();
                string finalHex = !string.IsNullOrWhiteSpace(picker.SelectedHex) ? picker.SelectedHex : lastPicked;
                if (!string.IsNullOrWhiteSpace(finalHex))
                {
                    activeHex = finalHex.Trim().ToUpperInvariant();
                    RecordRecentCustomColor(customList, activeHex);
                    if (rebuildSwatches != null) rebuildSwatches();
                }
            });
            customBtn.Padding = new Thickness(12, 5, 12, 5); customBtn.Margin = new Thickness(0);
            DockPanel.SetDock(customBtn, Dock.Right);
            top.Children.Add(customBtn);
            top.Children.Add(new TextBlock { Text = label, Foreground = WpfBrushes.White, FontSize = 12.5, FontWeight = FontWeights.Medium, VerticalAlignment = WpfVerticalAlignment.Center });
            sp.Children.Add(top);

            rebuildSwatches();
            sp.Children.Add(swatches);
            card.Child = sp;
            return card;
        }

        private UIElement MakeIntSliderCard(string label, int min, int max, int step, int val, string suffix, Action<int> onChange)
        {
            Border card = new Border { CornerRadius = new CornerRadius(12), Background = StyleUtil.MakeBrush("#17171B", 1.0), BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.07), BorderThickness = new Thickness(1), Padding = new Thickness(14, 10, 14, 10), Margin = new Thickness(0, 0, 0, 8) };
            StackPanel sp = new StackPanel();
            DockPanel top = new DockPanel();
            int clamped = Math.Max(min, Math.Min(max, val));
            TextBlock valText = new TextBlock { Text = string.Format("{0} {1}", clamped, suffix), Foreground = StyleUtil.MakeBrush("#E4E4E7", 1.0), FontSize = 12.5, FontWeight = FontWeights.SemiBold };
            DockPanel.SetDock(valText, Dock.Right);
            top.Children.Add(valText);
            top.Children.Add(new TextBlock { Text = label, Foreground = WpfBrushes.White, FontSize = 12.5 });
            sp.Children.Add(top);

            Slider sl = new Slider { Style = StyleUtil.GetModernSliderStyle(), Minimum = min, Maximum = max, TickFrequency = step, IsSnapToTickEnabled = true, IsMoveToPointEnabled = true, Value = clamped, Margin = new Thickness(0, 6, 0, 0) };
            sl.ValueChanged += delegate
            {
                int rounded = (int)Math.Round(sl.Value);
                valText.Text = string.Format("{0} {1}", rounded, suffix);
                onChange(rounded);
            };
            sp.Children.Add(sl);
            card.Child = sp;
            return card;
        }

        private UIElement MakeSegmentedCard(string label, string[] titles, string[] values, string currentVal, Action<string> onSelect)
        {
            Border card = new Border { CornerRadius = new CornerRadius(12), Background = StyleUtil.MakeBrush("#17171B", 1.0), BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.07), BorderThickness = new Thickness(1), Padding = new Thickness(14, 10, 14, 12), Margin = new Thickness(0, 0, 0, 8) };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = label, Foreground = WpfBrushes.White, FontSize = 12.5, Margin = new Thickness(0, 0, 0, 8) });

            Border pillTrack = new Border { CornerRadius = new CornerRadius(10), Background = StyleUtil.MakeBrush("#0A0A0C", 1.0), Padding = new Thickness(3) };
            Grid g = new Grid();
            List<Border> btns = new List<Border>();
            string activeVal = currentVal;

            Action refreshVisuals = delegate
            {
                for (int i = 0; i < btns.Count; i++)
                {
                    bool isSel = values[i] == activeVal;
                    btns[i].Background = isSel ? StyleUtil.MakeBrush("#F4F4F5", 1.0) : WpfBrushes.Transparent;
                    TextBlock tb = btns[i].Child as TextBlock;
                    if (tb != null) tb.Foreground = isSel ? StyleUtil.MakeBrush("#09090B", 1.0) : StyleUtil.MakeBrush("#8E8E93", 1.0);
                }
            };

            for (int i = 0; i < titles.Length; i++)
            {
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                string capturedVal = values[i];
                Border b = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(4, 7, 4, 7), Cursor = WpfCursors.Hand, Child = new TextBlock { Text = titles[i], FontSize = 12, FontWeight = FontWeights.SemiBold, HorizontalAlignment = WpfHorizontalAlignment.Center } };
                b.MouseLeftButtonUp += delegate { activeVal = capturedVal; refreshVisuals(); onSelect(capturedVal); };
                Grid.SetColumn(b, i); g.Children.Add(b); btns.Add(b);
            }

            refreshVisuals();
            pillTrack.Child = g; sp.Children.Add(pillTrack); card.Child = sp;
            return card;
        }

        private UIElement MakeSegmentedGridCard(string label, string[] titles, string[] values, int cols, string currentVal, Action<string> onSelect)
        {
            Border card = new Border { CornerRadius = new CornerRadius(12), Background = StyleUtil.MakeBrush("#17171B", 1.0), BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.07), BorderThickness = new Thickness(1), Padding = new Thickness(14, 10, 14, 12), Margin = new Thickness(0, 0, 0, 8) };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = label, Foreground = WpfBrushes.White, FontSize = 12.5, Margin = new Thickness(0, 0, 0, 8) });

            Border pillTrack = new Border { CornerRadius = new CornerRadius(10), Background = StyleUtil.MakeBrush("#0A0A0C", 1.0), Padding = new Thickness(3) };
            Grid g = new Grid();
            int rows = (titles.Length + cols - 1) / cols;
            for (int c = 0; c < cols; c++) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (int r = 0; r < rows; r++) g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            List<Border> btns = new List<Border>();
            string activeVal = currentVal;

            Action refreshVisuals = delegate
            {
                for (int i = 0; i < btns.Count; i++)
                {
                    bool isSel = values[i] == activeVal;
                    btns[i].Background = isSel ? StyleUtil.MakeBrush("#F4F4F5", 1.0) : WpfBrushes.Transparent;
                    TextBlock tb = btns[i].Child as TextBlock;
                    if (tb != null) tb.Foreground = isSel ? StyleUtil.MakeBrush("#09090B", 1.0) : StyleUtil.MakeBrush("#8E8E93", 1.0);
                }
            };

            for (int i = 0; i < titles.Length; i++)
            {
                string capturedVal = values[i];
                Border b = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(4, 7, 4, 7), Margin = new Thickness(1), Cursor = WpfCursors.Hand, Child = new TextBlock { Text = titles[i], FontSize = 12, FontWeight = FontWeights.SemiBold, HorizontalAlignment = WpfHorizontalAlignment.Center } };
                b.MouseLeftButtonUp += delegate { activeVal = capturedVal; refreshVisuals(); onSelect(capturedVal); };
                Grid.SetRow(b, i / cols);
                Grid.SetColumn(b, i % cols);
                g.Children.Add(b);
                btns.Add(b);
            }

            refreshVisuals();
            pillTrack.Child = g; sp.Children.Add(pillTrack); card.Child = sp;
            return card;
        }

        private UIElement MakeToggleSwitchCard(string title, string desc, bool initialState, Action<bool> onChange)
        {
            bool state = initialState;
            Border card = new Border { CornerRadius = new CornerRadius(12), Background = StyleUtil.MakeBrush("#17171B", 1.0), BorderBrush = StyleUtil.MakeBrush("#FFFFFF", 0.07), BorderThickness = new Thickness(1), Padding = new Thickness(14, 11, 14, 11), Margin = new Thickness(0, 0, 0, 8), Cursor = WpfCursors.Hand };
            DockPanel dp = new DockPanel();
            Border pill = new Border { Width = 42, Height = 24, CornerRadius = new CornerRadius(12), Padding = new Thickness(3), VerticalAlignment = WpfVerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            Ellipse knob = new Ellipse { Width = 18, Height = 18, Fill = WpfBrushes.White };
            pill.Child = knob;

            Action updateSwitch = delegate { pill.Background = StyleUtil.MakeBrush(state ? "#F4F4F5" : "#2A2A30", 1.0); knob.Fill = StyleUtil.MakeBrush(state ? "#09090B" : "#A1A1AA", 1.0); knob.HorizontalAlignment = state ? WpfHorizontalAlignment.Right : WpfHorizontalAlignment.Left; };
            updateSwitch();
            DockPanel.SetDock(pill, Dock.Right); dp.Children.Add(pill);

            StackPanel txt = new StackPanel();
            txt.Children.Add(new TextBlock { Text = title, Foreground = WpfBrushes.White, FontSize = 13, FontWeight = FontWeights.Medium });
            txt.Children.Add(new TextBlock { Text = desc, Foreground = StyleUtil.MakeBrush("#8E8E93", 1.0), FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            dp.Children.Add(txt);

            card.MouseLeftButtonUp += delegate { state = !state; updateSwitch(); onChange(state); };
            card.Child = dp;
            return card;
        }
    }

    // ==================== ENTRY POINT ====================

    public class Program
    {
        private static Mutex _singleInstanceMutex;

        [STAThread]
        public static void Main(string[] args)
        {
            bool wantsNewFolder = args != null && args.Any(a => string.Equals(a, "--new-folder", StringComparison.OrdinalIgnoreCase));
            bool wantsRestoreAll = args != null && args.Any(a => string.Equals(a, "--restore-all", StringComparison.OrdinalIgnoreCase));
            string convertFolderArg = null;
            if (args != null)
            {
                for (int i = 0; i < args.Length - 1; i++)
                {
                    if (string.Equals(args[i], "--convert-folder", StringComparison.OrdinalIgnoreCase))
                    {
                        convertFolderArg = args[i + 1].Trim('"');
                        break;
                    }
                }
            }

            if (wantsRestoreAll) { DesktopVault.RestoreEntireVaultToDesktop(); return; }

            bool createdNew;
            _singleInstanceMutex = new Mutex(true, "Global\\GlassFoldersWin11NativeApp", out createdNew);
            if (!createdNew)
            {
                if (!string.IsNullOrEmpty(convertFolderArg)) SendCommandToRunningInstance("CONVERT_FOLDER|" + convertFolderArg);
                else SendCommandToRunningInstance(wantsNewFolder ? "NEW_FOLDER" : "OPEN_SETTINGS");
                return;
            }

            WpfApplication app = new WpfApplication();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            AppController controller = new AppController();
            app.Startup += delegate
            {
                controller.Start(wantsNewFolder);
                if (!string.IsNullOrEmpty(convertFolderArg)) controller.ConvertSingleDesktopFolderToSuper(convertFolderArg);
            };
            app.Run();
        }

        private static void SendCommandToRunningInstance(string cmd)
        {
            try
            {
                using (NamedPipeClientStream client = new NamedPipeClientStream(".", AppController.PipeName, PipeDirection.Out))
                {
                    client.Connect(1200);
                    using (StreamWriter sw = new StreamWriter(client, Encoding.UTF8)) { sw.WriteLine(cmd); sw.Flush(); }
                }
            }
            catch { }
        }
    }
}
