using CoachTrack.Api.Models;

namespace CoachTrack.Api.Dtos; 
// Auth
public record LoginRequest(string Email, string Password); // DTO (Data Transfer Object) para la solicitud de inicio de sesión. Contiene el correo electrónico y la contraseña del usuario.
public record LoginResponse(string Token, int Id, string Nombre, string Email, string Rol); // DTO para la respuesta de inicio de sesión. Contiene el token JWT, el id, nombre, correo electrónico y rol del usuario.

// Clientes (para el Picker del Coach)
public record ClienteDto(int Id, string Nombre, string Email); // DTO para representar a un cliente. Contiene el id, nombre y correo electrónico del cliente.

// Rutinas
public record RutinaDto(
    int Id,
    int CoachId,
    int ClienteId,
    string ClienteNombre,
    string Titulo,
    string Objetivo,
    EstadoRutina Estado,
    DateTime ModificadoEnUtc,
    List<EjercicioDto> Ejercicios); // DTO para representar una rutina. Contiene el id, id del coach, id del cliente, nombre del cliente, título, objetivo, estado, fecha de modificación y lista de ejercicios.

public record RutinaCrearDto(int ClienteId, string Titulo, string Objetivo); // DTO para crear una nueva rutina. Contiene el id del cliente, título y objetivo de la rutina.
public record RutinaEditarDto(string Titulo, string Objetivo, EstadoRutina Estado); // DTO para editar una rutina existente. Contiene el título, objetivo y estado de la rutina.

// Ejercicios
public record EjercicioDto(
    int Id,
    int RutinaId,
    string Nombre,
    int Series,
    int Repeticiones,
    double PesoKg,
    EstadoEjercicio Estado,
    DateTime ModificadoEnUtc); // DTO para representar un ejercicio. Contiene el id, id de la rutina, nombre, series, repeticiones, peso en kg, estado y fecha de modificación del ejercicio.

public record EjercicioCrearDto(string Nombre, int Series, int Repeticiones, double PesoKg); // DTO para crear un nuevo ejercicio. Contiene el nombre, series, repeticiones y peso en kg del ejercicio.

public record EjercicioEditarDto(
    string? Nombre,
    int? Series,
    int? Repeticiones,
    double? PesoKg,
    EstadoEjercicio Estado); // DTO para editar un ejercicio existente. Contiene el nombre, series, repeticiones, peso en kg y estado del ejercicio. Todos los campos son opcionales (nullable) para permitir actualizaciones parciales.