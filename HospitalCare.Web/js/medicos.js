
// =====================================================
// HOSPITALCARE - GESTIÓN DE MÉDICOS
// Conexión con la API ASP.NET Core
// =====================================================

const API_URL = "https://localhost:7058/api";
const token = sessionStorage.getItem("token");

const headers = {
    "Authorization": `Bearer ${token}`,
    "Content-Type": "application/json"
};

const tabla = document.getElementById("doctorsTableBody");
const totalMedicos = document.getElementById("totalMedicos");
const totalEspecialidades = document.getElementById("totalEspecialidades");
const medicosActivos = document.getElementById("medicosActivos");
const buscador = document.getElementById("searchDoctor");

let medicos = [];
let especialidades = [];

// Verifica la sesión.
if (!token) {
    window.location.href = "login.html";
}

// =====================================================
// COMUNICACIÓN CON LA API
// =====================================================

async function solicitarAPI(url, opciones = {}) {
    const respuesta = await fetch(url, {
        ...opciones,
        headers: {
            ...headers,
            ...(opciones.headers || {})
        }
    });

    if (!respuesta.ok) {
        let mensaje = `Error ${respuesta.status}`;

        try {
            const datos = await respuesta.json();

            if (datos.errors) {
                mensaje = Object.values(datos.errors).flat().join(" ");
            } else {
                mensaje = datos.title || datos.mensaje || mensaje;
            }
        } catch {
            // La respuesta puede no contener JSON.
        }

        throw new Error(mensaje);
    }

    if (respuesta.status === 204) return null;

    const texto = await respuesta.text();
    return texto ? JSON.parse(texto) : null;
}

// =====================================================
// CARGAR MÉDICOS Y ESPECIALIDADES
// =====================================================

async function cargarDatos() {
    mostrarMensaje("Cargando médicos...");

    try {
        const resultados = await Promise.all([
            solicitarAPI(`${API_URL}/Medicos`),
            solicitarAPI(`${API_URL}/Especialidades`)
        ]);

        medicos = Array.isArray(resultados[0])
            ? resultados[0]
            : resultados[0]?.medicos || [];

        especialidades = Array.isArray(resultados[1])
            ? resultados[1]
            : resultados[1]?.especialidades || [];

        mostrarMedicos(medicos);
        actualizarEstadisticas();

    } catch (error) {
        console.error("Error al cargar información:", error);
        mostrarMensaje(error.message);
    }
}

// Actualiza los indicadores de la página.
function actualizarEstadisticas() {
    totalMedicos.textContent = medicos.length;
    totalEspecialidades.textContent = especialidades.length;

    medicosActivos.textContent = medicos.filter(
        medico => medico.activo === true
    ).length;
}

// =====================================================
// MOSTRAR MÉDICOS EN LA TABLA
// =====================================================

function mostrarMedicos(lista) {
    tabla.textContent = "";

    if (!lista.length) {
        mostrarMensaje("No hay médicos registrados.");
        return;
    }

    lista.forEach(medico => {
        const fila = document.createElement("tr");

        agregarCelda(fila, medico.medicoId);
        agregarCelda(fila, medico.nombres);
        agregarCelda(fila, medico.apellidos);

        const nombresEspecialidades = medico.especialidades
            ?.map(e => e.nombre)
            .join(", ") || medico.especialidad || "Sin especialidad";

        agregarCelda(fila, nombresEspecialidades);
        agregarCelda(fila, medico.telefono);
        agregarCelda(fila, medico.correo);

        const celdaEstado = document.createElement("td");
        const estado = document.createElement("span");

        const activo = medico.activo === true;

        estado.className = activo
            ? "status-indicator status-active"
            : "status-indicator status-inactive";

        estado.textContent = activo ? "Activo" : "Inactivo";

        celdaEstado.appendChild(estado);
        fila.appendChild(celdaEstado);

        const acciones = document.createElement("td");

        const editar = document.createElement("button");
        editar.type = "button";
        editar.textContent = "Editar";
        editar.className = "patient-edit-button";
        editar.addEventListener("click", () => abrirFormulario(medico));

        const eliminar = document.createElement("button");
        eliminar.type = "button";
        eliminar.textContent = "Desactivar";
        eliminar.className = "patient-delete-button";
        eliminar.disabled = !activo;
        eliminar.addEventListener("click", () => desactivarMedico(medico.medicoId));

        acciones.append(editar, eliminar);
        fila.appendChild(acciones);

        tabla.appendChild(fila);
    });
}

function agregarCelda(fila, valor) {
    const celda = document.createElement("td");
    celda.textContent = valor ?? "—";
    fila.appendChild(celda);
}

function mostrarMensaje(mensaje) {
    tabla.textContent = "";

    const fila = document.createElement("tr");
    const celda = document.createElement("td");

    celda.colSpan = 8;
    celda.className = "table-empty";
    celda.textContent = mensaje;

    fila.appendChild(celda);
    tabla.appendChild(fila);
}

// =====================================================
// CREAR FORMULARIO DINÁMICAMENTE
// =====================================================

