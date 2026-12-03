namespace CoachTrack.Api.Models;

public enum EstadoEjercicio
{
    Pendiente = 0,
    EnProgreso = 1,
    Completado = 2
}

public class Ejercicio
{
    public int Id { get; set; }
    public int RutinaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Series { get; set; }
    public int Repeticiones { get; set; }
    public double PesoKg { get; set; }
    public EstadoEjercicio Estado { get; set; } = EstadoEjercicio.Pendiente;
    public DateTime ModificadoEnUtc { get; set; } = DateTime.UtcNow;

    //Falta agregar la propiedad de navegación a Rutina para poder acceder a la rutina desde el ejercicio
    public Rutina? Rutina { get; set; }
}