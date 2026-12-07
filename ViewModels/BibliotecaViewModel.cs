namespace ProjetoMVC.ViewModels;

public class BibliotecaViewModel
{

    public const string AbaPlaylists = "playlists";
    public const string AbaPodcasts = "podcasts";
    public const string AbaArtistas = "artistas";

    // Aba selecionada (padrão Artistas)
    public string AbaAtiva { get; set; } = AbaArtistas;

    public List<ItemBibliotecaViewModel> Itens { get; set; } = new();
}


public class ItemBibliotecaViewModel
{
    public int Id { get; set; }

    public string Nome { get; set; } = string.Empty;

    public string? CaminhoImagem { get; set; }


    //TODO: Colocar link real quando a tela existir
    public string Link { get; set; } = "#";

    // Iniciais mostradas quando não há imagem
    public string Iniciais =>
        string.Concat(
            Nome.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Take(2)
                .Select(parte => parte[0])
        ).ToUpper();

    public int Cor => 0;
}