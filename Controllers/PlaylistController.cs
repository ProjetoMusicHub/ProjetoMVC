using System.Globalization;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoMVC.Data;
using ProjetoMVC.Models;
using ProjetoMVC.ViewModels;

namespace ProjetoMVC.Controllers;

public class PlaylistController : Controller
{
    // TODO: remover junto com o usuário temporário abaixo quando o login existir.
    private const int IdUsuarioTemporario = 1;

    private const long LimiteCapa = 5 * 1024 * 1024;
    private const string ImagemPadrao = "~/imgs/Logo MusicHub reduzida.svg";

    private static readonly string[] ExtensoesCapa = { ".jpg", ".jpeg", ".png", ".webp" };

    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<PlaylistController> _logger;

    public PlaylistController(AppDbContext context, IWebHostEnvironment environment, ILogger<PlaylistController> logger)
    {
        _context = context;
        _environment = environment;
        _logger = logger;
    }

    // ---------------------------------------------------------------
    // CRIAR
    // ---------------------------------------------------------------

    [HttpGet]
    public async Task<IActionResult> Criar()
    {
        if (ObterIdUsuario() is null)
            return Challenge();

        var model = new CriarPlaylistViewModel
        {
            Musicas = await CarregarCatalogo()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Criar(CriarPlaylistViewModel model)
    {
        int? idUsuario = ObterIdUsuario();
        if (idUsuario is null)
            return Challenge();

        string nome = model.Nome?.Trim() ?? string.Empty;

        ValidarCapa(model.Capa);

        // Playlist.IdUsuario aponta para Ouvinte: usuário que não é ouvinte quebraria a FK.
        if (!await _context.Ouvinte.AnyAsync(o => o.IdOuvinte == idUsuario.Value))
            ModelState.AddModelError(string.Empty, "Seu perfil não pode criar playlists.");

        List<int> ids = model.IdsMusicas.Distinct().ToList();

        List<Musica> musicas = ids.Count == 0
            ? new List<Musica>()
            : await _context.Musica.Where(m => ids.Contains(m.IdMusica)).ToListAsync();

        if (musicas.Count != ids.Count)
            ModelState.AddModelError(nameof(model.IdsMusicas), "Uma ou mais músicas selecionadas não existem mais.");

        if (!ModelState.IsValid)
            return await ReexibirCriar(model);

        string? caminhoCapa = null;
        Playlist playlist;

        try
        {
            await using var transacao = await _context.Database.BeginTransactionAsync();

            playlist = new Playlist
            {
                IdUsuario = idUsuario.Value,
                Nome = nome,
                DataCriacao = DateTime.Now
            };

            foreach (Musica musica in musicas)
                playlist.IdMusica1.Add(musica);

            _context.Playlist.Add(playlist);
            await _context.SaveChangesAsync();

            // A capa é salva depois porque o nome do arquivo usa o IdPlaylist.
            if (model.Capa is { Length: > 0 })
            {
                caminhoCapa = await SalvarCapa(model.Capa, playlist.IdPlaylist);
                playlist.CaminhoFoto = caminhoCapa;
                await _context.SaveChangesAsync();
            }

            await transacao.CommitAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao criar playlist do usuário {IdUsuario}.", idUsuario);

            // Não deixa arquivo órfão se algo falhar (o banco desfaz sozinho).
            ApagarArquivo(caminhoCapa);

            ModelState.AddModelError(string.Empty, "Não foi possível criar a playlist. Tente novamente.");
            return await ReexibirCriar(model);
        }

        TempData["Sucesso"] = $"Playlist \"{nome}\" criada com sucesso!";
        return RedirectToAction(nameof(Detalhes), new { id = playlist.IdPlaylist });
    }

    // ---------------------------------------------------------------
    // DETALHES (lista as músicas, adiciona e remove)
    // ---------------------------------------------------------------

    [HttpGet]
    public async Task<IActionResult> Detalhes(int id)
    {
        int? idUsuario = ObterIdUsuario();
        if (idUsuario is null)
            return Challenge();

        var playlist = await _context.Playlist
            .AsNoTracking()
            .Where(p => p.IdPlaylist == id)
            .Select(p => new
            {
                p.IdPlaylist,
                p.IdUsuario,
                p.Nome,
                p.CaminhoFoto,
                Dono = p.IdUsuarioNavigation.Nome
            })
            .FirstOrDefaultAsync();

        bool ehDono = playlist is not null && playlist.IdUsuario == idUsuario.Value;

        // Quem não é dono (nem administrador) recebe 404, para não revelar que a playlist existe.
        if (playlist is null || (!ehDono && !User.IsInRole("Administrador")))
            return NotFound();

        List<MusicaLinha> linhas = await _context.Playlist
            .AsNoTracking()
            .Where(p => p.IdPlaylist == id)
            .SelectMany(p => p.IdMusica1)
            .OrderBy(m => m.Titulo)
            .Select(ProjetarMusica)
            .ToListAsync();

        int totalSegundos = linhas.Sum(m => m.Duracao.Hour * 3600 + m.Duracao.Minute * 60 + m.Duracao.Second);

        var model = new PlaylistDetalhesViewModel
        {
            IdPlaylist = playlist.IdPlaylist,
            Nome = string.IsNullOrWhiteSpace(playlist.Nome) ? $"Playlist #{playlist.IdPlaylist}" : playlist.Nome,
            CapaUrl = TentarResolverImagem(playlist.CaminhoFoto),
            Dono = FormatarUsername(playlist.Dono),
            PodeEditar = ehDono,
            DuracaoTotalFormatada = $"{totalSegundos / 60}min",
            Musicas = linhas.Select((m, i) => ParaItem(m, i + 1)).ToList()
        };

        if (ehDono)
        {
            List<int> idsNaPlaylist = linhas.Select(m => m.IdMusica).ToList();
            model.Disponiveis = await CarregarCatalogo(idsNaPlaylist);
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdicionarMusicas(int id, List<int>? idsMusicas)
    {
        int? idUsuario = ObterIdUsuario();
        if (idUsuario is null)
            return Challenge();

        Playlist? playlist = await _context.Playlist
            .Include(p => p.IdMusica1)
            .FirstOrDefaultAsync(p => p.IdPlaylist == id && p.IdUsuario == idUsuario.Value);

        if (playlist is null)
            return NotFound();

        List<int> selecionadas = (idsMusicas ?? new List<int>()).Distinct().ToList();

        if (selecionadas.Count == 0)
        {
            TempData["Erro"] = "Selecione ao menos uma música para adicionar.";
            return RedirectToAction(nameof(Detalhes), new { id });
        }

        // Ignora o que já está na playlist (evita violar a chave da tabela Playlist_Musica).
        List<int> novas = selecionadas
            .Except(playlist.IdMusica1.Select(m => m.IdMusica))
            .ToList();

        if (novas.Count == 0)
        {
            TempData["Erro"] = "As músicas selecionadas já estão na playlist.";
            return RedirectToAction(nameof(Detalhes), new { id });
        }

        List<Musica> musicas = await _context.Musica
            .Where(m => novas.Contains(m.IdMusica))
            .ToListAsync();

        if (musicas.Count == 0)
        {
            TempData["Erro"] = "As músicas selecionadas não foram encontradas.";
            return RedirectToAction(nameof(Detalhes), new { id });
        }

        foreach (Musica musica in musicas)
            playlist.IdMusica1.Add(musica);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Erro ao adicionar músicas à playlist {IdPlaylist}.", id);
            TempData["Erro"] = "Não foi possível adicionar as músicas. Tente novamente.";
            return RedirectToAction(nameof(Detalhes), new { id });
        }

        TempData["Sucesso"] = musicas.Count == 1
            ? "1 música adicionada à playlist."
            : $"{musicas.Count} músicas adicionadas à playlist.";

        return RedirectToAction(nameof(Detalhes), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoverMusica(int id, int idMusica)
    {
        int? idUsuario = ObterIdUsuario();
        if (idUsuario is null)
            return Challenge();

        Playlist? playlist = await _context.Playlist
            .Include(p => p.IdMusica1)
            .FirstOrDefaultAsync(p => p.IdPlaylist == id && p.IdUsuario == idUsuario.Value);

        if (playlist is null)
            return NotFound();

        Musica? musica = playlist.IdMusica1.FirstOrDefault(m => m.IdMusica == idMusica);

        if (musica is not null)
        {
            playlist.IdMusica1.Remove(musica);

            try
            {
                await _context.SaveChangesAsync();
                TempData["Sucesso"] = $"\"{musica.Titulo}\" removida da playlist.";
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Erro ao remover a música {IdMusica} da playlist {IdPlaylist}.", idMusica, id);
                TempData["Erro"] = "Não foi possível remover a música. Tente novamente.";
            }
        }

        return RedirectToAction(nameof(Detalhes), new { id });
    }

    // ---------------------------------------------------------------
    // AUXILIARES
    // ---------------------------------------------------------------

    private async Task<IActionResult> ReexibirCriar(CriarPlaylistViewModel model)
    {
        model.Musicas = await CarregarCatalogo();
        return View(nameof(Criar), model);
    }

    // Todas as músicas (menos as de "excluir"), em ordem alfabética, para o seletor.
    private async Task<List<MusicaPlaylistItemViewModel>> CarregarCatalogo(List<int>? excluir = null)
    {
        IQueryable<Musica> consulta = _context.Musica.AsNoTracking();

        if (excluir is { Count: > 0 })
            consulta = consulta.Where(m => !excluir.Contains(m.IdMusica));

        List<MusicaLinha> linhas = await consulta
            .OrderBy(m => m.Titulo)
            .Select(ProjetarMusica)
            .ToListAsync();

        return linhas.Select(m => ParaItem(m)).ToList();
    }

    // Só os campos necessários, para não carregar Letra e outras colunas pesadas.
    private sealed class MusicaLinha
    {
        public int IdMusica { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Artista { get; set; } = string.Empty;
        public string? Album { get; set; }
        public TimeOnly Duracao { get; set; }
        public string? CaminhoCapa { get; set; }
        public string? FotoAlbum { get; set; }
        public string? FotoArtista { get; set; }
    }

    private static readonly Expression<Func<Musica, MusicaLinha>> ProjetarMusica = m => new MusicaLinha
    {
        IdMusica = m.IdMusica,
        Titulo = m.Titulo,
        Artista = m.IdArtistaNavigation.Nome,
        Album = m.IdAlbumNavigation != null ? m.IdAlbumNavigation.Titulo : null,
        Duracao = m.Duracao,
        CaminhoCapa = m.CaminhoCapa,
        FotoAlbum = m.IdAlbumNavigation != null ? m.IdAlbumNavigation.CaminhoFoto : null,
        FotoArtista = m.IdArtistaNavigation.CaminhoFoto
    };

    private MusicaPlaylistItemViewModel ParaItem(MusicaLinha m, int numero = 0)
    {
        return new MusicaPlaylistItemViewModel
        {
            Numero = numero,
            IdMusica = m.IdMusica,
            Titulo = m.Titulo,
            Artista = m.Artista,
            Album = m.Album ?? "Single",
            CapaUrl = ResolverImagem(m.CaminhoCapa, CapaPorTitulo(m.Titulo), m.FotoAlbum, m.FotoArtista),
            Minutagem = FormatarDuracao(m.Duracao)
        };
    }

    private static string FormatarDuracao(TimeOnly duracao)
    {
        int minutos = duracao.Hour * 60 + duracao.Minute;
        return $"{minutos}:{duracao.Second:D2}";
    }

    // "Maria Silva" -> "@mariasilva" (mesmo formato da tela de Favoritas)
    private static string FormatarUsername(string? nome)
    {
        if (string.IsNullOrWhiteSpace(nome))
            return "@username";

        return "@" + nome.Trim().ToLowerInvariant().Replace(" ", "");
    }

    private void ValidarCapa(IFormFile? capa)
    {
        if (capa is not { Length: > 0 })
            return;

        if (!ExtensoesCapa.Contains(Path.GetExtension(capa.FileName).ToLowerInvariant()))
            ModelState.AddModelError(nameof(CriarPlaylistViewModel.Capa), "Capa inválida. Use JPG, PNG ou WEBP.");
        else if (capa.Length > LimiteCapa)
            ModelState.AddModelError(nameof(CriarPlaylistViewModel.Capa), "A capa deve ter no máximo 5 MB.");
    }

    // Salva em wwwroot/uploads/playlists/{IdPlaylist}.{extensão} (nunca usa o nome enviado pelo usuário).
    private async Task<string> SalvarCapa(IFormFile arquivo, int idPlaylist)
    {
        string diretorio = Path.Combine(_environment.WebRootPath, "uploads", "playlists");
        Directory.CreateDirectory(diretorio);

        string nome = idPlaylist + Path.GetExtension(arquivo.FileName).ToLowerInvariant();

        await using var stream = System.IO.File.Create(Path.Combine(diretorio, nome));
        await arquivo.CopyToAsync(stream);

        return $"/uploads/playlists/{nome}";
    }

    private void ApagarArquivo(string? caminhoRelativo)
    {
        if (string.IsNullOrEmpty(caminhoRelativo))
            return;

        string completo = Path.Combine(_environment.WebRootPath, caminhoRelativo.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(completo))
            System.IO.File.Delete(completo);
    }

    private int? ObterIdUsuario()
    {
        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int id))
            return id;

        // Mesmo comportamento da BibliotecaController enquanto o login não é obrigatório em desenvolvimento.
        if (_environment.IsDevelopment())
            return IdUsuarioTemporario;

        return null;
    }

    // Devolve o primeiro candidato cujo arquivo existe em wwwroot; senão, null.
    private string? TentarResolverImagem(params string?[] candidatos)
    {
        foreach (string? candidato in candidatos)
        {
            if (string.IsNullOrWhiteSpace(candidato)) continue;

            string relativo = candidato.Trim().Replace('\\', '/').TrimStart('~').TrimStart('/');
            if (relativo.Contains("..")) continue;

            string fisico = Path.Combine(_environment.WebRootPath, relativo.Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(fisico))
                return Url.Content("~/" + relativo);
        }

        return null;
    }

    private string ResolverImagem(params string?[] candidatos)
    {
        return TentarResolverImagem(candidatos) ?? Url.Content(ImagemPadrao);
    }

    // "Carnívoro" -> "imgs/Musica Carnivoro.svg"
    private static string CapaPorTitulo(string titulo)
    {
        string semAcento = new string(titulo
            .Normalize(NormalizationForm.FormD)
            .Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            .ToArray());

        return $"imgs/Musica {semAcento}.svg";
    }
}
