using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoMVC.Data;
using ProjetoMVC.Models;
using ProjetoMVC.Models.ViewModels;

namespace ProjetoMVC.Controllers;

[Authorize(Roles = "Administrador")]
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
                    NIF = model.NIF!,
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

    private const string EmailAdminPrincipal = "admin@musichub.com";

    private static string ObterTipoUsuario(Usuario u)
    {
        if (u.Administrador != null) return "Administrador";
        if (u.Ouvinte?.Artista != null) return "Artista";
        return "Ouvinte";
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var usuario = await _context.Usuario
            .AsNoTracking()
            .Include(u => u.Administrador)
            .Include(u => u.Ouvinte)
                .ThenInclude(o => o!.Artista)
            .FirstOrDefaultAsync(u => u.IdUsuario == id);

        if (usuario == null) return NotFound();

        ViewData["IdUsuario"] = usuario.IdUsuario;
        ViewData["CaminhoFotoAtual"] = usuario.CaminhoFoto;

        var model = new CadastrarUsuarioViewModel
        {
            Nome = usuario.Nome,
            Email = usuario.Email,
            TipoUsuario = ObterTipoUsuario(usuario),
            NIF = usuario.Administrador?.NIF,
            Telefone = usuario.Ouvinte?.Telefone,
            DataNascimento = usuario.Ouvinte?.DataNascimento,
            Descricao = usuario.Ouvinte?.Artista?.Descricao
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(int id, CadastrarUsuarioViewModel model)
    {
        var usuario = await _context.Usuario
            .Include(u => u.Administrador)
            .Include(u => u.Ouvinte)
                .ThenInclude(o => o!.Artista)
            .FirstOrDefaultAsync(u => u.IdUsuario == id);

        if (usuario == null) return NotFound();

        ViewData["IdUsuario"] = usuario.IdUsuario;
        ViewData["CaminhoFotoAtual"] = usuario.CaminhoFoto;

        // Na edição a senha é opcional: em branco mantém a atual
        if (string.IsNullOrWhiteSpace(model.Senha))
        {
            ModelState.Remove(nameof(model.Senha));
        }

        string tipoAtual = ObterTipoUsuario(usuario);

        // Mesmas validações condicionais do Cadastrar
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

        // Proteções: admin principal e a própria conta não podem deixar de ser Administrador
        bool ehAdminPrincipal = string.Equals(usuario.Email, EmailAdminPrincipal, StringComparison.OrdinalIgnoreCase);
        bool ehPropriaConta = id == int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        if (tipoAtual == "Administrador" && model.TipoUsuario != "Administrador" && (ehAdminPrincipal || ehPropriaConta))
        {
            ModelState.AddModelError(nameof(model.TipoUsuario),
                ehAdminPrincipal
                    ? "O tipo do administrador principal não pode ser alterado."
                    : "Você não pode remover o seu próprio acesso de Administrador.");
        }

        if (ehAdminPrincipal && !string.Equals(model.Email.Trim(), EmailAdminPrincipal, StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(model.Email), "O e-mail do administrador principal não pode ser alterado.");
        }

        var emailEmUso = await _context.Usuario
            .AnyAsync(u => u.Email == model.Email.Trim() && u.IdUsuario != id);
        if (emailEmUso)
        {
            ModelState.AddModelError(nameof(model.Email), "Este e-mail já está em uso.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Salvar nova foto (se enviada) em wwwroot/imagens/usuarios
        string? novaFoto = null;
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

            novaFoto = $"/imagens/usuarios/{nomeArquivo}";
        }

        string? fotoAntiga = usuario.CaminhoFoto;

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // 1. Tabela Usuario
            usuario.Nome = model.Nome.Trim();
            usuario.Email = model.Email.Trim();

            // Senha só é alterada se for preenchida (mesmo formato salvo no Cadastrar)
            if (!string.IsNullOrWhiteSpace(model.Senha))
            {
                usuario.Senha = model.Senha;
            }

            if (novaFoto != null)
            {
                usuario.CaminhoFoto = novaFoto;
            }

            // 2. Tabelas especializadas
            if (model.TipoUsuario == "Administrador")
            {
                // Se era Ouvinte/Artista, remove essas linhas
                if (usuario.Ouvinte != null)
                {
                    if (usuario.Ouvinte.Artista != null) _context.Artista.Remove(usuario.Ouvinte.Artista);
                    _context.Ouvinte.Remove(usuario.Ouvinte);
                    await _context.SaveChangesAsync();
                }

                if (usuario.Administrador != null)
                {
                    usuario.Administrador.NIF = model.NIF!;
                }
                else
                {
                    _context.Administrador.Add(new Administrador
                    {
                        IdAdmin = usuario.IdUsuario,
                        NIF = model.NIF!,
                        NivelAcesso = "Padrao"
                    });
                }
            }
            else // Ouvinte ou Artista
            {
                // Se era Administrador, remove essa linha
                if (usuario.Administrador != null)
                {
                    _context.Administrador.Remove(usuario.Administrador);
                }

                var ouvinte = usuario.Ouvinte;
                if (ouvinte == null)
                {
                    ouvinte = new Ouvinte
                    {
                        IdOuvinte = usuario.IdUsuario,
                        EmailVerificado = false
                    };
                    _context.Ouvinte.Add(ouvinte);
                }

                ouvinte.Nome = usuario.Nome;
                ouvinte.Telefone = model.Telefone;
                ouvinte.DataNascimento = model.DataNascimento;

                if (model.TipoUsuario == "Artista")
                {
                    if (ouvinte.Artista != null)
                    {
                        ouvinte.Artista.Nome = usuario.Nome;
                        ouvinte.Artista.Descricao = model.Descricao;
                        ouvinte.Artista.CaminhoFoto = usuario.CaminhoFoto;
                    }
                    else
                    {
                        // Garante que o Ouvinte exista antes do Artista (FK)
                        await _context.SaveChangesAsync();
                        _context.Artista.Add(new Artista
                        {
                            IdArtista = ouvinte.IdOuvinte,
                            Nome = usuario.Nome,
                            Descricao = model.Descricao,
                            CaminhoFoto = usuario.CaminhoFoto
                        });
                    }
                }
                else if (ouvinte.Artista != null)
                {
                    // Deixou de ser Artista
                    _context.Artista.Remove(ouvinte.Artista);
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();

            // Descarta a foto nova que não foi usada
            if (novaFoto != null)
            {
                var caminhoNova = Path.Combine(_env.WebRootPath, novaFoto.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                if (System.IO.File.Exists(caminhoNova)) System.IO.File.Delete(caminhoNova);
            }

            ModelState.AddModelError("", "Erro ao salvar no banco. Verifique se o E-mail ou NIF já estão cadastrados, ou se o usuário possui músicas, álbuns ou playlists vinculados ao tipo anterior.");
            return View(model);
        }

        // Remove a foto antiga apenas se ela foi enviada pelo cadastro/edição (pasta imagens/usuarios)
        if (novaFoto != null && !string.IsNullOrWhiteSpace(fotoAntiga) &&
            fotoAntiga.StartsWith("/imagens/usuarios/", StringComparison.OrdinalIgnoreCase))
        {
            var caminhoAntigo = Path.Combine(_env.WebRootPath, fotoAntiga.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(caminhoAntigo)) System.IO.File.Delete(caminhoAntigo);
        }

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