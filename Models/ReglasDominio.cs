namespace CoachTrack.Api.Models;

public static class ReglasDominio
{
    public const double PesoMinimoKg = 0;
    public const double PesoMaximoKg = 500;

    // 1. Transiciones de estado de un ejercicio: Pendiente -> EnProgreso -> Completado
    public static bool PuedeCambiarEstado(EstadoEjercicio actual, EstadoEjercicio nuevo)
    {
        if (actual == nuevo)
            return true;

        if (actual == EstadoEjercicio.Completado)
            return false;

        if (actual == EstadoEjercicio.Pendiente && nuevo == EstadoEjercicio.EnProgreso)
            return true;

        if (actual == EstadoEjercicio.EnProgreso && nuevo == EstadoEjercicio.Completado)
            return true;

        return false;
    }

    // 2. Peso válido: sin negativos y máximo 500 kg
    public static bool EsPesoValido(double pesoKg)
        => pesoKg >= PesoMinimoKg && pesoKg <= PesoMaximoKg;

    // 3. Series y repeticiones válidas: sin cero ni negativos
    public static bool EsCantidadPositiva(int valor)
        => valor > 0;

    // 4. Rutina abierta: solo se puede modificar o interactuar si está Activa
    //    (bloquea Completada, Cancelada o Archivada)
    public static bool RutinaEstaAbierta(EstadoRutina estado)
        => estado == EstadoRutina.Activa;
}