
// Dirección base de la API de HospitalCare.
const API_URL = "https://localhost:7058/api";

// Elementos principales de la página.
const tablaConsultas = document.getElementById("consultationsTableBody");
const modal = document.getElementById("consultationModal");
const formulario = document.getElementById("consultationForm");

// Almacena los datos cargados desde la API.
let consultas = [];
let expedientes = [];
let pacientes = [];
let medicos = [];

// Comprueba que exista una sesión activa.
const token = sessionStorage.getItem("token");

if (!token) {
    window.location.href = "login.html";
}

// Muestra la fecha actual.
document.getElementById("currentDate").textContent =
    new Date().toLocaleDateString("es-DO", {
        day: "numeric",
        month: "long",
        year: "numeric"
    });

// Configura los encabezados de las solicitudes.
function obtenerOpciones(metodo = "GET", datos = null) {
    const opciones = {
        method: metodo,
        headers: {
            "Authorization": `Bearer ${token}`,
            "Content-Type": "application/json"
        }
    };

    if (datos !== null) {
        opciones.body = JSON.stringify(datos);
    }

    return opciones;
}

// Realiza solicitudes a la API y controla sus respuestas.
async function solicitarAPI(endpoint, opciones = {}) {
    const respuesta = await fetch(`${API_URL}${endpoint}`, {
        ...opciones,
        headers: {
            ...obtenerOpciones().headers,
            ...(opciones.headers || {})
        }
    });

    const contenido = await respuesta.text();
    let resultado = null;

    if (contenido) {
        try {
            resultado = JSON.parse(contenido);
        } catch {
            resultado = contenido;
        }
    }

    if (respuesta.status === 401 || respuesta.status === 403) {
        throw new Error("Tu sesión no tiene autorización para realizar esta operación.");
    }

    if (!respuesta.ok) {
        const mensaje =
            resultado?.mensaje ||
            resultado?.title ||
            resultado?.message ||
            "No se pudo completar la solicitud.";

        throw new Error(mensaje);
    }

    return resultado;
}

// Muestra mensajes dentro del formulario.
function mostrarMensaje(mensaje, tipo = "error") {
    const elemento = document.getElementById("consultationMessage");

    elemento.textContent = mensaje;
    elemento.className = `consultation-message ${tipo}`;
    elemento.style.display = "block";
}

// Limpia los mensajes del formulario.
function limpiarMensaje() {
    const elemento = document.getElementById("consultationMessage");

    elemento.textContent = "";
    elemento.className = "";
    elemento.style.display = "none";
}

// Escapa texto antes de insertarlo en la tabla.
function escaparHTML(valor) {
    return String(valor ?? "").replace(/[&<>"']/g, caracter => {
        const equivalencias = {
            "&": "&amp;",
            "<": "&lt;",
            ">": "&gt;",
            '"': "&quot;",
            "'": "&#39;"
        };

        return equivalencias[caracter];
    });
}

// Carga los pacientes activos desde el endpoint paginado.
async function cargarPacientes() {
    const respuesta = await solicitarAPI(
        "/Pacientes?page=1&pageSize=100",
        obtenerOpciones()
    );

    // El controlador devuelve los pacientes dentro de la propiedad "pacientes".
    pacientes = respuesta.pacientes || [];
}

// Carga los expedientes registrados.
async function cargarExpedientes() {
    expedientes = await solicitarAPI(
        "/Expedientes",
        obtenerOpciones()
    );

    if (!Array.isArray(expedientes)) {
        expedientes = [];
    }

    const selector = document.getElementById("consultationExpediente");

    selector.innerHTML = '<option value="">Selecciona un expediente</option>';

    expedientes.forEach(expediente => {
        const opcion = document.createElement("option");

        opcion.value = expediente.expedienteId;
        opcion.textContent =
            `${expediente.paciente} (Expediente #${expediente.expedienteId})`;

        selector.appendChild(opcion);
    });

    actualizarSelectorPacientes();
}

