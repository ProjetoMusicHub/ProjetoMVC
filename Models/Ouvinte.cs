﻿using System;
using System.Collections.Generic;

namespace ProjetoMVC.Models;

public partial class Ouvinte
{
    public int IdOuvinte { get; set; }

    public string Nome { get; set; } = null!;

    public string? Telefone { get; set; }

    public DateOnly? DataNascimento { get; set; }

    public string? CodVerifEmail { get; set; }

    public bool EmailVerificado { get; set; }

    public virtual Artista? Artista { get; set; }

    public virtual ICollection<Historico> Historico { get; set; } = new List<Historico>();

    public virtual Usuario IdOuvinteNavigation { get; set; } = null!;

    public virtual ICollection<Playlist> Playlist { get; set; } = new List<Playlist>();

    public virtual ICollection<Artista> IdArtista { get; set; } = new List<Artista>();
}