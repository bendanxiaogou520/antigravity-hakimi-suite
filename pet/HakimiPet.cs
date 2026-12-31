using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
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
                try
                {
                    using (EventWaitHandle ev = EventWaitHandle.OpenExisting("Local\\HakimiStarlightOpenPanel"))
                    {
                        ev.Set();
                    }
                }
                catch { }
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
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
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

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWCP_ROUND = 2;

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        public const int VK_ESCAPE = 0x1B;
        public const int VK_RBUTTON = 0x02;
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

    struct MusicNote
    {
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Life;
        public float MaxLife;
        public float Size;
        public string Glyph;
        public Color Color;
    }

    enum ToyKind
    {
        Fish,
        StarBall
    }

    class ToyProp
    {
        public ToyKind Kind;
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Rotation;
        public float Spin;
        public float Age;
        public int RalliesLeft;
        public bool Consumed;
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
        private HakimiControlPanel _panel;
        private EventWaitHandle _openPanelEvent;
        private DateTime _panelClosedAtUtc = DateTime.MinValue;
        private DateTime _lastTrayClickUtc = DateTime.MinValue;
        private Dictionary<ArtStyle, Bitmap> _styleThumbs = new Dictionary<ArtStyle, Bitmap>();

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
        private bool _musicReact = true;
        private bool _soundFx = false;
        private int _affinityXp = 0;

        // Interactive toys, music meter & enhanced reactions (v3.1)
        private PetPropsOverlay _propsOverlay;
        private SystemAudioMeter _audioMeter;
        private List<ToyProp> _toys = new List<ToyProp>();
        private List<MusicNote> _musicNotes = new List<MusicNote>();
        private bool _wandActive = false;
        private double _wandPounceCooldown = 0;
        private double _lastClickAt = -100;
        private float _trickTimer = 0f;
        private float _earTwitchTimer = 0f;
        private float _lastDragVy = 0f;
        private int _lastMouseY = 0;
        private int _groundBouncesLeft = 0;
        private double _lastTypingXpAt = -100;
        private double _nextAudioSampleAt = 0;
        private float _audioAvg = 0.01f;
        private float _musicActiveTimer = 0f;
        private float _musicQuietTimer = 0f;
        private double _musicBeatPhase = 0;
        private double _nextMusicNoteAt = 0;
        private bool _wasRightMouseDown = false;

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
        private readonly string[] _pokeEarLines = new string[] {
            "耳朵痒…",
            "别戳耳朵",
            "别捏脸啦",
            "喂…"
        };
        private readonly string[] _pokeBodyLines = new string[] {
            "干嘛呀",
            "在呢",
            "?"
        };
        private readonly string[] _trickLines = new string[] {
            "转个圈 ♪",
            "看我!",
            "嘿咻 ♪"
        };
        private readonly string[] _fishLines = new string[] {
            "真香 ♪",
            "咔嚓咔嚓",
            "还要!"
        };
        private readonly string[] _ballLines = new string[] {
            "接住!",
            "看招 ♪",
            "再来!"
        };
        private readonly string[] _throwLines = new string[] {
            "哇——!",
            "飞起来了",
            "好高…"
        };
        private static readonly int[] AffinityThresholds = new int[] {
            0, 40, 100, 190, 320, 500, 750, 1100, 1550, 2100
        };
        private static readonly string[] AffinityTitles = new string[] {
            "初次见面", "桌面邻居", "星光熟客", "贴心搭档", "默契拍档",
            "星海挚友", "专属猫娘", "心有灵犀", "星光契约", "满级羁绊"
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
            _propsOverlay = new PetPropsOverlay();
            _audioMeter = new SystemAudioMeter();
            InstallKeyboardHook();
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.SessionSwitch += OnSessionSwitch;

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
                if (_kbHookId != IntPtr.Zero)
                {
                    try { NativeMethods.UnhookWindowsHookEx(_kbHookId); } catch { }
                    _kbHookId = IntPtr.Zero;
                }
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
                        while (_keyTicks.Count > 0 && unchecked(nowTick - _keyTicks.Peek()) > 6000)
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
            return GetRecentKeyCount(1000);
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

        private static readonly int _cachedPid = ResolveCurrentPid();
        private static int ResolveCurrentPid()
        {
            using (Process p = Process.GetCurrentProcess()) return p.Id;
        }

        private void LoadConfig()
        {
            try
            {
                if (!File.Exists(_configPath)) return;
                foreach (string raw in File.ReadAllLines(_configPath, Encoding.UTF8))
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
                    else if (k == "offsetX" && int.TryParse(v, out iv)) _offsetX = Math.Max(-300, Math.Min(300, iv));
                    else if (k == "offsetY" && int.TryParse(v, out iv)) _offsetY = Math.Max(-200, Math.Min(200, iv));
                    else if (k == "petScale" && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out fv))
                        _petScale = Math.Max(0.6f, Math.Min(1.6f, fv));
                    else if (k == "clickThrough" && bool.TryParse(v, out bv)) _clickThrough = bv;
                    else if (k == "typingReact" && bool.TryParse(v, out bv)) _typingReact = bv;
                    else if (k == "careBubble" && bool.TryParse(v, out bv)) _careBubble = bv;
                    else if (k == "autoStart" && bool.TryParse(v, out bv)) _autoStart = bv;
                    else if (k == "musicReact" && bool.TryParse(v, out bv)) _musicReact = bv;
                    else if (k == "soundFx" && bool.TryParse(v, out bv)) _soundFx = bv;
                    else if (k == "affinityXp" && int.TryParse(v, out iv)) _affinityXp = Math.Max(0, iv);
                }
            }
            catch { }
        }

        private void SaveConfig()
        {
            string tmpPath = _configPath + "." + _cachedPid + ".tmp";
            string[] lines = new string[] {
                "skin=" + _skin,
                "artStyle=" + _artStyle,
                "patrolMode=" + _patrolMode,
                "offsetX=" + _offsetX,
                "offsetY=" + _offsetY,
                "petScale=" + _petScale.ToString("0.00", CultureInfo.InvariantCulture),
                "clickThrough=" + _clickThrough,
                "typingReact=" + _typingReact,
                "careBubble=" + _careBubble,
                "autoStart=" + _autoStart,
                "musicReact=" + _musicReact,
                "soundFx=" + _soundFx,
                "affinityXp=" + _affinityXp
            };
            Exception lastEx = null;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    File.WriteAllLines(tmpPath, lines, Encoding.UTF8);
                    if (File.Exists(_configPath))
                    {
                        File.Replace(tmpPath, _configPath, null);
                    }
                    else
                    {
                        File.Move(tmpPath, _configPath);
                    }
                    lastEx = null;
                    break;
                }
                catch (Exception ex)
                {
                    lastEx = ex;
                    Thread.Sleep(25 * (attempt + 1));
                }
                finally
                {
                    try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { }
                }
            }
            if (lastEx != null) LogError("SaveConfig", lastEx);
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            InvokeOnUiSafe(ClampToVisibleScreens);
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume)
            {
                InvokeOnUiSafe(HandleSystemWakeOrUnlock);
            }
        }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionUnlock || e.Reason == SessionSwitchReason.ConsoleConnect)
            {
                InvokeOnUiSafe(HandleSystemWakeOrUnlock);
            }
        }

        private void InvokeOnUiSafe(Action act)
        {
            try
            {
                if (IsDisposed) return;
                if (IsHandleCreated && InvokeRequired)
                {
                    BeginInvoke(act);
                }
                else
                {
                    act();
                }
            }
            catch { }
        }

        private void HandleSystemWakeOrUnlock()
        {
            try
            {
                InstallKeyboardHook();
                ClampToVisibleScreens();
                if (_isShowing && IsHandleCreated)
                {
                    NativeMethods.SetWindowPos(
                        Handle, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                        NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
                }
            }
            catch { }
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_DPICHANGED = 0x02E0;
            if (m.Msg == WM_DPICHANGED)
            {
                _nextWindowScan = 0;
            }
            base.WndProc(ref m);
        }

        private bool IsPointInAnyWorkingArea(float x, float y)
        {
            int px = (int)Math.Round(x);
            int py = (int)Math.Round(y);
            foreach (Screen s in Screen.AllScreens)
            {
                Rectangle wa = s.WorkingArea;
                if (px >= wa.Left && px <= wa.Right && py >= wa.Top && py <= wa.Bottom) return true;
            }
            return false;
        }

        private void ClampToVisibleScreens()
        {
            try
            {
                Screen sc = Screen.FromPoint(new Point((int)Math.Round(_worldX), (int)Math.Round(_worldY)));
                if (sc == null) sc = Screen.PrimaryScreen;
                Rectangle wa = sc.WorkingArea;
                try
                {
                    if (IsHandleCreated)
                    {
                        uint dpi = NativeMethods.GetDpiForWindow(Handle);
                        if (dpi > 0) _dpiScale = dpi / 96.0f;
                    }
                }
                catch { }
                if (_state == PetState.EdgePeek)
                {
                    _worldX = _edgePeekSide < 0 ? wa.Left + 26f * _dpiScale : wa.Right - 26f * _dpiScale;
                    _worldY = Math.Max(wa.Top + 60f * _dpiScale, Math.Min(wa.Bottom - 1f, _worldY));
                }
                else
                {
                    float marginX = 32f * _dpiScale;
                    _worldX = Math.Max(wa.Left + marginX, Math.Min(wa.Right - marginX, _worldX));
                    _worldY = Math.Max(wa.Top + 60f * _dpiScale, Math.Min(wa.Bottom - 1f, _worldY));
                    _targetX = Math.Max(wa.Left + marginX, Math.Min(wa.Right - marginX, _targetX));
                }
                _nextWindowScan = 0;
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

            if (_trayIcon != null) _trayIcon.Icon = ActivePack.TrayIcon ?? SystemIcons.Application;
            if (_panel != null && _panel.Visible) _panel.RefreshState();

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

        internal PetSkin CurrentSkin { get { return _skin; } }
        internal ArtStyle CurrentArtStyle { get { return _artStyle; } }
        internal PatrolMode CurrentPatrolMode { get { return _patrolMode; } }
        internal float CurrentScale { get { return _petScale; } }
        internal int CurrentOffsetX { get { return _offsetX; } }
        internal int CurrentOffsetY { get { return _offsetY; } }
        internal bool CurrentClickThrough { get { return _clickThrough; } }
        internal bool CurrentTypingReact { get { return _typingReact; } }
        internal bool CurrentCareBubble { get { return _careBubble; } }
        internal bool CurrentAutoStart { get { return _autoStart; } }
        internal bool CurrentPaused { get { return _paused; } }
        internal bool CurrentAgyBusy { get { return _agyBusy; } }
        internal bool CurrentMusicReact { get { return _musicReact; } }
        internal bool CurrentSoundFx { get { return _soundFx; } }
        internal bool CurrentWandActive { get { return _wandActive; } }

        internal void GetAffinityProgress(out int level, out string title, out int curInLevel, out int needInLevel)
        {
            level = 1;
            for (int i = 0; i < AffinityThresholds.Length; i++)
            {
                if (_affinityXp >= AffinityThresholds[i]) level = i + 1;
            }
            title = AffinityTitles[Math.Min(level - 1, AffinityTitles.Length - 1)];
            if (level >= AffinityThresholds.Length)
            {
                curInLevel = 100;
                needInLevel = 100;
            }
            else
            {
                int floorXp = AffinityThresholds[level - 1];
                int nextXp = AffinityThresholds[level];
                curInLevel = Math.Max(0, _affinityXp - floorXp);
                needInLevel = Math.Max(1, nextXp - floorXp);
            }
        }

        private void AddAffinity(int delta)
        {
            if (delta <= 0) return;
            int oldLv, c1, n1;
            string t1;
            GetAffinityProgress(out oldLv, out t1, out c1, out n1);
            _affinityXp += delta;
            int newLv, c2, n2;
            string t2;
            GetAffinityProgress(out newLv, out t2, out c2, out n2);
            SaveConfig();
            if (_panel != null && _panel.Visible) _panel.RefreshState();
            if (newLv > oldLv)
            {
                SpawnHearts(4);
                SpawnStarDust(6);
                ShowBubble("升到 Lv." + newLv + " · " + t2 + " ♪", 3.4);
                if (_soundFx) SoftSynthSfx.PlayLevelUp();
            }
        }

        internal void ToggleWandFromPanel()
        {
            _wandActive = !_wandActive;
            if (_wandActive)
            {
                _paused = false;
                if (_panel != null && _panel.Visible) _panel.Hide();
                ShowBubble("逗猫棒!", 1.8);
                if (_soundFx) SoftSynthSfx.PlayPop();
            }
            else
            {
                ShowBubble("收起来啦", 1.5);
            }
            if (_panel != null && _panel.Visible) _panel.RefreshState();
        }

        internal void SpawnFishFromPanel()
        {
            if (_panel != null && _panel.Visible) _panel.Hide();
            _paused = false;
            _wandActive = false;
            float span = Math.Max(120f * _dpiScale, _runwayRight - _runwayLeft);
            float dir = (_worldX > (_runwayLeft + _runwayRight) * 0.5f) ? -1f : 1f;
            float dropX = Math.Max(_runwayLeft + 30f * _dpiScale,
                Math.Min(_runwayRight - 30f * _dpiScale, _worldX + dir * Math.Min(span * 0.42f, 260f * _dpiScale)));
            _toys.Add(new ToyProp
            {
                Kind = ToyKind.Fish,
                X = dropX,
                Y = Math.Max(60f * _dpiScale, _runwayGroundY - 260f * _dpiScale),
                Vx = dir * 45f * _dpiScale,
                Vy = -110f * _dpiScale,
                Rotation = -18f,
                Spin = dir * 180f,
                Age = 0f,
                RalliesLeft = 0
            });
            ShowBubble("小鱼干!", 1.8);
            if (_soundFx) SoftSynthSfx.PlayPop();
        }

        internal void SpawnBallFromPanel()
        {
            if (_panel != null && _panel.Visible) _panel.Hide();
            _paused = false;
            _wandActive = false;
            float dir = (_worldX > (_runwayLeft + _runwayRight) * 0.5f) ? -1f : 1f;
            float dropX = Math.Max(_runwayLeft + 30f * _dpiScale,
                Math.Min(_runwayRight - 30f * _dpiScale, _worldX + dir * 210f * _dpiScale));
            _toys.Add(new ToyProp
            {
                Kind = ToyKind.StarBall,
                X = dropX,
                Y = Math.Max(60f * _dpiScale, _runwayGroundY - 290f * _dpiScale),
                Vx = dir * (220f + (float)_rng.NextDouble() * 90f) * _dpiScale,
                Vy = -160f * _dpiScale,
                Rotation = 0f,
                Spin = dir * 260f,
                Age = 0f,
                RalliesLeft = 3
            });
            ShowBubble("星光球!", 1.8);
            if (_soundFx) SoftSynthSfx.PlayBounce();
        }

        internal void SetMusicReactFromPanel(bool val)
        {
            _musicReact = val;
            SaveConfig();
        }

        internal void SetSoundFxFromPanel(bool val)
        {
            _soundFx = val;
            SaveConfig();
            if (_soundFx) SoftSynthSfx.PlayPop();
        }

        internal Bitmap GetStyleThumbnail(ArtStyle style)
        {
            Bitmap cached;
            if (_styleThumbs.TryGetValue(style, out cached) && cached != null) return cached;

            try
            {
                string assetsDir = Path.Combine(_baseDir, "assets");
                string origChibi = Path.Combine(assetsDir, "chibi");
                string sub = GetStyleFolderName(style);
                string dir = string.IsNullOrEmpty(sub) ? origChibi : Path.Combine(assetsDir, sub, "chibi");
                string path = ResolveSpritePath(dir, origChibi, "idle_wave.png");
                if (!File.Exists(path)) return null;

                using (Bitmap src = new Bitmap(path))
                {
                    Bitmap thumb = new Bitmap(96, 96, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(thumb))
                    {
                        g.Clear(Color.Transparent);
                        if (style == ArtStyle.Pixel)
                        {
                            g.InterpolationMode = InterpolationMode.NearestNeighbor;
                            g.PixelOffsetMode = PixelOffsetMode.Half;
                        }
                        else
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.SmoothingMode = SmoothingMode.HighQuality;
                        }

                        // Crop upper portrait region neatly so Hakimi's face fills the thumbnail cleanly
                        int cropW = src.Width;
                        int cropH = Math.Min(src.Height, (int)(src.Width * 1.02f));
                        int sx = 0;
                        int sy = 0;
                        float scale = Math.Min(92f / cropW, 92f / cropH);
                        int dw = (int)Math.Round(cropW * scale);
                        int dh = (int)Math.Round(cropH * scale);
                        int dx = (96 - dw) / 2;
                        int dy = (96 - dh) / 2 + 2;
                        g.DrawImage(src, new Rectangle(dx, dy, dw, dh), new Rectangle(sx, sy, cropW, cropH), GraphicsUnit.Pixel);
                    }
                    _styleThumbs[style] = thumb;
                    return thumb;
                }
            }
            catch
            {
                return null;
            }
        }

        internal void ApplySkinFromPanel(PetSkin skin)
        {
            SwitchSkin(skin);
        }

        internal void ApplyArtStyleFromPanel(ArtStyle style)
        {
            SwitchArtStyle(style);
        }

        internal void ApplyPatrolModeFromPanel(PatrolMode mode)
        {
            SetPatrolMode(mode);
        }

        internal void ApplyTransformLive(float scale, int offX, int offY, bool persist)
        {
            _petScale = Math.Max(0.6f, Math.Min(1.6f, scale));
            _offsetX = Math.Max(-300, Math.Min(300, offX));
            _offsetY = Math.Max(-200, Math.Min(200, offY));
            _nextWindowScan = 0;
            if (persist) SaveConfig();
        }

        internal void ResetTransformFromPanel()
        {
            _petScale = 1.0f;
            _offsetX = 0;
            _offsetY = 0;
            _edgePeekSide = 0;
            SaveConfig();
            _nextWindowScan = 0;
            PickNextRun();
            ShowBubble("恢复默认啦", 1.8);
        }

        internal void SetClickThroughFromPanel(bool val)
        {
            _clickThrough = val;
            ApplyClickThroughStyle(_clickThrough);
            SaveConfig();
            ShowBubble(_clickThrough ? "穿透已开" : "恢复点击", 2.0);
        }

        internal void SetTypingReactFromPanel(bool val)
        {
            _typingReact = val;
            SaveConfig();
        }

        internal void SetCareBubbleFromPanel(bool val)
        {
            _careBubble = val;
            SaveConfig();
        }

        internal void SetPausedFromPanel(bool val)
        {
            _paused = val;
        }

        internal void SetAutoStartFromPanel(bool val)
        {
            _autoStart = val;
            ApplyAutoStartRegistry(_autoStart);
            SaveConfig();
        }

        internal void RequestExitFromPanel()
        {
            if (_panel != null) _panel.Hide();
            if (_trayIcon != null) _trayIcon.Visible = false;
            if (_timer != null) _timer.Stop();
            Close();
            Application.ExitThread();
        }

        internal void NotifyPanelHidden()
        {
            _panelClosedAtUtc = DateTime.UtcNow;
        }

        private void SwitchSkin(PetSkin nextSkin)
        {
            if (_skin == nextSkin) return;
            _skin = nextSkin;
            _sleepZs.Clear();
            _sleepZTimer = 0.25;
            if (_trayIcon != null)
            {
                _trayIcon.Icon = ActivePack.TrayIcon ?? SystemIcons.Application;
                _trayIcon.Text = _skin == PetSkin.Tall
                    ? "哈基米桌宠 · 少女立绘版（点开控制卡片 / 双击切Q版）"
                    : "哈基米桌宠 · Q版萌妹版（点开控制卡片 / 双击切少女版）";
            }
            if (_panel != null && _panel.Visible) _panel.RefreshState();
            ShowBubble(_skin == PetSkin.Tall ? "换少女版啦" : "换 Q 版啦", 2.0);
            SaveConfig();
            _nextWindowScan = 0;
        }

        private void SetPatrolMode(PatrolMode mode)
        {
            _patrolMode = mode;
            if (_panel != null && _panel.Visible) _panel.RefreshState();
            SaveConfig();
            _nextWindowScan = 0;
            if (mode == PatrolMode.SmartDual) ShowBubble("双栖模式", 1.8);
            else if (mode == PatrolMode.TaskbarOnly) ShowBubble("去任务栏待着", 1.8);
            else ShowBubble("只留输入框", 1.8);
        }

        internal void ShowControlPanel(Point anchorScreen, bool fromTray)
        {
            if (_panel == null || _panel.IsDisposed)
            {
                _panel = new HakimiControlPanel(this);
            }

            if (_panel.Visible)
            {
                _panel.Hide();
                return;
            }

            // Avoid instant reopen when clicking tray icon while panel was just dismissed by Deactivate
            if (fromTray && (DateTime.UtcNow - _panelClosedAtUtc).TotalMilliseconds < 240)
            {
                return;
            }

            _panel.ShowNear(anchorScreen, fromTray);
        }

        private void InitTrayAndMenu()
        {
            try
            {
                _openPanelEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\HakimiStarlightOpenPanel");
            }
            catch { }

            _panel = new HakimiControlPanel(this);

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = ActivePack.TrayIcon ?? SystemIcons.Application;
            _trayIcon.Text = _skin == PetSkin.Tall
                ? "哈基米桌宠 · 少女立绘版（点开控制卡片 / 双击切Q版）"
                : "哈基米桌宠 · Q版萌妹版（点开控制卡片 / 双击切少女版）";
            _trayIcon.MouseUp += (s, e) =>
            {
                if (e.Button == MouseButtons.Right)
                {
                    ShowControlPanel(Cursor.Position, true);
                }
                else if (e.Button == MouseButtons.Left)
                {
                    DateTime nowUtc = DateTime.UtcNow;
                    if ((nowUtc - _lastTrayClickUtc).TotalMilliseconds <= SystemInformation.DoubleClickTime)
                    {
                        _lastTrayClickUtc = DateTime.MinValue;
                        if (_panel != null && _panel.Visible) _panel.Hide();
                        SwitchSkin(_skin == PetSkin.Tall ? PetSkin.Chibi : PetSkin.Tall);
                    }
                    else
                    {
                        _lastTrayClickUtc = nowUtc;
                        ShowControlPanel(Cursor.Position, true);
                    }
                }
            };
            _trayIcon.Visible = true;
        }

        // Mouse interactions directly on Hakimi's opaque pixels
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_clickThrough) return;

            if (e.Button == MouseButtons.Right)
            {
                ShowControlPanel(Cursor.Position, false);
                return;
            }

            if (e.Button == MouseButtons.Left)
            {
                _mouseDown = true;
                _isDragMoved = false;
                _mouseDownScreen = Cursor.Position;
                _lastMouseX = _mouseDownScreen.X;
                _lastMouseY = _mouseDownScreen.Y;
                _lastDragVy = 0f;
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
                float mvy = (float)((cur.Y - _lastMouseY) / dt);
                _lastMouseX = cur.X;
                _lastMouseY = cur.Y;
                _lastDragSample = now;

                _worldX = cur.X + _dragOffsetFromFeet.X;
                _worldY = cur.Y + _dragOffsetFromFeet.Y;

                // Soft pendulum swing based on drag speed
                float targetTilt = Math.Max(-18f, Math.Min(18f, -mvx * 0.022f));
                _tiltAngle += (targetTilt - _tiltAngle) * 0.35f;
                if (Math.Abs(mvx) > 40) _facing = mvx > 0 ? 1f : -1f;
                _vx = _vx * 0.35f + Math.Max(-850f * _dpiScale, Math.Min(850f * _dpiScale, mvx * 0.55f)) * 0.65f;
                _lastDragVy = _lastDragVy * 0.35f + Math.Max(-920f * _dpiScale, Math.Min(600f * _dpiScale, mvy * 0.55f)) * 0.65f;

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
                if (_state == PetState.EdgePeek)
                {
                    Screen sc = Screen.FromPoint(new Point((int)_worldX, (int)_worldY));
                    _worldX = _edgePeekSide < 0 ? sc.WorkingArea.Left + 120 * _dpiScale : sc.WorkingArea.Right - 120 * _dpiScale;
                    _facing = _edgePeekSide < 0 ? 1f : -1f;
                    _edgePeekSide = 0;
                    _state = PetState.Falling;
                    _vy = -180f * _dpiScale;
                    _groundBouncesLeft = 0;
                    ShowBubble("!", 1.3);
                    return;
                }

                double now = _clock.Elapsed.TotalSeconds;
                if (now - _lastClickAt <= 0.34)
                {
                    _lastClickAt = -100;
                    TriggerDoubleClickTrick();
                    return;
                }
                _lastClickAt = now;

                // Body-part aware interaction: headpat vs ear/cheek poke vs body poke
                Point cur = Cursor.Position;
                float petH = Math.Max(40f, ActivePack.BaseLogicalHeight * _petScale * _dpiScale);
                float relY = (_worldY - cur.Y) / petH;
                if (relY >= 0.72f)
                {
                    TriggerHeadpat();
                }
                else if (relY >= 0.50f)
                {
                    TriggerEarOrCheekPoke();
                }
                else
                {
                    TriggerBodyPoke();
                }
                return;
            }

            // Drag released: check screen edges for peek mode, else parabolic throw & gravity fall!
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
                bool isThrow = Math.Abs(_lastDragVy) > 190f * _dpiScale || Math.Abs(_vx) > 270f * _dpiScale;
                _vy = isThrow ? Math.Max(-780f * _dpiScale, Math.Min(350f * _dpiScale, _lastDragVy)) : 0f;
                _groundBouncesLeft = isThrow ? 1 : 0;
                _pendingDropHeight = Math.Max(0f, _runwayGroundY - _worldY);
                if (isThrow)
                {
                    ShowBubble(_throwLines[_rng.Next(_throwLines.Length)], 1.8);
                    if (_soundFx) SoftSynthSfx.PlayBounce();
                }
            }
        }

        private void TriggerDoubleClickTrick()
        {
            _trickTimer = 0.72f;
            _state = PetState.Petting;
            _stateTimer = 1.25;
            _moveVelX = 0f;
            _landingSquash = 0.14f;
            SpawnHearts(2);
            SpawnStarDust(4);
            ShowBubble(_trickLines[_rng.Next(_trickLines.Length)], 2.0);
            if (_soundFx) SoftSynthSfx.PlayBounce();
            AddAffinity(5);
        }

        private void TriggerEarOrCheekPoke()
        {
            _earTwitchTimer = 0.45f;
            _state = PetState.IdleB;
            _stateTimer = 1.6;
            _moveVelX = 0f;
            _landingSquash = 0.08f;
            float dodgeDir = _facing >= 0 ? -1f : 1f;
            _worldX = Math.Max(_runwayLeft, Math.Min(_runwayRight, _worldX + dodgeDir * 14f * _dpiScale));
            ShowBubble(_pokeEarLines[_rng.Next(_pokeEarLines.Length)], 1.9);
            if (_soundFx) SoftSynthSfx.PlayPop();
            AddAffinity(2);
        }

        private void TriggerBodyPoke()
        {
            _state = PetState.IdleA;
            _stateTimer = 1.5;
            _moveVelX = 0f;
            _landingSquash = 0.06f;
            ShowBubble(_pokeBodyLines[_rng.Next(_pokeBodyLines.Length)], 1.6);
            if (_soundFx) SoftSynthSfx.PlayPop();
            AddAffinity(1);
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
            if (_soundFx) SoftSynthSfx.PlayPop();
            AddAffinity(3);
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
                if (!NativeMethods.IsWindowVisible(fg) || NativeMethods.IsIconic(fg)) return false;

                StringBuilder sb = new StringBuilder(64);
                NativeMethods.GetClassName(fg, sb, sb.Capacity);
                string cls = sb.ToString();
                if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd")
                    return false;

                NativeMethods.RECT rc;
                if (!NativeMethods.GetWindowRect(fg, out rc)) return false;
                Screen fgScreen = Screen.FromHandle(fg);
                Screen petScreen = Screen.FromPoint(new Point((int)Math.Round(_worldX), (int)Math.Round(_worldY)));
                if (fgScreen != null && petScreen != null && !string.Equals(fgScreen.DeviceName, petScreen.DeviceName, StringComparison.OrdinalIgnoreCase))
                    return false;

                Rectangle b = fgScreen.Bounds;
                // True fullscreen covers entire monitor bounds within 2px tolerance
                return (rc.Left <= b.Left + 2 && rc.Top <= b.Top + 2 &&
                        rc.Right >= b.Right - 2 && rc.Bottom >= b.Bottom - 2);
            }
            catch { return false; }
        }

        private void HidePetAndOverlay()
        {
            if (_isShowing)
            {
                _isShowing = false;
                NativeMethods.ShowWindow(Handle, NativeMethods.SW_HIDE);
            }
            if (_propsOverlay != null)
            {
                _propsOverlay.HideOverlay();
            }
        }

        private void UpdateTargetRunway(double now)
        {
            if (now < _nextWindowScan) return;
            _nextWindowScan = now + 0.14;

            IntPtr fg = NativeMethods.GetForegroundWindow();
            if (IsForegroundFullscreen(fg) && _state != PetState.Dragging)
            {
                HidePetAndOverlay();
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
                HidePetAndOverlay();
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
                Screen sc = IsPointInAnyWorkingArea(_worldX, _worldY)
                    ? Screen.FromPoint(new Point((int)Math.Round(_worldX), (int)Math.Round(_worldY)))
                    : Screen.PrimaryScreen;
                if (sc == null) sc = Screen.PrimaryScreen;
                Rectangle wa = sc.WorkingArea;
                try
                {
                    uint dpi = IsHandleCreated ? NativeMethods.GetDpiForWindow(Handle) : 96;
                    _dpiScale = dpi > 0 ? dpi / 96.0f : 1.0f;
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
            else if (_state == PetState.EdgePeek && !IsPointInAnyWorkingArea(_worldX, _worldY))
            {
                ClampToVisibleScreens();
            }

            if (!_isShowing)
            {
                _isShowing = true;
                NativeMethods.SetWindowPos(
                    Handle, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
            }
        }

        private void PollAntigravityState(double now)
        {
            if (now < _nextStatePoll) return;
            _nextStatePoll = now + 0.35;

            if (_openPanelEvent != null)
            {
                try
                {
                    if (_openPanelEvent.WaitOne(0))
                    {
                        Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                        ShowControlPanel(new Point(wa.Right - 24, wa.Bottom - 8), true);
                    }
                }
                catch { }
            }

            try
            {
                if (!File.Exists(_stateJsonPath)) return;
                DateTime wt = File.GetLastWriteTimeUtc(_stateJsonPath);
                if (wt <= _lastStateWriteUtc) return;

                string raw;
                using (FileStream fs = new FileStream(_stateJsonPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                {
                    raw = sr.ReadToEnd();
                }
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                Dictionary<string, object> parsed = serializer.DeserializeObject(raw) as Dictionary<string, object>;
                if (parsed == null) return;

                // Update timestamp only after successful read and JSON parse so transient sharing conflicts retry next tick
                _lastStateWriteUtc = wt;

                object vEvt, vText, vBusy, vSilent;
                string evt = (parsed.TryGetValue("event", out vEvt) && vEvt != null) ? Convert.ToString(vEvt) : "";
                string text = (parsed.TryGetValue("text", out vText) && vText != null) ? Convert.ToString(vText) : "";
                bool isBusy = (parsed.TryGetValue("busy", out vBusy) && vBusy is bool) ? (bool)vBusy : (evt != "stop");
                bool isSilent = (parsed.TryGetValue("silent", out vSilent) && vSilent is bool) && (bool)vSilent;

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
                if (_state == PetState.Dragging || isSilent || string.IsNullOrEmpty(text)) return;

                if (evt == "stop")
                {
                    ShowBubble(text, IsSymbolBubble(text) ? 2.2 : 3.2);
                    if (_state != PetState.Petting && _state != PetState.EdgePeek && _state != PetState.Falling)
                    {
                        SpawnHearts(1);
                    }
                    AddAffinity(3);
                }
                else if (now - _lastToolBubbleAt >= 7.0)
                {
                    _lastToolBubbleAt = now;
                    ShowBubble(text, IsSymbolBubble(text) ? 1.8 : 2.8);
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
                        if (now - _lastTypingXpAt >= 45.0)
                        {
                            _lastTypingXpAt = now;
                            AddAffinity(1);
                        }
                    }
                }

                UpdateMusicRhythm(now, dt);
                UpdateToysAndWand(now, dt);
                CheckCursorBehaviors(now, dt);
                StepAnimation(dt, inFocusMode);
                RenderAndPosition();
                if (_propsOverlay != null)
                {
                    _propsOverlay.RenderOverlay(_wandActive, Cursor.Position, _toys, _dpiScale, _breathPhase);
                }
            }
            catch (Exception ex)
            {
                LogError("OnTick", ex);
            }
        }

        private void UpdateMusicRhythm(double now, float dt)
        {
            if (!_musicReact || _audioMeter == null || _state == PetState.Dragging || _state == PetState.Falling || _state == PetState.EdgePeek)
            {
                _musicActiveTimer = Math.Max(0f, _musicActiveTimer - dt * 2f);
                return;
            }
            if (now < _nextAudioSampleAt) return;
            _nextAudioSampleAt = now + 0.05;

            float peak = _audioMeter.GetPeakLevel();
            _audioAvg = _audioAvg * 0.90f + peak * 0.10f;

            if (peak > 0.022f)
            {
                _musicActiveTimer = Math.Min(6f, _musicActiveTimer + 0.05f);
                _musicQuietTimer = 0f;
                _musicBeatPhase += 0.28 + Math.Min(0.35, peak * 0.9);
                bool isBeat = peak > 0.055f && peak > _audioAvg * 1.28f;
                if (_musicActiveTimer >= 1.1f && !_wandActive && _toys.Count == 0)
                {
                    if (isBeat && _landingSquash < 0.03f)
                    {
                        _landingSquash = 0.042f;
                    }
                    if (now >= _nextMusicNoteAt)
                    {
                        _nextMusicNoteAt = now + 0.95 + _rng.NextDouble() * 0.65;
                        SpawnMusicNote();
                    }
                }
            }
            else
            {
                _musicQuietTimer += 0.05f;
                if (_musicQuietTimer > 1.8f)
                {
                    _musicActiveTimer = Math.Max(0f, _musicActiveTimer - 0.12f);
                }
            }
        }

        private void SpawnMusicNote()
        {
            float petH = ActivePack.BaseLogicalHeight * _petScale * _dpiScale;
            Color[] palette = new Color[] {
                Color.FromArgb(230, 0, 122, 255),
                Color.FromArgb(230, 124, 92, 255),
                Color.FromArgb(230, 236, 72, 153)
            };
            _musicNotes.Add(new MusicNote
            {
                X = ((float)_rng.NextDouble() - 0.5f) * 58f * _dpiScale,
                Y = -petH * (0.76f + (float)_rng.NextDouble() * 0.18f),
                Vx = ((float)_rng.NextDouble() - 0.5f) * 24f * _dpiScale,
                Vy = -(28f + (float)_rng.NextDouble() * 20f) * _dpiScale,
                Life = 0f,
                MaxLife = 1.35f + (float)_rng.NextDouble() * 0.45f,
                Size = (13f + (float)_rng.NextDouble() * 3.5f) * _dpiScale,
                Glyph = _rng.NextDouble() < 0.55 ? "♪" : "♫",
                Color = palette[_rng.Next(palette.Length)]
            });
        }

        private void UpdateToysAndWand(double now, float dt)
        {
            if (_wandPounceCooldown > 0) _wandPounceCooldown -= dt;

            // Dismiss wand cleanly with Escape or Right-click anywhere
            if (_wandActive)
            {
                bool escDown = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_ESCAPE) & 0x8000) != 0;
                bool rDown = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_RBUTTON) & 0x8000) != 0;
                if (escDown || (rDown && !_wasRightMouseDown))
                {
                    _wandActive = false;
                    ShowBubble("歇会儿", 1.5);
                }
                _wasRightMouseDown = rDown;
            }
            else
            {
                _wasRightMouseDown = false;
            }

            // Update physics of dropped Fish treats & bouncy StarBalls
            Screen sc = Screen.FromPoint(new Point((int)_worldX, (int)_worldY));
            Rectangle wa = sc.WorkingArea;
            for (int i = _toys.Count - 1; i >= 0; i--)
            {
                ToyProp t = _toys[i];
                t.Age += dt;
                if (t.Consumed || t.Age > 18f)
                {
                    _toys.RemoveAt(i);
                    continue;
                }

                t.Vy += 1450f * _dpiScale * dt;
                t.X += t.Vx * dt;
                t.Y += t.Vy * dt;
                t.Rotation += t.Spin * dt;

                float padX = 24f * _dpiScale;
                if (t.X < wa.Left + padX) { t.X = wa.Left + padX; t.Vx = Math.Abs(t.Vx) * 0.72f; }
                else if (t.X > wa.Right - padX) { t.X = wa.Right - padX; t.Vx = -Math.Abs(t.Vx) * 0.72f; }

                float floorY = _runwayGroundY - 10f * _dpiScale;
                if (t.Y >= floorY)
                {
                    t.Y = floorY;
                    if (t.Kind == ToyKind.StarBall)
                    {
                        if (Math.Abs(t.Vy) > 90f * _dpiScale)
                        {
                            t.Vy = -Math.Abs(t.Vy) * 0.72f;
                            t.Vx *= 0.88f;
                            t.Spin *= 0.85f;
                        }
                        else
                        {
                            t.Vy = 0f;
                            t.Vx *= (float)Math.Pow(0.25, dt);
                            t.Spin *= (float)Math.Pow(0.25, dt);
                        }
                    }
                    else // Fish biscuit
                    {
                        if (Math.Abs(t.Vy) > 110f * _dpiScale)
                        {
                            t.Vy = -Math.Abs(t.Vy) * 0.35f;
                            t.Vx *= 0.60f;
                        }
                        else
                        {
                            t.Vy = 0f;
                            t.Vx *= (float)Math.Pow(0.05, dt);
                            t.Spin = 0f;
                            t.Rotation += (0f - t.Rotation) * Math.Min(1f, dt * 10f);
                        }
                    }
                }
            }

            // Let Hakimi actively chase toys or the starlight wand when grounded!
            if (_state == PetState.Dragging || _state == PetState.Falling || _state == PetState.EdgePeek) return;

            if (_toys.Count > 0)
            {
                ToyProp target = _toys[0];
                float dx = target.X - _worldX;
                float absDx = Math.Abs(dx);
                _facing = dx >= 0 ? 1f : -1f;
                if (absDx > 44f * _dpiScale)
                {
                    _state = PetState.Running;
                    _turnPauseTimer = 0;
                    _targetX = Math.Max(_runwayLeft, Math.Min(_runwayRight, target.X));
                    _speed = (target.Kind == ToyKind.StarBall ? 245f : 210f) * _dpiScale;
                    _stateTimer = 2.0;
                }
                else if (Math.Abs(target.Y - _worldY) < 95f * _dpiScale)
                {
                    if (target.Kind == ToyKind.Fish)
                    {
                        target.Consumed = true;
                        _state = PetState.Petting;
                        _stateTimer = 1.6;
                        _moveVelX = 0f;
                        _landingSquash = 0.14f;
                        SpawnHearts(2);
                        SpawnStarDust(4);
                        ShowBubble(_fishLines[_rng.Next(_fishLines.Length)], 2.1);
                        if (_soundFx) SoftSynthSfx.PlayCrunch();
                        AddAffinity(8);
                    }
                    else if (target.Kind == ToyKind.StarBall)
                    {
                        _landingSquash = 0.14f;
                        SpawnStarDust(4);
                        if (target.RalliesLeft > 0)
                        {
                            target.RalliesLeft--;
                            float kickDir = (_worldX > (_runwayLeft + _runwayRight) * 0.5f) ? -1f : 1f;
                            if (_rng.NextDouble() < 0.35) kickDir = -kickDir;
                            target.Vx = kickDir * (260f + (float)_rng.NextDouble() * 110f) * _dpiScale;
                            target.Vy = -(460f + (float)_rng.NextDouble() * 120f) * _dpiScale;
                            target.Spin = kickDir * 360f;
                            ShowBubble(_ballLines[_rng.Next(_ballLines.Length)], 1.4);
                            if (_soundFx) SoftSynthSfx.PlayBounce();
                        }
                        else
                        {
                            target.Consumed = true;
                            _state = PetState.Petting;
                            _stateTimer = 1.6;
                            _moveVelX = 0f;
                            SpawnHearts(2);
                            ShowBubble("抓到啦 ♪", 2.0);
                            if (_soundFx) SoftSynthSfx.PlayPop();
                            AddAffinity(10);
                        }
                    }
                }
                return;
            }

            if (_wandActive)
            {
                Point cur = Cursor.Position;
                float clampedX = Math.Max(_runwayLeft, Math.Min(_runwayRight, cur.X));
                float dx = clampedX - _worldX;
                float absDx = Math.Abs(dx);
                _facing = (cur.X - _worldX) >= 0 ? 1f : -1f;

                if (absDx > 52f * _dpiScale)
                {
                    _state = PetState.Running;
                    _turnPauseTimer = 0;
                    _targetX = clampedX;
                    _speed = 255f * _dpiScale;
                    _stateTimer = 2.0;
                }
                else
                {
                    _moveVelX *= 0.6f;
                    float petH = ActivePack.BaseLogicalHeight * _petScale * _dpiScale;
                    if (_wandPounceCooldown <= 0 && cur.Y >= _worldY - petH * 2.1f && cur.Y <= _worldY + 40f * _dpiScale)
                    {
                        _wandPounceCooldown = 1.65;
                        _trickTimer = 0.42f;
                        _landingSquash = 0.13f;
                        SpawnStarDust(4);
                        SpawnHearts(1);
                        ShowBubble(_rng.NextDouble() < 0.5 ? "抓!" : "♪", 1.3);
                        if (_soundFx) SoftSynthSfx.PlayBounce();
                        AddAffinity(4);
                    }
                }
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
            if (_trickTimer > 0) _trickTimer = Math.Max(0f, _trickTimer - dt);
            if (_earTwitchTimer > 0) _earTwitchTimer = Math.Max(0f, _earTwitchTimer - dt);

            if (_state == PetState.Dragging)
            {
                _tiltAngle += (0f - _tiltAngle) * Math.Min(1f, dt * 4f);
            }
            else if (_state == PetState.Falling)
            {
                _vy += 1950f * _dpiScale * dt;
                _worldY += _vy * dt;
                _worldX += _vx * dt;
                _vx *= (float)Math.Pow(0.28, dt);
                _tiltAngle = Math.Max(-22f, Math.Min(22f, _vx * 0.03f));

                // Elastic horizontal bounce off screen edges when thrown!
                Screen sc = Screen.FromPoint(new Point((int)_worldX, (int)_worldY));
                float minX = sc.WorkingArea.Left + 40f * _dpiScale;
                float maxX = sc.WorkingArea.Right - 40f * _dpiScale;
                if (_worldX < minX) { _worldX = minX; _vx = Math.Abs(_vx) * 0.65f; }
                else if (_worldX > maxX) { _worldX = maxX; _vx = -Math.Abs(_vx) * 0.65f; }

                if (_worldY >= _runwayGroundY)
                {
                    _worldY = _runwayGroundY;
                    if (_groundBouncesLeft > 0 && _vy > 480f * _dpiScale)
                    {
                        _groundBouncesLeft--;
                        _vy = -_vy * 0.36f;
                        _vx *= 0.65f;
                        _landingSquash = 0.16f;
                        SpawnStarDust(3);
                        if (_soundFx) SoftSynthSfx.PlayBounce();
                    }
                    else
                    {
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
                        _groundBouncesLeft = 0;
                        _vy = 0f;
                        _vx = 0f;
                        _tiltAngle = 0f;
                        PickNextIdle();
                    }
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
                        if (_earTwitchTimer > 0)
                        {
                            _tiltAngle = (float)Math.Sin(_earTwitchTimer * 44.0) * 6.5f;
                        }
                        else if (_musicActiveTimer >= 1.1f && _musicReact && !_wandActive && _toys.Count == 0)
                        {
                            float musicSway = (float)Math.Sin(_musicBeatPhase) * 4.2f;
                            _tiltAngle += (musicSway - _tiltAngle) * Math.Min(1f, dt * 10f);
                        }
                        else
                        {
                            _tiltAngle += (0f - _tiltAngle) * Math.Min(1f, dt * 10f);
                        }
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

            for (int i = _musicNotes.Count - 1; i >= 0; i--)
            {
                MusicNote mn = _musicNotes[i];
                mn.Life += dt;
                if (mn.Life >= mn.MaxLife) { _musicNotes.RemoveAt(i); continue; }
                mn.X += (mn.Vx + (float)Math.Sin(mn.Life * 6.0) * 14f * _dpiScale) * dt;
                mn.Y += mn.Vy * dt;
                _musicNotes[i] = mn;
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

        private Bitmap _frameBmp;
        private int _frameBmpW;
        private int _frameBmpH;
        private readonly Dictionary<string, Font> _fontCache = new Dictionary<string, Font>();

        private Font GetCachedFont(string family, float pxSize, FontStyle style)
        {
            int rounded = Math.Max(7, (int)Math.Round(pxSize));
            string key = family + "|" + rounded + "|" + (int)style;
            Font f;
            if (_fontCache.TryGetValue(key, out f)) return f;
            if (_fontCache.Count > 64)
            {
                foreach (Font old in _fontCache.Values) { try { old.Dispose(); } catch { } }
                _fontCache.Clear();
            }
            f = new Font(family, rounded, style, GraphicsUnit.Pixel);
            _fontCache[key] = f;
            return f;
        }

        private void RenderAndPosition()
        {
            if (_winW <= 0 || _winH <= 0) return;

            float localFeetX = _winW / 2f;
            float localFeetY = _winH - 14f * _dpiScale;

            _winX = (int)Math.Round(_worldX - localFeetX);
            _winY = (int)Math.Round(_worldY - localFeetY);

            if (_frameBmp == null || _frameBmpW != _winW || _frameBmpH != _winH)
            {
                if (_frameBmp != null) _frameBmp.Dispose();
                _frameBmp = new Bitmap(_winW, _winH, PixelFormat.Format32bppArgb);
                _frameBmpW = _winW;
                _frameBmpH = _winH;
            }

            Bitmap bmp = _frameBmp;
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.Clear(Color.Transparent);
                g.CompositingMode = CompositingMode.SourceOver;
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

                if (_trickTimer > 0)
                {
                    float p = 1f - Math.Min(1f, _trickTimer / 0.72f);
                    float arc = (float)Math.Sin(p * Math.PI);
                    yOffset -= arc * 34f * _dpiScale * _petScale;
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
                if (_trickTimer > 0)
                {
                    float tp = 1f - Math.Min(1f, _trickTimer / 0.72f);
                    g.RotateTransform((float)Math.Sin(tp * Math.PI * 2.0) * 14f);
                }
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
                    Font f = GetCachedFont("Segoe UI", Math.Max(7f, fontSize), FontStyle.Bold);
                    using (SolidBrush zb = new SolidBrush(Color.FromArgb(a, 148, 163, 184)))
                    {
                        g.DrawString("z", f, zb, localFeetX + z.X, localFeetY + z.Y);
                    }
                }

                // Draw floating music notes when dancing to desktop audio
                foreach (MusicNote mn in _musicNotes)
                {
                    float t = mn.Life / mn.MaxLife;
                    float alphaWave = t < 0.20f ? (t / 0.20f) : (1f - (t - 0.20f) / 0.80f);
                    int a = Math.Max(0, Math.Min(235, (int)(alphaWave * mn.Color.A)));
                    Font mf = GetCachedFont("Segoe UI Symbol", Math.Max(9f, mn.Size), FontStyle.Bold);
                    using (SolidBrush mb = new SolidBrush(Color.FromArgb(a, mn.Color.R, mn.Color.G, mn.Color.B)))
                    {
                        g.DrawString(mn.Glyph, mf, mb, localFeetX + mn.X, localFeetY + mn.Y);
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
                    Font bf = GetCachedFont("Microsoft YaHei UI", fontPx, isMini ? FontStyle.Bold : FontStyle.Regular);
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
            try { SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged; } catch { }
            try { SystemEvents.PowerModeChanged -= OnPowerModeChanged; } catch { }
            try { SystemEvents.SessionSwitch -= OnSessionSwitch; } catch { }
            if (_kbHookId != IntPtr.Zero) { NativeMethods.UnhookWindowsHookEx(_kbHookId); _kbHookId = IntPtr.Zero; }
            if (_timer != null) { _timer.Stop(); _timer.Dispose(); }
            if (_frameBmp != null) { _frameBmp.Dispose(); _frameBmp = null; }
            foreach (Font cf in _fontCache.Values) { try { cf.Dispose(); } catch { } }
            _fontCache.Clear();
            if (_openPanelEvent != null) { _openPanelEvent.Dispose(); _openPanelEvent = null; }
            if (_panel != null) { _panel.Dispose(); _panel = null; }
            if (_propsOverlay != null) { _propsOverlay.Dispose(); _propsOverlay = null; }
            if (_audioMeter != null) { _audioMeter.Dispose(); _audioMeter = null; }
            if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); }
            foreach (Bitmap tb in _styleThumbs.Values)
            {
                if (tb != null) tb.Dispose();
            }
            _styleThumbs.Clear();
            if (_tallPack != null) _tallPack.Dispose();
            if (_chibiPack != null) _chibiPack.Dispose();
            base.OnFormClosing(e);
            Application.ExitThread();
        }
    }

    // Apple iOS HIG Light-Mode Floating Control Card (zero external dependencies)
    internal class HakimiControlPanel : Form
    {
        private static readonly Color BgCanvas = Color.FromArgb(242, 242, 247);      // iOS System Grouped Background #F2F2F7
        private static readonly Color CardSurface = Color.FromArgb(255, 255, 255);   // Pure White Borderless Card
        private static readonly Color SegTrack = Color.FromArgb(229, 229, 234);      // iOS System Gray 5 #E5E5EA
        private static readonly Color Hairline = Color.FromArgb(232, 232, 237);      // Subtle Inset Separator
        private static readonly Color InkPrimary = Color.FromArgb(28, 28, 30);       // #1C1C1E
        private static readonly Color InkSecondary = Color.FromArgb(142, 142, 147);  // #8E8E93
        private static readonly Color IosBlue = Color.FromArgb(0, 122, 255);         // #007AFF
        private static readonly Color IosBlueWash = Color.FromArgb(235, 244, 255);   // Subtle Active Tint
        private static readonly Color IosGreen = Color.FromArgb(52, 199, 89);        // #34C759
        private static readonly Color IosRed = Color.FromArgb(255, 59, 48);          // #FF3B30
        private static readonly Color HoverWash = Color.FromArgb(245, 245, 248);

        private readonly PetForm _owner;
        private float _scale = 1.0f;
        private DateTime _shownAtUtc = DateTime.MinValue;

        // Logical layout constants (scaled by _scale on paint & hit-test)
        private const int LogicalW = 348;
        private const int LogicalH = 696;

        // Cached hit rects (in physical client pixels)
        private RectangleF _rcClose;
        private RectangleF[] _rcToyBtns = new RectangleF[3];
        private RectangleF _rcSkinTall;
        private RectangleF _rcSkinChibi;
        private RectangleF[] _rcStyles = new RectangleF[4];
        private RectangleF _rcReset;
        private RectangleF[] _rcSliderTracks = new RectangleF[3];
        private RectangleF[] _rcSliderHit = new RectangleF[3];
        private RectangleF[] _rcModes = new RectangleF[3];
        private RectangleF[] _rcToggleRows = new RectangleF[7];
        private RectangleF _rcExit;

        private int _dragSliderIdx = -1;
        private string _hoverId = "";

        private static readonly ArtStyle[] StyleOrder = new ArtStyle[]
        {
            ArtStyle.Pixel, ArtStyle.Cel, ArtStyle.Sketch, ArtStyle.Original
        };
        private static readonly string[] StyleNames = new string[]
        {
            "真像素", "赛璐璐", "彩铅风", "原版"
        };
        private static readonly string[] ModeNames = new string[]
        {
            "智能双栖", "仅任务栏", "仅输入框"
        };
        private static readonly string[] ToggleNames = new string[]
        {
            "听歌节拍律动",
            "互动轻柔音效",
            "专注穿透（防误触）",
            "打字节奏互动",
            "定时关心气泡",
            "暂停乱跑",
            "开机自动启动"
        };

        public HakimiControlPanel(PetForm owner)
        {
            _owner = owner;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = BgCanvas;
            DoubleBuffered = true;
            KeyPreview = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true
            );
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_TOPMOST;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyWin11RoundedCorners();
        }

        private void ApplyWin11RoundedCorners()
        {
            try
            {
                int pref = NativeMethods.DWMWCP_ROUND;
                NativeMethods.DwmSetWindowAttribute(Handle, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, sizeof(int));
            }
            catch { }
        }

        private float GetDpiScale()
        {
            try
            {
                if (IsHandleCreated)
                {
                    uint dpi = NativeMethods.GetDpiForWindow(Handle);
                    if (dpi >= 96 && dpi <= 480) return dpi / 96.0f;
                }
            }
            catch { }
            return 1.0f;
        }

        public void ShowNear(Point anchorScreen, bool fromTray)
        {
            if (!IsHandleCreated) CreateHandle();
            _scale = GetDpiScale();
            int w = (int)Math.Round(LogicalW * _scale);
            int h = (int)Math.Round(LogicalH * _scale);
            Size = new Size(w, h);
            ApplyWin11RoundedCorners();
            BuildLayout();

            Screen scr = Screen.FromPoint(anchorScreen);
            Rectangle wa = scr.WorkingArea;
            int margin = (int)Math.Round(12 * _scale);

            int x;
            int y;
            if (fromTray)
            {
                x = Math.Min(wa.Right - w - margin, Math.Max(wa.Left + margin, anchorScreen.X - w / 2));
                y = wa.Bottom - h - margin;
            }
            else
            {
                x = anchorScreen.X + margin;
                if (x + w > wa.Right - margin) x = anchorScreen.X - w - margin;
                x = Math.Max(wa.Left + margin, Math.Min(wa.Right - w - margin, x));
                y = anchorScreen.Y - h / 2;
                y = Math.Max(wa.Top + margin, Math.Min(wa.Bottom - h - margin, y));
            }

            Location = new Point(x, y);
            _hoverId = "";
            _dragSliderIdx = -1;
            _shownAtUtc = DateTime.UtcNow;
            Show();
            NativeMethods.SetForegroundWindow(Handle);
            Activate();
            Invalidate();
        }

        public void RefreshState()
        {
            if (Visible) Invalidate();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if ((DateTime.UtcNow - _shownAtUtc).TotalMilliseconds < 180) return;
            _dragSliderIdx = -1;
            if (Visible)
            {
                Hide();
                _owner.NotifyPanelHidden();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                Hide();
                _owner.NotifyPanelHidden();
            }
        }

        private float S(float v) { return v * _scale; }

        private void BuildLayout()
        {
            float pad = S(14f);
            float cardW = S(LogicalW) - pad * 2f;

            // Header close button
            _rcClose = new RectangleF(S(LogicalW) - pad - S(26f), S(14f), S(26f), S(26f));

            // Interactive toy 3-pill strip
            float toyY = S(68f);
            float toyPad = S(6f);
            float toyGap = S(6f);
            float toyW = (cardW - toyPad * 2f - toyGap * 2f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                _rcToyBtns[i] = new RectangleF(pad + toyPad + i * (toyW + toyGap), toyY + toyPad, toyW, S(30f));
            }

            // Skin segmented control (Tall / Chibi)
            float segY = S(118f);
            float segH = S(30f);
            float halfW = (cardW - S(4f)) / 2f;
            _rcSkinTall = new RectangleF(pad + S(2f), segY + S(2f), halfW, segH - S(4f));
            _rcSkinChibi = new RectangleF(pad + S(2f) + halfW, segY + S(2f), halfW, segH - S(4f));

            // Style 4-column card
            float styleCardY = S(156f);
            float tilePad = S(8f);
            float tileGap = S(7f);
            float tileW = (cardW - tilePad * 2f - tileGap * 3f) / 4f;
            float tileH = S(80f);
            for (int i = 0; i < 4; i++)
            {
                _rcStyles[i] = new RectangleF(
                    pad + tilePad + i * (tileW + tileGap),
                    styleCardY + S(8f),
                    tileW,
                    tileH
                );
            }

            // Transform card (3 sliders + reset)
            float transCardY = S(260f);
            _rcReset = new RectangleF(pad + cardW - S(58f), transCardY + S(8f), S(46f), S(22f));
            for (int i = 0; i < 3; i++)
            {
                float rowY = transCardY + S(35f) + i * S(28f);
                float trackX = pad + S(74f);
                float trackW = cardW - S(74f) - S(52f);
                _rcSliderTracks[i] = new RectangleF(trackX, rowY + S(10f), trackW, S(4f));
                _rcSliderHit[i] = new RectangleF(trackX - S(10f), rowY - S(2f), trackW + S(20f), S(26f));
            }

            // Patrol mode segmented control
            float modeY = S(390f);
            float modeH = S(30f);
            float thirdW = (cardW - S(4f)) / 3f;
            for (int i = 0; i < 3; i++)
            {
                _rcModes[i] = new RectangleF(pad + S(2f) + i * thirdW, modeY + S(2f), thirdW, modeH - S(4f));
            }

            // 7 iOS toggles inside one grouped white card
            float togCardY = S(428f);
            float togRowH = S(30f);
            for (int i = 0; i < 7; i++)
            {
                _rcToggleRows[i] = new RectangleF(pad, togCardY + i * togRowH, cardW, togRowH);
            }

            // Exit card at bottom (clean 10px gap below the 7th toggle row)
            _rcExit = new RectangleF(pad, togCardY + togRowH * 7f + S(10f), cardW, S(34f));
        }

        private GraphicsPath CreateRoundRect(RectangleF r, float radius)
        {
            GraphicsPath gp = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.5f)
            {
                gp.AddRectangle(r);
                return gp;
            }
            gp.AddArc(r.Left, r.Top, d, d, 180, 90);
            gp.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            gp.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }

        private void FillRoundRect(Graphics g, Brush b, RectangleF r, float radius)
        {
            using (GraphicsPath gp = CreateRoundRect(r, radius))
            {
                g.FillPath(b, gp);
            }
        }

        private void DrawRoundRect(Graphics g, Pen p, RectangleF r, float radius)
        {
            using (GraphicsPath gp = CreateRoundRect(r, radius))
            {
                g.DrawPath(p, gp);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(BgCanvas);

            float pad = S(14f);
            float cardW = S(LogicalW) - pad * 2f;

            using (Font fTitle = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold))
            using (Font fSub = new Font("Microsoft YaHei UI", 7.8f, FontStyle.Regular))
            using (Font fItem = new Font("Microsoft YaHei UI", 8.8f, FontStyle.Regular))
            using (Font fItemBold = new Font("Microsoft YaHei UI", 8.6f, FontStyle.Bold))
            using (Font fSmall = new Font("Microsoft YaHei UI", 7.8f, FontStyle.Regular))
            using (SolidBrush brWhite = new SolidBrush(CardSurface))
            using (SolidBrush brTrack = new SolidBrush(SegTrack))
            using (SolidBrush brInk = new SolidBrush(InkPrimary))
            using (SolidBrush brMuted = new SolidBrush(InkSecondary))
            using (SolidBrush brBlue = new SolidBrush(IosBlue))
            using (SolidBrush brBlueWash = new SolidBrush(IosBlueWash))
            using (SolidBrush brGreen = new SolidBrush(IosGreen))
            using (SolidBrush brRed = new SolidBrush(IosRed))
            using (SolidBrush brHover = new SolidBrush(HoverWash))
            using (Pen penHair = new Pen(Hairline, 1f))
            using (StringFormat sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (StringFormat sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
            using (StringFormat sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
            {
                // 1. Header: avatar circle + title + affinity badge & sleek mini progress bar + close X
                RectangleF avRc = new RectangleF(pad, S(12f), S(42f), S(42f));
                g.FillEllipse(brWhite, avRc);
                Bitmap curThumb = _owner.GetStyleThumbnail(_owner.CurrentArtStyle);
                if (curThumb != null)
                {
                    using (GraphicsPath clip = new GraphicsPath())
                    {
                        clip.AddEllipse(avRc);
                        GraphicsState st = g.Save();
                        g.SetClip(clip);
                        g.InterpolationMode = _owner.CurrentArtStyle == ArtStyle.Pixel
                            ? InterpolationMode.NearestNeighbor
                            : InterpolationMode.HighQualityBicubic;
                        g.DrawImage(curThumb, avRc);
                        g.Restore(st);
                    }
                }
                g.DrawString("哈基米桌宠", fTitle, brInk, new RectangleF(pad + S(50f), S(10f), S(100f), S(20f)), sfLeft);

                int affLv, affCur, affNeed;
                string affTitle;
                _owner.GetAffinityProgress(out affLv, out affTitle, out affCur, out affNeed);
                RectangleF lvPill = new RectangleF(pad + S(142f), S(12f), S(108f), S(17f));
                FillRoundRect(g, brBlueWash, lvPill, S(8.5f));
                g.DrawString("Lv." + affLv + " · " + affTitle, fSub, brBlue, lvPill, sfCenter);

                string styleLabel = StyleNames[(int)_owner.CurrentArtStyle];
                string skinLabel = _owner.CurrentSkin == PetSkin.Tall ? "少女立绘" : "Q版萌妹";
                string busyLabel = _owner.CurrentAgyBusy ? " · 工作中" : "";
                g.DrawString(styleLabel + " · " + skinLabel + busyLabel, fSub, brMuted,
                    new RectangleF(pad + S(50f), S(30f), S(160f), S(14f)), sfLeft);

                // Subtle affinity progress bar under subtitle
                float barX = pad + S(50f);
                float barW = S(162f);
                RectangleF barBg = new RectangleF(barX, S(48f), barW, S(4f));
                FillRoundRect(g, brTrack, barBg, S(2f));
                float barPct = Math.Max(0.04f, Math.Min(1f, (float)affCur / Math.Max(1, affNeed)));
                FillRoundRect(g, brBlue, new RectangleF(barX, S(48f), barW * barPct, S(4f)), S(2f));
                g.DrawString(affCur + "/" + affNeed, fSub, brMuted,
                    new RectangleF(barX + barW + S(6f), S(43f), S(58f), S(14f)), sfLeft);

                // Close circle button (thin vector X)
                if (_hoverId == "close") g.FillEllipse(brTrack, _rcClose);
                else using (SolidBrush cb = new SolidBrush(Color.FromArgb(232, 232, 237))) g.FillEllipse(cb, _rcClose);
                using (Pen xp = new Pen(InkSecondary, S(1.5f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    float cx = _rcClose.X + _rcClose.Width / 2f;
                    float cy = _rcClose.Y + _rcClose.Height / 2f;
                    float d = S(4.2f);
                    g.DrawLine(xp, cx - d, cy - d, cx + d, cy + d);
                    g.DrawLine(xp, cx + d, cy - d, cx - d, cy + d);
                }

                // 1.5 Interactive Toys 3-Button White Card (Wand / Fish / StarBall)
                RectangleF toyCard = new RectangleF(pad, S(68f), cardW, S(42f));
                FillRoundRect(g, brWhite, toyCard, S(12f));
                string[] toyLabels = new string[]
                {
                    _owner.CurrentWandActive ? "收起逗猫棒" : "逗猫棒",
                    "喂小鱼干",
                    "丢星光球"
                };
                for (int i = 0; i < 3; i++)
                {
                    RectangleF tb = _rcToyBtns[i];
                    bool active = (i == 0 && _owner.CurrentWandActive);
                    bool hovered = (_hoverId == "toy_" + i);
                    FillRoundRect(g, active ? brBlue : (hovered ? brTrack : brBlueWash), tb, S(8f));
                    DrawToyMiniIcon(g, i, tb.X + S(12f), tb.Y + tb.Height / 2f, active ? CardSurface : IosBlue);
                    g.DrawString(toyLabels[i], active ? fItemBold : fSmall, active ? brWhite : brBlue,
                        new RectangleF(tb.X + S(18f), tb.Y, tb.Width - S(20f), tb.Height), sfCenter);
                }

                // 2. Skin Segmented Control
                RectangleF skinTrack = new RectangleF(pad, S(118f), cardW, S(30f));
                FillRoundRect(g, brTrack, skinTrack, S(9f));
                RectangleF activeSkinRc = _owner.CurrentSkin == PetSkin.Tall ? _rcSkinTall : _rcSkinChibi;
                FillRoundRect(g, brWhite, activeSkinRc, S(7f));
                g.DrawString("少女立绘", _owner.CurrentSkin == PetSkin.Tall ? fItemBold : fItem,
                    _owner.CurrentSkin == PetSkin.Tall ? brInk : brMuted, _rcSkinTall, sfCenter);
                g.DrawString("Q版萌妹", _owner.CurrentSkin == PetSkin.Chibi ? fItemBold : fItem,
                    _owner.CurrentSkin == PetSkin.Chibi ? brInk : brMuted, _rcSkinChibi, sfCenter);

                // 3. Art Style Card (4 real thumbnail tiles)
                RectangleF styleCard = new RectangleF(pad, S(156f), cardW, S(96f));
                FillRoundRect(g, brWhite, styleCard, S(12f));
                for (int i = 0; i < 4; i++)
                {
                    ArtStyle st = StyleOrder[i];
                    bool selected = (_owner.CurrentArtStyle == st);
                    bool hovered = (_hoverId == "style_" + i);
                    RectangleF tr = _rcStyles[i];

                    if (selected)
                    {
                        FillRoundRect(g, brBlueWash, tr, S(10f));
                        using (Pen bp = new Pen(IosBlue, S(1.6f))) DrawRoundRect(g, bp, tr, S(10f));
                    }
                    else if (hovered)
                    {
                        FillRoundRect(g, brHover, tr, S(10f));
                    }

                    Bitmap thumb = _owner.GetStyleThumbnail(st);
                    if (thumb != null)
                    {
                        float imgSz = S(48f);
                        RectangleF imgRc = new RectangleF(tr.X + (tr.Width - imgSz) / 2f, tr.Y + S(6f), imgSz, imgSz);
                        g.InterpolationMode = st == ArtStyle.Pixel
                            ? InterpolationMode.NearestNeighbor
                            : InterpolationMode.HighQualityBicubic;
                        g.DrawImage(thumb, imgRc);
                    }

                    g.DrawString(StyleNames[i], selected ? fItemBold : fSmall, selected ? brBlue : brInk,
                        new RectangleF(tr.X, tr.Bottom - S(22f), tr.Width, S(18f)), sfCenter);
                }

                // 4. Size & Position Slider Card
                RectangleF transCard = new RectangleF(pad, S(260f), cardW, S(122f));
                FillRoundRect(g, brWhite, transCard, S(12f));
                g.DrawString("大小与位置", fItemBold, brInk, new RectangleF(pad + S(14f), transCard.Y + S(9f), S(120f), S(20f)), sfLeft);
                FillRoundRect(g, _hoverId == "reset" ? brTrack : brBlueWash, _rcReset, S(11f));
                g.DrawString("重置", fSmall, brBlue, _rcReset, sfCenter);

                string[] sLabels = new string[] { "缩放", "左右", "上下" };
                float[] sNorm = new float[]
                {
                    (_owner.CurrentScale - 0.6f) / 1.0f,
                    (_owner.CurrentOffsetX + 300f) / 600f,
                    (_owner.CurrentOffsetY + 200f) / 400f
                };
                string[] sVals = new string[]
                {
                    ((int)Math.Round(_owner.CurrentScale * 100f)).ToString() + "%",
                    (_owner.CurrentOffsetX > 0 ? "+" : "") + _owner.CurrentOffsetX.ToString(),
                    (_owner.CurrentOffsetY > 0 ? "+" : "") + _owner.CurrentOffsetY.ToString()
                };

                for (int i = 0; i < 3; i++)
                {
                    float rowY = transCard.Y + S(35f) + i * S(28f);
                    float t = Math.Max(0f, Math.Min(1f, sNorm[i]));
                    g.DrawString(sLabels[i], fItem, brInk, new RectangleF(pad + S(14f), rowY, S(54f), S(24f)), sfLeft);
                    g.DrawString(sVals[i], fSmall, brMuted, new RectangleF(pad + cardW - S(48f), rowY, S(36f), S(24f)), sfRight);

                    RectangleF tk = _rcSliderTracks[i];
                    FillRoundRect(g, brTrack, tk, S(2f));
                    float fillW = Math.Max(S(4f), tk.Width * t);
                    FillRoundRect(g, brBlue, new RectangleF(tk.X, tk.Y, fillW, tk.Height), S(2f));

                    float knobD = S(16f);
                    float kx = tk.X + tk.Width * t - knobD / 2f;
                    float ky = tk.Y + tk.Height / 2f - knobD / 2f;
                    RectangleF kRc = new RectangleF(kx, ky, knobD, knobD);
                    using (SolidBrush ks = new SolidBrush(Color.FromArgb(28, 0, 0, 0)))
                    {
                        g.FillEllipse(ks, kRc.X, kRc.Y + S(1.2f), kRc.Width, kRc.Height);
                    }
                    g.FillEllipse(brWhite, kRc);
                    using (Pen kp = new Pen(Color.FromArgb(210, 210, 218), 1f)) g.DrawEllipse(kp, kRc);
                }

                // 5. Patrol Mode 3-way Segmented Control
                RectangleF modeTrack = new RectangleF(pad, S(390f), cardW, S(30f));
                FillRoundRect(g, brTrack, modeTrack, S(9f));
                int activeMode = (int)_owner.CurrentPatrolMode;
                if (activeMode >= 0 && activeMode < 3)
                {
                    FillRoundRect(g, brWhite, _rcModes[activeMode], S(7f));
                }
                for (int i = 0; i < 3; i++)
                {
                    bool act = (i == activeMode);
                    g.DrawString(ModeNames[i], act ? fItemBold : fSmall, act ? brInk : brMuted, _rcModes[i], sfCenter);
                }

                // 6. Toggles Grouped Card (7 iOS switches)
                RectangleF togCard = new RectangleF(pad, S(428f), cardW, S(30f) * 7f);
                FillRoundRect(g, brWhite, togCard, S(12f));
                bool[] vals = new bool[]
                {
                    _owner.CurrentMusicReact,
                    _owner.CurrentSoundFx,
                    _owner.CurrentClickThrough,
                    _owner.CurrentTypingReact,
                    _owner.CurrentCareBubble,
                    _owner.CurrentPaused,
                    _owner.CurrentAutoStart
                };

                for (int i = 0; i < 7; i++)
                {
                    RectangleF rr = _rcToggleRows[i];
                    if (_hoverId == "tog_" + i)
                    {
                        if (i == 0 || i == 6) FillRoundRect(g, brHover, rr, S(10f));
                        else g.FillRectangle(brHover, rr);
                    }
                    if (i > 0)
                    {
                        g.DrawLine(penHair, rr.X + S(14f), rr.Y, rr.Right - S(12f), rr.Y);
                    }

                    g.DrawString(ToggleNames[i], fItem, brInk, new RectangleF(rr.X + S(14f), rr.Y, rr.Width - S(72f), rr.Height), sfLeft);

                    // Draw iOS capsule switch
                    float swW = S(36f);
                    float swH = S(20f);
                    RectangleF swRc = new RectangleF(rr.Right - S(14f) - swW, rr.Y + (rr.Height - swH) / 2f, swW, swH);
                    FillRoundRect(g, vals[i] ? brGreen : brTrack, swRc, swH / 2f);
                    float kd = swH - S(4f);
                    float kx = vals[i] ? (swRc.Right - kd - S(2f)) : (swRc.Left + S(2f));
                    g.FillEllipse(brWhite, kx, swRc.Y + S(2f), kd, kd);
                }

                // 7. Exit Card
                FillRoundRect(g, _hoverId == "exit" ? brHover : brWhite, _rcExit, S(10f));
                g.DrawString("退出桌宠", fItemBold, brRed, _rcExit, sfCenter);
            }
        }

        private void DrawToyMiniIcon(Graphics g, int idx, float cx, float cy, Color col)
        {
            using (Pen p = new Pen(col, S(1.4f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (SolidBrush b = new SolidBrush(col))
            {
                if (idx == 0)
                {
                    // Thin vector wand + tiny 4-pt star
                    g.DrawLine(p, cx - S(4.5f), cy + S(4.5f), cx + S(2.5f), cy - S(2.5f));
                    g.FillEllipse(b, cx + S(1.5f), cy - S(5.5f), S(3.5f), S(3.5f));
                }
                else if (idx == 1)
                {
                    // Thin vector fish silhouette
                    g.DrawEllipse(p, cx - S(4.5f), cy - S(3f), S(7f), S(6f));
                    g.DrawLine(p, cx + S(2.5f), cy, cx + S(5.5f), cy - S(2.8f));
                    g.DrawLine(p, cx + S(2.5f), cy, cx + S(5.5f), cy + S(2.8f));
                }
                else
                {
                    // Thin vector starlight ball
                    g.DrawEllipse(p, cx - S(4.5f), cy - S(4.5f), S(9f), S(9f));
                    g.FillEllipse(b, cx - S(1.4f), cy - S(1.4f), S(2.8f), S(2.8f));
                }
            }
        }

        private string HitTestId(Point pt)
        {
            if (_rcClose.Contains(pt)) return "close";
            for (int i = 0; i < 3; i++) if (_rcToyBtns[i].Contains(pt)) return "toy_" + i;
            if (_rcSkinTall.Contains(pt)) return "skin_tall";
            if (_rcSkinChibi.Contains(pt)) return "skin_chibi";
            for (int i = 0; i < 4; i++) if (_rcStyles[i].Contains(pt)) return "style_" + i;
            if (_rcReset.Contains(pt)) return "reset";
            for (int i = 0; i < 3; i++) if (_rcSliderHit[i].Contains(pt)) return "slider_" + i;
            for (int i = 0; i < 3; i++) if (_rcModes[i].Contains(pt)) return "mode_" + i;
            for (int i = 0; i < 7; i++) if (_rcToggleRows[i].Contains(pt)) return "tog_" + i;
            if (_rcExit.Contains(pt)) return "exit";
            return "";
        }

        private void ApplySliderAtX(int idx, int mouseX, bool persist)
        {
            RectangleF tk = _rcSliderTracks[idx];
            float t = (mouseX - tk.X) / Math.Max(1f, tk.Width);
            t = Math.Max(0f, Math.Min(1f, t));

            float scale = _owner.CurrentScale;
            int ox = _owner.CurrentOffsetX;
            int oy = _owner.CurrentOffsetY;

            if (idx == 0) scale = (float)Math.Round((0.6f + t * 1.0f) * 20f) / 20f; // 5% clean steps
            else if (idx == 1) ox = (int)Math.Round((-300f + t * 600f) / 5f) * 5;
            else if (idx == 2) oy = (int)Math.Round((-200f + t * 400f) / 5f) * 5;

            _owner.ApplyTransformLive(scale, ox, oy, persist);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            for (int i = 0; i < 3; i++)
            {
                if (_rcSliderHit[i].Contains(e.Location))
                {
                    _dragSliderIdx = i;
                    Capture = true;
                    ApplySliderAtX(i, e.X, false);
                    return;
                }
            }

            string hit = HitTestId(e.Location);
            if (hit == "close")
            {
                Hide();
                _owner.NotifyPanelHidden();
            }
            else if (hit == "toy_0") { _owner.ToggleWandFromPanel(); }
            else if (hit == "toy_1") { _owner.SpawnFishFromPanel(); }
            else if (hit == "toy_2") { _owner.SpawnBallFromPanel(); }
            else if (hit == "skin_tall")
            {
                _owner.ApplySkinFromPanel(PetSkin.Tall);
                Invalidate();
            }
            else if (hit == "skin_chibi")
            {
                _owner.ApplySkinFromPanel(PetSkin.Chibi);
                Invalidate();
            }
            else if (hit.StartsWith("style_"))
            {
                int idx = int.Parse(hit.Substring(6));
                _owner.ApplyArtStyleFromPanel(StyleOrder[idx]);
                Invalidate();
            }
            else if (hit == "reset")
            {
                _owner.ResetTransformFromPanel();
                Invalidate();
            }
            else if (hit.StartsWith("mode_"))
            {
                int idx = int.Parse(hit.Substring(5));
                _owner.ApplyPatrolModeFromPanel((PatrolMode)idx);
                Invalidate();
            }
            else if (hit == "tog_0") { _owner.SetMusicReactFromPanel(!_owner.CurrentMusicReact); Invalidate(); }
            else if (hit == "tog_1") { _owner.SetSoundFxFromPanel(!_owner.CurrentSoundFx); Invalidate(); }
            else if (hit == "tog_2") { _owner.SetClickThroughFromPanel(!_owner.CurrentClickThrough); Invalidate(); }
            else if (hit == "tog_3") { _owner.SetTypingReactFromPanel(!_owner.CurrentTypingReact); Invalidate(); }
            else if (hit == "tog_4") { _owner.SetCareBubbleFromPanel(!_owner.CurrentCareBubble); Invalidate(); }
            else if (hit == "tog_5") { _owner.SetPausedFromPanel(!_owner.CurrentPaused); Invalidate(); }
            else if (hit == "tog_6") { _owner.SetAutoStartFromPanel(!_owner.CurrentAutoStart); Invalidate(); }
            else if (hit == "exit")
            {
                _owner.RequestExitFromPanel();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragSliderIdx >= 0)
            {
                ApplySliderAtX(_dragSliderIdx, e.X, false);
                return;
            }

            string hit = HitTestId(e.Location);
            if (hit != _hoverId)
            {
                _hoverId = hit;
                Cursor = string.IsNullOrEmpty(hit) ? Cursors.Default : Cursors.Hand;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragSliderIdx >= 0)
            {
                int idx = _dragSliderIdx;
                _dragSliderIdx = -1;
                Capture = false;
                ApplySliderAtX(idx, e.X, true);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (!string.IsNullOrEmpty(_hoverId))
            {
                _hoverId = "";
                Cursor = Cursors.Default;
                Invalidate();
            }
        }
    }

    // Lightweight click-through overlay for Starlight Wand, Fish Treats & Bouncy StarBalls (0% CPU when idle)
    internal class PetPropsOverlay : Form
    {
        private bool _visible = false;
        private Bitmap _cacheBmp;
        private int _cacheW = 0;
        private int _cacheH = 0;

        public PetPropsOverlay()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Bounds = new Rectangle(-3000, -3000, 100, 100);
        }

        public void HideOverlay()
        {
            if (_visible && IsHandleCreated)
            {
                _visible = false;
                NativeMethods.ShowWindow(Handle, NativeMethods.SW_HIDE);
            }
            if (_cacheBmp != null)
            {
                _cacheBmp.Dispose();
                _cacheBmp = null;
                _cacheW = 0;
                _cacheH = 0;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _cacheBmp != null)
            {
                _cacheBmp.Dispose();
                _cacheBmp = null;
            }
            base.Dispose(disposing);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_LAYERED
                            | NativeMethods.WS_EX_TRANSPARENT
                            | NativeMethods.WS_EX_TOOLWINDOW
                            | NativeMethods.WS_EX_TOPMOST
                            | NativeMethods.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        public void RenderOverlay(bool wandActive, Point cursor, List<ToyProp> toys, float dpi, double phase)
        {
            bool need = wandActive || (toys != null && toys.Count > 0);
            if (!need)
            {
                HideOverlay();
                return;
            }

            if (!IsHandleCreated) CreateHandle();
            Rectangle bounds = SystemInformation.VirtualScreen;
            int w = bounds.Width;
            int h = bounds.Height;
            if (w <= 0 || h <= 0) return;

            if (!_visible)
            {
                _visible = true;
                NativeMethods.ShowWindow(Handle, NativeMethods.SW_SHOWNOACTIVATE);
            }

            if (_cacheBmp == null || _cacheW != w || _cacheH != h)
            {
                if (_cacheBmp != null) _cacheBmp.Dispose();
                _cacheBmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                _cacheW = w;
                _cacheH = h;
            }

            using (Graphics g = Graphics.FromImage(_cacheBmp))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.Clear(Color.Transparent);
                g.CompositingMode = CompositingMode.SourceOver;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                // 1. Draw dropped Fish Treats & Bouncy Starlight Balls
                if (toys != null)
                {
                    foreach (ToyProp t in toys)
                    {
                        float lx = t.X - bounds.Left;
                        float ly = t.Y - bounds.Top;
                        GraphicsState gs = g.Save();
                        g.TranslateTransform(lx, ly);
                        g.RotateTransform(t.Rotation);
                        if (t.Kind == ToyKind.Fish)
                        {
                            DrawFishBiscuit(g, dpi);
                        }
                        else
                        {
                            DrawStarBall(g, dpi, phase);
                        }
                        g.Restore(gs);
                    }
                }

                // 2. Draw Starlight Cat-Wand near cursor
                if (wandActive)
                {
                    float cx = cursor.X - bounds.Left;
                    float cy = cursor.Y - bounds.Top;
                    DrawStarlightWand(g, cx, cy, dpi, phase);
                }

                PushBitmap(_cacheBmp, bounds.Left, bounds.Top, w, h);
            }
        }

        private void DrawFishBiscuit(Graphics g, float dpi)
        {
            float s = dpi;
            using (SolidBrush body = new SolidBrush(Color.FromArgb(245, 245, 178, 72)))
            using (SolidBrush belly = new SolidBrush(Color.FromArgb(230, 254, 232, 176)))
            using (Pen rim = new Pen(Color.FromArgb(235, 180, 102, 24), 1.6f * s))
            using (SolidBrush eye = new SolidBrush(Color.FromArgb(245, 58, 42, 32)))
            {
                // Tail triangle
                PointF[] tail = new PointF[]
                {
                    new PointF(7f * s, 0f),
                    new PointF(16f * s, -7.5f * s),
                    new PointF(14.5f * s, 0f),
                    new PointF(16f * s, 7.5f * s)
                };
                g.FillPolygon(body, tail);
                g.DrawPolygon(rim, tail);

                // Plump fish body
                RectangleF br = new RectangleF(-14f * s, -8.5f * s, 23f * s, 17f * s);
                g.FillEllipse(body, br);
                g.FillEllipse(belly, -9f * s, -2.5f * s, 14f * s, 8f * s);
                g.DrawEllipse(rim, br);

                // Cute eye & gill accent
                g.FillEllipse(eye, -9.5f * s, -3.5f * s, 3.2f * s, 3.2f * s);
                g.DrawArc(rim, -3f * s, -4.5f * s, 6f * s, 9f * s, -55, 110);
            }
        }

        private void DrawStarBall(Graphics g, float dpi, double phase)
        {
            float r = 13.5f * dpi;
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddEllipse(-r * 1.45f, -r * 1.45f, r * 2.9f, r * 2.9f);
                using (PathGradientBrush glow = new PathGradientBrush(gp))
                {
                    glow.CenterColor = Color.FromArgb(145, 129, 140, 248);
                    glow.SurroundColors = new Color[] { Color.FromArgb(0, 129, 140, 248) };
                    g.FillPath(glow, gp);
                }
            }
            using (LinearGradientBrush orb = new LinearGradientBrush(
                new RectangleF(-r, -r, r * 2f, r * 2f),
                Color.FromArgb(245, 196, 210, 255),
                Color.FromArgb(245, 99, 102, 241),
                45f))
            using (Pen rim = new Pen(Color.FromArgb(235, 255, 255, 255), 1.4f * dpi))
            {
                g.FillEllipse(orb, -r, -r, r * 2f, r * 2f);
                g.DrawEllipse(rim, -r, -r, r * 2f, r * 2f);
            }
            DrawFourPointStar(g, 0f, 0f, r * (0.58f + 0.08f * (float)Math.Sin(phase * 6.0)), Color.FromArgb(248, 255, 255, 255));
        }

        private void DrawStarlightWand(Graphics g, float cx, float cy, float dpi, double phase)
        {
            float s = dpi;
            float sway = (float)Math.Sin(phase * 5.2) * 8f * s;
            float starX = cx + sway;
            float starY = cy + 24f * s;

            // Delicate wand rod extending slightly upper-right from cursor
            using (Pen rod = new Pen(Color.FromArgb(220, 110, 124, 245), 2.8f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (Pen rodHi = new Pen(Color.FromArgb(200, 240, 244, 255), 1.0f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(rod, cx + 26f * s, cy - 22f * s, cx, cy);
                g.DrawLine(rodHi, cx + 24f * s, cy - 20f * s, cx + 2f * s, cy - 2f * s);
            }
            // Soft curved lavender string
            using (Pen str = new Pen(Color.FromArgb(190, 165, 180, 252), 1.5f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawBezier(str,
                    new PointF(cx, cy),
                    new PointF(cx + sway * 0.4f, cy + 9f * s),
                    new PointF(starX - sway * 0.25f, cy + 16f * s),
                    new PointF(starX, starY));
            }
            // Glowing dangling star
            float sr = 11f * s;
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddEllipse(starX - sr * 1.5f, starY - sr * 1.5f, sr * 3f, sr * 3f);
                using (PathGradientBrush glow = new PathGradientBrush(gp))
                {
                    glow.CenterColor = Color.FromArgb(160, 0, 122, 255);
                    glow.SurroundColors = new Color[] { Color.FromArgb(0, 0, 122, 255) };
                    g.FillPath(glow, gp);
                }
            }
            DrawFourPointStar(g, starX, starY, sr, Color.FromArgb(250, 255, 252, 224));
        }

        private void DrawFourPointStar(Graphics g, float cx, float cy, float r, Color col)
        {
            float inner = r * 0.28f;
            PointF[] pts = new PointF[]
            {
                new PointF(cx, cy - r),
                new PointF(cx + inner, cy - inner),
                new PointF(cx + r, cy),
                new PointF(cx + inner, cy + inner),
                new PointF(cx, cy + r),
                new PointF(cx - inner, cy + inner),
                new PointF(cx - r, cy),
                new PointF(cx - inner, cy - inner)
            };
            using (SolidBrush b = new SolidBrush(col))
            {
                g.FillPolygon(b, pts);
            }
        }

        private void PushBitmap(Bitmap bmp, int x, int y, int w, int h)
        {
            IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
            IntPtr memDc = NativeMethods.CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;
            try
            {
                hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                oldBitmap = NativeMethods.SelectObject(memDc, hBitmap);
                NativeMethods.SIZE size = new NativeMethods.SIZE(w, h);
                NativeMethods.POINT ptSrc = new NativeMethods.POINT(0, 0);
                NativeMethods.POINT ptDst = new NativeMethods.POINT(x, y);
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
    }

    // Zero-dependency Windows Core Audio peak meter (reads playback speaker scalar only, NEVER records audio)
    internal class SystemAudioMeter : IDisposable
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorCom { }

        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            int NotImpl1();
            [PreserveSig]
            int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice);
        }

        [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig]
            int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
            [PreserveSig]
            int OpenPropertyStore(int stgmAccess, out IntPtr ppProperties);
            [PreserveSig]
            int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
        }

        [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioMeterInformation
        {
            [PreserveSig]
            int GetPeakValue(out float pfPeak);
        }

        private IAudioMeterInformation _meter;
        private string _deviceId = null;
        private DateTime _nextInitUtc = DateTime.MinValue;
        private DateTime _nextDeviceCheckUtc = DateTime.MinValue;

        public float GetPeakLevel()
        {
            try
            {
                DateTime utcNow = DateTime.UtcNow;
                if (_meter != null && utcNow >= _nextDeviceCheckUtc)
                {
                    _nextDeviceCheckUtc = utcNow.AddSeconds(2.5);
                    string curId = QueryDefaultDeviceId();
                    if (!string.Equals(curId, _deviceId, StringComparison.Ordinal))
                    {
                        ReleaseMeter();
                        _nextInitUtc = DateTime.MinValue;
                    }
                }
                if (_meter == null)
                {
                    if (utcNow < _nextInitUtc) return 0f;
                    _nextInitUtc = utcNow.AddSeconds(5);
                    InitMeter();
                    _nextDeviceCheckUtc = utcNow.AddSeconds(2.5);
                }
                if (_meter == null) return 0f;
                float peak;
                int hr = _meter.GetPeakValue(out peak);
                if (hr != 0)
                {
                    ReleaseMeter();
                    return 0f;
                }
                return peak;
            }
            catch
            {
                ReleaseMeter();
                return 0f;
            }
        }

        private string QueryDefaultDeviceId()
        {
            IMMDeviceEnumerator en = null;
            IMMDevice dev = null;
            try
            {
                en = (IMMDeviceEnumerator)(new MMDeviceEnumeratorCom());
                if (en.GetDefaultAudioEndpoint(0, 1, out dev) == 0 && dev != null)
                {
                    string id;
                    if (dev.GetId(out id) == 0) return id;
                }
            }
            catch { }
            finally
            {
                if (dev != null) try { Marshal.ReleaseComObject(dev); } catch { }
                if (en != null) try { Marshal.ReleaseComObject(en); } catch { }
            }
            return null;
        }

        private void InitMeter()
        {
            IMMDeviceEnumerator en = null;
            IMMDevice dev = null;
            try
            {
                en = (IMMDeviceEnumerator)(new MMDeviceEnumeratorCom());
                if (en.GetDefaultAudioEndpoint(0, 1, out dev) == 0 && dev != null)
                {
                    string id;
                    if (dev.GetId(out id) != 0) id = null;
                    Guid iid = typeof(IAudioMeterInformation).GUID;
                    object obj;
                    if (dev.Activate(ref iid, 23, IntPtr.Zero, out obj) == 0 && obj != null)
                    {
                        _meter = (IAudioMeterInformation)obj;
                        _deviceId = id;
                    }
                }
            }
            catch
            {
                ReleaseMeter();
            }
            finally
            {
                if (dev != null) try { Marshal.ReleaseComObject(dev); } catch { }
                if (en != null) try { Marshal.ReleaseComObject(en); } catch { }
            }
        }

        private void ReleaseMeter()
        {
            if (_meter != null)
            {
                try { Marshal.ReleaseComObject(_meter); } catch { }
                _meter = null;
            }
            _deviceId = null;
        }

        public void Dispose()
        {
            ReleaseMeter();
        }
    }

    // Pure-memory gentle procedural WAV sound synthesizer (zero external audio files, off by default)
    internal static class SoftSynthSfx
    {
        private static readonly byte[] PopWav = BuildChirp(520, 780, 65, 0.14);
        private static readonly byte[] BounceWav = BuildChirp(340, 690, 95, 0.15);
        private static readonly byte[] CrunchWav = BuildDoubleTap(480, 620, 95, 0.13);
        private static readonly byte[] LevelUpWav = BuildArpeggio(new double[] { 523.25, 659.25, 783.99 }, 75, 0.15);

        public static void PlayPop() { PlayBytes(PopWav); }
        public static void PlayBounce() { PlayBytes(BounceWav); }
        public static void PlayCrunch() { PlayBytes(CrunchWav); }
        public static void PlayLevelUp() { PlayBytes(LevelUpWav); }

        private static int _playingFlag = 0;
        private static int _lastPlayTick = 0;

        private static void PlayBytes(byte[] wav)
        {
            if (wav == null || wav.Length == 0) return;
            int now = Environment.TickCount;
            if (unchecked(now - _lastPlayTick) < 60) return;
            if (Interlocked.CompareExchange(ref _playingFlag, 1, 0) != 0) return;
            _lastPlayTick = now;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    using (MemoryStream ms = new MemoryStream(wav, false))
                    using (SoundPlayer sp = new SoundPlayer(ms))
                    {
                        sp.PlaySync();
                    }
                }
                catch { }
                finally
                {
                    Interlocked.Exchange(ref _playingFlag, 0);
                }
            });
        }

        private static byte[] BuildChirp(double f0, double f1, int ms, double vol)
        {
            int sr = 22050;
            int n = Math.Max(1, sr * ms / 1000);
            short[] pcm = new short[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / n;
                double env = Math.Sin(t * Math.PI);
                double freq = f0 + (f1 - f0) * t;
                phase += 2.0 * Math.PI * freq / sr;
                pcm[i] = (short)(Math.Sin(phase) * env * vol * 32767.0);
            }
            return WrapWav(pcm, sr);
        }

        private static byte[] BuildDoubleTap(double f1, double f2, int ms, double vol)
        {
            int sr = 22050;
            int n = Math.Max(1, sr * ms / 1000);
            short[] pcm = new short[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / n;
                double local = t < 0.45 ? (t / 0.45) : (t > 0.55 ? ((t - 0.55) / 0.45) : 0.0);
                double env = local > 0 ? Math.Sin(local * Math.PI) : 0.0;
                double freq = t < 0.5 ? f1 : f2;
                phase += 2.0 * Math.PI * freq / sr;
                pcm[i] = (short)(Math.Sin(phase) * env * vol * 32767.0);
            }
            return WrapWav(pcm, sr);
        }

        private static byte[] BuildArpeggio(double[] notes, int noteMs, double vol)
        {
            int sr = 22050;
            int per = Math.Max(1, sr * noteMs / 1000);
            short[] pcm = new short[per * notes.Length];
            for (int k = 0; k < notes.Length; k++)
            {
                double phase = 0;
                for (int i = 0; i < per; i++)
                {
                    double t = (double)i / per;
                    double env = Math.Sin(t * Math.PI);
                    phase += 2.0 * Math.PI * notes[k] / sr;
                    pcm[k * per + i] = (short)(Math.Sin(phase) * env * vol * 32767.0);
                }
            }
            return WrapWav(pcm, sr);
        }

        private static byte[] WrapWav(short[] pcm, int sr)
        {
            int dataBytes = pcm.Length * 2;
            using (MemoryStream ms = new MemoryStream(44 + dataBytes))
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataBytes);
                bw.Write(Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1);
                bw.Write((short)1);
                bw.Write(sr);
                bw.Write(sr * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(Encoding.ASCII.GetBytes("data"));
                bw.Write(dataBytes);
                for (int i = 0; i < pcm.Length; i++) bw.Write(pcm[i]);
                return ms.ToArray();
            }
        }
    }
}