// Crea los controles para abrir expedientes desde la página.
function prepararControlesExpediente() {
    const selector = document.getElementById("consultationExpediente");

    if (document.getElementById("openRecordContainer")) {
        return;
    }

    const contenedor = document.createElement("div");
    contenedor.id = "openRecordContainer";
    contenedor.style.marginTop = "12px";
    contenedor.style.padding = "14px";
    contenedor.style.border = "1px solid #e2e8f0";
    contenedor.style.borderRadius = "8px";
    contenedor.style.background = "#f8fafc";

    contenedor.innerHTML = `
        <label for="patientWithoutRecord"
            style="display:block; margin-bottom:8px; font-weight:600;">
            ¿El paciente no tiene expediente?
        </label>

        <select id="patientWithoutRecord"
            style="width:100%; padding:10px; margin-bottom:10px;
            border:1px solid #cbd5e1; border-radius:6px;">
            <option value="">Selecciona un paciente</option>
        </select>

        <button type="button" id="openMedicalRecordButton"
            style="padding:10px 16px; border:0; border-radius:6px;
            background:#2563eb; color:white; font-weight:600; cursor:pointer;">
            Abrir expediente
        </button>

        <p id="recordCreationMessage"
            style="margin:10px 0 0; font-size:13px;"></p>
    `;

    selector.insertAdjacentElement("afterend", contenedor);

    document.getElementById("openMedicalRecordButton")
        .addEventListener("click", abrirExpediente);
}

// Actualiza la lista de pacientes que todavía no tienen expediente.
function actualizarSelectorPacientes() {
    const selector = document.getElementById("patientWithoutRecord");

    if (!selector) return;

    const pacientesConExpediente = new Set(
        expedientes.map(e => Number(e.pacienteId))
    );

    const pacientesSinExpediente = pacientes.filter(paciente =>
        !pacientesConExpediente.has(Number(paciente.pacienteId))
    );

    selector.innerHTML = '<option value="">Selecciona un paciente</option>';

    pacientesSinExpediente.forEach(paciente => {
        const opcion = document.createElement("option");

        opcion.value = paciente.pacienteId;
        opcion.textContent =
            `${paciente.nombres} ${paciente.apellidos}`;

        selector.appendChild(opcion);
    });

    const mensaje = document.getElementById("recordCreationMessage");

    if (mensaje) {
        mensaje.textContent = pacientesSinExpediente.length
            ? "Puedes abrir un expediente para cualquiera de estos pacientes."
            : "Todos los pacientes activos ya tienen expediente.";
    }
}

// Crea un expediente para el paciente seleccionado.
async function abrirExpediente() {
    const selector = document.getElementById("patientWithoutRecord");
    const boton = document.getElementById("openMedicalRecordButton");
    const mensaje = document.getElementById("recordCreationMessage");

    const pacienteId = Number(selector.value);

    if (!pacienteId) {
        mensaje.textContent = "Selecciona un paciente primero.";
        mensaje.style.color = "#dc2626";
        return;
    }

    boton.disabled = true;
    boton.textContent = "Abriendo expediente...";

    try {
        const nuevoExpediente = await solicitarAPI(
            "/Expedientes",
            obtenerOpciones("POST", {
                pacienteId: pacienteId,
                observacionesGenerales: null
            })
        );

        // Recarga los expedientes para actualizar el selector principal.
        await cargarExpedientes();

        // Selecciona automáticamente el expediente recién creado.
        document.getElementById("consultationExpediente").value =
            nuevoExpediente.expedienteId;

        mensaje.textContent = "Expediente abierto correctamente.";
        mensaje.style.color = "#15803d";

        selector.value = "";

    } catch (error) {
        mensaje.textContent = error.message;
        mensaje.style.color = "#dc2626";

    } finally {
        boton.disabled = false;
        boton.textContent = "Abrir expediente";
    }
}

// Carga los médicos disponibles.
async function cargarMedicos() {
    const respuesta = await solicitarAPI(
        "/Medicos",
        obtenerOpciones()
    );

    medicos = Array.isArray(respuesta)
        ? respuesta
        : respuesta?.datos || respuesta?.items || [];

    const selector = document.getElementById("consultationDoctor");

    selector.innerHTML = '<option value="">Selecciona un médico</option>';

    medicos
        .filter(medico => medico.activo !== false)
        .forEach(medico => {
            const opcion = document.createElement("option");

            opcion.value = medico.medicoId;
            opcion.textContent =
                `${medico.nombres} ${medico.apellidos}`;

            selector.appendChild(opcion);
        });
}

// Carga las consultas registradas.
async function cargarConsultas() {
    try {
        consultas = await solicitarAPI(
            "/Consultas",
            obtenerOpciones()
        );

        mostrarConsultas(consultas);
        actualizarEstadisticas(consultas);

    } catch (error) {
        tablaConsultas.innerHTML = `
            <tr>
                <td colspan="7" class="table-empty">
                    ${escaparHTML(error.message)}
                </td>
            </tr>
        `;

        console.error("Error al cargar consultas:", error);
    }
}

