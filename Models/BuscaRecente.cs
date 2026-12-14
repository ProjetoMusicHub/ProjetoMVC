using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace ProjetoMVC.Models;

[Table("BuscaRecente")]
public class BuscaRecente
{
    [Key]
    public int IdBuscaRecente { get; set; }

    public int IdUsuario { get; set; }

    public int IdMusica { get; set; }

    public DateTime DataBusca { get; set; } = DateTime.Now;

    [ForeignKey(nameof(IdMusica))]
    public Musica? Musica { get; set; }
}