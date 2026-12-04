using System;
using System.Collections.Generic;

namespace ProjetoMVC.Models;

public partial class Administrador
{
    public int IdAdmin { get; set; }

    public string NIF { get; set; } = null!;

    public string NivelAcesso { get; set; } = null!;

    public virtual Usuario IdAdminNavigation { get; set; } = null!;
}
