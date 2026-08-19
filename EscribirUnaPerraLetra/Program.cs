using System.Runtime.InteropServices;

namespace RE4AutoTest;

class Program
{
    // --- Win32 API x64 ---
    [StructLayout(LayoutKind.Sequential)]
    struct INPUT { public uint type; public InputUnion u; }

    [StructLayout(LayoutKind.Explicit)]
    struct InputUnion
    {
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    struct HARDWAREINPUT { public uint uMsg; public ushort wParamL; public ushort wParamH; }

    [DllImport("user32.dll")] private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
    [DllImport("user32.dll")] private static extern IntPtr FindWindow(string? lpClassName, string lpWindowName);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern IntPtr GetMessageExtraInfo();

    private const uint KEYEVENTF_SCANCODE = 0x0008;
    private const uint KEYEVENTF_KEYUP = 0x0002;

    // Diccionario con los nombres y sus ScanCodes
    private static readonly Dictionary<string, ushort> TeclasF = new()
    {
        ["F2"] = 0x3C,
        ["F3"] = 0x3D,
        ["F4"] = 0x3E,
        ["F5"] = 0x3F,
        ["F6"] = 0x40,
        ["F7"] = 0x41,
        ["F8"] = 0x42,
        ["F9"] = 0x43,
        ["F10"] = 0x44,
        ["F11"] = 0x57
    };

    static void Main()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("==================================================");
        Console.WriteLine("   RE4 ULTIMATE TRAINER - AUTO TEST LOOP");
        Console.WriteLine("==================================================");
        Console.ResetColor();
        Console.WriteLine("1. Abre RE4 y entra en una partida.");
        Console.WriteLine("2. Este programa recorrerá de F1 a F11 cada 10 seg.");
        Console.WriteLine("3. Ejecuta como ADMINISTRADOR.");
        Console.WriteLine("\nPresiona ENTER para comenzar el ciclo...");
        Console.ReadLine();

        // 1. Intentar buscar el juego primero
        IntPtr hwnd = GetGameWindow();
        if (hwnd == IntPtr.Zero)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("❌ ERROR: No se encontró la ventana de RE4.");
            Console.WriteLine("Asegúrate de que el juego esté abierto.");
            return;
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("✅ Juego detectado. Iniciando secuencia...");
        Console.ResetColor();

        foreach (var tecla in TeclasF)
        {
            // Poner el juego al frente en cada iteración por seguridad
            SetForegroundWindow(hwnd);
            Thread.Sleep(500);

            Console.WriteLine($"\n[{DateTime.Now:HH:mm:ss}] 🎹 Enviando tecla: {tecla.Key} (0x{tecla.Value:X2})");

            bool resultado = EnviarTeclaHardware(tecla.Value);

            if (resultado)
                Console.WriteLine($"   -> Comando enviado. Esperando 10 segundos...");
            else
                Console.WriteLine($"   -> ❌ Falló el envío de SendInput.");

            // Espera antes de la siguiente tecla
            Thread.Sleep(10000);
        }

        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("\n==================================================");
        Console.WriteLine("   PRUEBA FINALIZADA");
        Console.WriteLine("==================================================");
        Console.ResetColor();
        Console.ReadLine();
    }

    static IntPtr GetGameWindow()
    {
        string[] titles = { "BIOHAZARD RE:4", "RESIDENT EVIL 4", "Sin título: Bloc de notas" };
        foreach (var t in titles)
        {
            IntPtr h = FindWindow(null, t);
            if (h != IntPtr.Zero) return h;
        }
        return IntPtr.Zero;
    }

    static bool EnviarTeclaHardware(ushort scanCode)
    {
        INPUT[] inputs = new INPUT[1];
        int size = Marshal.SizeOf(typeof(INPUT));

        // Presionar
        inputs[0].type = 1; // KEYBOARD
        inputs[0].u.ki.wVk = 0;
        inputs[0].u.ki.wScan = scanCode;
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
}