using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoMVC.Data;
using ProjetoMVC.Models;

namespace ProjetoMVC.Controllers;

public class BuscarController : Controller
{
    private const string ImagemPadrao = "~/imgs/Logo MusicHub reduzida.svg";

    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _env;

    public BuscarController(AppDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? termo)
    {
        var idUsuario = ObterIdUsuarioAtual();

        var viewModel = new BuscarViewModel
        {
            TermoBusca = termo?.Trim()
        };

        // 1. Buscas recentes
        if (idUsuario.HasValue)
        {
            var historico = await _context.Historico
                .AsNoTracking()
                .Where(h => h.IdUsuario == idUsuario.Value)
                    .OrderByDescending(h => h.DataReproducao)
                .Select(h => new
                {
                    h.IdMusica,
                    Titulo = h.IdMusicaNavigation.Titulo,
                    Artista = h.IdMusicaNavigation.IdArtistaNavigation.Nome,
                    FotoArtista = h.IdMusicaNavigation.IdArtistaNavigation.CaminhoFoto,
                    FotoAlbum = h.IdMusicaNavigation.IdAlbumNavigation!.CaminhoFoto
                })
                .ToListAsync();

            viewModel.BuscasRecentes = historico
                .GroupBy(h => h.IdMusica)
                .Select(g => g.First())
                .Take(5)
                .Select(m => new ItemBuscaViewModel
                {
                    Id = m.IdMusica,
                    Titulo = m.Titulo,
                    Tipo = TipoItemBusca.Musica,
                    Subtitulo = $"Música • {m.Artista}",
                    CaminhoCapa = ResolverImagem(CapaPorTitulo(m.Titulo), m.FotoAlbum, m.FotoArtista)
                })
                .ToList();
        }

        // 2. Músicas mais pesquisadas no Brasil (Top 5)
        var topMusicas = await _context.Musica
            .AsNoTracking()
            .Select(m => new
            {
                m.IdMusica,
                m.Titulo,
                Artista = m.IdArtistaNavigation.Nome,
                FotoArtista = m.IdArtistaNavigation.CaminhoFoto,
                FotoAlbum = m.IdAlbumNavigation!.CaminhoFoto,
                TotalReproducoes = _context.Historico.Count(h => h.IdMusica == m.IdMusica)
            })
            .OrderByDescending(x => x.TotalReproducoes)
            .ThenBy(x => x.Titulo)
            .Take(5)
            .ToListAsync();

        viewModel.MaisPesquisadasBrasil = topMusicas
            .Select((x, index) => new ItemBuscaViewModel
            {
                Id = x.IdMusica,
                Titulo = x.Titulo,
                Tipo = TipoItemBusca.Musica,
                Subtitulo = x.Artista,
                CaminhoCapa = ResolverImagem(CapaPorTitulo(x.Titulo), x.FotoAlbum, x.FotoArtista),
                PosicaoRanking = index + 1
            })
            .ToList();

        // 3. Resultados quando há termo digitado
        if (viewModel.EstaBuscando)
        {
            var termoLower = viewModel.TermoBusca!.ToLower();

            var musicasDb = await _context.Musica
                .AsNoTracking()
                .Where(m => m.Titulo.ToLower().Contains(termoLower) ||
                            m.IdArtistaNavigation.Nome.ToLower().Contains(termoLower))
                .Select(m => new
                {
                    m.IdMusica,
                    m.Titulo,
                    Artista = m.IdArtistaNavigation.Nome,
                    FotoArtista = m.IdArtistaNavigation.CaminhoFoto,
                    FotoAlbum = m.IdAlbumNavigation!.CaminhoFoto
                })
                .ToListAsync();

            var albunsDb = await _context.Album
                .AsNoTracking()
                .Where(a => a.Titulo.ToLower().Contains(termoLower) ||
                            a.IdArtistaNavigation.Nome.ToLower().Contains(termoLower))
                .Select(a => new
                {
                    a.IdAlbum,
                    a.Titulo,
                    Artista = a.IdArtistaNavigation.Nome,
                    FotoArtista = a.IdArtistaNavigation.CaminhoFoto,
                    FotoAlbum = a.CaminhoFoto
                })
                .ToListAsync();

            var musicas = musicasDb.Select(m => new ItemBuscaViewModel
            {
                Id = m.IdMusica,
                Titulo = m.Titulo,
                Tipo = TipoItemBusca.Musica,
                Subtitulo = $"Música • {m.Artista}",
                CaminhoCapa = ResolverImagem(CapaPorTitulo(m.Titulo), m.FotoAlbum, m.FotoArtista)
            });

            var albuns = albunsDb.Select(a => new ItemBuscaViewModel
            {
                Id = a.IdAlbum,
                Titulo = a.Titulo,
                Tipo = TipoItemBusca.Album,
                Subtitulo = $"Álbum • {a.Artista}",
                CaminhoCapa = ResolverImagem(a.FotoAlbum, CapaPorTitulo(a.Titulo), a.FotoArtista)
            });

            viewModel.ResultadosBusca = musicas.Concat(albuns).ToList();
        }

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarHistorico(int idMusica, string? termo)
    {
        var idUsuario = ObterIdUsuarioAtual();
        if (idUsuario.HasValue)
        {
            var existeMusica = await _context.Musica.AnyAsync(m => m.IdMusica == idMusica);
            if (existeMusica)
            {
                _context.Historico.Add(new Historico
                {
                    IdUsuario = idUsuario.Value,
                    IdMusica = idMusica,
                    DataReproducao = DateTime.Now
                });
                await _context.SaveChangesAsync();
            }
        }

        return RedirectToAction(nameof(Index), new { termo });
    }

    private int? ObterIdUsuarioAtual()
    {
        var claimValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(claimValue, out var id))
            return id;

        // Fallback para testes locais se ainda não houver autenticação configurada
        return _context.Ouvinte.AsNoTracking().Select(o => (int?)o.IdOuvinte).FirstOrDefault();
    }

    // Devolve o primeiro candidato cujo arquivo existe em wwwroot; senão, a imagem padrão.
    private string ResolverImagem(params string?[] candidatos)
    {
        foreach (var candidato in candidatos)
        {
            if (string.IsNullOrWhiteSpace(candidato)) continue;

            var relativo = candidato.Trim().Replace('\\', '/').TrimStart('~').TrimStart('/');
            if (relativo.Contains("..")) continue;

            var fisico = Path.Combine(_env.WebRootPath, relativo.Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(fisico))
                return Url.Content("~/" + relativo);
        }

        return Url.Content(ImagemPadrao);
    }

    // "Carnívoro" -> "imgs/Musica Carnivoro.svg"
    private static string CapaPorTitulo(string titulo)
    {
        var semAcento = new string(titulo
            .Normalize(NormalizationForm.FormD)
            .Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            .ToArray());

        return $"imgs/Musica {semAcento}.svg";
    }
}