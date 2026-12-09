using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoMVC.Data;
using ProjetoMVC.Models;
using ProjetoMVC.ViewModels;

namespace ProjetoMVC.Controllers;

public class MusicaController : Controller
{
    private const string ViewCadastrar = "~/Views/CadastrarMusica.cshtml";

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

    [HttpGet("CadastrarMusica")]
    public async Task<IActionResult> Cadastrar()
    {
        var model = new CadastrarMusicaViewModel();

        // Se quem acessa é um artista logado, já vem com o nome dele.
        var logado = await ObterArtistaLogado();
        if (logado is not null)
            model.Artistas = logado.Nome;

        return View(ViewCadastrar, model);
    }

    [HttpPost("CadastrarMusica")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(40 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 40 * 1024 * 1024)]
    public async Task<IActionResult> Cadastrar(CadastrarMusicaViewModel model)
    {
        ValidarArquivos(model);

        var artistas = await BuscarArtistas(model);

        if (!ModelState.IsValid || artistas is null)
            return View(ViewCadastrar, model);

        string? caminhoCapa = null;
        string? caminhoAudio = null;

        try
        {
            await using var transacao = await _context.Database.BeginTransactionAsync();

            var hoje = DateOnly.FromDateTime(DateTime.Today);

            // A música é cadastrada como um álbum de faixa única: o álbum guarda o gênero
            // e todos os artistas informados ficam ligados a ele (tabela Artista_Album).
            var album = new Album
            {
                IdArtista = artistas[0].IdArtista,
                Titulo = model.Titulo.Trim(),
                DataLancamento = hoje,
                Genero = model.Genero
            };

            foreach (var artista in artistas)
                album.IdArtista1.Add(artista);

            _context.Album.Add(album);
            await _context.SaveChangesAsync();

            var musica = new Musica
            {
                IdAlbum = album.IdAlbum,
                IdArtista = artistas[0].IdArtista,
                Titulo = model.Titulo.Trim(),
                Duracao = TimeOnly.FromTimeSpan(TimeSpan.FromSeconds(model.DuracaoSegundos)),
                DataLancamento = hoje,
                Letra = string.IsNullOrWhiteSpace(model.Letra) ? null : model.Letra
            };

            _context.Musica.Add(musica);
            await _context.SaveChangesAsync();

            // Faixa principal do álbum (referência circular Album <-> Musica).
            album.IdMusica = musica.IdMusica;
            await _context.SaveChangesAsync();

            // Arquivos ficam em /uploads/audios/{IdMusica}.{extensão} e /uploads/capas/{IdMusica}.{extensão}
            caminhoAudio = await SalvarArquivo(model.Audio!, "audios", musica.IdMusica.ToString());

            if (model.Capa is { Length: > 0 })
                caminhoCapa = await SalvarArquivo(model.Capa, "capas", musica.IdMusica.ToString());

            await transacao.CommitAsync();
        }
        catch
        {
            // Não deixa arquivo órfão se algo falhar (o banco desfaz sozinho).
            ApagarArquivo(caminhoCapa);
            ApagarArquivo(caminhoAudio);

            ModelState.AddModelError(string.Empty, "Não foi possível registrar a música. Tente novamente.");
            return View(ViewCadastrar, model);
        }

        TempData["Sucesso"] = $"Música \"{model.Titulo.Trim()}\" registrada com sucesso!";
        return RedirectToAction(nameof(Cadastrar));
    }

    // Artista do usuário logado (null se não houver login ou se o usuário não for artista).
    private async Task<Artista?> ObterArtistaLogado()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int idUsuario))
            return null;

        return await _context.Artista.FindAsync(idUsuario);
    }

    // Converte o texto "Artista 1, Artista 2" nos artistas cadastrados no banco.
    // Devolve null (e registra o erro na tela) se algum nome não existir.
    private async Task<List<Artista>?> BuscarArtistas(CadastrarMusicaViewModel model)
    {
        var nomes = (model.Artistas ?? string.Empty)
            .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (nomes.Count == 0)
            return null; // o [Required] já mostra a mensagem

        var encontrados = await _context.Artista
            .Where(a => nomes.Contains(a.Nome))
            .ToListAsync();

        var resultado = new List<Artista>();
        var naoEncontrados = new List<string>();

        foreach (var nome in nomes)
        {
            var artista = encontrados.FirstOrDefault(a => string.Equals(a.Nome, nome, StringComparison.OrdinalIgnoreCase));
            if (artista is null) naoEncontrados.Add(nome);
            else resultado.Add(artista);
        }

        if (naoEncontrados.Count > 0)
        {
            ModelState.AddModelError(nameof(model.Artistas),
                "Artista não encontrado: " + string.Join(", ", naoEncontrados) + ".");
            return null;
        }

        // Artista logado sempre é o principal da música.
        var logado = await ObterArtistaLogado();
        if (logado is not null)
        {
            resultado.RemoveAll(a => a.IdArtista == logado.IdArtista);
            resultado.Insert(0, logado);
        }

        return resultado;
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

    // Salva em wwwroot/uploads/{pasta}/{nomeBase}.{extensão} (nunca usa o nome enviado pelo usuário).
    private async Task<string> SalvarArquivo(IFormFile arquivo, string pasta, string nomeBase)
    {
        var diretorio = Path.Combine(_environment.WebRootPath, "uploads", pasta);
        Directory.CreateDirectory(diretorio);

        var nome = nomeBase + Path.GetExtension(arquivo.FileName).ToLowerInvariant();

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
