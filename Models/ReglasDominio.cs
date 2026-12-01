namespace CoachTrack.Api.Models;

public static class ReglasDominio
{
    // Pendiente (0) -> EnProgreso (1) -> Completado (2). Completado ya no cambia.
    public static bool PuedeCambiarEstado(EstadoEjercicio actual, EstadoEjercicio nuevo)
    {
        if (actual == nuevo) return true; // permite actualizar solo pesoKg sin cambiar estado
        if (actual == EstadoEjercicio.Pendiente && nuevo == EstadoEjercicio.EnProgreso) return true;
        if (actual == EstadoEjercicio.EnProgreso && nuevo == EstadoEjercicio.Completado) return true;
        return false;
    }
}