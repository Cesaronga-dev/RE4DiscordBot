using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace RE4DiscordBot.Bot;

public sealed class KeyboardSpawner
{
    private readonly ILogger<KeyboardSpawner> _logger;

    private const int MaxPorComando = 5;
    private const int DelayEntreTeclas = 100;

    // Control Verdugo
    private int _verdugosSpawneados = 0;
    private DateTime _verdugoCooldownReset = DateTime.MinValue;
    private const int MaxVerdugos = 2;
    private const int VerdugoCooldownMin = 2;

    // Control infinito
    private bool _infiniteActive = false;
    private DateTime _infiniteExpiry = DateTime.MinValue;
    private readonly SemaphoreSlim _infiniteLock = new(1, 1);

    // --- Win32 API Estructuras Corregidas (x64 compatible) ---
    [StructLayout(LayoutKind.Sequential)]
    struct INPUT
    {
        public uint type;
        public InputUnion u;
    }

    [StructLayout(LayoutKind.Explicit)]
    struct InputUnion
    {
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public MOUSEINPUT mi;    // Necesario para el tamaño correcto
        [FieldOffset(0)] public HARDWAREINPUT hi; // Necesario para el tamaño correcto
    }

    [StructLayout(LayoutKind.Sequential)]
    struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    struct HARDWAREINPUT { public uint uMsg; public ushort wParamL; public ushort wParamH; }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr FindWindow(string? lpClassName, string lpWindowName);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetMessageExtraInfo();

    private const int INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_SCANCODE = 0x0008;
    private const uint KEYEVENTF_KEYUP = 0x0002;

    // Mapeo de Hardware ScanCodes (Set 1)
    private static readonly Dictionary<string, ushort> ScanCodesMap = new()
    {
        ["F1"] = 0x3B,
        ["F2"] = 0x3C,
        ["F3"] = 0x3D,
        ["F4"] = 0x3E,
        ["F5"] = 0x3F,
        ["F6"] = 0x40,
        ["F7"] = 0x41,
        ["F8"] = 0x42,
        ["F9"] = 0x43,
        ["F10"] = 0x44,
        ["F11"] = 0x57,
        ["F12"] = 0x58,
        ["-"] = 0x0C,
        ["="] = 0x0D,
        ["z"] = 0x2C,
        ["x"] = 0x2D,
        ["c"] = 0x2E,
        ["b"] = 0x30,
        ["n"] = 0x31,
        ["k"] = 0x25,
    };

    public static readonly Dictionary<string, string> EnemyKeyMap = new()
    {
        ["infinito"] = "F1",
        ["ganado"] = "F2",
        ["monje"] = "F3",
        ["soldado"] = "F4",
        ["bruto"] = "F5",
        ["novistador"] = "F6",
        ["salvador"] = "F7",
        ["garrador"] = "F8",
        ["arana"] = "F9",
        ["verdugo"] = "F10",
        ["lobo"] = "F11",
        ["EnemyMagnet"] = "F12",
        ["Speedy"] = "-",
        ["Slowy"] = "=",
        ["money"] = "z",
        ["ImBroke"] = "x",
        ["Bandana"] = "c",
        ["Change"] = "b",
        ["Biggy"] = "n",
        ["Smally"] = "k"


        //f12 mover enemigos a mi
        //- aumentar la velocidad de enemigos
        //= reducir velocidad de enemigos
        //z aumenta las pesetas en 10k
        //x disminuye las pesetas en 10k
        //c Municion infinita
        //b cambio de personaje
        //n Aumenta tamanio de enemigos
        //k reduce tamanio de enemigos
    };

    private static readonly string[] WindowTitles =
    [
        "BIOHAZARD RE:4",
        "RESIDENT EVIL 4",
        "RESIDENT EVIL 4 BIOHAZARD RE4",
    ];

    public KeyboardSpawner(ILogger<KeyboardSpawner> logger)
    {
        _logger = logger;
    }

    private IntPtr GetGameWindow()
    {
        foreach (var title in WindowTitles)
        {
            var hwnd = FindWindow(null, title);
            if (hwnd != IntPtr.Zero) return hwnd;
        }
        return IntPtr.Zero;
    }
    private bool PressKey(string tecla)
    {
        if (!ScanCodesMap.TryGetValue(tecla, out var sc))
        {
            _logger.LogWarning("Tecla desconocida en el mapa de ScanCodes: {Tecla}", tecla);
            return false;
        }

        var hwnd = GetGameWindow();
        if (hwnd == IntPtr.Zero)
        {
            _logger.LogWarning("⚠️ No se encontró la ventana del juego para enviar {Tecla}", tecla);
            return false;
        }

        SetForegroundWindow(hwnd);
        Thread.Sleep(150); // Delay para asegurar foco

        INPUT[] inputs = new INPUT[1];
        int size = Marshal.SizeOf(typeof(INPUT));

        // Presionar
        inputs[0].type = 1; // KEYBOARD
        inputs[0].u.ki.wVk = 0;
        inputs[0].u.ki.wScan = sc;
        inputs[0].u.ki.dwFlags = KEYEVENTF_SCANCODE;
        inputs[0].u.ki.dwExtraInfo = GetMessageExtraInfo();
        uint r1 = SendInput(1, inputs, size);

        // MANTENER PRESIONADA (150ms es perfecto para scripts de REFramework)
        Thread.Sleep(150);

        // Soltar
        inputs[0].u.ki.dwFlags = KEYEVENTF_SCANCODE | KEYEVENTF_KEYUP;
        uint r2 = SendInput(1, inputs, size);

        return r1 > 0 && r2 > 0;
    }