function crearFormulario() {
    if (document.getElementById("doctorModal")) return;

    const modal = document.createElement("div");
    modal.id = "doctorModal";
    modal.className = "modal";
    modal.hidden = true;

    modal.innerHTML = `
        <div class="modal-content">
            <h2 id="doctorModalTitle">Nuevo médico</h2>

            <form id="doctorForm">
                <input type="hidden" id="doctorId">

                <label for="doctorNombres">Nombre</label>
                <input id="doctorNombres" required maxlength="100">

                <label for="doctorApellidos">Apellido</label>
                <input id="doctorApellidos" required maxlength="100">

                <label for="doctorExequatur">Número de exequátur</label>
                <input id="doctorExequatur" required maxlength="50">

                <label for="doctorTelefono">Teléfono</label>
                <input id="doctorTelefono" required maxlength="20">

                <label for="doctorCorreo">Correo</label>
                <input id="doctorCorreo" type="email" maxlength="150">

                <label for="doctorEspecialidad">Especialidad</label>
                <select id="doctorEspecialidad" required>
                    <option value="">Selecciona una especialidad</option>
                </select>

                <p id="doctorFormMessage"></p>

                <button type="submit" id="saveDoctorButton">
                    Guardar médico
                </button>

                <button type="button" id="cancelDoctorButton">
                    Cancelar
                </button>
            </form>
        </div>
    `;

    document.body.appendChild(modal);

    document.getElementById("doctorForm")
        .addEventListener("submit", guardarMedico);

    document.getElementById("cancelDoctorButton")
        .addEventListener("click", cerrarFormulario);

    modal.addEventListener("click", event => {
        if (event.target === modal) cerrarFormulario();
    });

    cargarOpcionesEspecialidad();
}

// Llena el selector con las especialidades disponibles.
function cargarOpcionesEspecialidad() {
    const selector = document.getElementById("doctorEspecialidad");

    especialidades.forEach(especialidad => {
        if (especialidad.activo === false) return;

        const opcion = document.createElement("option");
        opcion.value = especialidad.especialidadId;
        opcion.textContent = especialidad.nombre;

        selector.appendChild(opcion);
    });
}

// =====================================================
// ABRIR Y CERRAR FORMULARIO
// =====================================================

function abrirFormulario(medico = null) {
    crearFormulario();

    const formulario = document.getElementById("doctorForm");
    formulario.reset();

    document.getElementById("doctorId").value =
        medico?.medicoId || "";

    document.getElementById("doctorNombres").value =
        medico?.nombres || "";

    document.getElementById("doctorApellidos").value =
        medico?.apellidos || "";

    document.getElementById("doctorExequatur").value =
        medico?.numeroExequatur || "";

    document.getElementById("doctorTelefono").value =
        medico?.telefono || "";

    document.getElementById("doctorCorreo").value =
        medico?.correo || "";

    document.getElementById("doctorModalTitle").textContent =
        medico ? "Editar médico" : "Nuevo médico";

    document.getElementById("doctorFormMessage").textContent = "";

    document.getElementById("doctorModal").hidden = false;
}

function cerrarFormulario() {
    document.getElementById("doctorModal").hidden = true;
}

// =====================================================
// REGISTRAR Y ACTUALIZAR MÉDICOS
// =====================================================

async function guardarMedico(event) {
    event.preventDefault();

    const id = document.getElementById("doctorId").value;
    const esEdicion = Boolean(id);

    const mensaje = document.getElementById("doctorFormMessage");
    const boton = document.getElementById("saveDoctorButton");

    const especialidadId = Number(
        document.getElementById("doctorEspecialidad").value
    );

    const medico = {
        nombres: document.getElementById("doctorNombres").value.trim(),
        apellidos: document.getElementById("doctorApellidos").value.trim(),
        numeroExequatur: document.getElementById("doctorExequatur").value.trim(),
        telefono: document.getElementById("doctorTelefono").value.trim(),
        correo: document.getElementById("doctorCorreo").value.trim() || null
    };

    if (!esEdicion) {
        medico.especialidadIds = [especialidadId];
    }

    boton.disabled = true;
    boton.textContent = "Guardando...";

    try {
        await solicitarAPI(
            esEdicion
                ? `${API_URL}/Medicos/${id}`
                : `${API_URL}/Medicos`,
            {
                method: esEdicion ? "PUT" : "POST",
                body: JSON.stringify(medico)
            }
        );

        cerrarFormulario();
        await cargarDatos();

        alert(
            esEdicion
                ? "Médico actualizado correctamente."
                : "Médico registrado correctamente."
        );

    } catch (error) {
        console.error("Error al guardar médico:", error);
        mensaje.textContent = error.message;

    } finally {
        boton.disabled = false;
        boton.textContent = "Guardar médico";
    }
}

// =====================================================
// DESACTIVAR MÉDICO
// =====================================================

async function desactivarMedico(id) {
    const confirmar = confirm(
        "¿Deseas desactivar este médico?"
    );

    if (!confirmar) return;

    try {
        await solicitarAPI(`${API_URL}/Medicos/${id}`, {
            method: "DELETE"
        });

        alert("Médico desactivado correctamente.");
        await cargarDatos();

    } catch (error) {
        alert(`No se pudo desactivar el médico: ${error.message}`);
    }
}

// =====================================================
// BUSCAR MÉDICOS
// =====================================================

function buscarMedicos() {
    const termino = buscador.value.trim().toLowerCase();

    const resultado = medicos.filter(medico => {
        const nombreCompleto =
            `${medico.nombres || ""} ${medico.apellidos || ""}`.toLowerCase();

        return nombreCompleto.includes(termino);
    });

    mostrarMedicos(resultado);
}

// =====================================================
// EVENTOS Y CARGA INICIAL
// =====================================================

document.getElementById("newDoctorButton")
    .addEventListener("click", () => abrirFormulario());

document.getElementById("searchDoctorButton")
    .addEventListener("click", buscarMedicos);

buscador.addEventListener("keydown", event => {
    if (event.key === "Enter") buscarMedicos();
});

document.getElementById("logoutButton")
    .addEventListener("click", () => {
        sessionStorage.removeItem("token");
        window.location.href = "login.html";
    });

document.getElementById("currentDate").textContent =
    new Date().toLocaleDateString("es-DO", {
        day: "numeric",
        month: "long",
        year: "numeric"
    });

cargarDatos();
