using Microsoft.AspNetCore.Mvc;
using ProjetoMVC.Data;
using ProjetoMVC.Models; // Onde está o AppDbContext e as Models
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
}