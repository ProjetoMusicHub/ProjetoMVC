namespace ProjetoMVC.Models;

public class MusicaCardViewModel
{
    public int Id { get; set; }
    public string Titulo { get; set; } = "";
    public string Artista { get; set; } = "";
    public string? CapaUrl { get; set; }
    public string? AudioUrl { get; set; }
}

public class HomeViewModel
{
    public List<MusicaCardViewModel> MaisEscutadas { get; set; } = new();
}