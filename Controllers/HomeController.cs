using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjetoMVC.Models;

namespace ProjetoMVC.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            // TODO: trocar por consulta ao banco quando a tabela de músicas estiver pronta
            var viewModel = new HomeViewModel
            {
                MaisEscutadas = new List<MusicaCardViewModel>
                {
                    new() { Id = 1, Titulo = "Hotline Bling", Artista = "Drake",             CapaUrl = "~/imgs/Musica Hotling Bling.svg", AudioUrl = "~/audio/Hotline bling.mp3" },
                    new() { Id = 2, Titulo = "Billie Jean",   Artista = "Michael Jackson",   CapaUrl = "~/imgs/Musica Billie Jean.svg", AudioUrl = "~/audio/billie Jean.mp3" },
                    new() { Id = 3, Titulo = "Noite Fria",    Artista = "MC IG",             CapaUrl = "~/imgs/Musica Noite Fria.svg" },
                    new() { Id = 4, Titulo = "Cherry Wave",   Artista = "Deftones",          CapaUrl = "~/imgs/Musica Cherry Waves.svg" },
                    new() { Id = 5, Titulo = "See You Again", Artista = "Tyler, The Creator", CapaUrl = "~/imgs/Musica See You Again.svg" }
                }
            };

            return View(viewModel);
        }

        [AllowAnonymous]
        public IActionResult Error() => Content("Ocorreu um erro.");
    }
}