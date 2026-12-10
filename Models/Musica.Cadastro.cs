namespace ProjetoMVC.Models;

// Colunas adicionadas por Database/AlterMusica.sql.
// Ficam em arquivo separado para não serem apagadas se o scaffold for gerado de novo.
public partial class Musica
{
    public string? Genero { get; set; }

    public string? Descricao { get; set; }

    public int? Bpm { get; set; }

    public string? CaminhoCapa { get; set; }

    public string? CaminhoAudio { get; set; }
}
