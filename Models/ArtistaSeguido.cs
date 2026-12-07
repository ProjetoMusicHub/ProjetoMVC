namespace ProjetoMVC.Models
{
    public class ArtistaSeguido
    {
        public int IdUsuario { get; set; }
        public int IdArtista { get; set; }

        public virtual Ouvinte? IdUsuarioNavigation { get; set; }
        public virtual Artista? IdArtistaNavigation { get; set; }
    }
}