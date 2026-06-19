namespace ServidorWeb;

/// <summary>
/// Procesa cada request HTTP y devuelve la respuesta adecuada.
/// </summary>
public class RequestHandler
{
    private readonly string _carpetaRaiz;

    public RequestHandler(string carpetaRaiz)
    {
        _carpetaRaiz = Path.GetFullPath(carpetaRaiz);
    }

    public async Task ManejarAsync(HttpRequest req, Stream stream, string ip)
    {
        // Log de la solicitud con IP (requisito 9)
        Logger.Log($"{req.Metodo} {req.RutaRaw}", ip);

        // Método no soportado
        if (req.Metodo != "GET" && req.Metodo != "POST")
        {
            await EnviarTexto(stream, 405, "Method Not Allowed", "Método no soportado.", ip, req);
            return;
        }

        // --- POST: solo loguear datos recibidos (requisito 6) ---
        if (req.Metodo == "POST")
        {
            Logger.Log($"POST datos recibidos: {req.Cuerpo}", ip);

            // Log de query params si los hay (requisito 7)
            if (req.QueryParams.Count > 0)
                Logger.Log($"Query params: {FormatearParams(req.QueryParams)}", ip);

            await EnviarTexto(stream, 200, "OK", "Datos recibidos correctamente.", ip, req);
            return;
        }

        // --- GET ---

        // Log de query params (requisito 7)
        if (req.QueryParams.Count > 0)
            Logger.Log($"Query params: {FormatearParams(req.QueryParams)}", ip);

        // Resolver ruta del archivo
        string rutaRelativa = req.Ruta;
        if (string.IsNullOrEmpty(rutaRelativa) || rutaRelativa == "/")
            rutaRelativa = "/index.html";
        else if (rutaRelativa.EndsWith('/'))
            rutaRelativa += "index.html";

        // Sanitizar: evitar path traversal
        rutaRelativa = rutaRelativa.Replace('/', Path.DirectorySeparatorChar);
        rutaRelativa = rutaRelativa.Replace('\\', Path.DirectorySeparatorChar);
        string rutaCompleta = Path.GetFullPath(Path.Combine(_carpetaRaiz, rutaRelativa.TrimStart(Path.DirectorySeparatorChar)));

        // Verificar que sigue dentro de la carpeta raíz
        if (!rutaCompleta.StartsWith(_carpetaRaiz, StringComparison.OrdinalIgnoreCase))
        {
            await Enviar404(stream, ip, req);
            return;
        }

        if (!File.Exists(rutaCompleta))
        {
            await Enviar404(stream, ip, req);
            return;
        }

        // Leer y servir el archivo estático
        byte[] contenido  = await File.ReadAllBytesAsync(rutaCompleta);
        string extension  = Path.GetExtension(rutaCompleta).ToLowerInvariant();
        string mime       = HttpResponse.ObtenerMime(extension);
        bool   aceptaGzip = AceptaGzip(req);

        var resp = new HttpResponse
        {
            StatusCode  = 200,
            StatusText  = "OK",
            ContentType = mime,
            Cuerpo      = contenido
        };

        await resp.EnviarAsync(stream, aceptaGzip);
    }

    // --- Helpers ---

    private static async Task EnviarTexto(Stream stream, int code, string status, string cuerpo, string ip, HttpRequest req)
    {
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(cuerpo);
        var resp = new HttpResponse
        {
            StatusCode  = code,
            StatusText  = status,
            ContentType = "text/plain; charset=utf-8",
            Cuerpo      = bytes
        };
        await resp.EnviarAsync(stream, AceptaGzip(req));
    }

    private async Task Enviar404(Stream stream, string ip, HttpRequest req)
    {
        Logger.Log($"404 - Archivo no encontrado: {req.Ruta}", ip);

        string ruta404 = Path.Combine(_carpetaRaiz, "404.html");
        byte[] cuerpo;

        if (File.Exists(ruta404))
            cuerpo = await File.ReadAllBytesAsync(ruta404);
        else
            cuerpo = System.Text.Encoding.UTF8.GetBytes("<h1>404 - No encontrado</h1>");

        var resp = new HttpResponse
        {
            StatusCode  = 404,
            StatusText  = "Not Found",
            ContentType = "text/html; charset=utf-8",
            Cuerpo      = cuerpo
        };

        await resp.EnviarAsync(stream, AceptaGzip(req));
    }

    private static bool AceptaGzip(HttpRequest req) =>
        req.Headers.TryGetValue("Accept-Encoding", out string? enc) &&
        enc.Contains("gzip", StringComparison.OrdinalIgnoreCase);

    private static string FormatearParams(Dictionary<string, string> p) =>
        string.Join(", ", p.Select(kv => $"{kv.Key}={kv.Value}"));
}
