using System;
using System.Collections.Generic;

namespace ProjetoMVC.Models;

public partial class Playlist
{
    public int IdPlaylist { get; set; }

    public int IdUsuario { get; set; }

    public int? IdMusica { get; set; }

    public string Nome { get; set; } = null!;

    public string? CaminhoFoto { get; set; }

    public DateTime DataCriacao { get; set; }

    public virtual Musica? IdMusicaNavigation { get; set; }

    public virtual Ouvinte IdUsuarioNavigation { get; set; } = null!;

    public virtual ICollection<Musica> IdMusica1 { get; set; } = new List<Musica>();
}
