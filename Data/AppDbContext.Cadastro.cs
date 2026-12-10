using Microsoft.EntityFrameworkCore;
using ProjetoMVC.Models;

namespace ProjetoMVC.Data;

// Parte do AppDbContext usada pela tela "Cadastrar Música".
// Fica em arquivo separado para não ser apagada se o scaffold for gerado de novo.
public partial class AppDbContext
{
    public virtual DbSet<MusicaArtista> MusicaArtista { get; set; }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MusicaArtista>(entity =>
        {
            entity.ToTable("Musica_Artista");
            entity.HasKey(e => new { e.IdMusica, e.IdArtista });

            entity.HasOne<Musica>().WithMany()
                .HasForeignKey(e => e.IdMusica)
                .HasConstraintName("FK_MusicaArtista_Musica");

            entity.HasOne<Artista>().WithMany()
                .HasForeignKey(e => e.IdArtista)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_MusicaArtista_Artista");
        });
    }
}
