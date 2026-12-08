namespace ProjetoMVC.Models
{
    public class PerfilViewModel 
    {
        public int UsuarioId { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Arroba { get; set; } = string.Empty;
        public string? Descricao { get; set; }
        public string? FotoUrl { get; set; }

        public int QtdSeguindo { get; set; }
        public int QtdCurtidas { get; set; }
        public int QtdFavoritas { get; set; }

        public List<PlaylistResumoViewModel> Playlists { get; set; } = new();
    }
}