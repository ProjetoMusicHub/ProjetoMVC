using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoMVC.Data;
using ProjetoMVC.Models;


namespace ProjetoMVC.Controllers
{
    public class PerfilController : Controller
    {
        private readonly AppDbContext _context;

        public PerfilController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Perfil ou /Perfil/Index/1
        public async Task<IActionResult> Index(int? id)
        {
            // Enquanto o sistema de Login (Session/Claims) não estiver pronto,
            // pega o ID passado na URL ou busca o primeiro usuário cadastrado no banco para teste
            int usuarioId = id ?? await _context.Usuario
                .Select(u => u.IdUsuario)
                .FirstOrDefaultAsync();

            var usuario = await _context.Usuario
                .Include(u => u.Favorito)
                .Include(u => u.Ouvinte)
                    .ThenInclude(o => o!.Playlist)
                .Include(u => u.Ouvinte)
                    .ThenInclude(o => o!.Artista)
                .FirstOrDefaultAsync(u => u.IdUsuario == usuarioId);

            if (usuario == null)
            {
                return NotFound("Nenhum usuário encontrado no banco de dados.");
            }

            // Gera o @arroba a partir da parte antes do @ do e-mail
            string arroba = !string.IsNullOrEmpty(usuario.Email) && usuario.Email.Contains('@')
                ? usuario.Email.Split('@')[0]
                : usuario.Nome.ToLower().Replace(" ", "");

            var viewModel = new PerfilViewModel
            {
                UsuarioId = usuario.IdUsuario,
                Nome = usuario.Nome,
                Email = usuario.Email,
                FotoUrl = usuario.CaminhoFoto,
                // Pega a descrição caso o usuário tenha perfil de Artista vinculado
                Descricao = usuario.Ouvinte?.Artista?.Descricao,
                
                // Contadores (Seguindo e Curtidas ficam 0 até criarem tabelas de Seguidores/Curtidas
                QtdSeguindo = 0,
                QtdCurtidas = 0,
                QtdFavoritas = usuario.Favorito.Count,

                // Lista as playlists do Ouvinte vinculadas a este Usuário
                Playlists = usuario.Ouvinte?.Playlist.Select(p => new PlaylistResumoViewModel
                {
                    Id = p.IdPlaylist,
                    Nome = $"Playlist #{p.IdPlaylist}",
                    CapaUrl = null
                }).ToList() ?? new List<PlaylistResumoViewModel>()
            };

            return View(viewModel);
        }
    }
}