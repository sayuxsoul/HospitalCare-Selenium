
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
    public class CitasController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CitasController(AppDbContext context)
        {
            _context = context;
        }

        // Obtiene todas las citas registradas con sus datos relacionados.
        [HttpGet]
        public async Task<IActionResult> ObtenerCitas()
        {
            var citas = await _context.Cita
                .AsNoTracking()
                .Include(c => c.Paciente)
                .Include(c => c.MedicoEspecialidad)
                    .ThenInclude(me => me.Medico)
                .Include(c => c.MedicoEspecialidad)
                    .ThenInclude(me => me.Especialidad)
                .OrderByDescending(c => c.FechaHoraInicio)
                .Select(c => new
                {
                    c.CitaId,
                    c.PacienteId,
                    Paciente = c.Paciente.Nombres + " " + c.Paciente.Apellidos,
                    c.MedicoId,
                    Medico = c.MedicoEspecialidad.Medico.Nombres + " " +
                             c.MedicoEspecialidad.Medico.Apellidos,
                    c.EspecialidadId,
                    Especialidad = c.MedicoEspecialidad.Especialidad.Nombre,
                    c.FechaHoraInicio,
                    c.FechaHoraFin,
                    c.Estado,
                    c.Motivo,
                    c.FechaCreacion
                })
                .ToListAsync();

            return Ok(citas);
        }

        // Busca una cita específica por su identificador.
        [HttpGet("{id}")]
        public async Task<IActionResult> ObtenerCita(long id)
        {
            var cita = await _context.Cita
                .AsNoTracking()
                .Include(c => c.Paciente)
                .Include(c => c.MedicoEspecialidad)
                    .ThenInclude(me => me.Medico)
                .Include(c => c.MedicoEspecialidad)
                    .ThenInclude(me => me.Especialidad)
                .Where(c => c.CitaId == id)
                .Select(c => new
                {
                    c.CitaId,
                    c.PacienteId,
                    Paciente = c.Paciente.Nombres + " " + c.Paciente.Apellidos,
                    c.MedicoId,
                    Medico = c.MedicoEspecialidad.Medico.Nombres + " " +
                             c.MedicoEspecialidad.Medico.Apellidos,
                    c.EspecialidadId,
                    Especialidad = c.MedicoEspecialidad.Especialidad.Nombre,
                    c.FechaHoraInicio,
                    c.FechaHoraFin,
                    c.Estado,
                    c.Motivo,
                    c.FechaCreacion
                })
                .FirstOrDefaultAsync();

            if (cita == null)
                return NotFound(new { mensaje = "Cita no encontrada." });

            return Ok(cita);
        }

        // Registra una nueva cita y valida la disponibilidad del médico.
        [HttpPost]
        public async Task<IActionResult> CrearCita([FromBody] CitaDto modelo)
        {
            if (modelo.FechaHoraFin <= modelo.FechaHoraInicio)
            {
                return BadRequest(new
                {
                    mensaje = "La fecha de finalización debe ser posterior al inicio."
                });
            }

            if (modelo.FechaHoraInicio <= DateTime.Now)
            {
                return BadRequest(new
                {
                    mensaje = "La fecha de la cita debe ser futura."
                });
            }

            var pacienteExiste = await _context.Pacientes
                .AnyAsync(p => p.PacienteId == modelo.PacienteId && p.Activo);

            if (!pacienteExiste)
                return BadRequest(new { mensaje = "El paciente no existe o está inactivo." });

            var medicoEspecialidad = await _context.MedicoEspecialidads
                .Include(me => me.Medico)
                .Include(me => me.Especialidad)
                .FirstOrDefaultAsync(me =>
                    me.MedicoId == modelo.MedicoId &&
                    me.EspecialidadId == modelo.EspecialidadId);

            if (medicoEspecialidad == null ||
                !medicoEspecialidad.Medico.Activo ||
                !medicoEspecialidad.Especialidad.Activa)
            {
                return BadRequest(new
                {
                    mensaje = "El médico no tiene asignada esa especialidad o está inactivo."
                });
            }

            // Comprueba que el médico no tenga otra cita en ese horario.
            var horarioOcupado = await _context.Cita.AnyAsync(c =>
                c.MedicoId == modelo.MedicoId &&
                c.EspecialidadId == modelo.EspecialidadId &&
                c.Estado != "Cancelada" &&
                modelo.FechaHoraInicio < c.FechaHoraFin &&
                modelo.FechaHoraFin > c.FechaHoraInicio);

            if (horarioOcupado)
            {
                return Conflict(new
                {
                    mensaje = "El médico ya tiene una cita en ese horario."
                });
            }

            var cita = new Citum
            {
                PacienteId = modelo.PacienteId,
                MedicoId = modelo.MedicoId,
                EspecialidadId = modelo.EspecialidadId,
                FechaHoraInicio = modelo.FechaHoraInicio,
                FechaHoraFin = modelo.FechaHoraFin,
                Estado = "Programada",
                Motivo = modelo.Motivo?.Trim(),
                FechaCreacion = DateTime.Now
            };

            _context.Cita.Add(cita);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(ObtenerCita),
                new { id = cita.CitaId },
                new
                {
                    mensaje = "Cita registrada correctamente.",
                    cita.CitaId
                });
        }

        // Actualiza los datos y el horario de una cita existente.
        [HttpPut("{id}")]
        public async Task<IActionResult> ActualizarCita(
            long id,
            [FromBody] CitaDto modelo)
        {
            var cita = await _context.Cita
                .FirstOrDefaultAsync(c => c.CitaId == id);

            if (cita == null)
                return NotFound(new { mensaje = "Cita no encontrada." });

            if (cita.Estado == "Cancelada")
                return BadRequest(new { mensaje = "No se puede modificar una cita cancelada." });

            if (modelo.FechaHoraFin <= modelo.FechaHoraInicio ||
                modelo.FechaHoraInicio <= DateTime.Now)
            {
                return BadRequest(new
                {
                    mensaje = "El horario indicado no es válido."
                });
            }

            var pacienteExiste = await _context.Pacientes
                .AnyAsync(p => p.PacienteId == modelo.PacienteId && p.Activo);

            if (!pacienteExiste)
                return BadRequest(new { mensaje = "El paciente no existe o está inactivo." });

            var medicoEspecialidad = await _context.MedicoEspecialidads
                .Include(me => me.Medico)
                .Include(me => me.Especialidad)
                .FirstOrDefaultAsync(me =>
                    me.MedicoId == modelo.MedicoId &&
                    me.EspecialidadId == modelo.EspecialidadId);

            if (medicoEspecialidad == null ||
                !medicoEspecialidad.Medico.Activo ||
                !medicoEspecialidad.Especialidad.Activa)
            {
                return BadRequest(new
                {
                    mensaje = "El médico no tiene asignada esa especialidad o está inactivo."
                });
            }

            // Excluye la cita actual al comprobar conflictos de horario.
            var horarioOcupado = await _context.Cita.AnyAsync(c =>
                c.CitaId != id &&
                c.MedicoId == modelo.MedicoId &&
                c.EspecialidadId == modelo.EspecialidadId &&
                c.Estado != "Cancelada" &&
                modelo.FechaHoraInicio < c.FechaHoraFin &&
                modelo.FechaHoraFin > c.FechaHoraInicio);

            if (horarioOcupado)
                return Conflict(new { mensaje = "El médico ya tiene una cita en ese horario." });

            cita.PacienteId = modelo.PacienteId;
            cita.MedicoId = modelo.MedicoId;
            cita.EspecialidadId = modelo.EspecialidadId;
            cita.FechaHoraInicio = modelo.FechaHoraInicio;
            cita.FechaHoraFin = modelo.FechaHoraFin;
            cita.Motivo = modelo.Motivo?.Trim();

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // Cancela una cita sin eliminar su registro de la base de datos.
        [HttpPatch("{id}/cancelar")]
        public async Task<IActionResult> CancelarCita(long id)
        {
            var cita = await _context.Cita
                .FirstOrDefaultAsync(c => c.CitaId == id);

            if (cita == null)
                return NotFound(new { mensaje = "Cita no encontrada." });

            if (cita.Estado == "Cancelada")
                return BadRequest(new { mensaje = "La cita ya está cancelada." });

            cita.Estado = "Cancelada";

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Cita cancelada correctamente." });
        }
    }

    // Estructura de los datos recibidos al registrar o actualizar una cita.
    public class CitaDto
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int PacienteId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int MedicoId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int EspecialidadId { get; set; }

        [Required]
        public DateTime FechaHoraInicio { get; set; }

        [Required]
        public DateTime FechaHoraFin { get; set; }

        [StringLength(500)]
        public string? Motivo { get; set; }
    }
}
