
# 🌐 Servidor Web

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?logo=csharp&logoColor=white)
![HTML](https://img.shields.io/badge/HTML5-E34F26?logo=html5&logoColor=white)
![CSS](https://img.shields.io/badge/CSS3-1572B6?logo=css3&logoColor=white)
![JavaScript](https://img.shields.io/badge/JavaScript-F7DF1E?logo=javascript&logoColor=black) 
Proyecto final — Crear un servidor web simple

Construido con C# y sockets, sin frameworks ni librerías adicionales

## 📋 Descripción

Servidor web desarrollado desde cero en C# utilizando únicamente sockets (capa de transporte), parseando las solicitudes HTTP de forma manual, no se utilizaron frameworks web externos. Incluye una interfaz visual desarrollada en HTML, CSS y JavaScript

 ## 🎯 Objetivos

- Comprender el funcionamiento del protocolo HTTP a bajo nivel
- Implementar un servidor web utilizando únicamente sockets de red
- Parsear solicitudes HTTP de forma manual sin librerías externas
- Manejar conexiones concurrentes de múltiples clientes
- Aplicar compresión de datos en las respuestas del servidor
- Registrar la actividad del servidor mediante un sistema de logs diarios
- Configurar el servidor de forma externa sin modificar el código fuente

## ✅ Requisitos Cumplidos

| # | Requisito | Estado | Implementación |
|---|-----------|:------:|----------------|
| 1 | Atender solicitudes concurrentes sin límite | ✅ | Cada conexión se maneja en una `Task` independiente |
| 2 | Servir `index.html` por defecto | ✅ | Si la URL no especifica archivo, se sirve `index.html` |
| 3 | Carpeta raíz configurable | ✅ | Configurable desde `config.json` |
| 4 | Puerto configurable | ✅ | Configurable desde `config.json` |
| 5 | Error 404  | ✅ | Página `404.html` propia con el mismo estilo visual |
| 6 | Aceptar GET y POST | ✅ | GET sirve archivos, POST loguea los datos recibidos |
| 7 | Manejar query params | ✅ | Se parsean y loguean desde la URL |
| 8 | Compresión gzip | ✅ | Se aplica automáticamente si el cliente la soporta |
| 9 | Logs diarios con IP | ✅ | Archivos `YYYY-MM-DD.log` en la carpeta `logs/` |
| 10 | Solo sockets | ✅ | Usa `TcpListener` / `Socket`, HTTP parseado a mano |

## 🗂️ Estructura del proyecto

```
ServidorWeb/
├── README.md             # Documentación del proyecto
├── .gitignore            # Archivos ignorados por Git
├── ServidorWeb.csproj    # Proyecto .NET 10
├── Program.cs            # Entrada principal, lee config.json
├── HttpServer.cs         # Acepta conexiones concurrentes con TcpListener
├── HttpRequest.cs        # Parseo manual del protocolo HTTP
├── HttpResponse.cs       # Construcción de respuesta HTTP + compresión gzip
├── RequestHandler.cs     # Lógica GET/POST, 404, logs de query params
├── Logger.cs             # Log diario por archivo con IP y hora
├── config.json           # Configuración de puerto y carpeta raíz
└── wwwroot/
    ├── index.html        # Página principal
    ├── 404.html          # Página de error personalizada
    ├── styles.css        # Hoja de estilos
    ├── script.js         # Interactividad del botón de prueba
    └── favicon.png       # Ícono del servidor
```

## ⚙️ Configuración:
El archivo config.json permite configurar el puerto y la carpeta raíz sin tocar el código:

{
  "puerto": 8080,
  "carpetaRaiz": "wwwroot"
}

##  Ejecución: 

### Requisitos
- .NET 10 SDK

### Pasos: 

1. Clonar el repositorio

2. Entrar a la carpeta
cd ServidorWeb

3. Ejecutar
dotnet run

Luego abrí el navegador en:

http://localhost:8080

Para detener el servidor presionás Ctrl + C.

Validación: 

1. POST http://localhost:8080/
Body: nombre=Juan 

- **Esperado:** El servidor responde 200 OK y loguea los datos recibidos en el archivo de log del día.
- **Cómo probarlo:** Usando Insomnia o Postman, creando una request POST a `http://localhost:8080/` con los datos en el body.
- **Resultado:** ✅ Datos registrados en el log con IP y hora:

2. GET — Página principal
GET http://localhost:8080/
- **Esperado:** Carga `index.html` con la página principal del servidor.
- **Resultado:** ✅ Página cargada correctamente. 

3. GET — Archivo estático (CSS)
GET http://localhost:8080/styles.css
**Esperado:** Código CSS

 4. GET — Error 404 
 GET http://localhost:8080/x
  **Esperado:** Página con "404" en rojo y mensaje de error, botón para volver a la página principal. 

 5. GET — Query String
GET http://localhost:8080/?nombre=Nadine&edad=20
- **Esperado:** La página carga normalmente y los parámetros se registran en el log.
- **Cómo probarlo:** Abrí el navegador y escribí la URL con los parámetros.
- **Resultado:** ✅ Parámetros logueados correctamente en `logs/2026-06-19.log`

6. Concurrencia
- **Esperado:** El servidor atiende múltiples solicitudes al mismo tiempo sin bloquearse.
- **Cómo probarlo:** Abrí varias pestañas del navegador apuntando a `http://localhost:8080/` al mismo tiempo.
- **Resultado:** ✅ Cada conexión se maneja en una `Task` independiente, sin bloqueos.