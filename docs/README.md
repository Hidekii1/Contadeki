# Contadeki

Contadeki es una aplicación de facturación para Windows. Permite organizar clientes por entorno de trabajo y facturar productos y servicios.

## Estructura del proyecto

- `src/Contadeki/` contiene la aplicación de Windows Forms. Los formularios están en `Forms/` y los modelos de facturación en `Models/`.
- `tests/Contadeki.Tests/` contiene las pruebas de formularios, importes y persistencia con bases SQLite temporales.
- `docs/` contiene la documentación del proyecto.
- `lib/` contiene los paquetes que NuGet descarga al restaurar la solución.

## Características principales

- Búsqueda de clientes por nombre o NIF y vista previa de la factura seleccionada.
- Resumen del entorno con el total facturado, el importe pendiente y los vencimientos.
- Registro del cobro y de la fecha de vencimiento desde **Editar cobro**. El filtro **Pendientes** incluye también las vencidas.
- Líneas de productos y servicios con cantidades, precios e IVA
- Impresión y descarga de la factura en PDF mediante Microsoft Print to PDF.

## Instalación y uso

Cada usuario de Windows tiene su propia base en `%LOCALAPPDATA%\Contadeki\contadeki.db`. La aplicación la crea con los ejemplos la primera vez y guarda cada cambio confirmado. Las facturas conservan los datos de facturación y sus líneas en el orden original. Eliminar un entorno elimina también sus clientes y facturas.

Si ya usabas Simafich y todavía no existe la base de Contadeki, la aplicación abre la base existente en `%LOCALAPPDATA%\Simafich\simafich.db`. Para hacer una copia de seguridad, cierra la aplicación y copia el archivo de la ruta que estés usando.

Al abrir una base anterior, Contadeki actualiza su esquema. Conserva una copia si necesitas volver a la versión anterior. Las facturas existentes figuran con el cobro «Sin registrar» y solo se incluyen en el importe pendiente después de registrar su estado.

En Windows, abre `Contadeki.slnx` en Visual Studio con el SDK de .NET 10 o compatible y la carga de trabajo de desarrollo de escritorio de .NET. Ejecuta el proyecto `Contadeki`.

Desde la raíz del repositorio también puedes ejecutar la aplicación y las pruebas con estos comandos.

```powershell
dotnet run --project src/Contadeki
dotnet test Contadeki.slnx
```
