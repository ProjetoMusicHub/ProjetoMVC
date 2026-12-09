using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoMVC.Data;
using ProjetoMVC.ViewModels;

namespace ProjetoMVC.Controllers;

public class FavoritasController : Controller
{
    private readonly AppDbContext _context;

    public FavoritasController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string ordem = "padrao")
    {
        var todosFavoritos = await _context.Favorito
            .AsNoTracking()
            .Include(f => f.IdMusicaNavigation)
                .ThenInclude(m => m.IdAlbumNavigation)
            .Include(f => f.IdUsuarioNavigation)
            .ToListAsync();

        // Prioriza um usuário que tenha favoritos; se nenhum tiver, pega o primeiro usuário
        var usuario = todosFavoritos
            .Select(f => f.IdUsuarioNavigation)
            .FirstOrDefault(u => u != null)
            ?? await _context.Usuario.AsNoTracking().FirstOrDefaultAsync();

        var favoritosFiltrados = usuario != null && todosFavoritos.Any(f => f.IdUsuario == usuario.IdUsuario)
            ? todosFavoritos.Where(f => f.IdUsuario == usuario.IdUsuario).ToList()
            : todosFavoritos;

        var itens = favoritosFiltrados
            .Where(f => f.IdMusicaNavigation != null)
            .Select(f =>
            {
                var m = f.IdMusicaNavigation;
                var duracao = m.Duracao;
                var minutos = duracao.Hour * 60 + duracao.Minute;
                var minutagemFormatada = $"{minutos}:{duracao.Second:D2}";

                var dataTexto = m.DataLancamento.HasValue
                    ? m.DataLancamento.Value.ToString("dd/MM/yyyy")
                    : DateTime.Today.ToString("dd/MM/yyyy");

                var capa = !string.IsNullOrWhiteSpace(m.IdAlbumNavigation?.CaminhoFoto)
                    ? m.IdAlbumNavigation!.CaminhoFoto!
                    : Url.Content("~/imgs/capa-padrao.png");

                return new
                {
                    Favorito = f,
                    Musica = m,
                    AlbumTitulo = m.IdAlbumNavigation?.Titulo ?? "Single",
                    CapaUrl = capa,
                    MinutagemFormatada = minutagemFormatada,
                    DataTexto = dataTexto,
                    TotalSegundos = (duracao.Hour * 3600) + (duracao.Minute * 60) + duracao.Second
                };
            })
            .ToList();

        itens = ordem switch
        {
            "titulo" => itens.OrderBy(x => x.Musica.Titulo).ToList(),
            "album" => itens.OrderBy(x => x.AlbumTitulo).ToList(),
            _ => itens.OrderBy(x => x.Favorito.IdFavorito).ToList()
        };

        var totalMinutosGerais = itens.Sum(x => x.TotalSegundos) / 60;

        var usernameFormatado = "@username";
        if (usuario != null && !string.IsNullOrWhiteSpace(usuario.Nome))
        {
            var baseNome = usuario.Nome.Trim().ToLowerInvariant().Replace(" ", "");
            usernameFormatado = $"@{baseNome}";
        }

        var viewModel = new FavoritasViewModel
        {
            Username = usernameFormatado,
            DuracaoTotalFormatada = $"{totalMinutosGerais}min",
            Musicas = itens.Select((x, index) => new MusicaFavoritaItemViewModel
            {
                Numero = index + 1,
                IdMusica = x.Musica.IdMusica,
                Titulo = x.Musica.Titulo,
                Album = x.AlbumTitulo,
                CapaUrl = x.CapaUrl,
                FavoritadaEm = x.DataTexto,
                Minutagem = x.MinutagemFormatada
            }).ToList()
        };

        return View(viewModel);
    }
}