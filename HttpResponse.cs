using System.IO.Compression;

namespace ServidorWeb;

/// <summary>
/// Construye y escribe una respuesta HTTP cruda al stream del socket.
/// Soporta compresión gzip (requisito 8).
/// </summary>
public class HttpResponse
{
    public int    StatusCode { get; set; } = 200;
    public string StatusText { get; set; } = "OK";
    public string ContentType { get; set; } = "text/html; charset=utf-8";
    public byte[] Cuerpo      { get; set; } = Array.Empty<byte>();

    private static readonly Dictionary<string, string> MimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".html"] = "text/html; charset=utf-8",
        [".css"]  = "text/css; charset=utf-8",
        [".js"]   = "application/javascript; charset=utf-8",
        [".json"] = "application/json",
        [".png"]  = "image/png",
        [".jpg"]  = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"]  = "image/gif",
        [".svg"]  = "image/svg+xml",
        [".ico"]  = "image/x-icon",
        [".txt"]  = "text/plain",
    };

    public static string ObtenerMime(string extension) =>
        MimeTypes.TryGetValue(extension, out string? mime) ? mime : "application/octet-stream";

    /// <summary>
    /// Escribe la respuesta completa al stream, con gzip si el cliente lo acepta.
    /// </summary>
    public async Task EnviarAsync(Stream stream, bool aceptaGzip)
    {
        byte[] cuerpoFinal;
        bool   comprimido = false;

        // Comprimir solo contenido comprimible (no imágenes ya comprimidas)
        bool esComprimible = ContentType.StartsWith("text/") ||
                             ContentType.Contains("javascript") ||
                             ContentType.Contains("json") ||
                             ContentType.Contains("svg");

        if (aceptaGzip && esComprimible && Cuerpo.Length > 0)
        {
            using var ms = new MemoryStream();
            await using (var gz = new GZipStream(ms, CompressionLevel.Optimal))
                await gz.WriteAsync(Cuerpo);
            cuerpoFinal = ms.ToArray();
            comprimido  = true;
        }
        else
        {
            cuerpoFinal = Cuerpo;
        }

        // --- Construir headers ---
        var sb = new System.Text.StringBuilder();
        sb.Append($"HTTP/1.1 {StatusCode} {StatusText}\r\n");
        sb.Append($"Content-Type: {ContentType}\r\n");
        sb.Append($"Content-Length: {cuerpoFinal.Length}\r\n");
        if (comprimido)
            sb.Append("Content-Encoding: gzip\r\n");
        sb.Append("Connection: close\r\n");
        sb.Append("Server: ServidorWeb-Sockets/1.0\r\n");
        sb.Append("\r\n");

        byte[] headBytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());

        await stream.WriteAsync(headBytes);
        if (cuerpoFinal.Length > 0)
            await stream.WriteAsync(cuerpoFinal);

        await stream.FlushAsync();
    }
}
