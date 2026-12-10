using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoMVC.Data;

namespace ProjetoMVC.Controllers
{
    public class UsuarioController : Controller
    {
        private readonly AppDbContext _context;

        public UsuarioController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var usuarios = await _context.Usuario
                .AsNoTracking()
                .ToListAsync();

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
                .AnyAsync(u => u.Email == email && u.IdUsuario != id);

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

            // Protege o administrador principal
            if (usuario.Email == "admin@musichub.com")
            {
                TempData["Erro"] = "O administrador principal não pode ser excluído.";
                return RedirectToAction(nameof(Index));
            }

            if (usuario.Administrador != null) _context.Remove(usuario.Administrador);
            if (usuario.Ouvinte != null) _context.Remove(usuario.Ouvinte);
            _context.RemoveRange(usuario.Favorito);

            _context.Usuario.Remove(usuario);
            await _context.SaveChangesAsync();

            TempData["Sucesso"] = "Usuário excluído com sucesso!";
            return RedirectToAction(nameof(Index));
        }
    }
}
