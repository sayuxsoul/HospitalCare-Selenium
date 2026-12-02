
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
    public class ConsultasController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ConsultasController(AppDbContext context)
        {
            _context = context;
        }

        // Obtiene todas las consultas médicas registradas.
        [HttpGet]
        public async Task<IActionResult> ObtenerConsultas()
        {
            var consultas = await _context.ConsultaMedicas
                .AsNoTracking()
                .Include(c => c.Expediente)
                    .ThenInclude(e => e.Paciente)
                .Include(c => c.Medico)
                .OrderByDescending(c => c.FechaHora)
                .Select(c => new
                {
                    c.ConsultaId,
                    c.ExpedienteId,
                    Paciente = c.Expediente.Paciente.Nombres + " " +
                               c.Expediente.Paciente.Apellidos,
                    c.CitaId,
                    c.MedicoId,
                    Medico = c.Medico.Nombres + " " + c.Medico.Apellidos,
                    c.FechaHora,
                    c.MotivoConsulta,
                    c.Sintomas,
                    c.NotasClinicas,
                    c.PlanSeguimiento
                })
                .ToListAsync();

            return Ok(consultas);
        }

        // Obtiene los detalles de una consulta específica.
        [HttpGet("{id}")]
        public async Task<IActionResult> ObtenerConsulta(long id)
        {
            var consulta = await _context.ConsultaMedicas
                .AsNoTracking()
                .Include(c => c.Expediente)
                    .ThenInclude(e => e.Paciente)
                .Include(c => c.Medico)
                .Include(c => c.Diagnosticos)
                .Include(c => c.Tratamientos)
                .Where(c => c.ConsultaId == id)
                .Select(c => new
                {
                    c.ConsultaId,
                    c.ExpedienteId,
                    Paciente = c.Expediente.Paciente.Nombres + " " +
                               c.Expediente.Paciente.Apellidos,
                    c.CitaId,
                    c.MedicoId,
                    Medico = c.Medico.Nombres + " " + c.Medico.Apellidos,
                    c.FechaHora,
                    c.MotivoConsulta,
                    c.Sintomas,
                    c.NotasClinicas,
                    c.PlanSeguimiento,
                    Diagnosticos = c.Diagnosticos.Select(d => new
                    {
                        d.DiagnosticoId,
                        d.Descripcion
                    }).ToList(),
                    Tratamientos = c.Tratamientos.Select(t => new
                    {
                        t.TratamientoId,
                        t.Descripcion
                    }).ToList()
                })
                .FirstOrDefaultAsync();

            if (consulta == null)
                return NotFound(new { mensaje = "Consulta médica no encontrada." });

            return Ok(consulta);
        }

        // Registra una nueva consulta médica.
        [HttpPost]
        public async Task<IActionResult> CrearConsulta(
            [FromBody] CrearConsultaDto modelo)
        {
            var expedienteExiste = await _context.Expedientes
                .AnyAsync(e => e.ExpedienteId == modelo.ExpedienteId);

            if (!expedienteExiste)
                return BadRequest(new { mensaje = "El expediente indicado no existe." });

            var medicoExiste = await _context.Medicos
                .AnyAsync(m => m.MedicoId == modelo.MedicoId && m.Activo);

            if (!medicoExiste)
                return BadRequest(new { mensaje = "El médico no existe o está inactivo." });

            if (modelo.CitaId.HasValue)
            {
                var citaValida = await _context.Cita.AnyAsync(c =>
                    c.CitaId == modelo.CitaId.Value &&
                    c.Estado != "Cancelada" &&
                    c.PacienteId == _context.Expedientes
                        .Where(e => e.ExpedienteId == modelo.ExpedienteId)
                        .Select(e => e.PacienteId)
                        .FirstOrDefault() &&
                    c.MedicoId == modelo.MedicoId);

                if (!citaValida)
                {
                    return BadRequest(new
                    {
                        mensaje = "La cita no existe, está cancelada o no corresponde al paciente y médico."
                    });
                }

                var consultaRegistrada = await _context.ConsultaMedicas
                    .AnyAsync(c => c.CitaId == modelo.CitaId.Value);

                if (consultaRegistrada)
                {
                    return Conflict(new
                    {
                        mensaje = "Ya existe una consulta registrada para esa cita."
                    });
                }
            }

            var consulta = new ConsultaMedica
            {
                ExpedienteId = modelo.ExpedienteId,
                CitaId = modelo.CitaId,
                MedicoId = modelo.MedicoId,
                FechaHora = modelo.FechaHora ?? DateTime.Now,
                MotivoConsulta = modelo.MotivoConsulta?.Trim(),
                Sintomas = modelo.Sintomas?.Trim(),
                NotasClinicas = modelo.NotasClinicas.Trim(),
                PlanSeguimiento = modelo.PlanSeguimiento?.Trim()
            };

            _context.ConsultaMedicas.Add(consulta);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(ObtenerConsulta),
                new { id = consulta.ConsultaId },
                new
                {
                    mensaje = "Consulta médica registrada correctamente.",
                    consulta.ConsultaId
                });
        }

        // Actualiza las notas y los detalles clínicos de una consulta.
        [HttpPut("{id}")]
        public async Task<IActionResult> ActualizarConsulta(
            long id,
            [FromBody] ActualizarConsultaDto modelo)
        {
            var consulta = await _context.ConsultaMedicas
                .FirstOrDefaultAsync(c => c.ConsultaId == id);

            if (consulta == null)
                return NotFound(new { mensaje = "Consulta médica no encontrada." });

            consulta.MotivoConsulta = modelo.MotivoConsulta?.Trim();
            consulta.Sintomas = modelo.Sintomas?.Trim();
            consulta.NotasClinicas = modelo.NotasClinicas.Trim();
            consulta.PlanSeguimiento = modelo.PlanSeguimiento?.Trim();

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }

    // Datos necesarios para registrar una consulta médica.
    public class CrearConsultaDto
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int ExpedienteId { get; set; }

        public long? CitaId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int MedicoId { get; set; }

        public DateTime? FechaHora { get; set; }

        [StringLength(500)]
        public string? MotivoConsulta { get; set; }

        [StringLength(2000)]
        public string? Sintomas { get; set; }

        [Required]
        [StringLength(5000, MinimumLength = 2)]
        public string NotasClinicas { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? PlanSeguimiento { get; set; }
    }

    // Datos que se pueden modificar después de registrar la consulta.
    public class ActualizarConsultaDto
    {
        [StringLength(500)]
        public string? MotivoConsulta { get; set; }

        [StringLength(2000)]
        public string? Sintomas { get; set; }

        [Required]
        [StringLength(5000, MinimumLength = 2)]
        public string NotasClinicas { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? PlanSeguimiento { get; set; }
    }
}