    // --- El resto de tus métodos permanecen igual, llamando al nuevo PressKey ---

    public async Task<(bool ok, string mensaje)> ToggleInfiniteAsync()
    {
        await _infiniteLock.WaitAsync();
        try
        {
            if (_infiniteActive && DateTime.UtcNow < _infiniteExpiry)
            {
                var restante = (_infiniteExpiry - DateTime.UtcNow).TotalSeconds;
                return (false, $"Ya está activo, faltan {restante:F0} segundos.");
            }

            _infiniteActive = true;
            _infiniteExpiry = DateTime.UtcNow.AddSeconds(10);

            if (!PressKey("F1"))
                return (false, "No se encontró la ventana del juego.");

            _ = Task.Run(async () =>
            {
                await Task.Delay(20_000);
                PressKey("F1");
                _infiniteActive = false;
                _logger.LogInformation("⏰ Enemigos infinitos desactivados");
            });

            return (true, "OK");
        }
        finally
        {
            _infiniteLock.Release();
        }
    }
    public async Task<(bool ok, string mensaje)> EncenderBaileImprovisadoAsync()
    {
        if (GetGameWindow() == IntPtr.Zero)
            return (false, "No se encontró la ventana del juego.");

        await Task.Run(async () =>
        {
            // ── ACTIVAR ──────────────────────────────────────────

            // Paso 1: Atraer todos los enemigos hacia el jugador (F12)
            PressKey(EnemyKeyMap["EnemyMagnet"]);

            // Paso 2: Aumentar velocidad de enemigos x3 (presiona "-" tres veces)
            for (int i = 0; i < 10; i++)
            {
                PressKey(EnemyKeyMap["Speedy"]);
            }

            // Paso 3: Reducir tamaño de enemigos (k)
            for (int i = 0; i < 10; i++)
            {
                PressKey(EnemyKeyMap["Smally"]);
            }

            // Paso 4: Activar munición infinita (c)
            PressKey(EnemyKeyMap["Bandana"]);

            _logger.LogInformation("⏰ Baile Improvisado activado.");
        });

        return (true, "OK");
    }
    public async Task<(bool ok, string mensaje)> ApagarBaileImprovisdoAsync()
    {
        if (GetGameWindow() == IntPtr.Zero)
            return (false, "No se encontró la ventana del juego.");

        await Task.Run(async () =>
        {
            // ── DESACTIVAR (mismas teclas en orden inverso) ───────

            // Revertir munición infinita (c — toggle off)
            PressKey(EnemyKeyMap["Bandana"]);

            // Revertir velocidad x3 — presionar Slowy 3 veces para contrarrestar los 3 Speedy
            for (int i = 0; i < 10; i++)
            {
                PressKey(EnemyKeyMap["Slowy"]);
            }

            // Revertir tamaño de enemigos (k — toggle off)
            for (int i = 0; i < 10; i++)
            {
                PressKey(EnemyKeyMap["Biggy"]);
            }

            
            _logger.LogInformation("⏰ Baile Improvisado desactivado");
        });

        return (true, "OK");
    }

    public async Task<(bool ok, string mensaje)> SpawnAsync(string tipo, int cantidad)
    {
        tipo = tipo.ToLower().Trim();

        if (!EnemyKeyMap.TryGetValue(tipo, out var tecla))
            return (false, $"Tipo desconocido: {tipo}");

        if (tipo == "verdugo")
        {
            if (DateTime.UtcNow >= _verdugoCooldownReset)
            {
                _verdugosSpawneados = 0;
                _verdugoCooldownReset = DateTime.UtcNow.AddMinutes(VerdugoCooldownMin);
            }

            if (_verdugosSpawneados >= MaxVerdugos)
            {
                var restante = (_verdugoCooldownReset - DateTime.UtcNow).TotalSeconds;
                return (false, $"Límite de Verdugos alcanzado. Espera {restante:F0}s.");
            }
            cantidad = Math.Min(cantidad, MaxVerdugos - _verdugosSpawneados);
        }

        cantidad = Math.Clamp(cantidad, 1, MaxPorComando);

        if (GetGameWindow() == IntPtr.Zero)
            return (false, "No se encontró la ventana del juego.");

        await Task.Run(async () =>
        {
            for (int i = 0; i < cantidad; i++)
            {
                PressKey(tecla);
                if (i < cantidad - 1)
                    await Task.Delay(DelayEntreTeclas);
            }
        });

        if (tipo == "verdugo")
            _verdugosSpawneados += cantidad;

        return (true, $"OK:{cantidad}");
    }
    public async Task<(bool ok, string mensaje)> DarPesetasAsync()
    {
        if (GetGameWindow() == IntPtr.Zero)
            return (false, "No se encontró la ventana del juego.");

        await Task.Run(async () =>
        {
            // Presiona "z" 10 veces para sumar 10,000 x 10 = 100,000 pesetas
            for (int i = 0; i < 50; i++)
            {
                PressKey(EnemyKeyMap["money"]);
            }
        });

        return (true, "OK");
    }

    public async Task<(bool ok, string mensaje)> QuitarPesetasAsync()
    {
        if (GetGameWindow() == IntPtr.Zero)
            return (false, "No se encontró la ventana del juego.");

        await Task.Run(async () =>
        {
            // Presiona "x" 10 veces para restar 10,000 x 10 = 100,000 pesetas
            for (int i = 0; i < 50; i++)
            {
                PressKey(EnemyKeyMap["ImBroke"]);
            }
        });

        return (true, "OK");
    }
}