using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoMVC.Data;
using ProjetoMVC.Models;
using ProjetoMVC.Models.ViewModels;


namespace ProjetoMVC.Controllers;

public class UsuarioController : Controller
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _env;

    public UsuarioController(AppDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    [HttpGet]
    public IActionResult Cadastrar()
    {
        return View(new CadastrarUsuarioViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cadastrar(CadastrarUsuarioViewModel model)
    {
        if (model.TipoUsuario == "Administrador" && string.IsNullOrWhiteSpace(model.NIF))
        {
            ModelState.AddModelError(nameof(model.NIF), "O NIF é obrigatório para Administrador.");
        }
        else if (model.TipoUsuario == "Ouvinte")
        {
            if (string.IsNullOrWhiteSpace(model.Telefone))
                ModelState.AddModelError(nameof(model.Telefone), "O telefone é obrigatório para Ouvinte.");
            if (!model.DataNascimento.HasValue)
                ModelState.AddModelError(nameof(model.DataNascimento), "A data de nascimento é obrigatória.");
        }
        else if (model.TipoUsuario == "Artista" && string.IsNullOrWhiteSpace(model.Descricao))
        {
            ModelState.AddModelError(nameof(model.Descricao), "A descrição é obrigatória para Artista.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Salvar foto em wwwroot/imagens/usuarios
        string? caminhoFoto = null;
        if (model.Foto != null && model.Foto.Length > 0)
        {
            string pastaDestino = Path.Combine(_env.WebRootPath, "imagens", "usuarios");
            Directory.CreateDirectory(pastaDestino);

            string nomeArquivo = $"{Guid.NewGuid()}{Path.GetExtension(model.Foto.FileName)}";
            string caminhoCompleto = Path.Combine(pastaDestino, nomeArquivo);

            using (var stream = new FileStream(caminhoCompleto, FileMode.Create))
            {
                await model.Foto.CopyToAsync(stream);
            }

            caminhoFoto = $"/imagens/usuarios/{nomeArquivo}";
        }

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // 1. Tabela Usuario
            var usuario = new Usuario
            {
                Nome = model.Nome,
                Email = model.Email,
                Senha = model.Senha,
                DataCadastro = DateOnly.FromDateTime(DateTime.Now),
                CaminhoFoto = caminhoFoto
            };

            _context.Usuario.Add(usuario);
            await _context.SaveChangesAsync();

            // 2. Tabela Especializada
            if (model.TipoUsuario == "Administrador")
            {
                var admin = new Administrador
                {
                    IdAdmin = usuario.IdUsuario,
                    NIF = model.NIF!, // O Scaffold costuma gerar NIF como "Nif"
                    NivelAcesso = "Padrao"
                };
                _context.Administrador.Add(admin);
            }
            else if (model.TipoUsuario == "Ouvinte" || model.TipoUsuario == "Artista")
            {
                var ouvinte = new Ouvinte
                {
                    IdOuvinte = usuario.IdUsuario,
                    Nome = model.Nome,
                    Telefone = model.Telefone,
                    DataNascimento = model.DataNascimento,
                    EmailVerificado = false
                };
                _context.Ouvinte.Add(ouvinte);
                await _context.SaveChangesAsync();

                if (model.TipoUsuario == "Artista")
                {
                    var artista = new Artista
                    {
                        IdArtista = ouvinte.IdOuvinte,
                        Nome = model.Nome,
                        Descricao = model.Descricao,
                        CaminhoFoto = caminhoFoto
                    };
                    _context.Artista.Add(artista);
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["Sucesso"] = $"Usuário {model.Nome} cadastrado com sucesso!";
            return RedirectToAction(nameof(Cadastrar));
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError("", "Erro ao salvar no banco. Verifique se o E-mail ou NIF já estão cadastrados.");
            return View(model);
        }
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
