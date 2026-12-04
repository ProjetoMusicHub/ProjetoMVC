using System;
using System.Collections.Generic;

namespace ProjetoMVC.Models;

public partial class Usuario
{
    public int IdUsuario { get; set; }

    public string Nome { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string Senha { get; set; } = null!;

    public DateOnly DataCadastro { get; set; }

    public string? CaminhoFoto { get; set; }

    public virtual Administrador? Administrador { get; set; }

    public virtual ICollection<Favorito> Favorito { get; set; } = new List<Favorito>();

    public virtual Ouvinte? Ouvinte { get; set; }
}
