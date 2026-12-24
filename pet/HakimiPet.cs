using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace HakimiPet
{
    static class Program
    {
        private static Mutex _mutex;

        [STAThread]
        static void Main()
        {
            bool createdNew;
            _mutex = new Mutex(true, "Local\\HakimiStarlightDesktopPet", out createdNew);
            if (!createdNew)
            {
                return;
            }

            try
            {
                IntPtr ctx = new IntPtr(-4); // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2
                if (!NativeMethods.SetProcessDpiAwarenessContext(ctx))
                {
                    NativeMethods.SetProcessDPIAware();
                }
            }
            catch
            {
                try { NativeMethods.SetProcessDPIAware(); } catch { }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                PetForm form = new PetForm();
                form.EnsureCreated();
                Application.Run();
            }
            catch (Exception ex)
            {
                try
                {
                    File.AppendAllText(
                        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "error.log"),
                        DateTime.Now.ToString("s") + " FATAL: " + ex + Environment.NewLine
                    );
                }
                catch { }
            }

            try { _mutex.ReleaseMutex(); } catch { }
            _mutex.Dispose();
        }
    }

    static class NativeMethods
    {
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public const byte AC_SRC_OVER = 0x00;
        public const byte AC_SRC_ALPHA = 0x01;
        public const int ULW_ALPHA = 0x00000002;

        public const int SW_HIDE = 0;
        public const int SW_SHOWNOACTIVATE = 4;

        public const int WH_KEYBOARD_LL = 13;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_SYSKEYDOWN = 0x0104;

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const uint SWP_NOSENDCHANGING = 0x0400;

        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
            public POINT(int x, int y) { X = x; Y = y; }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE
        {
            public int CX;
            public int CY;
            public SIZE(int cx, int cy) { CX = cx; CY = cy; }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("user32.dll")]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern uint GetDpiForWindow(IntPtr hWnd);

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool UpdateLayeredWindow(
            IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
            IntPtr hdcSrc, ref POINT pprSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll", ExactSpelling = true)]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll", ExactSpelling = true)]
        public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr handle);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(
            IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);
    }

    enum PetSkin
    {
        Tall,  // 5.5-head slender anime girl (195px base height)
        Chibi  // 2.3-head cute chibi catgirl (145px base height)
    }

    enum ArtStyle
    {
        Pixel,    // 32-bit crisp sel-out pixel art
        Cel,      // Hand-inked Japanese cel-shading (VPet style)
        Sketch,   // Warm colored-pencil & watercolor journal sticker
        Original  // Original HD illustration
    }

    enum PatrolMode
    {
        SmartDual,       // Antigravity composer when focused, Windows taskbar otherwise
        TaskbarOnly,     // Always wander above Windows taskbar
        AntigravityOnly  // Only appear over Antigravity composer
    }

    enum PetState
    {
        Running,
        IdleA,
        IdleB,
        IdleC,
        Petting,
        Dragging,
        Falling,
        EdgePeek
    }

    struct StarDust
    {
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Life;
        public float MaxLife;
        public float Size;
        public Color Color;
    }

    struct HeartParticle
    {
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Life;
        public float MaxLife;
        public float Size;
        public Color Color;
    }

    struct SleepZ
    {
        public float X;
        public float Y;
        public float Life;
        public float MaxLife;
        public float Size;
    }

    class SkinPack : IDisposable
    {
        public Bitmap[] RunRight = new Bitmap[3];
        public Bitmap[] RunLeft = new Bitmap[3];
        public Bitmap IdleARight;
        public Bitmap IdleALeft;
        public Bitmap IdleBRight;
        public Bitmap IdleBLeft;
        public Bitmap IdleCRight;
        public Bitmap IdleCLeft;
        public Bitmap DragRight;
        public Bitmap DragLeft;
        public Bitmap PetRight;
        public Bitmap PetLeft;
        public bool OwnsDrag;
        public bool OwnsPet;
        public Icon TrayIcon;
        public float BaseLogicalHeight;

        public void Dispose()
        {
            for (int i = 0; i < 3; i++)
            {
                if (RunRight[i] != null) RunRight[i].Dispose();
                if (RunLeft[i] != null) RunLeft[i].Dispose();
            }
            if (IdleARight != null) IdleARight.Dispose();
            if (IdleALeft != null) IdleALeft.Dispose();
            if (IdleBRight != null) IdleBRight.Dispose();
            if (IdleBLeft != null) IdleBLeft.Dispose();
            if (IdleCRight != null) IdleCRight.Dispose();
            if (IdleCLeft != null) IdleCLeft.Dispose();
            if (OwnsDrag)
            {
                if (DragRight != null) DragRight.Dispose();
                if (DragLeft != null) DragLeft.Dispose();
            }
            if (OwnsPet)
            {
                if (PetRight != null) PetRight.Dispose();
                if (PetLeft != null) PetLeft.Dispose();
            }
            if (TrayIcon != null) TrayIcon.Dispose();
        }
    }

    public class PetForm : Form
    {
        private const string RunRegPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunRegName = "HakimiPet";

        private readonly string _baseDir;
        private readonly string _configPath;
        private readonly string _exePath;
        private readonly string _stateJsonPath;

        private SkinPack _tallPack;
        private SkinPack _chibiPack;

        private NotifyIcon _trayIcon;
        private ContextMenuStrip _menu;
        private ToolStripMenuItem _menuSkinTall;
        private ToolStripMenuItem _menuSkinChibi;
        private ToolStripMenuItem _menuStylePixel;
        private ToolStripMenuItem _menuStyleCel;
        private ToolStripMenuItem _menuStyleSketch;
        private ToolStripMenuItem _menuStyleOriginal;
        private ToolStripMenuItem _menuModeDual;
        private ToolStripMenuItem _menuModeTaskbar;
        private ToolStripMenuItem _menuModeAgy;
        private ToolStripMenuItem _menuClickThrough;
        private ToolStripMenuItem _menuTypingReact;
        private ToolStripMenuItem _menuCareBubble;
        private ToolStripMenuItem _menuAutoStart;
        private ToolStripMenuItem _menuPause;

        private System.Windows.Forms.Timer _timer;
        private Stopwatch _clock = new Stopwatch();
        private double _lastTime = 0;
        private Random _rng = new Random();

        // Low-level keyboard hook ONLY for keystroke timestamps (zero keylogging!)
        private IntPtr _kbHookId = IntPtr.Zero;
        private NativeMethods.LowLevelKeyboardProc _kbProc;
        private readonly Queue<int> _keyTicks = new Queue<int>();
        private readonly object _keyLock = new object();
        private double _typingJumpCooldown = 0;
        private double _typingBubbleCooldown = 0;

        // Config
        private PetSkin _skin = PetSkin.Tall;
        private ArtStyle _artStyle = ArtStyle.Pixel;
        private PatrolMode _patrolMode = PatrolMode.SmartDual;
        private int _offsetX = 0;
        private int _offsetY = 0;
        private float _petScale = 1.0f;
        private bool _clickThrough = false;
        private bool _typingReact = true;
        private bool _careBubble = true;
        private bool _autoStart = true;
        private bool _paused = false;

        // Screen/window runway bounds in global physical pixels
        private bool _isShowing = false;
        private float _dpiScale = 1.0f;
        private float _runwayLeft = 100f;
        private float _runwayRight = 1000f;
        private float _runwayGroundY = 900f;
        private bool _lastSurfaceWasAgy = false;
        private double _nextWindowScan = 0;

        // Compact floating overlay geometry centered around the pet
        private int _winX = -3000;
        private int _winY = -3000;
        private int _winW = 300;
        private int _winH = 310;

        // Pet world position (bottom-center of Hakimi's feet)
        private float _worldX = 640f;
        private float _worldY = 760f;
        private float _targetX = 820f;
        private float _facing = 1f;
        private float _speed = 115f;
        private float _vx = 0f;
        private float _vy = 0f;
        private float _tiltAngle = 0f;
        private float _landingSquash = 0f;
        private int _edgePeekSide = 0; // -1 = left edge, 1 = right edge

        // Animation state
        private PetState _state = PetState.Running;
        private double _stateTimer = 3.0;
        private double _runAnimTime = 0;
        private double _breathPhase = 0;
        private double _sleepZTimer = 0;
        private int _runCycleIdx = 0;
        private readonly int[] _runSeq = new int[] { 0, 1, 2, 1 };
        private float _moveVelX = 0f;
        private double _turnPauseTimer = 0;
        private float _dizzyTimer = 0f;
        private float _dragShakeEnergy = 0f;
        private int _lastShakeDir = 0;
        private double _lastHeadpatAt = -100;
        private int _headpatStreak = 0;
        private double _ambientBubbleCooldown = 0;
        private bool _agyBusy = false;
        private double _agyBusyUntil = -100;
        private double _focusSitUntil = -100;
        private double _lastFocusNoteAt = -100;
        private double _lookDelayTimer = 0;
        private float _lookPendingFacing = 0f;
        private double _lookCooldown = 0;
        private int _hoverPatLastX = -9999;
        private int _hoverPatDir = 0;
        private int _hoverPatSwings = 0;
        private double _hoverPatLastSwingAt = -100;
        private double _hoverPatCooldown = 0;
        private double _nextCursorCheck = 0;
        private float _pendingDropHeight = 0f;

        // Mouse drag interaction
        private bool _mouseDown = false;
        private bool _isDragMoved = false;
        private Point _mouseDownScreen;
        private Point _dragOffsetFromFeet;
        private int _lastMouseX = 0;
        private double _lastDragSample = 0;

        // Speech bubble state
        private string _bubbleText = "";
        private double _bubbleRemaining = 0;
        private double _bubbleTotal = 1;
        private double _nextCareBubbleAt = 0;
        private DateTime _lastStateWriteUtc = DateTime.MinValue;
        private double _nextStatePoll = 0;
        private double _lastToolBubbleAt = -100;

        // Particles
        private List<StarDust> _particles = new List<StarDust>();
        private List<HeartParticle> _hearts = new List<HeartParticle>();
        private List<SleepZ> _sleepZs = new List<SleepZ>();

        // Restrained natural lines (70% minimal comic symbols + 30% relaxed short phrases)
        private readonly string[] _petSymbols = new string[] { "♪", "…", "· · ·", "♪" };
        private readonly string[] _petWords = new string[] {
            "毛乱了",
            "轻点揉",
            "嗯…",
            "再揉就塌了"
        };
        private readonly string[] _petShyLines = new string[] {
            "够啦够啦",
            "别一直薅啊",
            "…!"
        };
        private readonly string[] _dragLines = new string[] {
            "喂",
            "轻点拎",
            "放我下来"
        };
        private readonly string[] _dizzyLines = new string[] {
            "晕了…",
            "转晕了"
        };
        private readonly string[] _landLines = new string[] {
            "稳",
            "轻点放嘛"
        };
        private readonly string[] _peekLines = new string[] {
            "…",
            "?",
            "露个头"
        };
        private readonly string[] _typingLines = new string[] {
            "♪",
            "…",
            "敲挺快"
        };
        private readonly string[] _careLines = new string[] {
            "歇两分钟呗",
            "喝口水",
            "活动下脖子"
        };
        private readonly string[] _nightCareLines = new string[] {
            "还不睡啊",
            "困了…",
            "早点睡呗"
        };

        public PetForm()
        {
            _baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _configPath = Path.Combine(_baseDir, "config.txt");
            _stateJsonPath = Path.Combine(_baseDir, "state.json");
            _exePath = Application.ExecutablePath;

            LoadConfig();
            ApplyAutoStartRegistry(_autoStart);
            LoadSkins();

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Bounds = new Rectangle(-3000, -3000, _winW, _winH);

            // Seed initial position on primary working area
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            _worldX = wa.Left + wa.Width * 0.5f;
            _worldY = wa.Bottom;
            _targetX = _worldX + 180f;

            InitTrayAndMenu();
            InstallKeyboardHook();

            _clock.Start();
            _lastTime = _clock.Elapsed.TotalSeconds;
            _nextCareBubbleAt = _lastTime + 2100 + _rng.Next(0, 900); // 35~50 min

            // Ignore stale state.json from before startup
            try
            {
                if (File.Exists(_stateJsonPath))
                    _lastStateWriteUtc = File.GetLastWriteTimeUtc(_stateJsonPath);
            }
            catch { }

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 25; // ~40 fps for crisp physics & drag response
            _timer.Tick += OnTick;
            _timer.Start();

            ShowBubble(PickStartupGreeting(), 2.8);
        }

        private SkinPack ActivePack
        {
            get { return _skin == PetSkin.Tall ? _tallPack : _chibiPack; }
        }

        public void EnsureCreated()
        {
            if (!IsHandleCreated)
            {
                CreateHandle();
            }
            ApplyClickThroughStyle(_clickThrough);
            NativeMethods.ShowWindow(Handle, NativeMethods.SW_HIDE);
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_LAYERED
                            | NativeMethods.WS_EX_TOOLWINDOW
                            | NativeMethods.WS_EX_TOPMOST
                            | NativeMethods.WS_EX_NOACTIVATE;
                if (_clickThrough)
                {
                    cp.ExStyle |= NativeMethods.WS_EX_TRANSPARENT;
                }
                return cp;
            }
        }

        private void ApplyClickThroughStyle(bool enable)
        {
            if (!IsHandleCreated) return;
            try
            {
                int ex = NativeMethods.GetWindowLong(Handle, NativeMethods.GWL_EXSTYLE);
                if (enable) ex |= NativeMethods.WS_EX_TRANSPARENT;
                else ex &= ~NativeMethods.WS_EX_TRANSPARENT;
                NativeMethods.SetWindowLong(Handle, NativeMethods.GWL_EXSTYLE, ex);
            }
            catch (Exception ex)
            {
                LogError("ClickThrough", ex);
            }
        }

        private void InstallKeyboardHook()
        {
            try
            {
                _kbProc = KeyboardHookCallback;
                using (Process curProc = Process.GetCurrentProcess())
                using (ProcessModule curMod = curProc.MainModule)
                {
                    _kbHookId = NativeMethods.SetWindowsHookEx(
                        NativeMethods.WH_KEYBOARD_LL,
                        _kbProc,
                        NativeMethods.GetModuleHandle(curMod.ModuleName),
                        0
                    );
                }
            }
            catch (Exception ex)
            {
                LogError("KeyboardHook", ex);
            }
        }

        private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            // Strictly record ONLY timestamps for typing rhythm — NEVER read key codes or content!
            if (nCode >= 0 && _typingReact)
            {
                int msg = wParam.ToInt32();
                if (msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN)
                {
                    int nowTick = Environment.TickCount;
                    lock (_keyLock)
                    {
                        _keyTicks.Enqueue(nowTick);
                        while (_keyTicks.Count > 0 && unchecked(nowTick - _keyTicks.Peek()) > 1000)
                        {
                            _keyTicks.Dequeue();
                        }
                    }
                }
            }
            return NativeMethods.CallNextHookEx(_kbHookId, nCode, wParam, lParam);
        }

        private int GetKeysPerSecond()
        {
            int nowTick = Environment.TickCount;
            lock (_keyLock)
            {
                while (_keyTicks.Count > 0 && unchecked(nowTick - _keyTicks.Peek()) > 1000)
                {
                    _keyTicks.Dequeue();
                }
                return _keyTicks.Count;
            }
        }

        private void LogError(string where, Exception ex)
        {
            try
            {
                File.AppendAllText(
                    Path.Combine(_baseDir, "error.log"),
                    DateTime.Now.ToString("s") + " [" + where + "] " + ex + Environment.NewLine
                );
            }
            catch { }
        }

        private void LoadConfig()
        {
            try
            {
                if (!File.Exists(_configPath)) return;
                foreach (string raw in File.ReadAllLines(_configPath))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    string[] kv = line.Split('=');
                    if (kv.Length != 2) continue;
                    string k = kv[0].Trim();
                    string v = kv[1].Trim();
                    int iv;
                    float fv;
                    bool bv;
                    if (k == "skin")
                        _skin = string.Equals(v, "Chibi", StringComparison.OrdinalIgnoreCase) ? PetSkin.Chibi : PetSkin.Tall;
                    else if (k == "artStyle")
                    {
                        if (string.Equals(v, "Cel", StringComparison.OrdinalIgnoreCase)) _artStyle = ArtStyle.Cel;
                        else if (string.Equals(v, "Sketch", StringComparison.OrdinalIgnoreCase)) _artStyle = ArtStyle.Sketch;
                        else if (string.Equals(v, "Original", StringComparison.OrdinalIgnoreCase)) _artStyle = ArtStyle.Original;
                        else _artStyle = ArtStyle.Pixel;
                    }
                    else if (k == "patrolMode")
                    {
                        if (string.Equals(v, "TaskbarOnly", StringComparison.OrdinalIgnoreCase)) _patrolMode = PatrolMode.TaskbarOnly;
                        else if (string.Equals(v, "AntigravityOnly", StringComparison.OrdinalIgnoreCase)) _patrolMode = PatrolMode.AntigravityOnly;
                        else _patrolMode = PatrolMode.SmartDual;
                    }
                    else if (k == "offsetX" && int.TryParse(v, out iv)) _offsetX = iv;
                    else if (k == "offsetY" && int.TryParse(v, out iv)) _offsetY = iv;
                    else if (k == "petScale" && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out fv))
                        _petScale = Math.Max(0.6f, Math.Min(1.6f, fv));
                    else if (k == "clickThrough" && bool.TryParse(v, out bv)) _clickThrough = bv;
                    else if (k == "typingReact" && bool.TryParse(v, out bv)) _typingReact = bv;
                    else if (k == "careBubble" && bool.TryParse(v, out bv)) _careBubble = bv;
                    else if (k == "autoStart" && bool.TryParse(v, out bv)) _autoStart = bv;
                }
            }
            catch { }
        }

        private void SaveConfig()
        {
            try
            {
                File.WriteAllLines(_configPath, new string[] {
                    "skin=" + _skin,
                    "artStyle=" + _artStyle,
                    "patrolMode=" + _patrolMode,
                    "offsetX=" + _offsetX,
                    "offsetY=" + _offsetY,
                    "petScale=" + _petScale.ToString("0.00", CultureInfo.InvariantCulture),
                    "clickThrough=" + _clickThrough,
                    "typingReact=" + _typingReact,
                    "careBubble=" + _careBubble,
                    "autoStart=" + _autoStart
                });
            }
            catch { }
        }

        private void ApplyAutoStartRegistry(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegPath, true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        key.SetValue(RunRegName, "\"" + _exePath + "\"", RegistryValueKind.String);
                    }
                    else if (key.GetValue(RunRegName) != null)
                    {
                        key.DeleteValue(RunRegName, false);
                    }
                }
            }
            catch (Exception ex)
            {
                LogError("AutoStart", ex);
            }
        }

        private Bitmap LoadBitmapCopy(string path, out Bitmap flipped)
        {
            using (Bitmap tmp = new Bitmap(path))
            {
                Bitmap right = new Bitmap(tmp.Width, tmp.Height, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(right))
                {
                    g.DrawImage(tmp, 0, 0, tmp.Width, tmp.Height);
                }
                flipped = new Bitmap(right);
                flipped.RotateFlip(RotateFlipType.RotateNoneFlipX);
                return right;
            }
        }

        private Icon BuildTrayIcon(Bitmap faceSrc, float cropRatio, float topOffsetRatio)
        {
            try
            {
                int size = Math.Min(faceSrc.Width, (int)(faceSrc.Height * cropRatio));
                int sx = Math.Max(0, (faceSrc.Width - size) / 2);
                int sy = Math.Max(0, (int)(faceSrc.Height * topOffsetRatio));
                using (Bitmap icoBmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(icoBmp))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.Clear(Color.Transparent);
                    g.DrawImage(faceSrc, new Rectangle(0, 0, 32, 32), new Rectangle(sx, sy, size, size), GraphicsUnit.Pixel);
                    IntPtr hIcon = icoBmp.GetHicon();
                    Icon cloned = (Icon)Icon.FromHandle(hIcon).Clone();
                    NativeMethods.DestroyIcon(hIcon);
                    return cloned;
                }
            }
            catch
            {
                return null;
            }
        }

        private string ResolveSpritePath(string dir, string fallbackDir, string fileName)
        {
            string primary = Path.Combine(dir, fileName);
            if (File.Exists(primary)) return primary;
            if (!string.IsNullOrEmpty(fallbackDir))
            {
                string fb = Path.Combine(fallbackDir, fileName);
                if (File.Exists(fb)) return fb;
            }
            return primary;
        }

        private SkinPack LoadSkinPack(string dir, string fallbackDir, float baseH, string idleA, string idleB, string idleC,
            bool useBForPet, float iconCrop, float iconTop)
        {
            SkinPack pack = new SkinPack();
            pack.BaseLogicalHeight = baseH;
            pack.RunRight[0] = LoadBitmapCopy(ResolveSpritePath(dir, fallbackDir, "run_1.png"), out pack.RunLeft[0]);
            pack.RunRight[1] = LoadBitmapCopy(ResolveSpritePath(dir, fallbackDir, "run_2.png"), out pack.RunLeft[1]);
            pack.RunRight[2] = LoadBitmapCopy(ResolveSpritePath(dir, fallbackDir, "run_3.png"), out pack.RunLeft[2]);
            pack.IdleARight = LoadBitmapCopy(ResolveSpritePath(dir, fallbackDir, idleA), out pack.IdleALeft);
            pack.IdleBRight = LoadBitmapCopy(ResolveSpritePath(dir, fallbackDir, idleB), out pack.IdleBLeft);
            pack.IdleCRight = LoadBitmapCopy(ResolveSpritePath(dir, fallbackDir, idleC), out pack.IdleCLeft);

            // Hot-pluggable optional drag.png & pet.png (auto-detected when dropped into folder!)
            string dragPath = ResolveSpritePath(dir, fallbackDir, "drag.png");
            if (File.Exists(dragPath))
            {
                pack.DragRight = LoadBitmapCopy(dragPath, out pack.DragLeft);
                pack.OwnsDrag = true;
            }
            else
            {
                pack.DragRight = pack.RunRight[1];
                pack.DragLeft = pack.RunLeft[1];
                pack.OwnsDrag = false;
            }

            string petPath = ResolveSpritePath(dir, fallbackDir, "pet.png");
            if (File.Exists(petPath))
            {
                pack.PetRight = LoadBitmapCopy(petPath, out pack.PetLeft);
                pack.OwnsPet = true;
            }
            else
            {
                pack.PetRight = useBForPet ? pack.IdleBRight : pack.IdleARight;
                pack.PetLeft = useBForPet ? pack.IdleBLeft : pack.IdleALeft;
                pack.OwnsPet = false;
            }

            pack.TrayIcon = BuildTrayIcon(useBForPet ? pack.IdleBRight : pack.IdleARight, iconCrop, iconTop);
            return pack;
        }

        private string GetStyleFolderName(ArtStyle style)
        {
            switch (style)
            {
                case ArtStyle.Pixel: return "pixel";
                case ArtStyle.Cel: return "cel";
                case ArtStyle.Sketch: return "sketch";
                default: return "";
            }
        }

        private void BuildSkinPacksForStyle(ArtStyle style, out SkinPack tallOut, out SkinPack chibiOut)
        {
            string assetsDir = Path.Combine(_baseDir, "assets");
            string origTall = Path.Combine(assetsDir, "tall");
            string origChibi = Path.Combine(assetsDir, "chibi");
            string sub = GetStyleFolderName(style);
            string tallDir = string.IsNullOrEmpty(sub) ? origTall : Path.Combine(assetsDir, sub, "tall");
            string chibiDir = string.IsNullOrEmpty(sub) ? origChibi : Path.Combine(assetsDir, sub, "chibi");

            tallOut = LoadSkinPack(
                tallDir, origTall, 195f,
                "idle_arms.png", "idle_point.png", "idle_sit.png",
                true, 0.34f, 0.02f
            );
            chibiOut = LoadSkinPack(
                chibiDir, origChibi, 145f,
                "idle_wave.png", "idle_sit.png", "idle_sleep.png",
                false, 0.62f, 0.00f
            );
        }

        private void LoadSkins()
        {
            BuildSkinPacksForStyle(_artStyle, out _tallPack, out _chibiPack);
        }

        private void SwitchArtStyle(ArtStyle nextStyle)
        {
            if (_artStyle == nextStyle) return;
            SkinPack newTall = null;
            SkinPack newChibi = null;
            try
            {
                BuildSkinPacksForStyle(nextStyle, out newTall, out newChibi);
            }
            catch (Exception ex)
            {
                if (newTall != null) newTall.Dispose();
                if (newChibi != null) newChibi.Dispose();
                LogError("SwitchArtStyle", ex);
                return;
            }

            SkinPack oldTall = _tallPack;
            SkinPack oldChibi = _chibiPack;
            _tallPack = newTall;
            _chibiPack = newChibi;
            _artStyle = nextStyle;

            if (_menuStylePixel != null) _menuStylePixel.Checked = (_artStyle == ArtStyle.Pixel);
            if (_menuStyleCel != null) _menuStyleCel.Checked = (_artStyle == ArtStyle.Cel);
            if (_menuStyleSketch != null) _menuStyleSketch.Checked = (_artStyle == ArtStyle.Sketch);
            if (_menuStyleOriginal != null) _menuStyleOriginal.Checked = (_artStyle == ArtStyle.Original);
            if (_trayIcon != null) _trayIcon.Icon = ActivePack.TrayIcon ?? SystemIcons.Application;

            if (oldTall != null) oldTall.Dispose();
            if (oldChibi != null) oldChibi.Dispose();

            SaveConfig();
            if (nextStyle == ArtStyle.Pixel) ShowBubble("换像素风啦", 2.0);
            else if (nextStyle == ArtStyle.Cel) ShowBubble("换赛璐璐啦", 2.0);
            else if (nextStyle == ArtStyle.Sketch) ShowBubble("换彩铅风啦", 2.0);
            else ShowBubble("切回原版啦", 2.0);
        }

        private bool IsLateNight()
        {
            DateTime now = DateTime.Now;
            return now.Hour >= 24 || now.Hour < 6 || (now.Hour == 23 && now.Minute >= 30);
        }

        private string PickStartupGreeting()
        {
            DateTime now = DateTime.Now;
            if (IsLateNight()) return "还没睡呀";
            if (now.Hour >= 6 && now.Hour < 11) return "早";
            return "在呢";
        }

        private void ShowBubble(string text, double seconds)
        {
            if (string.IsNullOrEmpty(text)) return;
            _bubbleText = text;
            _bubbleTotal = Math.Max(1.0, seconds);
            _bubbleRemaining = _bubbleTotal;
        }

        private void ShowAmbientBubble(string text, double seconds)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (_ambientBubbleCooldown > 0) return;
            if (_bubbleRemaining > 0.25) return;
            ShowBubble(text, seconds);
            _ambientBubbleCooldown = 28.0 + _rng.NextDouble() * 17.0; // 28~45s anti-spam cooldown
        }

        private bool IsSymbolBubble(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > 5) return false;
            return text == "?" || text == "!" || text == "…" || text == "♪"
                || text == "zzZ" || text == "· · ·" || text == "…!" || text == "·";
        }

        private void SwitchSkin(PetSkin nextSkin)
        {
            if (_skin == nextSkin) return;
            _skin = nextSkin;
            _sleepZs.Clear();
            _sleepZTimer = 0.25;
            if (_menuSkinTall != null) _menuSkinTall.Checked = (_skin == PetSkin.Tall);
            if (_menuSkinChibi != null) _menuSkinChibi.Checked = (_skin == PetSkin.Chibi);
            if (_trayIcon != null)
            {
                _trayIcon.Icon = ActivePack.TrayIcon ?? SystemIcons.Application;
                _trayIcon.Text = _skin == PetSkin.Tall
                    ? "哈基米桌宠 · 少女立绘版（双击秒切 Q 版）"
                    : "哈基米桌宠 · Q版萌妹版（双击秒切少女版）";
            }
            ShowBubble(_skin == PetSkin.Tall ? "换少女版啦" : "换 Q 版啦", 2.0);
            SaveConfig();
            _nextWindowScan = 0;
        }

        private void SetPatrolMode(PatrolMode mode)
        {
            _patrolMode = mode;
            if (_menuModeDual != null) _menuModeDual.Checked = (mode == PatrolMode.SmartDual);
            if (_menuModeTaskbar != null) _menuModeTaskbar.Checked = (mode == PatrolMode.TaskbarOnly);
            if (_menuModeAgy != null) _menuModeAgy.Checked = (mode == PatrolMode.AntigravityOnly);
            SaveConfig();
            _nextWindowScan = 0;
            if (mode == PatrolMode.SmartDual) ShowBubble("双栖模式", 1.8);
            else if (mode == PatrolMode.TaskbarOnly) ShowBubble("去任务栏待着", 1.8);
            else ShowBubble("只留输入框", 1.8);
        }

        private void InitTrayAndMenu()
        {
            _menu = new ContextMenuStrip();

            ToolStripMenuItem titleItem = new ToolStripMenuItem("哈基米桌宠（完全体）");
            titleItem.Enabled = false;
            _menu.Items.Add(titleItem);
            _menu.Items.Add(new ToolStripSeparator());

            _menuSkinTall = new ToolStripMenuItem("少女立绘版（5.5头身）");
            _menuSkinTall.Checked = (_skin == PetSkin.Tall);
            _menuSkinTall.Click += (s, e) => SwitchSkin(PetSkin.Tall);
            _menu.Items.Add(_menuSkinTall);

            _menuSkinChibi = new ToolStripMenuItem("Q版萌妹版（2.3头身）");
            _menuSkinChibi.Checked = (_skin == PetSkin.Chibi);
            _menuSkinChibi.Click += (s, e) => SwitchSkin(PetSkin.Chibi);
            _menu.Items.Add(_menuSkinChibi);

            ToolStripMenuItem styleRoot = new ToolStripMenuItem("画风皮肤");
            _menuStylePixel = new ToolStripMenuItem("32-bit 真像素（彩线描边）");
            _menuStylePixel.Checked = (_artStyle == ArtStyle.Pixel);
            _menuStylePixel.Click += (s, e) => SwitchArtStyle(ArtStyle.Pixel);
            styleRoot.DropDownItems.Add(_menuStylePixel);

            _menuStyleCel = new ToolStripMenuItem("日系手绘赛璐璐（VPet风）");
            _menuStyleCel.Checked = (_artStyle == ArtStyle.Cel);
            _menuStyleCel.Click += (s, e) => SwitchArtStyle(ArtStyle.Cel);
            styleRoot.DropDownItems.Add(_menuStyleCel);

            _menuStyleSketch = new ToolStripMenuItem("彩铅水彩（手账贴纸风）");
            _menuStyleSketch.Checked = (_artStyle == ArtStyle.Sketch);
            _menuStyleSketch.Click += (s, e) => SwitchArtStyle(ArtStyle.Sketch);
            styleRoot.DropDownItems.Add(_menuStyleSketch);

            _menuStyleOriginal = new ToolStripMenuItem("原版立绘（经典）");
            _menuStyleOriginal.Checked = (_artStyle == ArtStyle.Original);
            _menuStyleOriginal.Click += (s, e) => SwitchArtStyle(ArtStyle.Original);
            styleRoot.DropDownItems.Add(_menuStyleOriginal);
            _menu.Items.Add(styleRoot);

            _menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem modeRoot = new ToolStripMenuItem("活动范围");
            _menuModeDual = new ToolStripMenuItem("智能双栖（输入框 + 任务栏）");
            _menuModeDual.Checked = (_patrolMode == PatrolMode.SmartDual);
            _menuModeDual.Click += (s, e) => SetPatrolMode(PatrolMode.SmartDual);
            modeRoot.DropDownItems.Add(_menuModeDual);

            _menuModeTaskbar = new ToolStripMenuItem("全桌面任务栏巡逻");
            _menuModeTaskbar.Checked = (_patrolMode == PatrolMode.TaskbarOnly);
            _menuModeTaskbar.Click += (s, e) => SetPatrolMode(PatrolMode.TaskbarOnly);
            modeRoot.DropDownItems.Add(_menuModeTaskbar);

            _menuModeAgy = new ToolStripMenuItem("仅吸附 Antigravity 输入框");
            _menuModeAgy.Checked = (_patrolMode == PatrolMode.AntigravityOnly);
            _menuModeAgy.Click += (s, e) => SetPatrolMode(PatrolMode.AntigravityOnly);
            modeRoot.DropDownItems.Add(_menuModeAgy);
            _menu.Items.Add(modeRoot);

            ToolStripMenuItem sizePosRoot = new ToolStripMenuItem("大小与位置");
            sizePosRoot.DropDownItems.Add("放大一点 (+15%)", null, (s, e) =>
            {
                _petScale = Math.Min(1.6f, _petScale + 0.15f);
                SaveConfig();
                _nextWindowScan = 0;
            });
            sizePosRoot.DropDownItems.Add("缩小一点 (-15%)", null, (s, e) =>
            {
                _petScale = Math.Max(0.6f, _petScale - 0.15f);
                SaveConfig();
                _nextWindowScan = 0;
            });
            sizePosRoot.DropDownItems.Add(new ToolStripSeparator());
            sizePosRoot.DropDownItems.Add("向上微调 10px", null, (s, e) => { _offsetY -= 10; SaveConfig(); _nextWindowScan = 0; });
            sizePosRoot.DropDownItems.Add("向下微调 10px", null, (s, e) => { _offsetY += 10; SaveConfig(); _nextWindowScan = 0; });
            sizePosRoot.DropDownItems.Add("向左微调 20px", null, (s, e) => { _offsetX -= 20; SaveConfig(); _nextWindowScan = 0; });
            sizePosRoot.DropDownItems.Add("向右微调 20px", null, (s, e) => { _offsetX += 20; SaveConfig(); _nextWindowScan = 0; });
            sizePosRoot.DropDownItems.Add(new ToolStripSeparator());
            sizePosRoot.DropDownItems.Add("重置大小与位置", null, (s, e) =>
            {
                _petScale = 1.0f;
                _offsetX = 0;
                _offsetY = 0;
                _edgePeekSide = 0;
                SaveConfig();
                _nextWindowScan = 0;
                PickNextRun();
            });
            _menu.Items.Add(sizePosRoot);

            _menu.Items.Add(new ToolStripSeparator());

            _menuClickThrough = new ToolStripMenuItem("专注穿透模式（防误触）");
            _menuClickThrough.Checked = _clickThrough;
            _menuClickThrough.Click += (s, e) =>
            {
                _clickThrough = !_clickThrough;
                _menuClickThrough.Checked = _clickThrough;
                ApplyClickThroughStyle(_clickThrough);
                SaveConfig();
                ShowBubble(_clickThrough ? "穿透已开" : "恢复点击", 2.0);
            };
            _menu.Items.Add(_menuClickThrough);

            _menuTypingReact = new ToolStripMenuItem("打字节奏互动");
            _menuTypingReact.Checked = _typingReact;
            _menuTypingReact.Click += (s, e) =>
            {
                _typingReact = !_typingReact;
                _menuTypingReact.Checked = _typingReact;
                SaveConfig();
            };
            _menu.Items.Add(_menuTypingReact);

            _menuCareBubble = new ToolStripMenuItem("定时关心气泡");
            _menuCareBubble.Checked = _careBubble;
            _menuCareBubble.Click += (s, e) =>
            {
                _careBubble = !_careBubble;
                _menuCareBubble.Checked = _careBubble;
                SaveConfig();
            };
            _menu.Items.Add(_menuCareBubble);

            _menuAutoStart = new ToolStripMenuItem("开机自动启动");
            _menuAutoStart.Checked = _autoStart;
            _menuAutoStart.Click += (s, e) =>
            {
                _autoStart = !_autoStart;
                _menuAutoStart.Checked = _autoStart;
                ApplyAutoStartRegistry(_autoStart);
                SaveConfig();
            };
            _menu.Items.Add(_menuAutoStart);

            _menuPause = new ToolStripMenuItem("暂停乱跑");
            _menuPause.Click += (s, e) =>
            {
                _paused = !_paused;
                _menuPause.Text = _paused ? "继续乱跑" : "暂停乱跑";
            };
            _menu.Items.Add(_menuPause);

            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add("退出桌宠", null, (s, e) =>
            {
                _trayIcon.Visible = false;
                if (_timer != null) _timer.Stop();
                Close();
                Application.ExitThread();
            });

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = ActivePack.TrayIcon ?? SystemIcons.Application;
            _trayIcon.Text = _skin == PetSkin.Tall
                ? "哈基米桌宠 · 少女立绘版（双击秒切 Q 版）"
                : "哈基米桌宠 · Q版萌妹版（双击秒切少女版）";
            _trayIcon.ContextMenuStrip = _menu;
            _trayIcon.DoubleClick += (s, e) => SwitchSkin(_skin == PetSkin.Tall ? PetSkin.Chibi : PetSkin.Tall);
            _trayIcon.Visible = true;
        }

        // Mouse interactions directly on Hakimi's opaque pixels
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_clickThrough) return;

            if (e.Button == MouseButtons.Right)
            {
                _menu.Show(Cursor.Position);
                return;
            }

            if (e.Button == MouseButtons.Left)
            {
                _mouseDown = true;
                _isDragMoved = false;
                _mouseDownScreen = Cursor.Position;
                _lastMouseX = _mouseDownScreen.X;
                _lastDragSample = _clock.Elapsed.TotalSeconds;
                _dragOffsetFromFeet = new Point(
                    (int)Math.Round(_worldX - _mouseDownScreen.X),
                    (int)Math.Round(_worldY - _mouseDownScreen.Y)
                );
                Capture = true;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_mouseDown) return;

            Point cur = Cursor.Position;
            int dx = cur.X - _mouseDownScreen.X;
            int dy = cur.Y - _mouseDownScreen.Y;
            if (!_isDragMoved && (Math.Abs(dx) >= 6 || Math.Abs(dy) >= 6))
            {
                _isDragMoved = true;
                _state = PetState.Dragging;
                _edgePeekSide = 0;
                _vy = 0;
                _vx = 0;
                _moveVelX = 0f;
                _turnPauseTimer = 0;
                _dragShakeEnergy = 0f;
                _lastShakeDir = 0;
                if (_rng.NextDouble() < 0.70) ShowBubble("!", 1.4);
                else ShowBubble(_dragLines[_rng.Next(_dragLines.Length)], 2.0);
            }

            if (_isDragMoved)
            {
                double now = _clock.Elapsed.TotalSeconds;
                double dt = Math.Max(0.01, now - _lastDragSample);
                float mvx = (float)((cur.X - _lastMouseX) / dt);
                _lastMouseX = cur.X;
                _lastDragSample = now;

                _worldX = cur.X + _dragOffsetFromFeet.X;
                _worldY = cur.Y + _dragOffsetFromFeet.Y;

                // Soft pendulum swing based on drag speed
                float targetTilt = Math.Max(-18f, Math.Min(18f, -mvx * 0.022f));
                _tiltAngle += (targetTilt - _tiltAngle) * 0.35f;
                if (Math.Abs(mvx) > 40) _facing = mvx > 0 ? 1f : -1f;
                _vx = Math.Max(-420f, Math.Min(420f, mvx * 0.35f));

                // Detect rapid horizontal shaking to trigger dizzy state
                if (Math.Abs(mvx) > 460f * _dpiScale)
                {
                    int dir = mvx > 0 ? 1 : -1;
                    if (_lastShakeDir != 0 && dir != _lastShakeDir)
                    {
                        _dragShakeEnergy += 1.35f;
                    }
                    else
                    {
                        _dragShakeEnergy += (float)dt * 1.4f;
                    }
                    _lastShakeDir = dir;
                    if (_dragShakeEnergy >= 4.2f && _dizzyTimer <= 0.4f)
                    {
                        _dizzyTimer = 2.8f;
                        _dragShakeEnergy = 0f;
                        ShowBubble(_dizzyLines[_rng.Next(_dizzyLines.Length)], 2.2);
                    }
                }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!_mouseDown) return;
            _mouseDown = false;
            Capture = false;

            if (!_isDragMoved)
            {
                // Left click = Headpat! (or pop out from edge peek)
                if (_state == PetState.EdgePeek)
                {
                    Screen sc = Screen.FromPoint(new Point((int)_worldX, (int)_worldY));
                    _worldX = _edgePeekSide < 0 ? sc.WorkingArea.Left + 120 * _dpiScale : sc.WorkingArea.Right - 120 * _dpiScale;
                    _facing = _edgePeekSide < 0 ? 1f : -1f;
                    _edgePeekSide = 0;
                    _state = PetState.Falling;
                    _vy = -180f * _dpiScale;
                    ShowBubble("!", 1.3);
                }
                else
                {
                    TriggerHeadpat();
                }
                return;
            }

            // Drag released: check screen edges for peek mode, else gravity fall!
            Screen curSc = Screen.FromPoint(new Point((int)_worldX, (int)_worldY));
            Rectangle bounds = curSc.WorkingArea;
            float edgeThreshold = 42f * _dpiScale;
            if (_worldX <= bounds.Left + edgeThreshold)
            {
                _state = PetState.EdgePeek;
                _edgePeekSide = -1;
                _worldX = bounds.Left + 26f * _dpiScale;
                _facing = 1f;
                _tiltAngle = 14f;
                ShowBubble(_peekLines[_rng.Next(_peekLines.Length)], 2.6);
            }
            else if (_worldX >= bounds.Right - edgeThreshold)
            {
                _state = PetState.EdgePeek;
                _edgePeekSide = 1;
                _worldX = bounds.Right - 26f * _dpiScale;
                _facing = -1f;
                _tiltAngle = -14f;
                ShowBubble(_peekLines[_rng.Next(_peekLines.Length)], 2.6);
            }
            else
            {
                _state = PetState.Falling;
                _vy = 0f;
                _pendingDropHeight = Math.Max(0f, _runwayGroundY - _worldY);
            }
        }

        private void TriggerHeadpat()
        {
            double now = _clock.Elapsed.TotalSeconds;
            if (now - _lastHeadpatAt <= 6.0) _headpatStreak++;
            else _headpatStreak = 1;
            _lastHeadpatAt = now;

            _state = PetState.Petting;
            _stateTimer = 2.0;
            _moveVelX = 0f;
            _turnPauseTimer = 0;
            _tiltAngle = 0f;
            _landingSquash = 0.07f;

            if (_headpatStreak >= 4)
            {
                _headpatStreak = 0;
                // Shyly sidestep away a little after rapid consecutive pats
                float dodgeDir = _facing >= 0 ? -1f : 1f;
                float dodgeDist = (28f + (float)_rng.NextDouble() * 17f) * _dpiScale;
                _worldX = Math.Max(_runwayLeft, Math.Min(_runwayRight, _worldX + dodgeDir * dodgeDist));
                ShowBubble(_petShyLines[_rng.Next(_petShyLines.Length)], 2.2);
                SpawnHearts(1);
                return;
            }

            if (_rng.NextDouble() < 0.70)
            {
                ShowBubble(_petSymbols[_rng.Next(_petSymbols.Length)], 1.6);
            }
            else
            {
                ShowBubble(_petWords[_rng.Next(_petWords.Length)], 2.0);
            }
            SpawnHearts(1 + _rng.Next(0, 2));
        }

        private void SpawnHearts(int count)
        {
            float petH = ActivePack.BaseLogicalHeight * _petScale * _dpiScale;
            Color[] heartPalette = new Color[] {
                Color.FromArgb(245, 244, 114, 182),
                Color.FromArgb(245, 251, 113, 133),
                Color.FromArgb(240, 232, 121, 249)
            };
            for (int i = 0; i < count; i++)
            {
                _hearts.Add(new HeartParticle
                {
                    X = ((float)_rng.NextDouble() - 0.5f) * 68f * _dpiScale,
                    Y = -petH * (0.72f + (float)_rng.NextDouble() * 0.22f),
                    Vx = ((float)_rng.NextDouble() - 0.5f) * 36f * _dpiScale,
                    Vy = -(42f + (float)_rng.NextDouble() * 38f) * _dpiScale,
                    Life = 0,
                    MaxLife = 0.9f + (float)_rng.NextDouble() * 0.65f,
                    Size = (7f + (float)_rng.NextDouble() * 4.5f) * _dpiScale,
                    Color = heartPalette[_rng.Next(heartPalette.Length)]
                });
            }
        }

        private void SpawnStarDust(int count)
        {
            // Restrained soft pale starlight (only 1~2 faint sparkles on jump/land)
            Color[] palette = new Color[] {
                Color.FromArgb(115, 196, 181, 253),
                Color.FromArgb(100, 147, 197, 253),
                Color.FromArgb(110, 244, 194, 218),
                Color.FromArgb(105, 254, 240, 138)
            };
            for (int i = 0; i < count; i++)
            {
                _particles.Add(new StarDust
                {
                    X = _worldX + ((float)_rng.NextDouble() - 0.5f) * 32f * _dpiScale,
                    Y = _worldY - (4f + (float)_rng.NextDouble() * 14f) * _dpiScale,
                    Vx = ((float)_rng.NextDouble() - 0.5f) * 26f * _dpiScale,
                    Vy = -(10f + (float)_rng.NextDouble() * 20f) * _dpiScale,
                    Life = 0,
                    MaxLife = 0.42f + (float)_rng.NextDouble() * 0.25f,
                    Size = (2.6f + (float)_rng.NextDouble() * 2.2f) * _dpiScale,
                    Color = palette[_rng.Next(palette.Length)]
                });
            }
        }

        private bool IsAntigravityWindow(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return false;
            try
            {
                uint pid;
                NativeMethods.GetWindowThreadProcessId(hWnd, out pid);
                if (pid == 0) return false;
                using (Process p = Process.GetProcessById((int)pid))
                {
                    return string.Equals(p.ProcessName, "Antigravity", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch { return false; }
        }

        private bool IsForegroundFullscreen(IntPtr fg)
        {
            if (fg == IntPtr.Zero || fg == Handle) return false;
            try
            {
                StringBuilder sb = new StringBuilder(64);
                NativeMethods.GetClassName(fg, sb, sb.Capacity);
                string cls = sb.ToString();
                if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd")
                    return false;

                NativeMethods.RECT rc;
                if (!NativeMethods.GetWindowRect(fg, out rc)) return false;
                Screen sc = Screen.FromHandle(fg);
                Rectangle b = sc.Bounds;
                // True fullscreen covers entire monitor bounds within 2px tolerance
                return (rc.Left <= b.Left + 2 && rc.Top <= b.Top + 2 &&
                        rc.Right >= b.Right - 2 && rc.Bottom >= b.Bottom - 2);
            }
            catch { return false; }
        }

        private void UpdateTargetRunway(double now)
        {
            if (now < _nextWindowScan) return;
            _nextWindowScan = now + 0.14;

            IntPtr fg = NativeMethods.GetForegroundWindow();
            if (IsForegroundFullscreen(fg) && _state != PetState.Dragging)
            {
                if (_isShowing) { _isShowing = false; NativeMethods.ShowWindow(Handle, NativeMethods.SW_HIDE); }
                return;
            }

            bool isAgyFg = IsAntigravityWindow(fg) && !NativeMethods.IsIconic(fg);
            bool useAgy = false;
            bool shouldShow = true;

            if (_patrolMode == PatrolMode.AntigravityOnly)
            {
                if (isAgyFg) useAgy = true;
                else shouldShow = false;
            }
            else if (_patrolMode == PatrolMode.TaskbarOnly)
            {
                useAgy = false;
            }
            else // SmartDual
            {
                useAgy = isAgyFg;
            }

            if (!shouldShow && _state != PetState.Dragging)
            {
                if (_isShowing) { _isShowing = false; NativeMethods.ShowWindow(Handle, NativeMethods.SW_HIDE); }
                return;
            }

            float newLeft, newRight, newGroundY;
            if (useAgy)
            {
                NativeMethods.RECT rc;
                if (!NativeMethods.GetWindowRect(fg, out rc)) return;
                try
                {
                    uint dpi = NativeMethods.GetDpiForWindow(fg);
                    _dpiScale = dpi > 0 ? dpi / 96.0f : 1.0f;
                }
                catch { _dpiScale = 1.0f; }

                int ww = rc.Right - rc.Left;
                int composerCenterX = rc.Left + (int)(ww * 0.525f) + (int)(_offsetX * _dpiScale);
                float span = Math.Min(640f * _dpiScale, Math.Max(300f * _dpiScale, ww * 0.44f));
                newLeft = composerCenterX - span / 2f;
                newRight = composerCenterX + span / 2f;
                newGroundY = rc.Bottom - 130f * _dpiScale + _offsetY * _dpiScale;
            }
            else
            {
                Screen sc = Screen.PrimaryScreen;
                Rectangle wa = sc.WorkingArea;
                try
                {
                    using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                    {
                        _dpiScale = g.DpiX > 0 ? g.DpiX / 96.0f : 1.0f;
                    }
                }
                catch { _dpiScale = 1.0f; }

                newLeft = wa.Left + 64f * _dpiScale;
                newRight = wa.Right - 64f * _dpiScale;
                newGroundY = wa.Bottom + _offsetY * _dpiScale;
            }

            // Detect surface transition (e.g. Antigravity <-> Taskbar)
            bool surfaceChanged = (useAgy != _lastSurfaceWasAgy);
            _lastSurfaceWasAgy = useAgy;
            _runwayLeft = newLeft;
            _runwayRight = newRight;
            _runwayGroundY = newGroundY;

            // Update compact floating window size around pet + bubble
            float petH = ActivePack.BaseLogicalHeight * _petScale;
            _winW = Math.Max(290, (int)Math.Round((petH * 1.48f) * _dpiScale));
            _winH = Math.Max(250, (int)Math.Round((petH + 114f) * _dpiScale));

            if (_state != PetState.Dragging && _state != PetState.EdgePeek && _state != PetState.Falling)
            {
                if (_worldX < _runwayLeft || _worldX > _runwayRight)
                {
                    _worldX = Math.Max(_runwayLeft, Math.Min(_runwayRight, _worldX));
                    PickNextRun();
                }

                if (surfaceChanged && _worldY < _runwayGroundY - 25f * _dpiScale)
                {
                    // Drop gracefully with gravity from composer onto taskbar!
                    _state = PetState.Falling;
                    _vy = 0f;
                    _vx = 0f;
                }
                else
                {
                    _worldY = _runwayGroundY;
                }
            }

            if (!_isShowing)
            {
                _isShowing = true;
                NativeMethods.ShowWindow(Handle, NativeMethods.SW_SHOWNOACTIVATE);
            }
        }

        private void PollAntigravityState(double now)
        {
            if (now < _nextStatePoll) return;
            _nextStatePoll = now + 0.4;
            try
            {
                if (!File.Exists(_stateJsonPath)) return;
                DateTime wt = File.GetLastWriteTimeUtc(_stateJsonPath);
                if (wt <= _lastStateWriteUtc) return;
                _lastStateWriteUtc = wt;

                string raw = File.ReadAllText(_stateJsonPath, Encoding.UTF8);
                Match mText = Regex.Match(raw, "\"text\"\\s*:\\s*\"([^\"]*)\"");
                Match mEvt = Regex.Match(raw, "\"event\"\\s*:\\s*\"([^\"]+)\"");
                Match mBusy = Regex.Match(raw, "\"busy\"\\s*:\\s*(true|false)");

                string evt = mEvt.Success ? mEvt.Groups[1].Value : "";
                string text = mText.Success ? Regex.Unescape(mText.Groups[1].Value) : "";
                bool isBusy = mBusy.Success ? (mBusy.Groups[1].Value == "true") : (evt != "stop");

                _agyBusy = isBusy;
                if (isBusy)
                {
                    _agyBusyUntil = now + 14.0;
                    _focusSitUntil = Math.Max(_focusSitUntil, now + 18.0);
                }
                else
                {
                    _agyBusyUntil = -100;
                }

                // Don't interrupt user dragging; respect silent throttle updates
                if (_state == PetState.Dragging || string.IsNullOrEmpty(text)) return;

                if (evt == "stop")
                {
                    ShowBubble(text, IsSymbolBubble(text) ? 2.2 : 3.2);
                    if (_state != PetState.Petting && _state != PetState.EdgePeek && _state != PetState.Falling)
                    {
                        SpawnHearts(1);
                    }
                }
                else if (now - _lastToolBubbleAt >= 28.0)
                {
                    _lastToolBubbleAt = now;
                    ShowAmbientBubble(text, IsSymbolBubble(text) ? 1.8 : 2.6);
                }
            }
            catch { }
        }

        private int GetRecentKeyCount(int windowMs)
        {
            int nowTick = Environment.TickCount;
            lock (_keyLock)
            {
                while (_keyTicks.Count > 0 && unchecked(nowTick - _keyTicks.Peek()) > Math.Max(6000, windowMs))
                {
                    _keyTicks.Dequeue();
                }
                int count = 0;
                foreach (int t in _keyTicks)
                {
                    if (unchecked(nowTick - t) <= windowMs) count++;
                }
                return count;
            }
        }

        private void CheckCursorBehaviors(double now, float dt)
        {
            if (_state == PetState.Dragging || _state == PetState.Falling || _state == PetState.EdgePeek)
            {
                _lookDelayTimer = 0;
                _hoverPatSwings = 0;
                return;
            }
            if (_lookCooldown > 0) _lookCooldown -= dt;
            if (_hoverPatCooldown > 0) _hoverPatCooldown -= dt;

            if (now < _nextCursorCheck) return;
            _nextCursorCheck = now + 0.08;

            Point cur = Cursor.Position;
            float petH = ActivePack.BaseLogicalHeight * _petScale * _dpiScale;
            float centerX = _worldX;
            float centerY = _worldY - petH * 0.5f;
            float distX = cur.X - centerX;
            float distY = cur.Y - centerY;
            float dist = (float)Math.Sqrt(distX * distX + distY * distY);

            // Hover-pat detection over upper head area (no click required)
            bool inHeadZone = Math.Abs(distX) <= 44f * _dpiScale
                           && cur.Y >= _worldY - petH * 1.05f
                           && cur.Y <= _worldY - petH * 0.58f;
            if (inHeadZone && _hoverPatCooldown <= 0)
            {
                if (_hoverPatLastX != -9999)
                {
                    int dx = cur.X - _hoverPatLastX;
                    if (Math.Abs(dx) >= 5)
                    {
                        int dir = dx > 0 ? 1 : -1;
                        if (_hoverPatDir != 0 && dir != _hoverPatDir)
                        {
                            if (now - _hoverPatLastSwingAt > 1.2) _hoverPatSwings = 1;
                            else _hoverPatSwings++;
                            _hoverPatLastSwingAt = now;
                            if (_hoverPatSwings >= 3)
                            {
                                _hoverPatSwings = 0;
                                _hoverPatCooldown = 6.0;
                                TriggerHeadpat();
                            }
                        }
                        _hoverPatDir = dir;
                    }
                }
                _hoverPatLastX = cur.X;
            }
            else if (!inHeadZone)
            {
                _hoverPatLastX = -9999;
                _hoverPatDir = 0;
                if (now - _hoverPatLastSwingAt > 1.2) _hoverPatSwings = 0;
            }

            // Curious gaze toward nearby cursor (delayed, natural, not staring)
            bool isSleeping = (_skin == PetSkin.Chibi && _state == PetState.IdleC);
            bool isIdleLookable = (_state == PetState.IdleA || _state == PetState.IdleB || (_skin == PetSkin.Tall && _state == PetState.IdleC));
            if (isIdleLookable && !isSleeping && _lookCooldown <= 0 && dist <= 180f * _dpiScale && Math.Abs(distX) >= 34f * _dpiScale)
            {
                float wantFacing = distX > 0 ? 1f : -1f;
                if (wantFacing != _facing)
                {
                    if (_lookPendingFacing != wantFacing)
                    {
                        _lookPendingFacing = wantFacing;
                        _lookDelayTimer = 0.25;
                    }
                    else
                    {
                        _lookDelayTimer -= 0.08;
                        if (_lookDelayTimer <= 0)
                        {
                            _facing = wantFacing;
                            _lookPendingFacing = 0f;
                            _lookCooldown = 3.5;
                        }
                    }
                }
                else
                {
                    _lookPendingFacing = 0f;
                    _lookDelayTimer = 0;
                }
            }
            else
            {
                _lookPendingFacing = 0f;
                _lookDelayTimer = 0;
            }
        }

        private void EnterFocusSit()
        {
            PetState sitState = _skin == PetSkin.Tall ? PetState.IdleC : PetState.IdleB;
            if (_state != sitState && _state != PetState.Petting)
            {
                _state = sitState;
                _moveVelX = 0f;
                _turnPauseTimer = 0;
            }
            _stateTimer = Math.Max(_stateTimer, 3.0);
        }

        private void OnTick(object sender, EventArgs e)
        {
            try
            {
                double now = _clock.Elapsed.TotalSeconds;
                float dt = (float)(now - _lastTime);
                _lastTime = now;
                if (dt > 0.08f) dt = 0.08f;

                if (_ambientBubbleCooldown > 0) _ambientBubbleCooldown = Math.Max(0, _ambientBubbleCooldown - dt);
                if (_dizzyTimer > 0) _dizzyTimer = Math.Max(0, _dizzyTimer - dt);
                if (_dragShakeEnergy > 0) _dragShakeEnergy = Math.Max(0, _dragShakeEnergy - dt * 1.15f);

                UpdateTargetRunway(now);
                PollAntigravityState(now);
                if (!_isShowing) return;

                // Occasional relaxed care / late-night reminder (35~50 min random)
                if (_careBubble && now >= _nextCareBubbleAt && _state != PetState.Dragging)
                {
                    _nextCareBubbleAt = now + 2100 + _rng.Next(0, 900);
                    string[] pool = IsLateNight() ? _nightCareLines : _careLines;
                    ShowAmbientBubble(pool[_rng.Next(pool.Length)], 4.0);
                }

                // Focus companion mode: stay quietly seated when user is typing or Antigravity is busy
                int keys6s = _typingReact ? GetRecentKeyCount(6000) : 0;
                bool activeTyping = keys6s >= 6;
                if (activeTyping) _focusSitUntil = Math.Max(_focusSitUntil, now + 18.0);
                bool agyActive = _agyBusy && now < _agyBusyUntil;
                bool inFocusMode = (now < _focusSitUntil) || agyActive;

                if (inFocusMode && _state != PetState.Dragging && _state != PetState.Falling && _state != PetState.EdgePeek && _state != PetState.Petting)
                {
                    if (_state == PetState.Running || (_skin == PetSkin.Tall && _state != PetState.IdleC) || (_skin == PetSkin.Chibi && _state != PetState.IdleB))
                    {
                        EnterFocusSit();
                    }
                    if ((activeTyping || agyActive) && now - _lastFocusNoteAt >= 26.0)
                    {
                        _lastFocusNoteAt = now;
                        if (_rng.NextDouble() < 0.35)
                        {
                            string line = activeTyping ? _typingLines[_rng.Next(_typingLines.Length)] : "♪";
                            ShowAmbientBubble(line, IsSymbolBubble(line) ? 1.6 : 2.4);
                        }
                    }
                }

                // Subtle typing rhythm bounce (zero keylogging!)
                if (_typingReact && _state != PetState.Dragging && _state != PetState.Falling && _state != PetState.EdgePeek)
                {
                    _typingJumpCooldown -= dt;
                    _typingBubbleCooldown -= dt;
                    int kps = GetKeysPerSecond();
                    if (kps >= 3 && _typingJumpCooldown <= 0)
                    {
                        _typingJumpCooldown = 0.34;
                        _landingSquash = 0.045f;
                        if (kps >= 6 && _typingBubbleCooldown <= 0)
                        {
                            _typingBubbleCooldown = 32.0;
                            string line = _typingLines[_rng.Next(_typingLines.Length)];
                            ShowAmbientBubble(line, IsSymbolBubble(line) ? 1.6 : 2.4);
                        }
                    }
                }

                CheckCursorBehaviors(now, dt);
                StepAnimation(dt, inFocusMode);
                RenderAndPosition();
            }
            catch (Exception ex)
            {
                LogError("OnTick", ex);
            }
        }

        private void PickNextRun()
        {
            float span = Math.Max(90f, _runwayRight - _runwayLeft);
            float candidate = _runwayLeft + (float)_rng.NextDouble() * span;
            if (Math.Abs(candidate - _worldX) < span * 0.22f)
            {
                candidate = _worldX < (_runwayLeft + _runwayRight) * 0.5f
                    ? _runwayLeft + span * (0.65f + (float)_rng.NextDouble() * 0.30f)
                    : _runwayLeft + span * (0.05f + (float)_rng.NextDouble() * 0.30f);
            }
            _targetX = Math.Max(_runwayLeft, Math.Min(_runwayRight, candidate));
            float nextFacing = _targetX >= _worldX ? 1f : -1f;
            if (nextFacing != _facing)
            {
                // Natural brief pause before turning around
                _turnPauseTimer = 0.18 + _rng.NextDouble() * 0.14;
                _facing = nextFacing;
            }
            float nightFactor = IsLateNight() ? 0.80f : 1.0f;
            _speed = (_skin == PetSkin.Tall
                ? (92f + (float)_rng.NextDouble() * 44f)
                : (82f + (float)_rng.NextDouble() * 40f)) * _dpiScale * nightFactor;
            _moveVelX = 0f;
            _state = PetState.Running;
            _stateTimer = (IsLateNight() ? 2.0 : 2.6) + _rng.NextDouble() * 2.8;
        }

        private void PickNextIdle()
        {
            _moveVelX = 0f;
            double roll = _rng.NextDouble();
            bool night = IsLateNight();
            if (night)
            {
                // Late night: ~65% sit/doze
                if (roll < 0.65)
                {
                    _state = PetState.IdleC;
                    _stateTimer = _skin == PetSkin.Tall ? (4.0 + _rng.NextDouble() * 3.0) : (5.5 + _rng.NextDouble() * 4.0);
                    _sleepZTimer = 0.25;
                }
                else if (roll < 0.85)
                {
                    _state = PetState.IdleB;
                    _stateTimer = 2.6 + _rng.NextDouble() * 2.0;
                }
                else
                {
                    _state = PetState.IdleA;
                    _stateTimer = 2.0 + _rng.NextDouble() * 1.6;
                }
                return;
            }

            if (roll < 0.34)
            {
                _state = PetState.IdleA;
                _stateTimer = _skin == PetSkin.Tall ? (2.2 + _rng.NextDouble() * 1.8) : (1.8 + _rng.NextDouble() * 1.3);
            }
            else if (roll < 0.68)
            {
                _state = PetState.IdleB;
                _stateTimer = _skin == PetSkin.Tall ? (2.2 + _rng.NextDouble() * 1.8) : (2.6 + _rng.NextDouble() * 2.0);
            }
            else
            {
                _state = PetState.IdleC;
                _stateTimer = _skin == PetSkin.Tall ? (2.8 + _rng.NextDouble() * 2.4) : (3.8 + _rng.NextDouble() * 2.4);
                _sleepZTimer = 0.25;
            }
        }

        private void StepAnimation(float dt, bool inFocusMode)
        {
            _breathPhase += dt * 1.0; // Natural ~3.5s breath cycle in Render
            if (_bubbleRemaining > 0) _bubbleRemaining = Math.Max(0, _bubbleRemaining - dt);
            if (_landingSquash > 0) _landingSquash = Math.Max(0, _landingSquash - dt * 0.45f);

            if (_state == PetState.Dragging)
            {
                _tiltAngle += (0f - _tiltAngle) * Math.Min(1f, dt * 4f);
            }
            else if (_state == PetState.Falling)
            {
                _vy += 1950f * _dpiScale * dt;
                _worldY += _vy * dt;
                _worldX += _vx * dt;
                _vx *= (float)Math.Pow(0.18, dt);
                _tiltAngle += (0f - _tiltAngle) * Math.Min(1f, dt * 8f);

                // Clamp inside active screen bounds horizontally
                Screen sc = Screen.FromPoint(new Point((int)_worldX, (int)_worldY));
                _worldX = Math.Max(sc.WorkingArea.Left + 40f * _dpiScale,
                                   Math.Min(sc.WorkingArea.Right - 40f * _dpiScale, _worldX));

                if (_worldY >= _runwayGroundY)
                {
                    _worldY = _runwayGroundY;
                    if (_vy > 280f * _dpiScale)
                    {
                        _landingSquash = 0.13f;
                        SpawnStarDust(1 + _rng.Next(0, 2)); // Faint 1~2 sparkles on landing
                        if (_pendingDropHeight > 120f * _dpiScale && _rng.NextDouble() < 0.45)
                        {
                            ShowBubble(_landLines[_rng.Next(_landLines.Length)], 1.8);
                        }
                    }
                    _pendingDropHeight = 0f;
                    _vy = 0f;
                    _vx = 0f;
                    _tiltAngle = 0f;
                    PickNextIdle();
                }
            }
            else if (_state == PetState.Petting)
            {
                _stateTimer -= dt;
                _tiltAngle = (float)Math.Sin(_breathPhase * 7.5) * 3.0f;
                if (_stateTimer <= 0)
                {
                    _tiltAngle = 0f;
                    PickNextIdle();
                }
            }
            else if (_state == PetState.EdgePeek)
            {
                // Stay peeking comfortably until user clicks or drags her out
                _tiltAngle = _edgePeekSide < 0 ? 14f : -14f;
            }
            else if (!_paused)
            {
                if (_dizzyTimer > 0)
                {
                    _tiltAngle = (float)Math.Sin(_breathPhase * 12.0) * 5.0f;
                }
                _stateTimer -= dt;

                if (_state == PetState.Running)
                {
                    if (_turnPauseTimer > 0)
                    {
                        _turnPauseTimer -= dt;
                        _moveVelX *= (float)Math.Pow(0.02, dt);
                        _tiltAngle += (0f - _tiltAngle) * Math.Min(1f, dt * 10f);
                    }
                    else
                    {
                        float dx = _targetX - _worldX;
                        float absDx = Math.Abs(dx);
                        float dir = dx >= 0 ? 1f : -1f;
                        _facing = dir;

                        // Smooth ease-out braking within 55px of target
                        float brakeRadius = 55f * _dpiScale;
                        float targetSpeed = absDx < brakeRadius
                            ? _speed * Math.Max(0.22f, absDx / brakeRadius)
                            : _speed;
                        float desiredVel = dir * targetSpeed;

                        // Smooth start acceleration (~0.25s) and gentle deceleration
                        float accelRate = Math.Min(1f, dt * 4.8f);
                        _moveVelX += (desiredVel - _moveVelX) * accelRate;

                        float step = _moveVelX * dt;
                        float speedRatio = _speed > 1f ? Math.Min(1f, Math.Abs(_moveVelX) / _speed) : 0f;

                        // Subtle forward lean while moving, gentle settle when braking
                        float targetLean = (_dizzyTimer > 0)
                            ? (float)Math.Sin(_breathPhase * 12.0) * 5.0f
                            : (dir * speedRatio * (absDx < brakeRadius ? 0.6f : 2.1f));
                        _tiltAngle += (targetLean - _tiltAngle) * Math.Min(1f, dt * 9f);

                        _runAnimTime += dt * (0.65 + 0.45 * speedRatio);
                        if (_runAnimTime >= 0.135)
                        {
                            _runAnimTime -= 0.135;
                            int prevIdx = _runSeq[_runCycleIdx];
                            _runCycleIdx = (_runCycleIdx + 1) % _runSeq.Length;
                            // Occasional faint sparkle only at peak hop
                            if (_runSeq[_runCycleIdx] == 1 && prevIdx != 1 && _rng.NextDouble() < 0.22)
                            {
                                SpawnStarDust(1);
                            }
                        }

                        if (absDx <= Math.Max(2.5f * _dpiScale, Math.Abs(step)))
                        {
                            _worldX = _targetX;
                            _moveVelX = 0f;
                            PickNextIdle();
                        }
                        else
                        {
                            _worldX += step;
                            if (_stateTimer <= 0) PickNextIdle();
                        }
                    }
                }
                else
                {
                    if (_dizzyTimer <= 0)
                    {
                        _tiltAngle += (0f - _tiltAngle) * Math.Min(1f, dt * 10f);
                    }
                    if (_skin == PetSkin.Chibi && _state == PetState.IdleC)
                    {
                        _sleepZTimer -= dt;
                        if (_sleepZTimer <= 0)
                        {
                            _sleepZTimer = 1.05;
                            _sleepZs.Add(new SleepZ
                            {
                                X = 26f * _dpiScale + (float)_rng.NextDouble() * 10f * _dpiScale,
                                Y = -(92f * _petScale) * _dpiScale,
                                Life = 0,
                                MaxLife = 2.0f,
                                Size = 11.5f * _dpiScale
                            });
                        }
                    }

                    if (!inFocusMode && _stateTimer <= 0) PickNextRun();
                }
            }

            // Update particles
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                StarDust p = _particles[i];
                p.Life += dt;
                if (p.Life >= p.MaxLife) { _particles.RemoveAt(i); continue; }
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
                _particles[i] = p;
            }

            for (int i = _hearts.Count - 1; i >= 0; i--)
            {
                HeartParticle h = _hearts[i];
                h.Life += dt;
                if (h.Life >= h.MaxLife) { _hearts.RemoveAt(i); continue; }
                h.X += h.Vx * dt;
                h.Y += h.Vy * dt;
                _hearts[i] = h;
            }

            for (int i = _sleepZs.Count - 1; i >= 0; i--)
            {
                SleepZ z = _sleepZs[i];
                z.Life += dt;
                if (z.Life >= z.MaxLife) { _sleepZs.RemoveAt(i); continue; }
                z.X += 10f * dt * _dpiScale;
                z.Y -= 22f * dt * _dpiScale;
                _sleepZs[i] = z;
            }
        }

        private Bitmap GetActiveSprite()
        {
            SkinPack pack = ActivePack;
            switch (_state)
            {
                case PetState.Running:
                    int frame = _runSeq[_runCycleIdx];
                    return _facing >= 0 ? pack.RunRight[frame] : pack.RunLeft[frame];
                case PetState.IdleA:
                    return _facing >= 0 ? pack.IdleARight : pack.IdleALeft;
                case PetState.IdleB:
                    return _facing >= 0 ? pack.IdleBRight : pack.IdleBLeft;
                case PetState.IdleC:
                    return _facing >= 0 ? pack.IdleCRight : pack.IdleCLeft;
                case PetState.Petting:
                    return _facing >= 0 ? pack.PetRight : pack.PetLeft;
                case PetState.Dragging:
                case PetState.Falling:
                    return _facing >= 0 ? pack.DragRight : pack.DragLeft;
                case PetState.EdgePeek:
                    return _edgePeekSide < 0 ? pack.IdleARight : pack.IdleALeft;
                default:
                    return pack.RunRight[0];
            }
        }

        private GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void DrawHeart(Graphics g, float cx, float cy, float size, Color color)
        {
            using (GraphicsPath hp = new GraphicsPath())
            {
                float s = size * 0.5f;
                hp.AddBezier(cx, cy + s * 0.8f, cx - s * 1.4f, cy - s * 0.1f, cx - s * 0.8f, cy - s * 1.1f, cx, cy - s * 0.35f);
                hp.AddBezier(cx, cy - s * 0.35f, cx + s * 0.8f, cy - s * 1.1f, cx + s * 1.4f, cy - s * 0.1f, cx, cy + s * 0.8f);
                using (SolidBrush b = new SolidBrush(color))
                {
                    g.FillPath(b, hp);
                }
            }
        }

        private void RenderAndPosition()
        {
            if (_winW <= 0 || _winH <= 0) return;

            float localFeetX = _winW / 2f;
            float localFeetY = _winH - 14f * _dpiScale;

            _winX = (int)Math.Round(_worldX - localFeetX);
            _winY = (int)Math.Round(_worldY - localFeetY);

            using (Bitmap bmp = new Bitmap(_winW, _winH, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                Bitmap sp = GetActiveSprite();
                float drawScale = 0.5f * _petScale * _dpiScale;
                float rawW = sp.Width * drawScale;
                float rawH = sp.Height * drawScale;

                // Subtle squash/stretch on landing + feet-anchored gentle breathing (no floating!)
                float sx = 1f + _landingSquash * 0.65f;
                float sy = 1f - _landingSquash * 0.85f;
                float yOffset = 0f;
                if (_state == PetState.Running && !_paused)
                {
                    int idx = _runSeq[_runCycleIdx];
                    float hop = _skin == PetSkin.Tall ? -7.5f : -6f;
                    yOffset = (_turnPauseTimer > 0 ? 0f : (idx == 1 ? hop : -1f)) * _dpiScale * _petScale;
                }
                else if (_state == PetState.IdleA || _state == PetState.IdleB || _state == PetState.IdleC || _state == PetState.Petting)
                {
                    // Natural ~3.5s breath anchored strictly at feet
                    float breath = (float)Math.Sin(_breathPhase * 1.8);
                    sy *= (1f + 0.015f * breath);
                    sx *= (1f - 0.006f * breath);
                }

                float drawW = rawW * sx;
                float drawH = rawH * sy;

                // Soft neutral-gray radial ground contact shadow (fades with height)
                if (_state != PetState.Dragging && _state != PetState.EdgePeek)
                {
                    float airHeight = Math.Max(0f, _runwayGroundY - _worldY);
                    float airFade = Math.Max(0f, 1f - airHeight / (150f * _dpiScale));
                    if (airFade > 0.04f)
                    {
                        bool isSitting = (_skin == PetSkin.Tall && _state == PetState.IdleC)
                                      || (_skin == PetSkin.Chibi && (_state == PetState.IdleB || _state == PetState.IdleC));
                        float baseShadowW = _skin == PetSkin.Tall ? (isSitting ? 94f : 62f) : (isSitting ? 84f : 68f);
                        float hopShrink = 1f + Math.Min(0f, yOffset) / (48f * _dpiScale * _petScale);
                        float shadowW = Math.Max(26f, baseShadowW * _petScale * _dpiScale * Math.Max(0.72f, hopShrink) * (0.75f + 0.25f * airFade));
                        float shadowH = Math.Max(6f, 10.5f * _petScale * _dpiScale * (0.8f + 0.2f * airFade));
                        RectangleF shRect = new RectangleF(localFeetX - shadowW / 2f, localFeetY - shadowH / 2f, shadowW, shadowH);
                        using (GraphicsPath shPath = new GraphicsPath())
                        {
                            shPath.AddEllipse(shRect);
                            using (PathGradientBrush pgb = new PathGradientBrush(shPath))
                            {
                                int centerAlpha = Math.Max(0, Math.Min(64, (int)(62 * airFade * Math.Max(0.55f, hopShrink))));
                                pgb.CenterColor = Color.FromArgb(centerAlpha, 18, 20, 28);
                                pgb.SurroundColors = new Color[] { Color.FromArgb(0, 18, 20, 28) };
                                g.FillPath(pgb, shPath);
                            }
                        }
                    }
                }

                // Draw faint starlight dust sparkles (convert world coords into local overlay coords)
                foreach (StarDust p in _particles)
                {
                    float lx = p.X - _winX;
                    float ly = p.Y - _winY;
                    if (lx < -20 || lx > _winW + 20 || ly < -20 || ly > _winH + 20) continue;
                    float t = 1f - (p.Life / p.MaxLife);
                    int a = Math.Max(0, Math.Min(255, (int)(p.Color.A * t)));
                    float r = p.Size * (0.45f + 0.55f * t);
                    using (SolidBrush pb = new SolidBrush(Color.FromArgb(a, p.Color.R, p.Color.G, p.Color.B)))
                    {
                        g.FillEllipse(pb, lx - r * 0.25f, ly - r, r * 0.5f, r * 2f);
                        g.FillEllipse(pb, lx - r, ly - r * 0.25f, r * 2f, r * 0.5f);
                    }
                    using (SolidBrush cb = new SolidBrush(Color.FromArgb(a, 255, 255, 255)))
                    {
                        g.FillEllipse(cb, lx - r * 0.20f, ly - r * 0.20f, r * 0.40f, r * 0.40f);
                    }
                }

                // Draw Hakimi sprite with optional pendulum tilt when dragged / patted / turning
                GraphicsState gs = g.Save();
                float pivotX = localFeetX;
                float pivotY = _state == PetState.Dragging ? (localFeetY - drawH * 0.85f) : localFeetY;
                g.TranslateTransform(pivotX, pivotY);
                if (Math.Abs(_tiltAngle) > 0.1f) g.RotateTransform(_tiltAngle);
                g.TranslateTransform(-pivotX, -pivotY);
                if (_artStyle == ArtStyle.Pixel)
                {
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                }
                g.DrawImage(sp, new RectangleF(localFeetX - drawW / 2f, localFeetY - drawH + yOffset, drawW, drawH));
                if (_artStyle == ArtStyle.Pixel)
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                }
                g.Restore(gs);

                // Draw lightweight spinning dizzy halo when shaken
                if (_dizzyTimer > 0)
                {
                    float dizzyFade = Math.Min(1f, _dizzyTimer / 0.5f);
                    int da = (int)(185 * dizzyFade);
                    float hx = localFeetX;
                    float hy = localFeetY - drawH + yOffset - 8f * _dpiScale;
                    float rx = 20f * _dpiScale * _petScale;
                    float ry = 5.5f * _dpiScale * _petScale;
                    using (Pen dp = new Pen(Color.FromArgb(da, 120, 125, 145), Math.Max(1.2f, 1.5f * _dpiScale)))
                    {
                        g.DrawEllipse(dp, hx - rx, hy - ry, rx * 2f, ry * 2f);
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        double ang = _breathPhase * 7.0 + k * Math.PI;
                        float dxDot = hx + (float)Math.Cos(ang) * rx;
                        float dyDot = hy + (float)Math.Sin(ang) * ry;
                        float dotR = 3.2f * _dpiScale;
                        using (SolidBrush db = new SolidBrush(Color.FromArgb(da, 250, 204, 21)))
                        {
                            g.FillEllipse(db, dxDot - dotR, dyDot - dotR, dotR * 2f, dotR * 2f);
                        }
                    }
                }

                // Draw floating heart particles
                foreach (HeartParticle h in _hearts)
                {
                    float t = 1f - (h.Life / h.MaxLife);
                    int a = Math.Max(0, Math.Min(255, (int)(h.Color.A * t)));
                    DrawHeart(g, localFeetX + h.X, localFeetY + h.Y, h.Size * (0.75f + 0.35f * (1f - t)),
                              Color.FromArgb(a, h.Color.R, h.Color.G, h.Color.B));
                }

                // Draw Chibi sleeping z bubbles
                foreach (SleepZ z in _sleepZs)
                {
                    float t = z.Life / z.MaxLife;
                    float alphaWave = t < 0.25f ? (t / 0.25f) : (1f - (t - 0.25f) / 0.75f);
                    int a = Math.Max(0, Math.Min(195, (int)(alphaWave * 190)));
                    float fontSize = z.Size * (0.75f + t * 0.50f);
                    using (Font f = new Font("Segoe UI", Math.Max(7f, fontSize), FontStyle.Bold, GraphicsUnit.Pixel))
                    using (SolidBrush zb = new SolidBrush(Color.FromArgb(a, 148, 163, 184)))
                    {
                        g.DrawString("z", f, zb, localFeetX + z.X, localFeetY + z.Y);
                    }
                }

                // Draw clean Apple-style light frosted speech bubble / mini comic pill
                if (_bubbleRemaining > 0 && !string.IsNullOrEmpty(_bubbleText))
                {
                    double elapsed = _bubbleTotal - _bubbleRemaining;
                    float fade = 1f;
                    if (_bubbleRemaining < 0.35) fade = (float)(_bubbleRemaining / 0.35);
                    else if (elapsed < 0.14) fade = (float)(elapsed / 0.14);

                    // Pop-in ease scale (0.86 -> 1.0 over 0.16s)
                    float popScale = 1f;
                    if (elapsed < 0.16)
                    {
                        float p = (float)(elapsed / 0.16);
                        float ease = 1f - (1f - p) * (1f - p);
                        popScale = 0.86f + 0.14f * ease;
                    }

                    bool isMini = IsSymbolBubble(_bubbleText);
                    int shA = (int)(26 * fade);
                    int bgA = (int)(242 * fade);
                    int bdA = (int)(28 * fade);
                    int txA = (int)(232 * fade);

                    float fontPx = (isMini ? 13f : 12f) * _dpiScale;
                    using (Font bf = new Font("Microsoft YaHei UI", fontPx, isMini ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
                    {
                        SizeF ts = g.MeasureString(_bubbleText, bf);
                        float padX = (isMini ? 8f : 12f) * _dpiScale;
                        float padY = (isMini ? 4f : 5.5f) * _dpiScale;
                        float bw = Math.Min(_winW - 14f * _dpiScale, Math.Max((isMini ? 26f : 44f) * _dpiScale, ts.Width + padX * 2f));
                        float bh = Math.Max(22f * _dpiScale, ts.Height + padY * 2f);
                        float bx = Math.Max(7f * _dpiScale, Math.Min(_winW - bw - 7f * _dpiScale, localFeetX - bw / 2f));
                        float by = Math.Max(6f * _dpiScale, localFeetY - drawH + yOffset - bh - (_dizzyTimer > 0 ? 22f : 11f) * _dpiScale);

                        float bCx = bx + bw / 2f;
                        float bCy = by + bh;
                        GraphicsState bgs = g.Save();
                        g.TranslateTransform(bCx, bCy);
                        g.ScaleTransform(popScale, popScale);
                        g.TranslateTransform(-bCx, -bCy);

                        float radius = isMini ? (bh / 2f) : (12f * _dpiScale);
                        RectangleF rect = new RectangleF(bx, by, bw, bh);
                        RectangleF shadowRect = new RectangleF(bx, by + 2f * _dpiScale, bw, bh);

                        using (GraphicsPath shPath = RoundedRect(shadowRect, radius))
                        using (SolidBrush shb = new SolidBrush(Color.FromArgb(shA, 0, 0, 0)))
                        {
                            g.FillPath(shb, shPath);
                        }

                        // Speech pointer triangle
                        float triX = Math.Max(bx + 12f * _dpiScale, Math.Min(bx + bw - 12f * _dpiScale, localFeetX));
                        float triW = 4.5f * _dpiScale;
                        float triH = 5.5f * _dpiScale;
                        PointF[] tri = new PointF[] {
                            new PointF(triX - triW, by + bh - 1f),
                            new PointF(triX + triW, by + bh - 1f),
                            new PointF(triX, by + bh + triH)
                        };

                        using (GraphicsPath path = RoundedRect(rect, radius))
                        using (SolidBrush bg = new SolidBrush(Color.FromArgb(bgA, 255, 255, 255)))
                        using (Pen pen = new Pen(Color.FromArgb(bdA, 0, 0, 0), Math.Max(1f, 1.0f * _dpiScale)))
                        {
                            g.FillPath(bg, path);
                            g.DrawPath(pen, path);
                            g.FillPolygon(bg, tri);
                            g.DrawLine(pen, tri[0], tri[2]);
                            g.DrawLine(pen, tri[1], tri[2]);
                        }

                        using (SolidBrush tb = new SolidBrush(Color.FromArgb(txA, 28, 28, 34)))
                        using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
                        {
                            g.DrawString(_bubbleText, bf, tb, rect, sf);
                        }

                        g.Restore(bgs);
                    }
                }

                PushBitmapToLayeredWindow(bmp);
            }
        }

        private void PushBitmapToLayeredWindow(Bitmap bmp)
        {
            IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
            IntPtr memDc = NativeMethods.CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;
            try
            {
                hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                oldBitmap = NativeMethods.SelectObject(memDc, hBitmap);

                NativeMethods.SIZE size = new NativeMethods.SIZE(_winW, _winH);
                NativeMethods.POINT ptSrc = new NativeMethods.POINT(0, 0);
                NativeMethods.POINT ptDst = new NativeMethods.POINT(_winX, _winY);
                NativeMethods.BLENDFUNCTION blend = new NativeMethods.BLENDFUNCTION();
                blend.BlendOp = NativeMethods.AC_SRC_OVER;
                blend.BlendFlags = 0;
                blend.SourceConstantAlpha = 255;
                blend.AlphaFormat = NativeMethods.AC_SRC_ALPHA;

                NativeMethods.UpdateLayeredWindow(Handle, screenDc, ref ptDst, ref size, memDc, ref ptSrc, 0, ref blend, NativeMethods.ULW_ALPHA);
            }
            finally
            {
                if (screenDc != IntPtr.Zero) NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
                if (hBitmap != IntPtr.Zero)
                {
                    NativeMethods.SelectObject(memDc, oldBitmap);
                    NativeMethods.DeleteObject(hBitmap);
                }
                if (memDc != IntPtr.Zero) NativeMethods.DeleteDC(memDc);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_kbHookId != IntPtr.Zero) { NativeMethods.UnhookWindowsHookEx(_kbHookId); _kbHookId = IntPtr.Zero; }
            if (_timer != null) { _timer.Stop(); _timer.Dispose(); }
            if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); }
            if (_tallPack != null) _tallPack.Dispose();
            if (_chibiPack != null) _chibiPack.Dispose();
            base.OnFormClosing(e);
        }
    }
}
