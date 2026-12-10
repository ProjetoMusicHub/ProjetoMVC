﻿using System;
using System.Collections.Generic;

namespace ProjetoMVC.Models;

public partial class Artista
{
    public int IdArtista { get; set; }

    public string Nome { get; set; } = null!;

    public string? Descricao { get; set; }

    public string? CaminhoFoto { get; set; }

    public virtual ICollection<Album> Album { get; set; } = new List<Album>();

    public virtual Ouvinte IdArtistaNavigation { get; set; } = null!;

    public virtual ICollection<Musica> Musica { get; set; } = new List<Musica>();

    public virtual ICollection<Album> IdAlbum { get; set; } = new List<Album>();

    public virtual ICollection<Ouvinte> IdUsuario { get; set; } = new List<Ouvinte>();
}