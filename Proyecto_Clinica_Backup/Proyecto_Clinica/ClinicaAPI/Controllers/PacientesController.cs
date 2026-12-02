
using ClinicaAPI.Data;
using ClinicaAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace ClinicaAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Administrador,Secretaria")]
    public class PacientesController : ControllerBase
    {
        private readonly AppDbContext _context;

        // Constructor that receives the database context.
        public PacientesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Pacientes?page=1&pageSize=10
        // Gets active patients using filters, pagination and sorting.
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<object>> ObtenerPacientes(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? nombre = null,
            [FromQuery] string? apellido = null,
            [FromQuery] string? cedula = null,
            [FromQuery] string? correo = null,
            [FromQuery] string ordenarPor = "pacienteId",
            [FromQuery] string direccion = "asc")
        {
            // Validate pagination parameters.
            if (page < 1 || pageSize < 1 || pageSize > 100)
            {
                return BadRequest(new
                {
                    mensaje = "La página debe ser mayor que cero y el tamaño debe estar entre 1 y 100."
                });
            }

            // Normalize sorting parameters.
            ordenarPor = ordenarPor.Trim().ToLowerInvariant();
            direccion = direccion.Trim().ToLowerInvariant();

            // Validate allowed sorting fields.
            var camposPermitidos = new[]
            {
                "pacienteid",
                "nombre",
                "apellido",
                "fecharegistro"
            };

            if (!camposPermitidos.Contains(ordenarPor))
            {
                return BadRequest(new
                {
                    mensaje = "El campo de ordenamiento no es válido. Utilice pacienteId, nombre, apellido o fechaRegistro."
                });
            }

            // Validate sorting direction.
            if (direccion != "asc" && direccion != "desc")
            {
                return BadRequest(new
                {
                    mensaje = "La dirección debe ser asc o desc."
                });
            }

            // Query only active patients.
            var consulta = _context.Pacientes
                .Where(p => p.Activo);

            // Filter by first name.
            if (!string.IsNullOrWhiteSpace(nombre))
            {
                nombre = nombre.Trim();
                consulta = consulta.Where(p => p.Nombres.Contains(nombre));
            }

            // Filter by last name.
            if (!string.IsNullOrWhiteSpace(apellido))
            {
                apellido = apellido.Trim();
                consulta = consulta.Where(p => p.Apellidos.Contains(apellido));
            }

            // Filter by identification number.
            if (!string.IsNullOrWhiteSpace(cedula))
            {
                cedula = cedula.Trim();
                consulta = consulta.Where(p => p.Cedula.Contains(cedula));
            }

            // Filter by email.
            if (!string.IsNullOrWhiteSpace(correo))
            {
                correo = correo.Trim();
                consulta = consulta.Where(p =>
                    p.Correo != null && p.Correo.Contains(correo));
            }

            // Count records that match the filters.
            var totalRegistros = await consulta.CountAsync();

            // Calculate the total number of pages.
            var totalPaginas = (int)Math.Ceiling(
                totalRegistros / (double)pageSize);

            // Apply the selected sorting option.
            IOrderedQueryable<Paciente> consultaOrdenada =
                (ordenarPor, direccion) switch
                {
                    ("nombre", "asc") =>
                        consulta.OrderBy(p => p.Nombres)
                                .ThenBy(p => p.PacienteId),

                    ("nombre", "desc") =>
                        consulta.OrderByDescending(p => p.Nombres)
                                .ThenBy(p => p.PacienteId),

                    ("apellido", "asc") =>
                        consulta.OrderBy(p => p.Apellidos)
                                .ThenBy(p => p.PacienteId),

                    ("apellido", "desc") =>
                        consulta.OrderByDescending(p => p.Apellidos)
                                .ThenBy(p => p.PacienteId),

                    ("fecharegistro", "asc") =>
                        consulta.OrderBy(p => p.FechaRegistro)
                                .ThenBy(p => p.PacienteId),

                    ("fecharegistro", "desc") =>
                        consulta.OrderByDescending(p => p.FechaRegistro)
                                .ThenBy(p => p.PacienteId),

                    ("pacienteid", "desc") =>
                        consulta.OrderByDescending(p => p.PacienteId),

                    _ => consulta.OrderBy(p => p.PacienteId)
                };

            // Get the patients for the requested page.
            var pacientes = await consultaOrdenada
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // Return patients with pagination and sorting information.
            return Ok(new
            {
                paginaActual = page,
                tamañoPagina = pageSize,
                totalRegistros,
                totalPaginas,
                ordenarPor,
                direccion,
                pacientes = pacientes.Select(p => ConvertirADto(p))
            });
        }

        // GET: api/Pacientes/inactivos
        // Gets all patients that have been logically deactivated.
        [HttpGet("inactivos")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<object>>> ObtenerPacientesInactivos()
        {
            var pacientes = await _context.Pacientes
                .Where(p => !p.Activo)
                .OrderBy(p => p.PacienteId)
                .ToListAsync();

            return Ok(pacientes.Select(p => ConvertirADto(p)));
        }

        // GET: api/Pacientes/estadisticas
        // Gets general patient statistics.
        [HttpGet("estadisticas")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<object>> ObtenerEstadisticas()
        {
            // Get the first day of the current month.
            var inicioMes = new DateTime(
                DateTime.Today.Year,
                DateTime.Today.Month,
                1);

            // Get the first day of the next month.
            var inicioProximoMes = inicioMes.AddMonths(1);

            // Count all registered patients.
            var totalPacientes = await _context.Pacientes.CountAsync();

            // Count active patients.
            var pacientesActivos = await _context.Pacientes
                .CountAsync(p => p.Activo);

            // Count inactive patients.
            var pacientesInactivos = await _context.Pacientes
                .CountAsync(p => !p.Activo);

            // Count patients registered during the current month.
            var registrosMesActual = await _context.Pacientes
                .CountAsync(p => p.FechaRegistro >= inicioMes &&
                                 p.FechaRegistro < inicioProximoMes);

            return Ok(new
            {
                totalPacientes,
                pacientesActivos,
                pacientesInactivos,
                registrosMesActual,
                mes = DateTime.Today.Month,
                año = DateTime.Today.Year
            });
        }

        // GET: api/Pacientes/5
        // Gets an active patient by ID.
        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<object>> ObtenerPaciente(int id)
        {
            var paciente = await _context.Pacientes
                .FirstOrDefaultAsync(p => p.PacienteId == id && p.Activo);

            if (paciente == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el paciente."
                });
            }

            return Ok(ConvertirADto(paciente));
        }

        // GET: api/Pacientes/buscar?termino=...
        // Searches active patients by name, surname, ID number or patient code.
        [HttpGet("buscar")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<IEnumerable<object>>> BuscarPacientes(
            [FromQuery] string termino)
        {
            if (string.IsNullOrWhiteSpace(termino))
            {
                return BadRequest(new
                {
                    mensaje = "Debe escribir un término para realizar la búsqueda."
                });
            }

            termino = termino.Trim();

            var pacientes = await _context.Pacientes
                .Where(p => p.Activo &&
                    (p.Nombres.Contains(termino) ||
                     p.Apellidos.Contains(termino) ||
                     p.Cedula.Contains(termino) ||
                     ("PAC-" + p.PacienteId.ToString()).Contains(termino)))
                .ToListAsync();

            return Ok(pacientes.Select(p => ConvertirADto(p)));
        }

        // POST: api/Pacientes
        // Creates a new patient or reactivates an inactive patient with the same ID number.
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<object>> CrearPaciente(
            [FromBody] Paciente datos)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (!ValidarPaciente(datos, out var error))
            {
                return BadRequest(new { mensaje = error });
            }

            var pacienteExistente = await _context.Pacientes
                .FirstOrDefaultAsync(p => p.Cedula == datos.Cedula);

            if (pacienteExistente != null)
            {
                if (pacienteExistente.Activo)
                {
                    return Conflict(new
                    {
                        mensaje = "Ya existe un paciente activo con esa cédula."
                    });
                }

                // Reactivate the existing record without creating a duplicate.
                pacienteExistente.Nombres = datos.Nombres;
                pacienteExistente.Apellidos = datos.Apellidos;
                pacienteExistente.FechaNacimiento = datos.FechaNacimiento;
                pacienteExistente.Telefono = datos.Telefono;
                pacienteExistente.Correo = datos.Correo;
                pacienteExistente.Direccion = datos.Direccion;
                pacienteExistente.Activo = true;

                await _context.SaveChangesAsync();

                return Ok(ConvertirADto(pacienteExistente));
            }

            // Create a new patient.
            var nuevoPaciente = new Paciente
            {
                Cedula = datos.Cedula,
                Nombres = datos.Nombres,
                Apellidos = datos.Apellidos,
                FechaNacimiento = datos.FechaNacimiento,
                Telefono = datos.Telefono,
                Correo = datos.Correo,
                Direccion = datos.Direccion,
                FechaRegistro = DateTime.Now,
                Activo = true
            };

            _context.Pacientes.Add(nuevoPaciente);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(ObtenerPaciente),
                new { id = nuevoPaciente.PacienteId },
                ConvertirADto(nuevoPaciente));
        }

        // PUT: api/Pacientes/5
        // Updates an existing active patient.
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> ActualizarPaciente(
            int id,
            [FromBody] Paciente datos)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (!ValidarPaciente(datos, out var error))
            {
                return BadRequest(new { mensaje = error });
            }

            var paciente = await _context.Pacientes
                .FirstOrDefaultAsync(p => p.PacienteId == id && p.Activo);

            if (paciente == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el paciente."
                });
            }

            var cedulaExistente = await _context.Pacientes
                .AnyAsync(p => p.Cedula == datos.Cedula &&
                               p.PacienteId != id);

            if (cedulaExistente)
            {
                return Conflict(new
                {
                    mensaje = "Ya existe otro paciente con esa cédula."
                });
            }

            paciente.Cedula = datos.Cedula;
            paciente.Nombres = datos.Nombres;
            paciente.Apellidos = datos.Apellidos;
            paciente.FechaNacimiento = datos.FechaNacimiento;
            paciente.Telefono = datos.Telefono;
            paciente.Correo = datos.Correo;
            paciente.Direccion = datos.Direccion;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // PUT: api/Pacientes/5/activar
        // Reactivates a patient using their existing database ID.
        [HttpPut("{id}/activar")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<object>> ActivarPaciente(int id)
        {
            var paciente = await _context.Pacientes
                .FirstOrDefaultAsync(p => p.PacienteId == id);

            if (paciente == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el paciente."
                });
            }

            if (paciente.Activo)
            {
                return BadRequest(new
                {
                    mensaje = "El paciente ya se encuentra activo."
                });
            }

            // Check that another patient is not using the same ID number.
            var cedulaEnUso = await _context.Pacientes
                .AnyAsync(p => p.Cedula == paciente.Cedula &&
                               p.PacienteId != id &&
                               p.Activo);

            if (cedulaEnUso)
            {
                return Conflict(new
                {
                    mensaje = "No se puede activar el paciente porque existe otro paciente activo con esa cédula."
                });
            }

            // Reactivate the original patient record.
            paciente.Activo = true;

            await _context.SaveChangesAsync();

            return Ok(ConvertirADto(paciente));
        }

        // DELETE: api/Pacientes/5
        // Performs a logical deletion by deactivating the patient.
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> EliminarPaciente(int id)
        {
            var paciente = await _context.Pacientes
                .FirstOrDefaultAsync(p => p.PacienteId == id && p.Activo);

            if (paciente == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el paciente."
                });
            }

            paciente.Activo = false;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // Custom validation for patient data.
        private static bool ValidarPaciente(
            Paciente datos,
            out string error)
        {
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(datos.Cedula))
            {
                error = "La cédula es obligatoria.";
                return false;
            }

            if (datos.Cedula.Length != 11 ||
                !datos.Cedula.All(char.IsDigit))
            {
                error = "La cédula debe contener exactamente 11 dígitos.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(datos.Nombres))
            {
                error = "Los nombres son obligatorios.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(datos.Apellidos))
            {
                error = "Los apellidos son obligatorios.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(datos.Telefono))
            {
                error = "El teléfono es obligatorio.";
                return false;
            }

            if (!string.IsNullOrWhiteSpace(datos.Correo) &&
                !new System.ComponentModel.DataAnnotations.EmailAddressAttribute()
                    .IsValid(datos.Correo))
            {
                error = "El correo electrónico no tiene un formato válido.";
                return false;
            }

            if (datos.FechaNacimiento.HasValue &&
                datos.FechaNacimiento.Value > DateOnly.FromDateTime(DateTime.Today))
            {
                error = "La fecha de nacimiento no puede ser futura.";
                return false;
            }

            return true;
        }

        // Converts patient information into a DTO object.
        private static object ConvertirADto(Paciente paciente)
        {
            return new
            {
                pacienteId = paciente.PacienteId,
                codigoPaciente = $"PAC-{paciente.PacienteId:D4}",
                cedula = paciente.Cedula,
                nombres = paciente.Nombres,
                apellidos = paciente.Apellidos,
                fechaNacimiento = paciente.FechaNacimiento,
                telefono = paciente.Telefono,
                correo = paciente.Correo,
                direccion = paciente.Direccion,
                fechaRegistro = paciente.FechaRegistro,

                // Sends the current status to the frontend.
                activo = paciente.Activo
            };
        }
    }
}
