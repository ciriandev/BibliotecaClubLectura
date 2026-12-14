namespace BibliotecaAPI.DTOs
{
    /// <summary>Ejemplares de un libro: los que tiene el club, los prestados y los que quedan libres.</summary>
    public record DisponibilidadDTO(int LibrosId, int Total, int Prestados, int Disponibles);
}
