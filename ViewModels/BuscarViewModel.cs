using System;
using System.Collections.Generic;

namespace ProjetoMVC.Models;

public enum TipoItemBusca
{
    Musica,
    Album,
    Artista
}

public class ItemBuscaViewModel
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public TipoItemBusca Tipo { get; set; }
    public string Subtitulo { get; set; } = string.Empty; // Ex.: "Música • Mc Jacaré..." ou "Álbum • Orochi"
    public string CaminhoCapa { get; set; } = string.Empty;
    public int? PosicaoRanking { get; set; }
}

public class BuscarViewModel
{
    public string? TermoBusca { get; set; }
    public bool EstaBuscando => !string.IsNullOrWhiteSpace(TermoBusca);

    public List<ItemBuscaViewModel> BuscasRecentes { get; set; } = new();
    public List<ItemBuscaViewModel> MaisPesquisadasBrasil { get; set; } = new();
    public List<ItemBuscaViewModel> ResultadosBusca { get; set; } = new();
}