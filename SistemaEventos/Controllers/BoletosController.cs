using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaEventos.Application.Interfaces;

namespace SistemaEventos.Controllers
{
    [Authorize]
    public class BoletosController : Controller
    {
        private readonly ICatalogoServicio _catalogo;

        public BoletosController(ICatalogoServicio catalogo)
        {
            _catalogo = catalogo;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var identificador = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(identificador, out var usuarioId) || usuarioId <= 0)
                return Forbid();

            // El usuario se obtiene de la identidad autenticada, nunca de la URL.
            return View(await _catalogo.ObtenerMisBoletosAsync(usuarioId, cancellationToken));
        }
    }
}