// Presenta las consultas en la tabla.
function mostrarConsultas(lista) {
    if (!lista.length) {
        tablaConsultas.innerHTML = `
            <tr>
                <td colspan="7" class="table-empty">
                    No hay consultas médicas registradas actualmente.
                </td>
            </tr>
        `;

        return;
    }

    tablaConsultas.innerHTML = lista.map(consulta => `
        <tr>
            <td>${consulta.consultaId}</td>
            <td>${escaparHTML(consulta.paciente)}</td>
            <td>${escaparHTML(consulta.medico)}</td>
            <td>${formatearFecha(consulta.fechaHora)}</td>
            <td>${escaparHTML(consulta.motivoConsulta || "No especificado")}</td>
            <td>${escaparHTML(consulta.notasClinicas)}</td>
            <td>
                <button type="button"
                    class="consultation-edit-button"
                    data-id="${consulta.consultaId}">
                    Editar
                </button>
            </td>
        </tr>
    `).join("");
}

// Actualiza las tarjetas estadísticas.
function actualizarEstadisticas(lista) {
    const fechaHoy = new Date().toLocaleDateString("en-CA");

    const consultasHoyLista = lista.filter(consulta =>
        obtenerFechaISO(consulta.fechaHora) === fechaHoy
    );

    const pacientesUnicos = new Set(
        lista.map(consulta => consulta.expedienteId)
    );

    document.getElementById("totalConsultas").textContent = lista.length;
    document.getElementById("consultasHoy").textContent =
        consultasHoyLista.length;

    document.getElementById("pacientesAtendidos").textContent =
        pacientesUnicos.size;
}

// Convierte una fecha a formato legible.
function formatearFecha(fecha) {
    if (!fecha) return "No disponible";

    return new Date(fecha).toLocaleString("es-DO", {
        day: "2-digit",
        month: "2-digit",
        year: "numeric",
        hour: "2-digit",
        minute: "2-digit"
    });
}

// Obtiene la fecha en formato YYYY-MM-DD.
function obtenerFechaISO(fecha) {
    if (!fecha) return "";

    const fechaObjeto = new Date(fecha);

    const año = fechaObjeto.getFullYear();
    const mes = String(fechaObjeto.getMonth() + 1).padStart(2, "0");
    const dia = String(fechaObjeto.getDate()).padStart(2, "0");

    return `${año}-${mes}-${dia}`;
}

// Abre el formulario para registrar una consulta.
function abrirFormularioNuevo() {
    formulario.reset();

    document.getElementById("consultationId").value = "";

    document.getElementById("consultationModalTitle").textContent =
        "Nueva consulta";

    document.getElementById("saveConsultation").textContent =
        "Guardar consulta";

    document.getElementById("consultationAppointment").disabled = false;

    limpiarMensaje();
    modal.style.display = "flex";
}

// Abre el formulario con los datos de una consulta existente.
function abrirFormularioEditar(id) {
    const consulta = consultas.find(c => c.consultaId === id);

    if (!consulta) return;

    formulario.reset();

    document.getElementById("consultationId").value = consulta.consultaId;
    document.getElementById("consultationExpediente").value = consulta.expedienteId;
    document.getElementById("consultationDoctor").value = consulta.medicoId;
    document.getElementById("consultationAppointment").value =
        consulta.citaId || "";

    document.getElementById("consultationAppointment").disabled = true;

    document.getElementById("consultationReason").value =
        consulta.motivoConsulta || "";

    document.getElementById("consultationSymptoms").value =
        consulta.sintomas || "";

    document.getElementById("consultationNotes").value =
        consulta.notasClinicas || "";

    document.getElementById("consultationPlan").value =
        consulta.planSeguimiento || "";

    document.getElementById("consultationModalTitle").textContent =
        "Editar consulta";

    document.getElementById("saveConsultation").textContent =
        "Guardar cambios";

    limpiarMensaje();
    modal.style.display = "flex";
}

// Cierra el formulario.
function cerrarFormulario() {
    modal.style.display = "none";
    formulario.reset();

    document.getElementById("consultationAppointment").disabled = false;

    limpiarMensaje();
}

