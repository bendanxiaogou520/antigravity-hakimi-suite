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
        private double _dustTimer = 0;
        private int _runCycleIdx = 0;
        private readonly int[] _runSeq = new int[] { 0, 1, 2, 1 };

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

        // Tsundere lines
        private readonly string[] _petLines = new string[] {
            "哼，别乱摸猫耳啦！",
            "就、就让你摸一下哦…",
            "毛都给你揉乱了笨蛋！",
            "别以为摸头我就会夸你！",
            "唔…看在你勤快的份上"
        };
        private readonly string[] _dragLines = new string[] {
            "喂！快放我下来啦！",
            "拎太高了笨蛋！",
            "别晃啦，要晕了！",
            "本小姐可是有尊严的！"
        };
        private readonly string[] _landLines = new string[] {
            "稳稳落地，哼～",
            "下次放轻点啦！",
            "才没有吓到呢…"
        };
        private readonly string[] _peekLines = new string[] {
            "暗中观察中…",
            "猜猜我在哪～",
            "点我一下就出来哦"
        };
        private readonly string[] _typingLines = new string[] {
            "哇，手速好快呀！",
            "键盘要冒烟啦笨蛋！",
            "敲这么快是在赶工吗？"
        };
        private readonly string[] _careLines = new string[] {
            "喂，喝口水歇会儿吧～",
            "盯屏幕好久啦，活动下脖子！",
            "累了就伸个懒腰嘛，笨蛋～",
            "记得眨眨眼，别变近视猫啦！"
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
            _nextCareBubbleAt = _lastTime + 1680 + _rng.Next(0, 420); // 28~35 min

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

            ShowBubble("哼，本小姐来陪你啦～", 3.2);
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

        private SkinPack LoadSkinPack(string dir, float baseH, string idleA, string idleB, string idleC,
            bool useBForPet, float iconCrop, float iconTop)
        {
            SkinPack pack = new SkinPack();
            pack.BaseLogicalHeight = baseH;
            pack.RunRight[0] = LoadBitmapCopy(Path.Combine(dir, "run_1.png"), out pack.RunLeft[0]);
            pack.RunRight[1] = LoadBitmapCopy(Path.Combine(dir, "run_2.png"), out pack.RunLeft[1]);
            pack.RunRight[2] = LoadBitmapCopy(Path.Combine(dir, "run_3.png"), out pack.RunLeft[2]);
            pack.IdleARight = LoadBitmapCopy(Path.Combine(dir, idleA), out pack.IdleALeft);
            pack.IdleBRight = LoadBitmapCopy(Path.Combine(dir, idleB), out pack.IdleBLeft);
            pack.IdleCRight = LoadBitmapCopy(Path.Combine(dir, idleC), out pack.IdleCLeft);

            // Hot-pluggable optional drag.png & pet.png (auto-detected when dropped into folder!)
            string dragPath = Path.Combine(dir, "drag.png");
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

            string petPath = Path.Combine(dir, "pet.png");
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

        private void LoadSkins()
        {
            string assetsDir = Path.Combine(_baseDir, "assets");
            _tallPack = LoadSkinPack(
                Path.Combine(assetsDir, "tall"), 195f,
                "idle_arms.png", "idle_point.png", "idle_sit.png",
                true, 0.34f, 0.02f
            );
            _chibiPack = LoadSkinPack(
                Path.Combine(assetsDir, "chibi"), 145f,
                "idle_wave.png", "idle_sit.png", "idle_sleep.png",
                false, 0.62f, 0.00f
            );
        }

        private void ShowBubble(string text, double seconds)
        {
            if (string.IsNullOrEmpty(text)) return;
            _bubbleText = text;
            _bubbleTotal = Math.Max(1.0, seconds);
            _bubbleRemaining = _bubbleTotal;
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
            ShowBubble(_skin == PetSkin.Tall ? "本小姐闪亮登场～" : "变身 Q 版哈基米喵！", 2.4);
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
            if (mode == PatrolMode.SmartDual) ShowBubble("智能双栖模式开启！", 2.2);
            else if (mode == PatrolMode.TaskbarOnly) ShowBubble("去任务栏上兜风咯～", 2.2);
            else ShowBubble("只在输入框上陪你啦", 2.2);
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
                ShowBubble(_clickThrough ? "已开启防误触穿透（托盘可关）" : "可以重新摸我头啦～", 2.8);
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
                ShowBubble(_dragLines[_rng.Next(_dragLines.Length)], 2.4);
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
                    ShowBubble("哼，被你发现啦！", 2.0);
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
            }
        }

        private void TriggerHeadpat()
        {
            _state = PetState.Petting;
            _stateTimer = 2.4;
            _tiltAngle = 0f;
            _landingSquash = 0.08f;
            ShowBubble(_petLines[_rng.Next(_petLines.Length)], 2.5);
            SpawnHearts(5);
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
            Color[] palette = new Color[] {
                Color.FromArgb(180, 165, 180, 252),
                Color.FromArgb(170, 244, 114, 182),
                Color.FromArgb(180, 253, 224, 71),
                Color.FromArgb(165, 147, 197, 253)
            };
            for (int i = 0; i < count; i++)
            {
                _particles.Add(new StarDust
                {
                    X = _worldX - _facing * (20f + (float)_rng.NextDouble() * 20f) * _dpiScale,
                    Y = _worldY - (6f + (float)_rng.NextDouble() * 20f) * _dpiScale,
                    Vx = -_facing * (12f + (float)_rng.NextDouble() * 28f) * _dpiScale,
                    Vy = -(14f + (float)_rng.NextDouble() * 30f) * _dpiScale,
                    Life = 0,
                    MaxLife = 0.55f + (float)_rng.NextDouble() * 0.45f,
                    Size = (3f + (float)_rng.NextDouble() * 3.5f) * _dpiScale,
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
                Match mText = Regex.Match(raw, "\"text\"\\s*:\\s*\"([^\"]+)\"");
                Match mEvt = Regex.Match(raw, "\"event\"\\s*:\\s*\"([^\"]+)\"");
                if (!mText.Success) return;

                string evt = mEvt.Success ? mEvt.Groups[1].Value : "";
                string text = Regex.Unescape(mText.Groups[1].Value);

                // Don't interrupt user dragging, and throttle frequent pre_tool bubbles
                if (_state == PetState.Dragging) return;
                if (evt == "stop")
                {
                    ShowBubble(text, 4.5);
                    if (_state != PetState.Petting && _state != PetState.EdgePeek && _state != PetState.Falling)
                    {
                        SpawnHearts(2);
                    }
                }
                else if (now - _lastToolBubbleAt >= 4.2)
                {
                    _lastToolBubbleAt = now;
                    ShowBubble(text, 3.6);
                }
            }
            catch { }
        }

        private void OnTick(object sender, EventArgs e)
        {
            try
            {
                double now = _clock.Elapsed.TotalSeconds;
                float dt = (float)(now - _lastTime);
                _lastTime = now;
                if (dt > 0.08f) dt = 0.08f;

                UpdateTargetRunway(now);
                PollAntigravityState(now);
                if (!_isShowing) return;

                // Occasional tsundere care reminder (~30 min)
                if (_careBubble && now >= _nextCareBubbleAt && _state != PetState.Dragging)
                {
                    _nextCareBubbleAt = now + 1740 + _rng.Next(0, 480);
                    ShowBubble(_careLines[_rng.Next(_careLines.Length)], 5.0);
                }

                // Typing rhythm bounce (zero keylogging!)
                if (_typingReact && _state != PetState.Dragging && _state != PetState.Falling && _state != PetState.EdgePeek)
                {
                    _typingJumpCooldown -= dt;
                    _typingBubbleCooldown -= dt;
                    int kps = GetKeysPerSecond();
                    if (kps >= 3 && _typingJumpCooldown <= 0)
                    {
                        _typingJumpCooldown = 0.28;
                        _landingSquash = 0.07f;
                        if (kps >= 6)
                        {
                            SpawnStarDust(2);
                            if (_typingBubbleCooldown <= 0)
                            {
                                _typingBubbleCooldown = 14.0;
                                ShowBubble(_typingLines[_rng.Next(_typingLines.Length)], 2.8);
                            }
                        }
                    }
                }

                StepAnimation(dt);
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
            _facing = _targetX >= _worldX ? 1f : -1f;
            _speed = (_skin == PetSkin.Tall
                ? (96f + (float)_rng.NextDouble() * 52f)
                : (85f + (float)_rng.NextDouble() * 47f)) * _dpiScale;
            _state = PetState.Running;
            _stateTimer = 2.6 + _rng.NextDouble() * 3.2;
        }

        private void PickNextIdle()
        {
            double roll = _rng.NextDouble();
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

        private void StepAnimation(float dt)
        {
            _breathPhase += dt * 3.0;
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
                    if (_vy > 320f * _dpiScale)
                    {
                        _landingSquash = 0.14f;
                        ShowBubble(_landLines[_rng.Next(_landLines.Length)], 2.0);
                    }
                    _vy = 0f;
                    _vx = 0f;
                    _tiltAngle = 0f;
                    PickNextIdle();
                }
            }
            else if (_state == PetState.Petting)
            {
                _stateTimer -= dt;
                _tiltAngle = (float)Math.Sin(_breathPhase * 2.8) * 3.5f;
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
                _tiltAngle += (0f - _tiltAngle) * Math.Min(1f, dt * 10f);
                _stateTimer -= dt;

                if (_state == PetState.Running)
                {
                    _runAnimTime += dt;
                    if (_runAnimTime >= 0.135)
                    {
                        _runAnimTime -= 0.135;
                        _runCycleIdx = (_runCycleIdx + 1) % _runSeq.Length;
                    }

                    float dx = _targetX - _worldX;
                    float step = _speed * dt;
                    if (Math.Abs(dx) <= step)
                    {
                        _worldX = _targetX;
                        PickNextIdle();
                    }
                    else
                    {
                        _facing = dx > 0 ? 1f : -1f;
                        _worldX += _facing * step;
                        if (_stateTimer <= 0) PickNextIdle();
                    }

                    _dustTimer -= dt;
                    if (_dustTimer <= 0)
                    {
                        _dustTimer = 0.13 + _rng.NextDouble() * 0.10;
                        SpawnStarDust(1);
                    }
                }
                else
                {
                    if (_skin == PetSkin.Chibi && _state == PetState.IdleC)
                    {
                        _sleepZTimer -= dt;
                        if (_sleepZTimer <= 0)
                        {
                            _sleepZTimer = 0.95;
                            _sleepZs.Add(new SleepZ
                            {
                                X = 26f * _dpiScale + (float)_rng.NextDouble() * 10f * _dpiScale,
                                Y = -(92f * _petScale) * _dpiScale,
                                Life = 0,
                                MaxLife = 2.0f,
                                Size = 12f * _dpiScale
                            });
                        }
                    }

                    if (_stateTimer <= 0) PickNextRun();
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

                // Subtle squash/stretch on landing or typing bounce
                float sx = 1f + _landingSquash * 0.65f;
                float sy = 1f - _landingSquash * 0.85f;
                float drawW = rawW * sx;
                float drawH = rawH * sy;

                float yOffset = 0f;
                if (_state == PetState.Running && !_paused)
                {
                    int idx = _runSeq[_runCycleIdx];
                    float hop = _skin == PetSkin.Tall ? -9f : -7f;
                    yOffset = (idx == 1 ? hop : -1f) * _dpiScale * _petScale;
                }
                else if (_state == PetState.IdleA || _state == PetState.IdleB)
                {
                    yOffset = (float)Math.Sin(_breathPhase * 1.3) * 1.6f * _dpiScale;
                }

                // Ground contact shadow (fade out when high in the air)
                if (_state != PetState.Dragging && _state != PetState.EdgePeek && _state != PetState.Falling)
                {
                    bool isSitting = (_skin == PetSkin.Tall && _state == PetState.IdleC)
                                  || (_skin == PetSkin.Chibi && (_state == PetState.IdleB || _state == PetState.IdleC));
                    float baseShadowW = _skin == PetSkin.Tall ? (isSitting ? 96f : 62f) : (isSitting ? 86f : 72f);
                    float shadowW = Math.Max(28f, baseShadowW * _petScale * _dpiScale + yOffset * 1.1f);
                    float shadowH = 9f * _petScale * _dpiScale;
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(52, 99, 102, 241)))
                    {
                        g.FillEllipse(sb, localFeetX - shadowW / 2f, localFeetY - shadowH / 2f, shadowW, shadowH);
                    }
                }

                // Draw starlight dust trail (convert world coords into local overlay coords)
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
                        g.FillEllipse(cb, lx - r * 0.22f, ly - r * 0.22f, r * 0.44f, r * 0.44f);
                    }
                }

                // Draw Hakimi sprite with optional pendulum tilt when dragged / patted
                GraphicsState gs = g.Save();
                float pivotX = localFeetX;
                float pivotY = _state == PetState.Dragging ? (localFeetY - drawH * 0.85f) : localFeetY;
                g.TranslateTransform(pivotX, pivotY);
                if (Math.Abs(_tiltAngle) > 0.1f) g.RotateTransform(_tiltAngle);
                g.TranslateTransform(-pivotX, -pivotY);
                g.DrawImage(sp, new RectangleF(localFeetX - drawW / 2f, localFeetY - drawH + yOffset, drawW, drawH));
                g.Restore(gs);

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
                    int a = Math.Max(0, Math.Min(220, (int)(alphaWave * 215)));
                    float fontSize = z.Size * (0.75f + t * 0.55f);
                    using (Font f = new Font("Segoe UI", Math.Max(7f, fontSize), FontStyle.Bold, GraphicsUnit.Pixel))
                    using (SolidBrush zb = new SolidBrush(Color.FromArgb(a, 196, 181, 253)))
                    {
                        g.DrawString("z", f, zb, localFeetX + z.X, localFeetY + z.Y);
                    }
                }

                // Draw sleek frosted speech bubble above Hakimi's head
                if (_bubbleRemaining > 0 && !string.IsNullOrEmpty(_bubbleText))
                {
                    float fade = 1f;
                    if (_bubbleRemaining < 0.45) fade = (float)(_bubbleRemaining / 0.45);
                    else if (_bubbleTotal - _bubbleRemaining < 0.16) fade = (float)((_bubbleTotal - _bubbleRemaining) / 0.16);
                    int bgA = (int)(228 * fade);
                    int bdA = (int)(165 * fade);
                    int txA = (int)(248 * fade);

                    using (Font bf = new Font("Microsoft YaHei UI", 12f * _dpiScale, FontStyle.Regular, GraphicsUnit.Pixel))
                    {
                        SizeF ts = g.MeasureString(_bubbleText, bf);
                        float padX = 12f * _dpiScale;
                        float padY = 6f * _dpiScale;
                        float bw = Math.Min(_winW - 14f * _dpiScale, ts.Width + padX * 2f);
                        float bh = ts.Height + padY * 2f;
                        float bx = Math.Max(7f * _dpiScale, Math.Min(_winW - bw - 7f * _dpiScale, localFeetX - bw / 2f));
                        float by = Math.Max(6f * _dpiScale, localFeetY - drawH + yOffset - bh - 12f * _dpiScale);

                        RectangleF rect = new RectangleF(bx, by, bw, bh);
                        using (GraphicsPath path = RoundedRect(rect, 11f * _dpiScale))
                        using (SolidBrush bg = new SolidBrush(Color.FromArgb(bgA, 28, 25, 48)))
                        using (Pen pen = new Pen(Color.FromArgb(bdA, 155, 135, 245), Math.Max(1f, 1.2f * _dpiScale)))
                        {
                            g.FillPath(bg, path);
                            g.DrawPath(pen, path);
                        }

                        // Tiny speech pointer triangle
                        float triX = Math.Max(bx + 14f * _dpiScale, Math.Min(bx + bw - 14f * _dpiScale, localFeetX));
                        PointF[] tri = new PointF[] {
                            new PointF(triX - 5f * _dpiScale, by + bh - 1f),
                            new PointF(triX + 5f * _dpiScale, by + bh - 1f),
                            new PointF(triX, by + bh + 6f * _dpiScale)
                        };
                        using (SolidBrush bg = new SolidBrush(Color.FromArgb(bgA, 28, 25, 48)))
                        {
                            g.FillPolygon(bg, tri);
                        }

                        using (SolidBrush tb = new SolidBrush(Color.FromArgb(txA, 244, 242, 255)))
                        using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
                        {
                            g.DrawString(_bubbleText, bf, tb, rect, sf);
                        }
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
