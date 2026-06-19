using System.Text.Json;
using ServidorWeb;

// ── Leer configuración externa (requisitos 3 y 4) ──────────────────────────
string configPath = Path.Combine(AppContext.BaseDirectory, "config.json");

if (!File.Exists(configPath))
{
    Console.Error.WriteLine($"[ERROR] No se encontró config.json en: {configPath}");
    return;
}

using JsonDocument doc = JsonDocument.Parse(await File.ReadAllTextAsync(configPath));
JsonElement root = doc.RootElement;

int    puerto      = root.GetProperty("puerto").GetInt32();
string carpetaRaiz = root.GetProperty("carpetaRaiz").GetString() ?? "wwwroot";

// Resolver ruta relativa al directorio del ejecutable
if (!Path.IsPathRooted(carpetaRaiz))
    carpetaRaiz = Path.Combine(AppContext.BaseDirectory, carpetaRaiz);

if (!Directory.Exists(carpetaRaiz))
{
    Console.Error.WriteLine($"[ERROR] La carpeta raíz no existe: {carpetaRaiz}");
    return;
}

// ── Inicializar logger ──────────────────────────────────────────────────────
string logsDir = Path.Combine(AppContext.BaseDirectory, "logs");
Logger.SetLogDirectory(logsDir);
Logger.Log($"Configuración cargada | Puerto: {puerto} | Raíz: {carpetaRaiz}");

// ── Iniciar servidor ────────────────────────────────────────────────────────
var servidor = new HttpServer(puerto, carpetaRaiz);

// Ctrl+C para detener limpiamente
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    Logger.Log("Señal de detención recibida (Ctrl+C).");
    cts.Cancel();
};

await servidor.IniciarAsync(cts.Token);
