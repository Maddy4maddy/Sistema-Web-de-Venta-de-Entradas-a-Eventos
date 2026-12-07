# Eventia

Sistema web de venta de entradas para eventos. Permite consultar la cartelera, reservar y comprar entradas, recibir comprobantes con códigos QR, consultar compras y solicitar anulaciones. También incluye gestión de eventos para organizadores y validación de entradas.

Está desarrollado con ASP.NET Core MVC (.NET 10), SQL Server y Bootstrap.

## Requisitos

- SDK de .NET 10.
- SQL Server y una herramienta para ejecutar scripts SQL.

## Ejecutar en local

1. En una base de datos nueva, ejecuta `Sistema_Ventas/SistemaVentas.sql` y después `Sistema_Ventas/Script_Requerimientos_09_10_14_16.sql`. El segundo script modifica tablas: no lo ejecutes de nuevo en una base que ya tenga esos cambios.
2. Configura la conexión y, si vas a usar el correo, la cuenta emisora mediante secretos de usuario desde la raíz del repositorio:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:ConexionSQL" "<cadena de conexión SQL Server>" --project Sistema_Ventas/Sistema_Ventas/Sistema_Ventas.csproj
   dotnet user-secrets set "Correo:Gmail" "<correo emisor>" --project Sistema_Ventas/Sistema_Ventas/Sistema_Ventas.csproj
   dotnet user-secrets set "Correo:ContrasenaAplicacion" "<contraseña de aplicación>" --project Sistema_Ventas/Sistema_Ventas/Sistema_Ventas.csproj
   ```

3. Inicia la aplicación:

   ```powershell
   dotnet run --project Sistema_Ventas/Sistema_Ventas/Sistema_Ventas.csproj
   ```

Abre la dirección local que indique la consola. No guardes credenciales reales en `appsettings.json` ni en el repositorio.

## Sitio publicado

El proyecto está publicado en Plesk: [Eventia](https://tiusr30pl.cuc-carrera-ti.ac.cr/EntradasV/).
