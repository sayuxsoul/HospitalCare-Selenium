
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
    public class EspecialidadesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public EspecialidadesController(AppDbContext context)
        {
            _context = context;
        }

        // Obtiene todas las especialidades registradas.
        [HttpGet]
        public async Task<IActionResult> ObtenerEspecialidades()
        {
            var especialidades = await _context.Especialidads
                .AsNoTracking()
                .Select(e => new
                {
                    e.EspecialidadId,
                    e.Nombre,
                    e.Descripcion,
                    e.Activa,
                    TotalMedicos = e.MedicoEspecialidads
                        .Count(me => me.Medico.Activo)
                })
                .OrderBy(e => e.Nombre)
                .ToListAsync();

            return Ok(especialidades);
        }

        // Obtiene una especialidad por su identificador.
        [HttpGet("{id}")]
        public async Task<IActionResult> ObtenerEspecialidad(int id)
        {
            var especialidad = await _context.Especialidads
                .AsNoTracking()
                .Where(e => e.EspecialidadId == id)
                .Select(e => new
                {
                    e.EspecialidadId,
                    e.Nombre,
                    e.Descripcion,
                    e.Activa,
                    Medicos = e.MedicoEspecialidads
                        .Where(me => me.Medico.Activo)
                        .Select(me => new
                        {
                            me.Medico.MedicoId,
                            me.Medico.Nombres,
                            me.Medico.Apellidos
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (especialidad == null)
            {
                return NotFound(new
                {
                    mensaje = "Especialidad no encontrada."
                });
            }

            return Ok(especialidad);
        }

        // Registra una nueva especialidad.
        [HttpPost]
        public async Task<IActionResult> CrearEspecialidad(
            [FromBody] EspecialidadDto modelo)
        {
            var nombre = modelo.Nombre.Trim();

            var existe = await _context.Especialidads
                .AnyAsync(e => e.Nombre.ToLower() == nombre.ToLower());

            if (existe)
            {
                return Conflict(new
                {
                    mensaje = "Ya existe una especialidad con ese nombre."
                });
            }

            var especialidad = new Especialidad
            {
                Nombre = nombre,
                Descripcion = modelo.Descripcion?.Trim(),
                Activa = true
            };

            _context.Especialidads.Add(especialidad);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(ObtenerEspecialidad),
                new { id = especialidad.EspecialidadId },
                new
                {
                    mensaje = "Especialidad registrada correctamente.",
                    especialidad.EspecialidadId
                });
        }

        // Actualiza el nombre y la descripción de una especialidad.
        [HttpPut("{id}")]
        public async Task<IActionResult> ActualizarEspecialidad(
            int id,
            [FromBody] EspecialidadDto modelo)
        {
            var especialidad = await _context.Especialidads
                .FirstOrDefaultAsync(e => e.EspecialidadId == id);

            if (especialidad == null)
            {
                return NotFound(new
                {
                    mensaje = "Especialidad no encontrada."
                });
            }

            var nombre = modelo.Nombre.Trim();

            var existe = await _context.Especialidads.AnyAsync(e =>
                e.Nombre.ToLower() == nombre.ToLower() &&
                e.EspecialidadId != id);

            if (existe)
            {
                return Conflict(new
                {
                    mensaje = "Otra especialidad ya utiliza ese nombre."
                });
            }

            especialidad.Nombre = nombre;
            especialidad.Descripcion = modelo.Descripcion?.Trim();

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // Desactiva una especialidad sin eliminar su registro.
        [HttpDelete("{id}")]
        public async Task<IActionResult> EliminarEspecialidad(int id)
        {
            var especialidad = await _context.Especialidads
                .FirstOrDefaultAsync(e => e.EspecialidadId == id);

            if (especialidad == null)
            {
                return NotFound(new
                {
                    mensaje = "Especialidad no encontrada."
                });
            }

            if (!especialidad.Activa)
            {
                return BadRequest(new
                {
                    mensaje = "La especialidad ya está desactivada."
                });
            }

            especialidad.Activa = false;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = "Especialidad desactivada correctamente."
            });
        }

        // Permite volver a activar una especialidad.
        [HttpPatch("{id}/activar")]
        public async Task<IActionResult> ActivarEspecialidad(int id)
        {
            var especialidad = await _context.Especialidads
                .FirstOrDefaultAsync(e => e.EspecialidadId == id);

            if (especialidad == null)
            {
                return NotFound(new
                {
                    mensaje = "Especialidad no encontrada."
                });
            }

            if (especialidad.Activa)
            {
                return BadRequest(new
                {
                    mensaje = "La especialidad ya está activa."
                });
            }

            especialidad.Activa = true;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = "Especialidad activada correctamente."
            });
        }
    }

    // Datos que recibe la API al crear o actualizar una especialidad.
    public class EspecialidadDto
    {
        [Required]
        [StringLength(100, MinimumLength = 2)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Descripcion { get; set; }
    }
}
