using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ProjetoMVC.ViewModels;

// Música exibida no seletor e na tabela de uma playlist.
public class MusicaPlaylistItemViewModel
{
    public int Numero { get; set; }
    public int IdMusica { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Artista { get; set; } = string.Empty;
    public string Album { get; set; } = string.Empty;
    public string CapaUrl { get; set; } = string.Empty;
    public string Minutagem { get; set; } = "0:00";
}

// Modelo da partial _SeletorMusicas (lista com busca e caixas de seleção).
public class SeletorMusicasViewModel
{
    public List<MusicaPlaylistItemViewModel> Musicas { get; set; } = new();

    // Músicas já marcadas (usado quando a tela é exibida de novo após um erro).
    public HashSet<int> Selecionadas { get; set; } = new();
}

public class CriarPlaylistViewModel
{
    [Required(ErrorMessage = "Informe o nome da playlist.")]
    [StringLength(120, ErrorMessage = "O nome pode ter no máximo 120 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    public IFormFile? Capa { get; set; }

    // Ids marcados no seletor (campo "IdsMusicas" do formulário).
    public List<int> IdsMusicas { get; set; } = new();

    // Catálogo mostrado no seletor. Preenchido pelo controller, nunca vem do formulário.
    [BindNever]
    [ValidateNever]
    public List<MusicaPlaylistItemViewModel> Musicas { get; set; } = new();
}

public class PlaylistDetalhesViewModel
{
    public int IdPlaylist { get; set; }
    public string Nome { get; set; } = string.Empty;

    // Null quando a playlist não tem capa (a view mostra o ícone padrão).
    public string? CapaUrl { get; set; }

    public string Dono { get; set; } = "@username";

    // Só o dono pode adicionar/remover músicas.
    public bool PodeEditar { get; set; }

    public string DuracaoTotalFormatada { get; set; } = "0min";

    public int TotalMusicas => Musicas.Count;

    // Músicas que já estão na playlist.
    public List<MusicaPlaylistItemViewModel> Musicas { get; set; } = new();

    // Músicas do catálogo que ainda não estão na playlist (seletor "Adicionar músicas").
    public List<MusicaPlaylistItemViewModel> Disponiveis { get; set; } = new();
}
