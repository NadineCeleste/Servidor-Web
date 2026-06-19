namespace ServidorWeb;

public static class Logger
{
    private static readonly object _lock = new();
    private static string _logDir = "logs";

    public static void SetLogDirectory(string dir)
    {
        _logDir = dir;
        Directory.CreateDirectory(_logDir);
    }

    public static void Log(string mensaje, string? ip = null)
    {
        string fecha   = DateTime.Now.ToString("yyyy-MM-dd");
        string hora    = DateTime.Now.ToString("HH:mm:ss");
        string archivo = Path.Combine(_logDir, $"{fecha}.log");
        string ipPart  = ip is not null ? $"[{ip}] " : "";
        string linea   = $"[{hora}] {ipPart}{mensaje}";

        lock (_lock)
        {
            File.AppendAllText(archivo, linea + Environment.NewLine);
        }

        Console.WriteLine(linea);
    }
}
