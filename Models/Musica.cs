using System;
using System.Collections.Generic;

namespace ProjetoMVC.Models;

public partial class Musica
{
    public int IdMusica { get; set; }

    public int? IdAlbum { get; set; }

    public int IdArtista { get; set; }

    public string Titulo { get; set; } = null!;

    public TimeOnly Duracao { get; set; }

    public bool Favorito { get; set; }

    public DateOnly? DataLancamento { get; set; }

    public string? Letra { get; set; }

    public virtual ICollection<Album> Album { get; set; } = new List<Album>();

    public virtual ICollection<Favorito> FavoritoNavigation { get; set; } = new List<Favorito>();

    public virtual ICollection<Historico> Historico { get; set; } = new List<Historico>();

    public virtual Album? IdAlbumNavigation { get; set; }

    public virtual Artista IdArtistaNavigation { get; set; } = null!;

    public virtual ICollection<Playlist> Playlist { get; set; } = new List<Playlist>();

    public virtual ICollection<Favorito> IdFavorito { get; set; } = new List<Favorito>();

    public virtual ICollection<Playlist> IdPlaylist { get; set; } = new List<Playlist>();
}
