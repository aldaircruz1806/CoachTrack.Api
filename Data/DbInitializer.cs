using CoachTrack.Api.Models;

namespace CoachTrack.Api.Data;

public static class DbInitializer // CLASE ESTÁTICA PARA SEMBRAR DATOS INICIALES EN LA BASE DE DATOS
{
    public static void Sembrar(CoachTrackContext db) 
    {
        if (db.Usuarios.Any()) return; //Si ya hay usuarios en la base de datos, no hace nada y sale del método

        var coach = new Usuario
        {
            Nombre = "Aldair",
            Email = "coach@gym.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("123"),
            Rol = "Coach",
            Activo = true
        };

        var erik = new Usuario
        {
            Nombre = "Erik",
            Email = "erik@gym.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("123"),
            Rol = "Cliente",
            Activo = true
        };

        var william = new Usuario
        {
            Nombre = "William",
            Email = "william@gym.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("123"),
            Rol = "Cliente",
            Activo = true
        };

        db.Usuarios.AddRange(coach, erik, william);
        db.SaveChanges(); // GUARDA LOS USUARIOS EN LA BASE DE DATOS

        var rutinaErik = new Rutina
        {
            CoachId = coach.Id,
            ClienteId = erik.Id,
            Titulo = "Pierna Hipertrofia",
            Objetivo = "Fuerza y volumen en tren inferior",
            Estado = EstadoRutina.Activa,
            ModificadoEnUtc = DateTime.UtcNow, 
            Ejercicios = new List<Ejercicio>
            {
                new() { Nombre = "Sentadilla libre", Series = 4, Repeticiones = 10, PesoKg = 80, Estado = EstadoEjercicio.Pendiente, ModificadoEnUtc = DateTime.UtcNow },
                new() { Nombre = "Prensa inclinada", Series = 4, Repeticiones = 12, PesoKg = 140, Estado = EstadoEjercicio.EnProgreso, ModificadoEnUtc = DateTime.UtcNow }
            }
        };

        var rutinaWilliam = new Rutina
        {
            CoachId = coach.Id,
            ClienteId = william.Id,
            Titulo = "Pecho y Tríceps",
            Objetivo = "Resistencia y fuerza en empuje",
            Estado = EstadoRutina.Activa,
            ModificadoEnUtc = DateTime.UtcNow,
            Ejercicios = new List<Ejercicio>
            {
                new() { Nombre = "Press de banca plano", Series = 4, Repeticiones = 8, PesoKg = 70, Estado = EstadoEjercicio.Pendiente, ModificadoEnUtc = DateTime.UtcNow },
                new() { Nombre = "Fondos en paralelas", Series = 3, Repeticiones = 12, PesoKg = 0, Estado = EstadoEjercicio.Completado, ModificadoEnUtc = DateTime.UtcNow }
            }
        };

        db.Rutinas.AddRange(rutinaErik, rutinaWilliam);
        db.SaveChanges();
    } // GUARDA LAS RUTINAS Y SUS EJERCICIOS EN LA BASE DE DATOS
}