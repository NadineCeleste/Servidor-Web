namespace ServidorWeb;

/// <summary>
/// Parsea manualmente un request HTTP crudo leído del socket.
/// </summary>
public class HttpRequest
{
    public string Metodo     { get; private set; } = "";
    public string RutaRaw    { get; private set; } = "";   // /ruta?a=1&b=2
    public string Ruta       { get; private set; } = "";   // /ruta
    public string Version    { get; private set; } = "";
    public Dictionary<string, string> Headers     { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> QueryParams { get; } = new();
    public string Cuerpo     { get; private set; } = "";

    private HttpRequest() { }

    /// <summary>
    /// Lee bytes del stream del socket y construye el HttpRequest.
    /// Retorna null si la conexión se cerró o el request estaba vacío.
    /// </summary>
    public static async Task<HttpRequest?> LeerAsync(Stream stream)
    {
        // --- 1. Leer headers (hasta \r\n\r\n) ---
        var buffer   = new byte[8192];
        var rawBytes = new List<byte>();
        int bytesLeidos;

        // Leer en chunks hasta encontrar el final de los headers
        while (true)
        {
            bytesLeidos = await stream.ReadAsync(buffer, 0, buffer.Length);
            if (bytesLeidos == 0) return null;   // conexión cerrada

            rawBytes.AddRange(buffer[..bytesLeidos]);

            // Buscamos \r\n\r\n
            byte[] separador = "\r\n\r\n"u8.ToArray();
            int idx = BuscarSecuencia(rawBytes, separador);
            if (idx >= 0) break;

            if (rawBytes.Count > 65536) break;   // límite de seguridad
        }

        string raw = System.Text.Encoding.UTF8.GetString(rawBytes.ToArray());

        // --- 2. Separar head / body ---
        int separadorIdx = raw.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        string headSection = separadorIdx >= 0 ? raw[..separadorIdx] : raw;
        string bodySection = separadorIdx >= 0 ? raw[(separadorIdx + 4)..] : "";

        string[] lineas = headSection.Split("\r\n");
        if (lineas.Length == 0) return null;

        // --- 3. Request line ---
        string[] requestLine = lineas[0].Split(' ');
        if (requestLine.Length < 3) return null;

        var req = new HttpRequest
        {
            Metodo  = requestLine[0].ToUpper(),
            RutaRaw = requestLine[1],
            Version = requestLine[2]
        };

        // --- 4. Separar ruta y query string ---
        int qIdx = req.RutaRaw.IndexOf('?');
        if (qIdx >= 0)
        {
            req.Ruta = req.RutaRaw[..qIdx];
            string qs = req.RutaRaw[(qIdx + 1)..];
            foreach (var par in qs.Split('&'))
            {
                var kv = par.Split('=', 2);
                string key = Uri.UnescapeDataString(kv[0]);
                string val = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]) : "";
                req.QueryParams[key] = val;
            }
        }
        else
        {
            req.Ruta = req.RutaRaw;
        }

        // --- 5. Headers ---
        for (int i = 1; i < lineas.Length; i++)
        {
            int colon = lineas[i].IndexOf(':');
            if (colon < 0) continue;
            string nombre = lineas[i][..colon].Trim();
            string valor  = lineas[i][(colon + 1)..].Trim();
            req.Headers[nombre] = valor;
        }

        // --- 6. Body (POST) ---
        if (req.Metodo == "POST" &&
            req.Headers.TryGetValue("Content-Length", out string? clStr) &&
            int.TryParse(clStr, out int contentLength) &&
            contentLength > 0)
        {
            // Es posible que ya tengamos parte del body en lo que leímos
            byte[] bodyBytes = new byte[contentLength];
            int yaLeidoLen = System.Text.Encoding.UTF8.GetByteCount(bodySection);
            byte[] yaLeido = System.Text.Encoding.UTF8.GetBytes(bodySection);

            int copiado = Math.Min(yaLeido.Length, contentLength);
            Array.Copy(yaLeido, bodyBytes, copiado);

            int faltante = contentLength - copiado;
            if (faltante > 0)
            {
                int offset = copiado;
                while (offset < contentLength)
                {
                    int leido = await stream.ReadAsync(bodyBytes, offset, contentLength - offset);
                    if (leido == 0) break;
                    offset += leido;
                }
            }
            req.Cuerpo = System.Text.Encoding.UTF8.GetString(bodyBytes);
        }

        return req;
    }

    // Busca la posición de una secuencia de bytes dentro de una lista
    private static int BuscarSecuencia(List<byte> datos, byte[] patron)
    {
        for (int i = 0; i <= datos.Count - patron.Length; i++)
        {
            bool encontrado = true;
            for (int j = 0; j < patron.Length; j++)
            {
                if (datos[i + j] != patron[j]) { encontrado = false; break; }
            }
            if (encontrado) return i;
        }
        return -1;
    }
}
