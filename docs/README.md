# Simafich2.0

Simafich2.0 es una aplicación de facturación para talleres y profesionales de servicios técnicos de cualquier especialidad. Permite gestionar clientes, registrar los trabajos realizados y emitir facturas desde Windows.

## Estructura del proyecto

- `src/Simafich2.0/` contiene la aplicación de Windows Forms. Los formularios están en `Forms/` y los modelos de facturación en `Models/`.
- `tests/Simafich.Tests/` contiene las pruebas de formularios, importes y persistencia con bases SQLite temporales.
- `docs/` contiene la documentación del proyecto.
- `lib/` contiene los paquetes que NuGet descarga al restaurar la solución.

## Características principales

- Gestión de clientes
- Gestión de facturas
- Registro de servicios técnicos realizados
- Impresión de facturas desde su vista de detalle, con opción de guardarlas como PDF mediante Microsoft Print to PDF

## Instalación y uso

Cada usuario de Windows tiene su propia base en `%LOCALAPPDATA%\Simafich\simafich.db`. La aplicación la crea con los ejemplos la primera vez y guarda cada cambio confirmado. Las facturas conservan los datos de facturación y sus líneas en el orden original. Eliminar un entorno elimina también sus clientes y facturas.

Para hacer una copia de seguridad, cierra la aplicación y copia el archivo `simafich.db`.

En Windows, abre `Simafich2.0.slnx` en Visual Studio con el SDK de .NET 10 o compatible y la carga de trabajo de desarrollo de escritorio de .NET. Ejecuta el proyecto `Simafich2.0`.

Desde la raíz del repositorio también puedes ejecutar la aplicación y las pruebas con estos comandos.

```powershell
dotnet run --project src/Simafich2.0
dotnet test Simafich2.0.slnx
```
