using System;
using System.Collections.Generic;

namespace ProjetoMVC.Models;

public partial class Favorito
{
    public int IdFavorito { get; set; }

    public int IdMusica { get; set; }

    public int IdUsuario { get; set; }

    public virtual Musica IdMusicaNavigation { get; set; } = null!;

    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;

    public virtual ICollection<Musica> IdMusica1 { get; set; } = new List<Musica>();
}
