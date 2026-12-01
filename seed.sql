-- Datos iniciales de CoachTrack (contraseña de prueba para los 3 usuarios: "123")
INSERT INTO "Usuarios" ("Id", "Nombre", "Email", "PasswordHash", "Rol", "Activo") VALUES
(1, 'Aldair', 'coach@gym.com', '$2a$11$AFj.rJA8KaN.DmPtq/gK/.EATkFVaYtJEib5ccXa3Ex0Nrg/DlbXW', 'Coach', true),
(2, 'Erik', 'erik@gym.com', '$2a$11$AFj.rJA8KaN.DmPtq/gK/.EATkFVaYtJEib5ccXa3Ex0Nrg/DlbXW', 'Cliente', true),
(3, 'William', 'william@gym.com', '$2a$11$AFj.rJA8KaN.DmPtq/gK/.EATkFVaYtJEib5ccXa3Ex0Nrg/DlbXW', 'Cliente', true)
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO "Rutinas" ("Id", "CoachId", "ClienteId", "Titulo", "Objetivo", "Estado", "ModificadoEnUtc") VALUES
(1, 1, 2, 'Pierna Hipertrofia', 'Fuerza y volumen en tren inferior', 0, NOW() AT TIME ZONE 'utc'),
(2, 1, 3, 'Pecho y Tríceps', 'Resistencia y fuerza en empuje', 0, NOW() AT TIME ZONE 'utc')
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO "Ejercicios" ("Id", "RutinaId", "Nombre", "Series", "Repeticiones", "PesoKg", "Estado", "ModificadoEnUtc") VALUES
(1, 1, 'Sentadilla libre', 4, 10, 80, 0, NOW() AT TIME ZONE 'utc'),
(2, 1, 'Prensa inclinada', 4, 12, 140, 1, NOW() AT TIME ZONE 'utc'),
(3, 2, 'Press de banca plano', 4, 8, 70, 0, NOW() AT TIME ZONE 'utc'),
(4, 2, 'Fondos en paralelas', 3, 12, 0, 2, NOW() AT TIME ZONE 'utc')
ON CONFLICT ("Id") DO NOTHING;

-- Sincroniza las secuencias para que los próximos POST no choquen con los IDs sembrados
SELECT setval(pg_get_serial_sequence('"Usuarios"', 'Id'), COALESCE(MAX("Id"), 1)) FROM "Usuarios";
SELECT setval(pg_get_serial_sequence('"Rutinas"', 'Id'), COALESCE(MAX("Id"), 1)) FROM "Rutinas";
SELECT setval(pg_get_serial_sequence('"Ejercicios"', 'Id'), COALESCE(MAX("Id"), 1)) FROM "Ejercicios";