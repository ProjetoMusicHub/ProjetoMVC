using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoMVC.Data;
using ProjetoMVC.Models;
using ProjetoMVC.ViewModels;

namespace ProjetoMVC.Controllers;

[Authorize]
public class BibliotecaController : Controller
{
    private readonly AppDbContext _context;

    public BibliotecaController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? aba)
    {
        int idUsuario = ObterIdUsuario();

        // Qualquer valor inválido cai em Artistas
        string abaAtiva = (aba ?? "").ToLowerInvariant() switch
        {
            BibliotecaViewModel.AbaPlaylists => BibliotecaViewModel.AbaPlaylists,
            BibliotecaViewModel.AbaPodcasts => BibliotecaViewModel.AbaPodcasts,
            _ => BibliotecaViewModel.AbaArtistas
        };

        var model = new BibliotecaViewModel { AbaAtiva = abaAtiva };

        if (abaAtiva == BibliotecaViewModel.AbaPlaylists)
        {
            List<Playlist> playlists = await _context.Playlist
                .Where(p => p.IdUsuario == idUsuario)
                .OrderBy(p => p.Nome)
                .ToListAsync();

            model.Itens = playlists
                .Select(p => new ItemBibliotecaViewModel
                {
                    Id = p.IdPlaylist,
                    Nome = p.Nome ?? string.Empty,
                    CaminhoImagem = p.CaminhoFoto,
                    Link = LinkPlaylist(p.IdPlaylist)
                })
                .ToList();
        }
        else if (abaAtiva == BibliotecaViewModel.AbaArtistas)
        {
            // Artistas que o ouvinte segue.
            List<Artista> artistas = await _context.Ouvinte
                .Where(o => o.IdOuvinte == idUsuario)
                .SelectMany(o => o.IdArtista)
                .OrderBy(a => a.Nome)
                .ToListAsync();

            model.Itens = artistas
                .Select(a => new ItemBibliotecaViewModel
                {
                    Id = a.IdArtista,
                    Nome = a.Nome,
                    CaminhoImagem = a.CaminhoFoto,
                    Link = LinkArtista(a.IdArtista)
                })
                .ToList();
        }


        // Aba Podcasts: nada a buscar no banco (os botões são fixos na view)

        return View(model);
    }

    // Lê o id do usuário que fez login (gravado no cookie pelo AccountController)
    private int ObterIdUsuario()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }

    private string LinkArtista(int idArtista)
    {
        return Url.Action("Detalhes", "Artista", new { id = idArtista }) ?? "#";
    }

    private string LinkPlaylist(int idPlaylist)
    {
        return Url.Action("Detalhes", "Playlist", new { id = idPlaylist }) ?? "#";
    }
}