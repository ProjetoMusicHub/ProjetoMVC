using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ProjetoMVC.Models.ViewModels;

public class CadastrarUsuarioViewModel
{
    [Required(ErrorMessage = "O nome completo é obrigatório.")]
    [StringLength(120)]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    [StringLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "A senha é obrigatória.")]
    [StringLength(255, MinimumLength = 6, ErrorMessage = "A senha deve ter no mínimo 6 caracteres.")]
    [DataType(DataType.Password)]
    public string Senha { get; set; } = string.Empty;

    [Required(ErrorMessage = "Selecione um tipo de usuário.")]
    public string TipoUsuario { get; set; } = string.Empty;

    public IFormFile? Foto { get; set; }

    // Administrador
    [StringLength(20)]
    public string? NIF { get; set; }

    // Ouvinte
    [StringLength(20)]
    public string? Telefone { get; set; }

    [DataType(DataType.Date)]
    public DateOnly? DataNascimento { get; set; }

    // Artista
    [StringLength(500)]
    public string? Descricao { get; set; }
}