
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
    public class DiagnosticosController : ControllerBase
    {
        private readonly AppDbContext _context;

        public DiagnosticosController(AppDbContext context)
        {
            _context = context;
        }

        // Obtiene todos los diagnósticos registrados.
        [HttpGet]
        public async Task<IActionResult> ObtenerDiagnosticos()
        {
            var diagnosticos = await _context.Diagnosticos
                .AsNoTracking()
                .Include(d => d.Consulta)
                    .ThenInclude(c => c.Expediente)
                    .ThenInclude(e => e.Paciente)
                .OrderByDescending(d => d.FechaRegistro)
                .Select(d => new
                {
                    d.DiagnosticoId,
                    d.ConsultaId,
                    Paciente = d.Consulta.Expediente.Paciente.Nombres + " " +
                               d.Consulta.Expediente.Paciente.Apellidos,
                    d.Codigo,
                    d.Descripcion,
                    d.Tipo,
                    d.FechaRegistro
                })
                .ToListAsync();

            return Ok(diagnosticos);
        }

        // Busca un diagnóstico específico por su identificador.
        [HttpGet("{id}")]
        public async Task<IActionResult> ObtenerDiagnostico(long id)
        {
            var diagnostico = await _context.Diagnosticos
                .AsNoTracking()
                .Include(d => d.Consulta)
                    .ThenInclude(c => c.Expediente)
                    .ThenInclude(e => e.Paciente)
                .Where(d => d.DiagnosticoId == id)
                .Select(d => new
                {
                    d.DiagnosticoId,
                    d.ConsultaId,
                    Paciente = d.Consulta.Expediente.Paciente.Nombres + " " +
                               d.Consulta.Expediente.Paciente.Apellidos,
                    d.Codigo,
                    d.Descripcion,
                    d.Tipo,
                    d.FechaRegistro
                })
                .FirstOrDefaultAsync();

            if (diagnostico == null)
            {
                return NotFound(new
                {
                    mensaje = "Diagnóstico no encontrado."
                });
            }

            return Ok(diagnostico);
        }

        // Registra un diagnóstico asociado a una consulta médica.
        [HttpPost]
        public async Task<IActionResult> CrearDiagnostico(
            [FromBody] DiagnosticoDto modelo)
        {
            var consultaExiste = await _context.ConsultaMedicas
                .AnyAsync(c => c.ConsultaId == modelo.ConsultaId);

            if (!consultaExiste)
            {
                return BadRequest(new
                {
                    mensaje = "La consulta médica indicada no existe."
                });
            }

            var diagnostico = new Diagnostico
            {
                ConsultaId = modelo.ConsultaId,
                Codigo = modelo.Codigo?.Trim(),
                Descripcion = modelo.Descripcion.Trim(),
                Tipo = modelo.Tipo.Trim(),
                FechaRegistro = DateTime.Now
            };

            _context.Diagnosticos.Add(diagnostico);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(ObtenerDiagnostico),
                new { id = diagnostico.DiagnosticoId },
                new
                {
                    mensaje = "Diagnóstico registrado correctamente.",
                    diagnostico.DiagnosticoId
                });
        }

        // Actualiza la información de un diagnóstico existente.
        [HttpPut("{id}")]
        public async Task<IActionResult> ActualizarDiagnostico(
            long id,
            [FromBody] DiagnosticoDto modelo)
        {
            var diagnostico = await _context.Diagnosticos
                .FirstOrDefaultAsync(d => d.DiagnosticoId == id);

            if (diagnostico == null)
            {
                return NotFound(new
                {
                    mensaje = "Diagnóstico no encontrado."
                });
            }

            var consultaExiste = await _context.ConsultaMedicas
                .AnyAsync(c => c.ConsultaId == modelo.ConsultaId);

            if (!consultaExiste)
            {
                return BadRequest(new
                {
                    mensaje = "La consulta médica indicada no existe."
                });
            }

            diagnostico.ConsultaId = modelo.ConsultaId;
            diagnostico.Codigo = modelo.Codigo?.Trim();
            diagnostico.Descripcion = modelo.Descripcion.Trim();
            diagnostico.Tipo = modelo.Tipo.Trim();

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // Elimina un diagnóstico de forma controlada.
        [HttpDelete("{id}")]
        public async Task<IActionResult> EliminarDiagnostico(long id)
        {
            var diagnostico = await _context.Diagnosticos
                .FirstOrDefaultAsync(d => d.DiagnosticoId == id);

            if (diagnostico == null)
            {
                return NotFound(new
                {
                    mensaje = "Diagnóstico no encontrado."
                });
            }

            _context.Diagnosticos.Remove(diagnostico);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = "Diagnóstico eliminado correctamente."
            });
        }
    }

    // Datos necesarios para registrar o actualizar un diagnóstico.
    public class DiagnosticoDto
    {
        [Required]
        [Range(1, long.MaxValue)]
        public long ConsultaId { get; set; }

        [StringLength(50)]
        public string? Codigo { get; set; }

        [Required]
        [StringLength(500, MinimumLength = 2)]
        public string Descripcion { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 2)]
        public string Tipo { get; set; } = string.Empty;
    }
}