// Registra o actualiza una consulta.
async function guardarConsulta(evento) {
    evento.preventDefault();

    const id = document.getElementById("consultationId").value;

    const datos = {
        expedienteId: Number(
            document.getElementById("consultationExpediente").value
        ),
        medicoId: Number(
            document.getElementById("consultationDoctor").value
        ),
        motivoConsulta:
            document.getElementById("consultationReason").value.trim() || null,
        sintomas:
            document.getElementById("consultationSymptoms").value.trim() || null,
        notasClinicas:
            document.getElementById("consultationNotes").value.trim(),
        planSeguimiento:
            document.getElementById("consultationPlan").value.trim() || null
    };

    if (!datos.expedienteId || !datos.medicoId) {
        mostrarMensaje("Selecciona un expediente y un médico.");
        return;
    }

    if (datos.notasClinicas.length < 2) {
        mostrarMensaje("Las notas clínicas deben contener al menos 2 caracteres.");
        return;
    }

    if (!id) {
        const citaId = document.getElementById("consultationAppointment").value;
        datos.citaId = citaId ? Number(citaId) : null;
    }

    const boton = document.getElementById("saveConsultation");

    boton.disabled = true;
    boton.textContent = "Guardando...";

    try {
        if (id) {
            await solicitarAPI(
                `/Consultas/${id}`,
                obtenerOpciones("PUT", datos)
            );
        } else {
            await solicitarAPI(
                "/Consultas",
                obtenerOpciones("POST", datos)
            );
        }

        cerrarFormulario();
        await cargarConsultas();

        alert(id
            ? "Consulta actualizada correctamente."
            : "Consulta registrada correctamente.");

    } catch (error) {
        mostrarMensaje(error.message);
        console.error("Error al guardar consulta:", error);

    } finally {
        boton.disabled = false;
        boton.textContent = id ? "Guardar cambios" : "Guardar consulta";
    }
}

// Busca consultas por paciente, médico o fecha.
function buscarConsultas() {
    const termino = document.getElementById("searchConsultation")
        .value.trim().toLowerCase();

    const fecha = document.getElementById("consultationDate").value;

    const filtradas = consultas.filter(consulta => {
        const coincideTexto =
            (consulta.paciente || "").toLowerCase().includes(termino) ||
            (consulta.medico || "").toLowerCase().includes(termino);

        const coincideFecha =
            !fecha || obtenerFechaISO(consulta.fechaHora) === fecha;

        return coincideTexto && coincideFecha;
    });

    mostrarConsultas(filtradas);
}

// Conecta los botones y formularios con sus funciones.
document.getElementById("newConsultationButton")
    .addEventListener("click", abrirFormularioNuevo);

document.getElementById("closeConsultationModal")
    .addEventListener("click", cerrarFormulario);

document.getElementById("cancelConsultation")
    .addEventListener("click", cerrarFormulario);

document.getElementById("consultationModal")
    .addEventListener("click", evento => {
        if (evento.target === modal) {
            cerrarFormulario();
        }
    });

formulario.addEventListener("submit", guardarConsulta);

document.getElementById("searchConsultationButton")
    .addEventListener("click", buscarConsultas);

document.getElementById("clearConsultationFilters")
    .addEventListener("click", () => {
        document.getElementById("searchConsultation").value = "";
        document.getElementById("consultationDate").value = "";

        mostrarConsultas(consultas);
    });

// Permite editar una consulta desde la tabla.
tablaConsultas.addEventListener("click", evento => {
    const boton = evento.target.closest(".consultation-edit-button");

    if (!boton) return;

    abrirFormularioEditar(Number(boton.dataset.id));
});

// Permite cerrar el formulario con Escape.
document.addEventListener("keydown", evento => {
    if (evento.key === "Escape" && modal.style.display === "flex") {
        cerrarFormulario();
    }
});

// Inicializa los datos del módulo.
async function inicializarModulo() {
    try {
        // Carga primero pacientes y expedientes para relacionarlos.
        await Promise.all([
            cargarPacientes(),
            cargarExpedientes(),
            cargarMedicos()
        ]);

        prepararControlesExpediente();
        actualizarSelectorPacientes();

        await cargarConsultas();

    } catch (error) {
        console.error("Error al inicializar consultas:", error);

        tablaConsultas.innerHTML = `
            <tr>
                <td colspan="7" class="table-empty">
                    ${escaparHTML(error.message)}
                </td>
            </tr>
        `;
    }
}

// Cierra la sesión del usuario.
document.getElementById("logoutButton")
    .addEventListener("click", () => {
        sessionStorage.removeItem("token");
        window.location.href = "login.html";
    });

// Inicia el módulo.
inicializarModulo();
