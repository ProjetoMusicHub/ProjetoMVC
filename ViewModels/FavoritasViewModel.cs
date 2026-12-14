namespace ProjetoMVC.ViewModels;

public class FavoritasViewModel
{
    public string Username { get; set; } = "@username";
    public int TotalMusicas => Musicas.Count;
    public string DuracaoTotalFormatada { get; set; } = "0min";
    public List<MusicaFavoritaItemViewModel> Musicas { get; set; } = new();
}

public class MusicaFavoritaItemViewModel
{
    public int Numero { get; set; }
    public int IdMusica { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Album { get; set; } = string.Empty;
    public string CapaUrl { get; set; } = "~/imgs/capa-padrao.png";
    public string FavoritadaEm { get; set; } = string.Empty;
    public string Minutagem { get; set; } = "0:00";
}