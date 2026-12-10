using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoMVC.Data;

namespace ProjetoMVC.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class UsuarioController : Controller
    {
        private readonly AppDbContext _context;

        public UsuarioController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? busca)
        {
            var query = _context.Usuario.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(busca))
            {
                var termo = busca.Trim();
                query = query.Where(u => u.Nome.Contains(termo) || u.Email.Contains(termo));
            }

            ViewData["Busca"] = busca;

            var usuarios = await query.OrderBy(u => u.Nome).ToListAsync();
            return View(usuarios);
        }

        [HttpGet]
        public async Task<IActionResult> Editar(int id)
        {
            var usuario = await _context.Usuario
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.IdUsuario == id);

            if (usuario == null) return NotFound();

            return View(usuario);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(int id, string nome, string email)
        {
            var usuario = await _context.Usuario.FindAsync(id);
            if (usuario == null) return NotFound();

            if (string.IsNullOrWhiteSpace(nome) || string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError("", "Nome e e-mail são obrigatórios.");
                return View(usuario);
            }

            var emailEmUso = await _context.Usuario
                .AnyAsync(u => u.Email == email.Trim() && u.IdUsuario != id);

            if (emailEmUso)
            {
                ModelState.AddModelError("", "Este e-mail já está em uso.");
                return View(usuario);
            }

            usuario.Nome = nome.Trim();
            usuario.Email = email.Trim();

            await _context.SaveChangesAsync();
            TempData["Sucesso"] = "Usuário atualizado com sucesso!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Excluir(int id)
        {
            var usuario = await _context.Usuario
                .Include(u => u.Administrador)
                .Include(u => u.Ouvinte)
                .Include(u => u.Favorito)
                .FirstOrDefaultAsync(u => u.IdUsuario == id);

            if (usuario == null) return NotFound();

            // Ninguém exclui a si mesmo
            if (id == int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!))
            {
                TempData["Erro"] = "Você não pode excluir a sua própria conta.";
                return RedirectToAction(nameof(Index));
            }

            // Protege o administrador principal
            if (string.Equals(usuario.Email, "admin@musichub.com", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Erro"] = "O administrador principal não pode ser excluído.";
                return RedirectToAction(nameof(Index));
            }

            if (usuario.Administrador != null) _context.Remove(usuario.Administrador);
            if (usuario.Ouvinte != null) _context.Remove(usuario.Ouvinte);
            _context.RemoveRange(usuario.Favorito);

            _context.Usuario.Remove(usuario);

            try
            {
                await _context.SaveChangesAsync();
                TempData["Sucesso"] = "Usuário excluído com sucesso!";
            }
            catch (DbUpdateException)
            {
                TempData["Erro"] = "Não foi possível excluir: o usuário tem playlists ou histórico vinculados.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}