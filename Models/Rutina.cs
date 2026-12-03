namespace CoachTrack.Api.Models;

public enum EstadoRutina
{
    Activa = 0,
    Completada = 1,
    Cancelada = 2
}

public class Rutina
{
    public int Id { get; set; }
    public int CoachId { get; set; }
    public int ClienteId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Objetivo { get; set; } = string.Empty;
    public EstadoRutina Estado { get; set; } = EstadoRutina.Activa;
    public DateTime ModificadoEnUtc { get; set; } = DateTime.UtcNow; 

    // Navegación 
    public Usuario? Cliente { get; set; }
    public List<Ejercicio> Ejercicios { get; set; } = new();

}