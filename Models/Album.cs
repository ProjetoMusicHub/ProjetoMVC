using System;
using System.Collections.Generic;

namespace ProjetoMVC.Models;

public partial class Album
{
    public int IdAlbum { get; set; }

    public int IdArtista { get; set; }

    public int? IdMusica { get; set; }

    public string Titulo { get; set; } = null!;

    public DateOnly? DataLancamento { get; set; }

    public string? Genero { get; set; }

    public string? CaminhoFoto { get; set; }

    public virtual Artista IdArtistaNavigation { get; set; } = null!;

    public virtual Musica? IdMusicaNavigation { get; set; }

    public virtual ICollection<Musica> Musica { get; set; } = new List<Musica>();

    public virtual ICollection<Artista> IdArtista1 { get; set; } = new List<Artista>();
}
