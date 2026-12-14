using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using ProjetoMVC.Models;

namespace ProjetoMVC.Data;

public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Administrador> Administrador { get; set; }

    public virtual DbSet<Album> Album { get; set; }

    public virtual DbSet<Artista> Artista { get; set; }

    public virtual DbSet<Favorito> Favorito { get; set; }

    public virtual DbSet<Historico> Historico { get; set; }

    public virtual DbSet<Musica> Musica { get; set; }

    public virtual DbSet<Ouvinte> Ouvinte { get; set; }

    public virtual DbSet<Playlist> Playlist { get; set; }

    public virtual DbSet<Usuario> Usuario { get; set; }

    public DbSet<BuscaRecente> BuscaRecente { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Administrador>(entity =>
        {
            entity.HasKey(e => e.IdAdmin).HasName("PK__Administ__4C3F97F491373C87");

            entity.HasIndex(e => e.NIF, "UQ__Administ__C7DEC3307B5A15C6").IsUnique();

            entity.Property(e => e.IdAdmin).ValueGeneratedNever();
            entity.Property(e => e.NIF)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.NivelAcesso)
                .HasMaxLength(50)
                .IsUnicode(false);

            entity.HasOne(d => d.IdAdminNavigation).WithOne(p => p.Administrador)
                .HasForeignKey<Administrador>(d => d.IdAdmin)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Administrador_Usuario");
        });

        modelBuilder.Entity<Album>(entity =>
        {
            entity.HasKey(e => e.IdAlbum).HasName("PK__Album__BF9C2A22E193BCBF");

            entity.Property(e => e.CaminhoFoto)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.Genero)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Titulo)
                .HasMaxLength(120)
                .IsUnicode(false);

            entity.HasOne(d => d.IdArtistaNavigation).WithMany(p => p.Album)
                .HasForeignKey(d => d.IdArtista)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Album_Artista");

            entity.HasOne(d => d.IdMusicaNavigation).WithMany(p => p.Album)
                .HasForeignKey(d => d.IdMusica)
                .HasConstraintName("FK_Album_Musica");
        });

        modelBuilder.Entity<Artista>(entity =>
        {
            entity.HasKey(e => e.IdArtista).HasName("PK__Artista__0A2C192571720600");

            entity.Property(e => e.IdArtista).ValueGeneratedNever();
            entity.Property(e => e.CaminhoFoto)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.Descricao)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Nome)
                .HasMaxLength(120)
                .IsUnicode(false);

            entity.HasOne(d => d.IdArtistaNavigation).WithOne(p => p.Artista)
                .HasForeignKey<Artista>(d => d.IdArtista)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Artista_Ouvinte");

            entity.HasMany(d => d.IdAlbum).WithMany(p => p.IdArtista1)
                .UsingEntity<Dictionary<string, object>>(
                    "Artista_Album",
                    r => r.HasOne<Album>().WithMany()
                        .HasForeignKey("IdAlbum")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_ArtistaAlbum_Album"),
                    l => l.HasOne<Artista>().WithMany()
                        .HasForeignKey("IdArtista")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_ArtistaAlbum_Artista"),
                    j =>
                    {
                        j.HasKey("IdArtista", "IdAlbum").HasName("PK__Artista___31D5DB87FC5A9427");
                    });
        });

        modelBuilder.Entity<Favorito>(entity =>
        {
            entity.HasKey(e => e.IdFavorito).HasName("PK__Favorito__39DCEE50E2B11D79");

            entity.HasOne(d => d.IdMusicaNavigation).WithMany(p => p.FavoritoNavigation)
                .HasForeignKey(d => d.IdMusica)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Favorito_Musica");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.Favorito)
                .HasForeignKey(d => d.IdUsuario)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Favorito_Usuario");

            entity.HasMany(d => d.IdMusica1).WithMany(p => p.IdFavorito)
                .UsingEntity<Dictionary<string, object>>(
                    "Favorito_Musica",
                    r => r.HasOne<Musica>().WithMany()
                        .HasForeignKey("IdMusica")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_FavoritoMusica_Musica"),
                    l => l.HasOne<Favorito>().WithMany()
                        .HasForeignKey("IdFavorito")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_FavoritoMusica_Favorito"),
                    j =>
                    {
                        j.HasKey("IdFavorito", "IdMusica").HasName("PK__Favorito__56DE849AE7A6C64F");
                    });
        });

        modelBuilder.Entity<Historico>(entity =>
        {
            entity.HasKey(e => new { e.IdUsuario, e.IdMusica, e.DataReproducao }).HasName("PK__Historic__B3181F4ED400A0F0");

            entity.Property(e => e.DataReproducao)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdMusicaNavigation).WithMany(p => p.Historico)
                .HasForeignKey(d => d.IdMusica)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Historico_Musica");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.Historico)
                .HasForeignKey(d => d.IdUsuario)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Historico_Ouvinte");
        });

        modelBuilder.Entity<Musica>(entity =>
        {
            entity.HasKey(e => e.IdMusica).HasName("PK__Musica__F026ACA76B390A58");

            entity.Property(e => e.Letra).HasColumnType("text");
            entity.Property(e => e.Titulo)
                .HasMaxLength(150)
                .IsUnicode(false);

            entity.HasOne(d => d.IdAlbumNavigation).WithMany(p => p.Musica)
                .HasForeignKey(d => d.IdAlbum)
                .HasConstraintName("FK_Musica_Album");

            entity.HasOne(d => d.IdArtistaNavigation).WithMany(p => p.Musica)
                .HasForeignKey(d => d.IdArtista)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Musica_Artista");
        });

        modelBuilder.Entity<Ouvinte>(entity =>
        {
            entity.HasKey(e => e.IdOuvinte).HasName("PK__Ouvinte__FD677C5E875F43DA");

            entity.Property(e => e.IdOuvinte).ValueGeneratedNever();
            entity.Property(e => e.CodVerifEmail)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.Nome)
                .HasMaxLength(120)
                .IsUnicode(false);
            entity.Property(e => e.Telefone)
                .HasMaxLength(20)
                .IsUnicode(false);

            entity.HasOne(d => d.IdOuvinteNavigation).WithOne(p => p.Ouvinte)
                .HasForeignKey<Ouvinte>(d => d.IdOuvinte)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Ouvinte_Usuario");

            entity.HasMany(d => d.IdArtista).WithMany(p => p.IdUsuario)
                .UsingEntity<Dictionary<string, object>>(
                    "ArtistaSeguido",
                    r => r.HasOne<Artista>().WithMany()
                        .HasForeignKey("IdArtista")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_ArtistaSeguido_Artista"),
                    l => l.HasOne<Ouvinte>().WithMany()
                        .HasForeignKey("IdUsuario")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_ArtistaSeguido_Ouvinte"),
                    j =>
                    {
                        j.HasKey("IdUsuario", "IdArtista").HasName("PK__ArtistaS__1BC77E05D486403F");
                    });
        });

        modelBuilder.Entity<Playlist>(entity =>
        {
            entity.HasKey(e => e.IdPlaylist).HasName("PK__Playlist__72ACF23BE2EE0B77");

            entity.Property(e => e.CaminhoFoto)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.DataCriacao)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Nome)
                .HasMaxLength(120)
                .IsUnicode(false);

            entity.HasOne(d => d.IdMusicaNavigation).WithMany(p => p.Playlist)
                .HasForeignKey(d => d.IdMusica)
                .HasConstraintName("FK_Playlist_Musica");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.Playlist)
                .HasForeignKey(d => d.IdUsuario)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Playlist_Ouvinte");

            entity.HasMany(d => d.IdMusica1).WithMany(p => p.IdPlaylist)
                .UsingEntity<Dictionary<string, object>>(
                    "Playlist_Musica",
                    r => r.HasOne<Musica>().WithMany()
                        .HasForeignKey("IdMusica")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_PlaylistMusica_Musica"),
                    l => l.HasOne<Playlist>().WithMany()
                        .HasForeignKey("IdPlaylist")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_PlaylistMusica_Playlist"),
                    j =>
                    {
                        j.HasKey("IdPlaylist", "IdMusica").HasName("PK__Playlist__1DAE98F1A808BB28");
                    });
        });

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasKey(e => e.IdUsuario).HasName("PK__Usuario__5B65BF971A314640");

            entity.HasIndex(e => e.Email, "UQ__Usuario__A9D10534F129B4C4").IsUnique();

            entity.Property(e => e.CaminhoFoto)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Email)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.Nome)
                .HasMaxLength(120)
                .IsUnicode(false);
            entity.Property(e => e.Senha)
                .HasMaxLength(255)
                .IsUnicode(false);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}