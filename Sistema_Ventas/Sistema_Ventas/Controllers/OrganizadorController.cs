using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sistema_Ventas.Services;
using Sistema_Ventas.ViewModels;
using System.Security.Claims;

namespace Sistema_Ventas.Controllers
{
    [Authorize(Roles = "Organizador")]
    public class OrganizadorController : Controller
    {
        private readonly OrganizadorEventoService organizadorEventoService;
        private readonly IWebHostEnvironment entorno;

        public OrganizadorController(
            OrganizadorEventoService organizadorEventoService,
            IWebHostEnvironment entorno)
        {
            this.organizadorEventoService = organizadorEventoService;
            this.entorno = entorno;
        }

        [HttpGet]
        public async Task<IActionResult> MisEventos()
        {
            int idOrganizador = ObtenerIdOrganizador();

            var eventos = await organizadorEventoService
                .ObtenerEventosPorOrganizador(idOrganizador);

            return View(eventos);
        }

        [HttpGet]
        public IActionResult CrearEvento()
        {
            return MostrarFormulario(new EventoOrganizadorViewModel());
        }

        [HttpGet]
        public async Task<IActionResult> EditarEvento(int id)
        {
            int idOrganizador = ObtenerIdOrganizador();

            var modelo = await organizadorEventoService
                .ObtenerEventoParaEditar(id, idOrganizador);

            if (modelo == null)
            {
                return NotFound();
            }

            return MostrarFormulario(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuardarEvento(
            EventoOrganizadorViewModel modelo)
        {
            int idOrganizador = ObtenerIdOrganizador();
            if (modelo.IdEvento < 0)
            {
                return NotFound();
            }

            if (modelo.IdEvento > 0)
            {
                var eventoActual = await organizadorEventoService
                    .ObtenerEventoParaEditar(modelo.IdEvento, idOrganizador);

                if (eventoActual == null)
                {
                    return NotFound();
                }

                modelo.Imagen = eventoActual.Imagen;
            }

            if (modelo.Sectores == null || modelo.Sectores.Count == 0)
            {
                ModelState.AddModelError(
                    nameof(modelo.Sectores),
                    "Agrega al menos un sector.");
            }

            if (modelo.Fecha <= DateTime.Now)
            {
                ModelState.AddModelError(
                    nameof(modelo.Fecha),
                    "La fecha del evento debe ser futura.");
            }

            string? extensionImagen = null;
            if (modelo.ArchivoImagen != null)
            {
                extensionImagen = await ValidarImagen(modelo.ArchivoImagen);
            }

            if (!ModelState.IsValid)
            {
                return MostrarFormulario(modelo);
            }

            string? imagenAnterior = modelo.Imagen;
            string? rutaArchivo = null;
            if (extensionImagen != null)
            {
                try
                {
                    (modelo.Imagen, rutaArchivo) = await GuardarImagen(
                        modelo.ArchivoImagen!, extensionImagen);
                }
                catch (IOException)
                {
                    ModelState.AddModelError(
                        nameof(modelo.ArchivoImagen),
                        "No se pudo guardar la imagen. Inténtalo de nuevo.");
                    return MostrarFormulario(modelo);
                }
                catch (UnauthorizedAccessException)
                {
                    ModelState.AddModelError(
                        nameof(modelo.ArchivoImagen),
                        "No se pudo guardar la imagen. Revisa los permisos del servidor.");
                    return MostrarFormulario(modelo);
                }
            }

            bool guardado = false;
            try
            {
                if (modelo.IdEvento == 0)
                {
                    await organizadorEventoService.CrearEvento(
                        modelo,
                        idOrganizador);

                    TempData["Mensaje"] =
                        "El evento se guardó como borrador. Puedes publicarlo desde Mis eventos.";
                }
                else
                {
                    bool actualizado = await organizadorEventoService.ActualizarEvento(
                        modelo,
                        idOrganizador);

                    if (!actualizado)
                    {
                        modelo.Imagen = imagenAnterior;
                        ModelState.AddModelError(
                            string.Empty,
                            "No se guardaron los cambios. Revisa los sectores y sus aforos.");

                        return MostrarFormulario(modelo);
                    }

                    TempData["Mensaje"] = "El evento se actualizó.";
                }

                guardado = true;
                return RedirectToAction(nameof(MisEventos));
            }
            finally
            {
                if (!guardado && rutaArchivo != null && System.IO.File.Exists(rutaArchivo))
                {
                    System.IO.File.Delete(rutaArchivo);
                }
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PublicarEvento(int id)
        {
            int idOrganizador = ObtenerIdOrganizador();

            bool publicado = await organizadorEventoService
                .CambiarEstadoEvento(id, idOrganizador, true);

            TempData[publicado ? "Mensaje" : "Error"] = publicado
                ? "El evento ya está publicado."
                : "No se pudo publicar. Revisa que tenga sectores y una fecha futura.";

            return RedirectToAction(nameof(MisEventos));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelarEvento(int id)
        {
            int idOrganizador = ObtenerIdOrganizador();

            bool cancelado = await organizadorEventoService
                .CancelarEventoConReembolsos(id, idOrganizador);

            TempData[cancelado ? "Mensaje" : "Error"] = cancelado
                ? "El evento se canceló. Se anularon las reservas y se registraron los reembolsos simulados."
                : "No se encontró el evento.";

            return RedirectToAction(nameof(MisEventos));
        }

        private async Task<string?> ValidarImagen(IFormFile archivo)
        {
            const int tamanoMaximo = 5 * 1024 * 1024;
            string extension = Path.GetExtension(archivo.FileName)
                .ToLowerInvariant();

            if (archivo.Length == 0 || archivo.Length > tamanoMaximo)
            {
                ModelState.AddModelError(
                    nameof(EventoOrganizadorViewModel.ArchivoImagen),
                    "La imagen debe pesar entre 1 byte y 5 MB.");
                return null;
            }

            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
            {
                ModelState.AddModelError(
                    nameof(EventoOrganizadorViewModel.ArchivoImagen),
                    "Selecciona una imagen JPG o PNG.");
                return null;
            }

            byte[] firma = new byte[8];
            await using Stream contenido = archivo.OpenReadStream();
            int leidos = await contenido.ReadAtLeastAsync(
                firma, firma.Length, throwOnEndOfStream: false);

            bool esPng = extension == ".png" && leidos == 8
                && firma.AsSpan().SequenceEqual(
                    new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            bool esJpeg = extension != ".png" && leidos == 8
                && firma[0] == 255 && firma[1] == 216 && firma[2] == 255;

            if (!esPng && !esJpeg)
            {
                ModelState.AddModelError(
                    nameof(EventoOrganizadorViewModel.ArchivoImagen),
                    "El archivo no corresponde a una imagen JPG o PNG válida.");
                return null;
            }

            return esPng ? ".png" : ".jpg";
        }

        private async Task<(string Imagen, string RutaArchivo)> GuardarImagen(
            IFormFile archivo,
            string extension)
        {
            string carpeta = Path.Combine(
                entorno.WebRootPath ?? Path.Combine(entorno.ContentRootPath, "wwwroot"),
                "img", "eventos");
            Directory.CreateDirectory(carpeta);

            string nombreArchivo = $"{Guid.NewGuid():N}{extension}";
            string rutaArchivo = Path.Combine(carpeta, nombreArchivo);

            try
            {
                await using FileStream destino = new FileStream(
                    rutaArchivo, FileMode.CreateNew, FileAccess.Write);
                await archivo.CopyToAsync(destino);
            }
            catch
            {
                if (System.IO.File.Exists(rutaArchivo))
                {
                    System.IO.File.Delete(rutaArchivo);
                }

                throw;
            }

            return ($"~/img/eventos/{nombreArchivo}", rutaArchivo);
        }

        private IActionResult MostrarFormulario(
            EventoOrganizadorViewModel modelo)
        {
            ViewData["Title"] = modelo.IdEvento == 0
                ? "Crear evento"
                : "Editar evento";

            return View("FormularioEvento", modelo);
        }

        private int ObtenerIdOrganizador()
        {
            string? id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(id, out int idOrganizador))
            {
                throw new InvalidOperationException(
                    "No se encontró el identificador del organizador.");
            }

            return idOrganizador;
        }
    }
}
