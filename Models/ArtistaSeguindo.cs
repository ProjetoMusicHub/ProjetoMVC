using System;

namespace ProjetoMVC.Models;

public partial class ArtistaSeguido
{
    public int IdUsuario { get; set; }

    public int IdArtista { get; set; }

    public virtual Ouvinte IdUsuarioNavigation { get; set; } = null!;

    public virtual Artista IdArtistaNavigation { get; set; } = null!;
}