using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoMVC.Data;
using ProjetoMVC.Models;

namespace ProjetoMVC.Controllers;

public class BuscarController : Controller
{
    private readonly AppDbContext _context;

    public BuscarController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? termo)
    {
        var idUsuario = ObterIdUsuarioAtual();

        var viewModel = new BuscarViewModel
        {
            TermoBusca = termo?.Trim()
        };

        // 1. Buscas recentes (últimas músicas reproduzidas/buscadas pelo usuário)
        if (idUsuario.HasValue)
        {
            var historicoRecente = await _context.Historico
                .AsNoTracking()
                .Include(h => h.IdMusicaNavigation)
                    .ThenInclude(m => m.IdArtistaNavigation)
                .Include(h => h.IdMusicaNavigation)
                    .ThenInclude(m => m.IdAlbumNavigation)
                .Where(h => h.IdUsuario == idUsuario.Value)
                .OrderByDescending(h => h.DataReproducao)
                .ToListAsync();

            viewModel.BuscasRecentes = historicoRecente
                .GroupBy(h => h.IdMusica)
                .Select(g => g.First().IdMusicaNavigation)
                .Take(5)
                .Select(m => new ItemBuscaViewModel
                {
                    Id = m.IdMusica,
                    Titulo = m.Titulo,
                    Tipo = TipoItemBusca.Musica,
                    Subtitulo = $"Música • {m.IdArtistaNavigation?.Nome ?? "Artista"}",
                    CaminhoCapa = !string.IsNullOrWhiteSpace(m.IdArtistaNavigation?.CaminhoFoto)
                        ? m.IdArtistaNavigation!.CaminhoFoto!
                        : "~/imgs/Musica Carnivoro.svg"
                })
                .ToList();
        }

        // 2. Músicas mais pesquisadas no Brasil (Top 5)
        var topMusicas = await _context.Musica
            .AsNoTracking()
            .Include(m => m.IdArtistaNavigation)
            .Select(m => new
            {
                Musica = m,
                TotalReproducoes = _context.Historico.Count(h => h.IdMusica == m.IdMusica)
            })
            .OrderByDescending(x => x.TotalReproducoes)
            .ThenBy(x => x.Musica.Titulo)
            .Take(5)
            .ToListAsync();

        viewModel.MaisPesquisadasBrasil = topMusicas
            .Select((x, index) => new ItemBuscaViewModel
            {
                Id = x.Musica.IdMusica,
                Titulo = x.Musica.Titulo,
                Tipo = TipoItemBusca.Musica,
                Subtitulo = x.Musica.IdArtistaNavigation?.Nome ?? "Artista",
                CaminhoCapa = !string.IsNullOrWhiteSpace(x.Musica.IdArtistaNavigation?.CaminhoFoto)
                    ? x.Musica.IdArtistaNavigation!.CaminhoFoto!
                    : $"~/imgs/Musica {x.Musica.Titulo}.svg",
                PosicaoRanking = index + 1
            })
            .ToList();

        // 3. Resultados quando há termo digitado
        if (viewModel.EstaBuscando)
        {
            var termoLower = viewModel.TermoBusca!.ToLower();

            var musicas = await _context.Musica
                .AsNoTracking()
                .Include(m => m.IdArtistaNavigation)
                .Where(m => m.Titulo.ToLower().Contains(termoLower) ||
                            m.IdArtistaNavigation.Nome.ToLower().Contains(termoLower))
                .Select(m => new ItemBuscaViewModel
                {
                    Id = m.IdMusica,
                    Titulo = m.Titulo,
                    Tipo = TipoItemBusca.Musica,
                    Subtitulo = $"Música • {m.IdArtistaNavigation.Nome}",
                    CaminhoCapa = m.IdArtistaNavigation.CaminhoFoto ?? "~/imgs/Musica Carnivoro.svg"
                })
                .ToListAsync();

            var albuns = await _context.Album
                .AsNoTracking()
                .Include(a => a.IdArtistaNavigation)
                .Where(a => a.Titulo.ToLower().Contains(termoLower) ||
                            a.IdArtistaNavigation.Nome.ToLower().Contains(termoLower))
                .Select(a => new ItemBuscaViewModel
                {
                    Id = a.IdAlbum,
                    Titulo = a.Titulo,
                    Tipo = TipoItemBusca.Album,
                    Subtitulo = $"Álbum • {a.IdArtistaNavigation.Nome}",
                    CaminhoCapa = a.IdArtistaNavigation.CaminhoFoto ?? "~/imgs/Musica Vida Cara.svg"
                })
                .ToListAsync();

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
}