using System.ComponentModel.DataAnnotations;

namespace ProjetoMVC.ViewModels;

public class CadastrarMusicaViewModel
{
    public static readonly string[] Generos =
    {
        "Funk", "Heavy Metal", "Hip-Hop", "K-pop", "MPB", "Nu Metal",
        "Pagode", "Pop", "Rap / Trap", "Rock", "Samba", "Sertanejo", "Outro"
    };

    [Required(ErrorMessage = "Informe o nome da música.")]
    [StringLength(150, ErrorMessage = "O nome pode ter no máximo 150 caracteres.")]
    [Display(Name = "Nome da música")]
    public string Titulo { get; set; } = string.Empty;

    // Só exibição: a música é sempre cadastrada no artista logado.
    public string? ArtistaNome { get; set; }

    public bool UsuarioEhArtista { get; set; } = true;

    [Required(ErrorMessage = "Escolha o gênero.")]
    [Display(Name = "Gênero")]
    public string? Genero { get; set; }

    [Range(30, 300, ErrorMessage = "Informe um BPM entre 30 e 300.")]
    [Display(Name = "Tempo (BPM)")]
    public int? Bpm { get; set; }

    [StringLength(500, ErrorMessage = "A descrição pode ter no máximo 500 caracteres.")]
    public string? Descricao { get; set; }

    public string? Letra { get; set; }

    public IFormFile? Capa { get; set; }

    public IFormFile? Audio { get; set; }

    // Preenchido pelo navegador ao ler o arquivo de áudio (a coluna Duracao é obrigatória).
    public int DuracaoSegundos { get; set; }
}
