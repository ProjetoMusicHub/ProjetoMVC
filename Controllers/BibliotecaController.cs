using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoMVC.Data;
using ProjetoMVC.Models;
using ProjetoMVC.ViewModels;

namespace ProjetoMVC.Controllers;

public class BibliotecaController : Controller
{
    // TODO: remover junto com o usuário temporário abaixo quando o login existir.
    private const int IdUsuarioTemporario = 1;

    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public BibliotecaController(AppDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? aba)
    {
        int? idUsuarioLogado = ObterIdUsuario();

        if (idUsuarioLogado == null)
        {
            return Unauthorized();
        }

        int idUsuario = idUsuarioLogado.Value;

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
<<<<<<< HEAD
            // Artistas que o ouvinte segue
=======
            // Artistas que o usuário segue (relação muitos-para-muitos configurada em Ouvinte.IdArtista)
>>>>>>> b62a7c67420336f821f9123fca24a90ea5fca2c6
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

    private int? ObterIdUsuario()
    {
        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int id))
        {
            return id;
        }

        if (_environment.IsDevelopment())
        {
            return IdUsuarioTemporario;
        }

        return null;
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