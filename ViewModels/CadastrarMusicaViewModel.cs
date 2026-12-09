using System.ComponentModel.DataAnnotations;

namespace ProjetoMVC.ViewModels;

public class CadastrarMusicaViewModel
{
    public static readonly string[] Generos =
    {
        "Funk", "Heavy Metal", "Hip-Hop", "K-pop", "MPB", "Nu Metal",
        "Pagode", "Pop", "Rap / Trap", "Rock", "Samba", "Sertanejo", "Eletrônica", "Outro"
    };

    [Required(ErrorMessage = "Informe o nome da música.")]
    [StringLength(120, ErrorMessage = "O nome pode ter no máximo 120 caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    // Um ou mais artistas separados por vírgula. O primeiro é o artista principal.
    [Required(ErrorMessage = "Informe o artista.")]
    [StringLength(250, ErrorMessage = "Texto muito longo.")]
    public string Artistas { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escolha o gênero.")]
    public string? Genero { get; set; }

    [Range(30, 300, ErrorMessage = "Informe um BPM entre 30 e 300.")]
    public int? Bpm { get; set; }

    [StringLength(500, ErrorMessage = "A descrição pode ter no máximo 500 caracteres.")]
    public string? Descricao { get; set; }

    public string? Letra { get; set; }

    public IFormFile? Capa { get; set; }

    public IFormFile? Audio { get; set; }

    // Preenchido pelo navegador ao ler o áudio (a coluna Duracao é obrigatória).
    public int DuracaoSegundos { get; set; }
}
