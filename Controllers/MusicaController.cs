using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjetoMVC.Data;
using ProjetoMVC.Models;
using ProjetoMVC.ViewModels;

namespace ProjetoMVC.Controllers;

[Authorize]
public class MusicaController : Controller
{
    private const long LimiteCapa = 5 * 1024 * 1024;
    private const long LimiteAudio = 30 * 1024 * 1024;

    private static readonly string[] ExtensoesCapa = { ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly string[] ExtensoesAudio = { ".mp3", ".wav", ".ogg", ".m4a" };

    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public MusicaController(AppDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    [HttpGet]
    public async Task<IActionResult> Cadastrar()
    {
        var model = new CadastrarMusicaViewModel();
        await PreencherArtista(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(40 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 40 * 1024 * 1024)]
    public async Task<IActionResult> Cadastrar(CadastrarMusicaViewModel model)
    {
        var artista = await PreencherArtista(model);

        if (artista is null)
        {
            ModelState.AddModelError(string.Empty, "Apenas artistas podem cadastrar músicas.");
            return View(model);
        }

        ValidarArquivos(model);

        if (!ModelState.IsValid)
            return View(model);

        string? caminhoAudio = null;
        string? caminhoCapa = null;

        try
        {
            caminhoAudio = await SalvarArquivo(model.Audio!, "audios");

            if (model.Capa is { Length: > 0 })
                caminhoCapa = await SalvarArquivo(model.Capa, "capas");

            var musica = new Musica
            {
                IdArtista = artista.IdArtista,
                Titulo = model.Titulo.Trim(),
                Genero = model.Genero,
                Bpm = model.Bpm,
                Descricao = string.IsNullOrWhiteSpace(model.Descricao) ? null : model.Descricao.Trim(),
                Letra = string.IsNullOrWhiteSpace(model.Letra) ? null : model.Letra,
                Duracao = TimeOnly.FromTimeSpan(TimeSpan.FromSeconds(model.DuracaoSegundos)),
                DataLancamento = DateOnly.FromDateTime(DateTime.Today),
                CaminhoAudio = caminhoAudio,
                CaminhoCapa = caminhoCapa
            };

            _context.Musica.Add(musica);
            await _context.SaveChangesAsync();
        }
        catch
        {
            // Não deixa arquivo órfão se o banco falhar.
            ApagarArquivo(caminhoAudio);
            ApagarArquivo(caminhoCapa);

            ModelState.AddModelError(string.Empty, "Não foi possível registrar a música. Tente novamente.");
            return View(model);
        }

        TempData["Sucesso"] = $"Música \"{model.Titulo.Trim()}\" registrada com sucesso!";
        return RedirectToAction(nameof(Cadastrar));
    }

    // Busca o artista do usuário logado e preenche o nome exibido na tela.
    private async Task<Artista?> PreencherArtista(CadastrarMusicaViewModel model)
    {
        Artista? artista = null;

        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int idUsuario))
            artista = await _context.Artista.FindAsync(idUsuario);

        model.ArtistaNome = artista?.Nome;
        model.UsuarioEhArtista = artista is not null;
        return artista;
    }

    private void ValidarArquivos(CadastrarMusicaViewModel model)
    {
        if (model.Audio is null || model.Audio.Length == 0)
        {
            ModelState.AddModelError(nameof(model.Audio), "Escolha o arquivo de áudio.");
        }
        else
        {
            if (!ExtensoesAudio.Contains(Path.GetExtension(model.Audio.FileName).ToLowerInvariant()))
                ModelState.AddModelError(nameof(model.Audio), "Áudio inválido. Use MP3, WAV, OGG ou M4A.");
            else if (model.Audio.Length > LimiteAudio)
                ModelState.AddModelError(nameof(model.Audio), "O áudio deve ter no máximo 30 MB.");
            else if (model.DuracaoSegundos <= 0 || model.DuracaoSegundos > 86399)
                ModelState.AddModelError(nameof(model.Audio), "Não foi possível ler a duração do áudio. Escolha o arquivo novamente.");
        }

        if (model.Capa is { Length: > 0 })
        {
            if (!ExtensoesCapa.Contains(Path.GetExtension(model.Capa.FileName).ToLowerInvariant()))
                ModelState.AddModelError(nameof(model.Capa), "Capa inválida. Use JPG, PNG ou WEBP.");
            else if (model.Capa.Length > LimiteCapa)
                ModelState.AddModelError(nameof(model.Capa), "A capa deve ter no máximo 5 MB.");
        }
    }

    // Salva em wwwroot/uploads/{pasta} com nome aleatório (nunca usa o nome enviado).
    private async Task<string> SalvarArquivo(IFormFile arquivo, string pasta)
    {
        var diretorio = Path.Combine(_environment.WebRootPath, "uploads", pasta);
        Directory.CreateDirectory(diretorio);

        var nome = Guid.NewGuid().ToString("N") + Path.GetExtension(arquivo.FileName).ToLowerInvariant();

        await using var stream = System.IO.File.Create(Path.Combine(diretorio, nome));
        await arquivo.CopyToAsync(stream);

        return $"/uploads/{pasta}/{nome}";
    }

    private void ApagarArquivo(string? caminhoRelativo)
    {
        if (string.IsNullOrEmpty(caminhoRelativo)) return;

        var completo = Path.Combine(_environment.WebRootPath, caminhoRelativo.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(completo))
            System.IO.File.Delete(completo);
    }
}
