
using ClinicaAPI.Data;
using ClinicaAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ClinicaAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Administrador,Secretaria")]
    public class MedicosController : ControllerBase
    {
        private readonly AppDbContext _context;

        public MedicosController(AppDbContext context)
        {
            _context = context;
        }

        // Obtiene todos los médicos activos y sus especialidades.
        [HttpGet]
        public async Task<IActionResult> ObtenerMedicos()
        {
            var medicos = await _context.Medicos
                .AsNoTracking()
                .Include(m => m.MedicoEspecialidads)
                    .ThenInclude(me => me.Especialidad)
                .Where(m => m.Activo)
                .ToListAsync();

            var resultado = medicos.Select(m => new
            {
                m.MedicoId,
                m.Nombres,
                m.Apellidos,
                m.NumeroExequatur,
                m.Telefono,
                m.Correo,
                m.Activo,
                Especialidades = m.MedicoEspecialidads
                    .Select(me => new
                    {
                        me.EspecialidadId,
                        Nombre = me.Especialidad.Nombre
                    })
                    .ToList()
            });

            return Ok(resultado);
        }

        // Busca un médico específico por su identificador.
        [HttpGet("{id}")]
        public async Task<IActionResult> ObtenerMedico(int id)
        {
            var medico = await _context.Medicos
                .AsNoTracking()
                .Include(m => m.MedicoEspecialidads)
                    .ThenInclude(me => me.Especialidad)
                .FirstOrDefaultAsync(m => m.MedicoId == id && m.Activo);

            if (medico == null)
                return NotFound(new { mensaje = "Médico no encontrado." });

            var resultado = new
            {
                medico.MedicoId,
                medico.Nombres,
                medico.Apellidos,
                medico.NumeroExequatur,
                medico.Telefono,
                medico.Correo,
                medico.Activo,
                Especialidades = medico.MedicoEspecialidads
                    .Select(me => new
                    {
                        me.EspecialidadId,
                        Nombre = me.Especialidad.Nombre
                    }).ToList()
            };

            return Ok(resultado);
        }

        // Registra un médico y le asigna sus especialidades.
        [HttpPost]
        public async Task<IActionResult> CrearMedico(
            [FromBody] CrearMedicoDto modelo)
        {
            if (await _context.Medicos.AnyAsync(
                m => m.NumeroExequatur == modelo.NumeroExequatur))
            {
                return Conflict(new
                {
                    mensaje = "Ya existe un médico con ese número de exequátur."
                });
            }

            var especialidadIds = modelo.EspecialidadIds.Distinct().ToList();

            if (especialidadIds.Count == 0)
                return BadRequest(new { mensaje = "Debe asignar al menos una especialidad." });

            var especialidades = await _context.Especialidads
                .Where(e => especialidadIds.Contains(e.EspecialidadId) && e.Activa)
                .ToListAsync();

            if (especialidades.Count != especialidadIds.Count)
                return BadRequest(new { mensaje = "Una o más especialidades no existen o están inactivas." });

            var medico = new Medico
            {
                Nombres = modelo.Nombres.Trim(),
                Apellidos = modelo.Apellidos.Trim(),
                NumeroExequatur = modelo.NumeroExequatur.Trim(),
                Telefono = modelo.Telefono?.Trim(),
                Correo = modelo.Correo?.Trim(),
                Activo = true
            };

            // Crea las relaciones entre el médico y sus especialidades.
            foreach (var especialidad in especialidades)
            {
                medico.MedicoEspecialidads.Add(new MedicoEspecialidad
                {
                    EspecialidadId = especialidad.EspecialidadId,
                    FechaAsignacion = DateOnly.FromDateTime(DateTime.Today)
                });
            }

            _context.Medicos.Add(medico);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(ObtenerMedico),
                new { id = medico.MedicoId },
                new
                {
                    mensaje = "Médico registrado correctamente.",
                    medico.MedicoId
                });
        }

        // Actualiza los datos personales y profesionales del médico.
        [HttpPut("{id}")]
        public async Task<IActionResult> ActualizarMedico(
            int id,
            [FromBody] ActualizarMedicoDto modelo)
        {
            var medico = await _context.Medicos
                .FirstOrDefaultAsync(m => m.MedicoId == id && m.Activo);

            if (medico == null)
                return NotFound(new { mensaje = "Médico no encontrado." });

            if (await _context.Medicos.AnyAsync(m =>
                m.NumeroExequatur == modelo.NumeroExequatur &&
                m.MedicoId != id))
            {
                return Conflict(new
                {
                    mensaje = "Ese número de exequátur ya pertenece a otro médico."
                });
            }

            medico.Nombres = modelo.Nombres.Trim();
            medico.Apellidos = modelo.Apellidos.Trim();
            medico.NumeroExequatur = modelo.NumeroExequatur.Trim();
            medico.Telefono = modelo.Telefono?.Trim();
            medico.Correo = modelo.Correo?.Trim();

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // Asigna una especialidad adicional a un médico existente.
        [HttpPost("{id}/especialidades")]
        public async Task<IActionResult> AsignarEspecialidad(
            int id,
            [FromBody] AsignarEspecialidadDto modelo)
        {
            var medico = await _context.Medicos
                .FirstOrDefaultAsync(m => m.MedicoId == id && m.Activo);

            if (medico == null)
                return NotFound(new { mensaje = "Médico no encontrado." });

            var especialidad = await _context.Especialidads
                .FirstOrDefaultAsync(e =>
                    e.EspecialidadId == modelo.EspecialidadId && e.Activa);

            if (especialidad == null)
                return NotFound(new { mensaje = "Especialidad no encontrada o inactiva." });

            var existe = await _context.MedicoEspecialidads.AnyAsync(me =>
                me.MedicoId == id &&
                me.EspecialidadId == modelo.EspecialidadId);

            if (existe)
                return Conflict(new { mensaje = "El médico ya tiene asignada esa especialidad." });

            _context.MedicoEspecialidads.Add(new MedicoEspecialidad
            {
                MedicoId = id,
                EspecialidadId = modelo.EspecialidadId,
                FechaAsignacion = DateOnly.FromDateTime(DateTime.Today)
            });

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Especialidad asignada correctamente." });
        }

        // Realiza una baja lógica sin borrar el registro de la base de datos.
        [HttpDelete("{id}")]
        public async Task<IActionResult> EliminarMedico(int id)
        {
            var medico = await _context.Medicos
                .FirstOrDefaultAsync(m => m.MedicoId == id && m.Activo);

            if (medico == null)
                return NotFound(new { mensaje = "Médico no encontrado." });

            medico.Activo = false;

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Médico desactivado correctamente." });
        }
    }

    // Datos necesarios para registrar un médico.
    public class CrearMedicoDto
    {
        [Required, StringLength(80)]
        public string Nombres { get; set; } = string.Empty;

        [Required, StringLength(80)]
        public string Apellidos { get; set; } = string.Empty;

        [Required, StringLength(30)]
        public string NumeroExequatur { get; set; } = string.Empty;

        [StringLength(20)]
        public string? Telefono { get; set; }

        [EmailAddress, StringLength(254)]
        public string? Correo { get; set; }

        [Required, MinLength(1)]
        public List<int> EspecialidadIds { get; set; } = new();
    }

    // Datos permitidos para actualizar un médico.
    public class ActualizarMedicoDto
    {
        [Required, StringLength(80)]
        public string Nombres { get; set; } = string.Empty;

        [Required, StringLength(80)]
        public string Apellidos { get; set; } = string.Empty;

        [Required, StringLength(30)]
        public string NumeroExequatur { get; set; } = string.Empty;

        [StringLength(20)]
        public string? Telefono { get; set; }

        [EmailAddress, StringLength(254)]
        public string? Correo { get; set; }
    }

    // Identificador de la especialidad que se desea asignar.
    public class AsignarEspecialidadDto
    {
        [Required]
        public int EspecialidadId { get; set; }
    }
}
