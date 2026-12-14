using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoMVC.Data;
using ProjetoMVC.Models;

namespace ProjetoMVC.Controllers
{
    [Authorize]
    public class PerfilController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public PerfilController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private int IdLogado() =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private string ObterFotoValida(string? caminhoBanco)
        {
            const string fotoPadrao = "/imgs/Icone perfil.svg";

            if (string.IsNullOrWhiteSpace(caminhoBanco))
                return fotoPadrao;

            // Normaliza o caminho para checar se o arquivo realmente existe em wwwroot
            string caminhoRelativo = caminhoBanco.TrimStart('~', '/').Replace('/', Path.DirectorySeparatorChar);
            string caminhoFisico = Path.Combine(_env.WebRootPath, caminhoRelativo);

            return System.IO.File.Exists(caminhoFisico) ? caminhoBanco : fotoPadrao;
        }

        // GET: /Perfil  ou  /Perfil/Index/3 (3 só para administrador)
        public async Task<IActionResult> Index(int? id)
        {
            int usuarioId = IdLogado();

            if (id.HasValue && id.Value != usuarioId && User.IsInRole("Administrador"))
                usuarioId = id.Value;

            var usuario = await _context.Usuario
                .Include(u => u.Favorito)
                .Include(u => u.Ouvinte)
                    .ThenInclude(o => o!.Playlist)
                .Include(u => u.Ouvinte)
                    .ThenInclude(o => o!.Artista)
                .FirstOrDefaultAsync(u => u.IdUsuario == usuarioId);

            if (usuario == null)
                return NotFound("Usuário não encontrado.");

            var viewModel = new PerfilViewModel
            {
                UsuarioId = usuario.IdUsuario,
                Nome = usuario.Nome,
                Email = usuario.Email,
                FotoUrl = ObterFotoValida(usuario.CaminhoFoto),
                
                QtdSeguindo = 0,
                QtdCurtidas = 0,
                QtdFavoritas = usuario.Favorito.Count,

                Playlists = usuario.Ouvinte?.Playlist.Select(p => new PlaylistResumoViewModel
                {
                    Id = p.IdPlaylist,
                    Nome = string.IsNullOrWhiteSpace(p.Nome) ? $"Playlist #{p.IdPlaylist}" : p.Nome,
                    CapaUrl = p.CaminhoFoto
                }).ToList() ?? new List<PlaylistResumoViewModel>()
            };

            return View(viewModel);
        }
    }
}