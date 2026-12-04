using System;
using System.Collections.Generic;

namespace ProjetoMVC.Models;

public partial class Historico
{
    public int IdUsuario { get; set; }

    public int IdMusica { get; set; }

    public DateTime DataReproducao { get; set; }

    public virtual Musica IdMusicaNavigation { get; set; } = null!;

    public virtual Ouvinte IdUsuarioNavigation { get; set; } = null!;
}
