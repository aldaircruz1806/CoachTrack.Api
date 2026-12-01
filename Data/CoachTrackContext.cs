using CoachTrack.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CoachTrack.Api.Data;

public class CoachTrackContext : DbContext
{
    public CoachTrackContext(DbContextOptions<CoachTrackContext> options) : base(options) { }

    public DbSet<Usuario> Usuarios => Set<Usuario>(); //SIRVE PARA HACER CONSULTAS A LA TABLA USUARIOS Y PARA QUE ENTITY FRAMEWORK CORE GENERE LA TABLA EN LA BASE DE DATOS
    public DbSet<Rutina> Rutinas => Set<Rutina>();
    public DbSet<Ejercicio> Ejercicios => Set<Ejercicio>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) // EL MÉTODO OnModelCreating SE UTILIZA PARA CONFIGURAR EL MODELO DE DATOS Y LAS RELACIONES ENTRE LAS ENTIDADES. SE LLAMA CUANDO SE CREA EL CONTEXTO DE LA BASE DE DATOS.
    {
        modelBuilder.Entity<Usuario>() // CONFIGURA LA ENTIDAD Usuario
            .HasIndex(u => u.Email)
            .IsUnique(); // CREA UN ÍNDICE ÚNICO EN LA COLUMNA Email PARA EVITAR QUE HAYA USUARIOS CON EL MISMO EMAIL

        modelBuilder.Entity<Rutina>() // CONFIGURA LA ENTIDAD Rutina
            .HasOne(r => r.Cliente)
            .WithMany()
            .HasForeignKey(r => r.ClienteId)
            .OnDelete(DeleteBehavior.Restrict); // EVITA QUE SE PUEDA ELIMINAR UN USUARIO SI TIENE RUTINAS ASOCIADAS

        modelBuilder.Entity<Rutina>() // CONFIGURA LA RELACIÓN ENTRE Rutina Y Ejercicio. UNA RUTINA PUEDE TENER MUCHOS EJERCICIOS, PERO UN EJERCICIO SOLO PERTENECE A UNA RUTINA. 
            .HasMany(r => r.Ejercicios)
            .WithOne()
            .HasForeignKey(e => e.RutinaId)
            .OnDelete(DeleteBehavior.Cascade); // CUANDO SE ELIMINA UNA RUTINA, SE ELIMINAN SUS EJERCICIOS ASOCIADOS
    }
}