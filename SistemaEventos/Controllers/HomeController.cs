using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SistemaEventos.Application.Interfaces;
using SistemaEventos.Models;
using System.Diagnostics;

namespace SistemaEventos.Controllers
{
    public class HomeController : Controller
    {
        private readonly ICatalogoServicio _catalogo;

        public HomeController(ICatalogoServicio catalogo)
        {
            _catalogo = catalogo;
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            return View(await _catalogo.ObtenerProximosAsync(cancellationToken));
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Detalle(int id, CancellationToken cancellationToken)
        {
            var evento = await _catalogo.ObtenerDetalleAsync(id, cancellationToken);
            return evento is null ? NotFound() : View(evento);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
