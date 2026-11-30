# Simafich2.0

Simafich2.0 es un programa de facturación para el servicio técnico Telimagen, especializado en la reparación de televisores, audio, hi-fi, ordenadores y otros dispositivos electrónicos.

## Estructura del proyecto

- `src/Simafich2.0/` contiene la aplicación de Windows Forms. Los formularios están en `Forms/` y los modelos de facturación en `Models/`.
- `tests/Simafich.Tests/` contiene las pruebas de los formularios y del cálculo de importes.
- `docs/` contiene la documentación del proyecto.
- `lib/` contiene los paquetes que NuGet descarga al restaurar la solución.

## Características principales

- Gestión de clientes
- Gestión de facturas
- Registro de servicios técnicos realizados
- Impresión de facturas desde su vista de detalle, con opción de guardarlas como PDF mediante Microsoft Print to PDF

## Instalación y uso

En Windows, abre `Simafich2.0.slnx` en Visual Studio con el SDK de .NET 10 o compatible y la carga de trabajo de desarrollo de escritorio de .NET. Ejecuta el proyecto `Simafich2.0`.

Desde la raíz del repositorio también puedes ejecutar la aplicación y las pruebas con estos comandos.

```powershell
dotnet run --project src/Simafich2.0
dotnet test Simafich2.0.slnx
```
