
using ClinicaAPI.Data;
using ClinicaAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicaAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Administrador,Secretaria")]
    public class ExpedientesController : ControllerBase
    {
        private readonly AppDbContext _context;

        // Constructor que recibe el contexto de la base de datos.
        public ExpedientesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Expedientes
        // Obtiene todos los expedientes registrados.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> ObtenerExpedientes()
        {
            var expedientes = await _context.Expedientes
                .Include(e => e.Paciente)
                .OrderBy(e => e.ExpedienteId)
                .Select(e => new
                {
                    e.ExpedienteId,
                    e.PacienteId,
                    Paciente = e.Paciente.Nombres + " " + e.Paciente.Apellidos,
                    e.FechaApertura,
                    e.ObservacionesGenerales
                })
                .ToListAsync();

            return Ok(expedientes);
        }

        // GET: api/Expedientes/5
        // Busca un expediente por su identificador.
        [HttpGet("{id}")]
        public async Task<ActionResult> ObtenerPorId(int id)
        {
            var expediente = await _context.Expedientes
                .Include(e => e.Paciente)
                .Where(e => e.ExpedienteId == id)
                .Select(e => new
                {
                    e.ExpedienteId,
                    e.PacienteId,
                    Paciente = e.Paciente.Nombres + " " + e.Paciente.Apellidos,
                    e.FechaApertura,
                    e.ObservacionesGenerales
                })
                .FirstOrDefaultAsync();

            if (expediente == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el expediente solicitado."
                });
            }

            return Ok(expediente);
        }

        // GET: api/Expedientes/paciente/1
        // Busca el expediente asociado a un paciente.
        [HttpGet("paciente/{pacienteId}")]
        public async Task<ActionResult> ObtenerPorPaciente(int pacienteId)
        {
            var expediente = await _context.Expedientes
                .Include(e => e.Paciente)
                .Where(e => e.PacienteId == pacienteId)
                .Select(e => new
                {
                    e.ExpedienteId,
                    e.PacienteId,
                    Paciente = e.Paciente.Nombres + " " + e.Paciente.Apellidos,
                    e.FechaApertura,
                    e.ObservacionesGenerales
                })
                .FirstOrDefaultAsync();

            if (expediente == null)
            {
                return NotFound(new
                {
                    mensaje = "Este paciente todavía no tiene un expediente médico."
                });
            }

            return Ok(expediente);
        }

        // POST: api/Expedientes
        // Crea un expediente para un paciente que todavía no tenga uno.
        [HttpPost]
        public async Task<ActionResult> CrearExpediente(
            [FromBody] CrearExpedienteDto datos)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var paciente = await _context.Pacientes
                .FirstOrDefaultAsync(p => p.PacienteId == datos.PacienteId);

            if (paciente == null)
            {
                return NotFound(new
                {
                    mensaje = "El paciente indicado no existe."
                });
            }

            if (!paciente.Activo)
            {
                return BadRequest(new
                {
                    mensaje = "No se puede crear un expediente para un paciente inactivo."
                });
            }

            // Cada paciente solamente puede tener un expediente.
            var expedienteExistente = await _context.Expedientes
                .AnyAsync(e => e.PacienteId == datos.PacienteId);

            if (expedienteExistente)
            {
                return Conflict(new
                {
                    mensaje = "Este paciente ya tiene un expediente médico."
                });
            }

            var expediente = new Expediente
            {
                PacienteId = datos.PacienteId,
                ObservacionesGenerales = datos.ObservacionesGenerales
            };

            _context.Expedientes.Add(expediente);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(ObtenerPorId),
                new { id = expediente.ExpedienteId },
                new
                {
                    expediente.ExpedienteId,
                    expediente.PacienteId,
                    expediente.FechaApertura,
                    expediente.ObservacionesGenerales
                });
        }

        // PUT: api/Expedientes/5
        // Actualiza las observaciones generales del expediente.
        [HttpPut("{id}")]
        public async Task<ActionResult> ActualizarExpediente(
            int id,
            [FromBody] ActualizarExpedienteDto datos)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var expediente = await _context.Expedientes
                .FirstOrDefaultAsync(e => e.ExpedienteId == id);

            if (expediente == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el expediente solicitado."
                });
            }

            expediente.ObservacionesGenerales = datos.ObservacionesGenerales;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = "El expediente se actualizó correctamente.",
                expediente.ExpedienteId,
                expediente.PacienteId,
                expediente.FechaApertura,
                expediente.ObservacionesGenerales
            });
        }
    }

    // Datos necesarios para registrar un expediente.
    public class CrearExpedienteDto
    {
        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)]
        public int PacienteId { get; set; }

        [System.ComponentModel.DataAnnotations.MaxLength(1000)]
        public string? ObservacionesGenerales { get; set; }
    }

    // Datos permitidos al actualizar un expediente.
    public class ActualizarExpedienteDto
    {
        [System.ComponentModel.DataAnnotations.MaxLength(1000)]
        public string? ObservacionesGenerales { get; set; }
    }
}
