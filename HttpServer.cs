using System.Net;
using System.Net.Sockets;

namespace ServidorWeb;

/// <summary>
/// Servidor HTTP basado en sockets (TcpListener usa Socket internamente).
/// Acepta conexiones concurrentes sin límite mediante Task por conexión.
/// Requisito 10: solo sockets, HTTP parseado a mano.
/// </summary>
public class HttpServer
{
    private readonly int            _puerto;
    private readonly RequestHandler _handler;
    private readonly TcpListener    _listener;

    public HttpServer(int puerto, string carpetaRaiz)
    {
        _puerto   = puerto;
        _handler  = new RequestHandler(carpetaRaiz);
        _listener = new TcpListener(IPAddress.Any, puerto);
    }

    public async Task IniciarAsync(CancellationToken ct = default)
    {
        _listener.Start();
        Logger.Log($"Servidor escuchando en puerto {_puerto}...");

        while (!ct.IsCancellationRequested)
        {
            try
            {
                // AcceptTcpClientAsync es simplemente Accept sobre el socket subyacente
                TcpClient cliente = await _listener.AcceptTcpClientAsync(ct);

                // Cada conexión se maneja en su propia Task → concurrencia ilimitada (requisito 1)
                _ = Task.Run(() => ManejarClienteAsync(cliente), ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Logger.Log($"Error aceptando conexión: {ex.Message}");
            }
        }

        _listener.Stop();
        Logger.Log("Servidor detenido.");
    }

    private async Task ManejarClienteAsync(TcpClient cliente)
    {
        string ip = (cliente.Client.RemoteEndPoint as IPEndPoint)?.Address.ToString() ?? "desconocida";

        try
        {
            // NetworkStream es el stream del socket TCP
            await using NetworkStream stream = cliente.GetStream();
            stream.ReadTimeout  = 5000;
            stream.WriteTimeout = 5000;

            HttpRequest? req = await HttpRequest.LeerAsync(stream);

            if (req is null)
            {
                Logger.Log("Request vacío o conexión cerrada.", ip);
                return;
            }

            await _handler.ManejarAsync(req, stream, ip);
        }
        catch (Exception ex)
        {
            Logger.Log($"Error manejando cliente: {ex.Message}", ip);
        }
        finally
        {
            cliente.Close();
        }
    }
}
