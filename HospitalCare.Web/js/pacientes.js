
 // =====================================================
 // HOSPITALCARE - GESTIÓN DE PACIENTES
 // Conexión con la API ASP.NET Core
 // =====================================================

 // Dirección base de la API.
 const API_URL = "https://localhost:7058/api/Pacientes";

 // Recupera el token de autenticación.
 const token = sessionStorage.getItem("token");

 // Configura los encabezados de las solicitudes.
 const headers = {
     "Authorization": `Bearer ${token}`,
     "Content-Type": "application/json"
 };

 // Referencias a los elementos de la página.
 const patientsTableBody = document.getElementById("patientsTableBody");
 const totalPacientes = document.getElementById("totalPacientes");
 const pacientesActivos = document.getElementById("pacientesActivos");
 const pacientesInactivos = document.getElementById("pacientesInactivos");

 const searchPatient = document.getElementById("searchPatient");
 const searchPatientButton = document.getElementById("searchPatientButton");

 const patientModal = document.getElementById("patientModal");
 const patientForm = document.getElementById("patientForm");
 const modalTitle = document.getElementById("modalTitle");
 const patientFormMessage = document.getElementById("patientFormMessage");
 const savePatientButton = document.getElementById("savePatientButton");

 // Campos del formulario.
 const patientId = document.getElementById("patientId");
 const cedula = document.getElementById("cedula");
 const nombres = document.getElementById("nombres");
 const apellidos = document.getElementById("apellidos");
 const fechaNacimiento = document.getElementById("fechaNacimiento");
 const telefono = document.getElementById("telefono");
 const correo = document.getElementById("correo");
 const direccion = document.getElementById("direccion");

 // Almacena los pacientes cargados.
 let listaPacientes = [];

 // Comprueba que exista una sesión iniciada.
 if (!token) {
     window.location.href = "login.html";
 }

 // =====================================================
 // NOTIFICACIONES PERSONALIZADAS DE HOSPITALCARE
 // =====================================================

 // Agrega los estilos de las notificaciones sin modificar main.css.
 const estilosNotificaciones = document.createElement("style");

 estilosNotificaciones.textContent = `
     .hc-notification-overlay {
         position: fixed;
         inset: 0;
         z-index: 99999;
         display: flex;
         justify-content: center;
         align-items: center;
         padding: 20px;
         background: rgba(15, 23, 42, 0.55);
         backdrop-filter: blur(4px);
     }

     .hc-notification-box {
         width: 100%;
         max-width: 420px;
         padding: 30px;
         background: #ffffff;
         border-radius: 16px;
         box-shadow: 0 20px 60px rgba(0, 0, 0, 0.22);
         text-align: center;
         animation: hcNotificationAppear 0.2s ease-out;
         font-family: inherit;
     }

     .hc-notification-icon {
         width: 58px;
         height: 58px;
         margin: 0 auto 16px;
         display: flex;
         align-items: center;
         justify-content: center;
         border-radius: 50%;
         font-size: 27px;
         font-weight: bold;
     }

     .hc-notification-icon.success {
         color: #15803d;
         background: #dcfce7;
     }

     .hc-notification-icon.error {
         color: #b91c1c;
         background: #fee2e2;
     }

     .hc-notification-icon.warning {
         color: #b45309;
         background: #fef3c7;
     }

     .hc-notification-title {
         margin: 0 0 10px;
         color: #172554;
         font-size: 21px;
         font-weight: 700;
     }

     .hc-notification-message {
         margin: 0 0 24px;
         color: #64748b;
         font-size: 14px;
         line-height: 1.6;
     }

     .hc-notification-actions {
         display: flex;
         justify-content: center;
         gap: 10px;
     }

     .hc-notification-button {
         min-width: 110px;
         padding: 11px 20px;
         border: none;
         border-radius: 8px;
         background: #2563eb;
         color: #ffffff;
         font-size: 14px;
         font-weight: 600;
         cursor: pointer;
         transition: background 0.2s ease;
     }

     .hc-notification-button:hover {
         background: #1d4ed8;
     }

     .hc-notification-button.secondary {
         background: #e2e8f0;
         color: #334155;
     }

     .hc-notification-button.secondary:hover {
         background: #cbd5e1;
     }

     @keyframes hcNotificationAppear {
         from {
             opacity: 0;
             transform: translateY(10px) scale(0.97);
         }
         to {
             opacity: 1;
             transform: translateY(0) scale(1);
         }
     }
 `;

 document.head.appendChild(estilosNotificaciones);

 // Crea una ventana personalizada de confirmación o notificación.
 function mostrarNotificacion({
     titulo,
     mensaje,
     tipo = "success",
     confirmar = false
 }) {
     return new Promise(resolve => {

         const overlay = document.createElement("div");
         overlay.className = "hc-notification-overlay";

         const caja = document.createElement("div");
         caja.className = "hc-notification-box";

         const icono = document.createElement("div");
         icono.className = `hc-notification-icon ${tipo}`;

         icono.textContent =
             tipo === "success" ? "✓" :
             tipo === "error" ? "✕" : "!";

         const tituloElemento = document.createElement("h2");
         tituloElemento.className = "hc-notification-title";
         tituloElemento.textContent = titulo;

         const mensajeElemento = document.createElement("p");
         mensajeElemento.className = "hc-notification-message";
         mensajeElemento.textContent = mensaje;

         const acciones = document.createElement("div");
         acciones.className = "hc-notification-actions";

         function cerrar(resultado) {
             overlay.remove();
             resolve(resultado);
         }

         if (confirmar) {

             const cancelar = document.createElement("button");
             cancelar.type = "button";
             cancelar.className =
                 "hc-notification-button secondary";
             cancelar.textContent = "Cancelar";
             cancelar.addEventListener("click", () => cerrar(false));

             const aceptar = document.createElement("button");
             aceptar.type = "button";
             aceptar.className = "hc-notification-button";
             aceptar.textContent = "Confirmar";
             aceptar.addEventListener("click", () => cerrar(true));

             acciones.append(cancelar, aceptar);

         } else {

             const aceptar = document.createElement("button");
             aceptar.type = "button";
             aceptar.className = "hc-notification-button";
             aceptar.textContent = "Aceptar";
             aceptar.addEventListener("click", () => cerrar(true));

             acciones.appendChild(aceptar);

         }

         caja.append(
             icono,
             tituloElemento,
             mensajeElemento,
             acciones
         );

         overlay.appendChild(caja);
         document.body.appendChild(overlay);

         if (!confirmar) {
             aceptarAutomaticamente();
         }

         function aceptarAutomaticamente() {
             // Permite cerrar la notificación con Escape.
             function cerrarConEscape(event) {
                 if (event.key === "Escape") {
                     cerrar(true);
                     document.removeEventListener(
                         "keydown",
                         cerrarConEscape
                     );
                 }
             }

             document.addEventListener("keydown", cerrarConEscape);
         }

     });
 }

 // =====================================================
 // FUNCIÓN GENERAL PARA COMUNICARSE CON LA API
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
                 mensaje = datos.mensaje || datos.title || mensaje;
             }

         } catch {
             // La respuesta puede no contener JSON.
         }

         throw new Error(mensaje);
     }

     if (respuesta.status === 204) {
         return null;
     }

     const texto = await respuesta.text();

     return texto ? JSON.parse(texto) : null;
 }

 // =====================================================
 // ESTADÍSTICAS DE PACIENTES
 // =====================================================

 async function cargarEstadisticas() {

     try {

         const datos = await solicitarAPI(`${API_URL}/estadisticas`);

         totalPacientes.textContent = datos.totalPacientes ?? 0;
         pacientesActivos.textContent = datos.pacientesActivos ?? 0;
         pacientesInactivos.textContent = datos.pacientesInactivos ?? 0;

     } catch (error) {

         console.error("Error al cargar estadísticas:", error);

     }
 }

 // =====================================================
 // CONSULTAR PACIENTES ACTIVOS E INACTIVOS
 // =====================================================

 async function cargarPacientes() {

     mostrarMensajeTabla("Cargando pacientes...");

     try {

         // Consulta los pacientes activos e inactivos.
         const [datosActivos, datosInactivos] = await Promise.all([
             solicitarAPI(
                 `${API_URL}?page=1&pageSize=100&ordenarPor=pacienteId&direccion=asc`
             ),
             solicitarAPI(`${API_URL}/inactivos`)
         ]);

         const activos = datosActivos.pacientes || [];
         const inactivos = Array.isArray(datosInactivos)
             ? datosInactivos
             : [];

         // Combina los resultados para mostrarlos en una sola tabla.
         listaPacientes = [...activos, ...inactivos]
             .sort((a, b) => a.pacienteId - b.pacienteId);

         mostrarPacientes(listaPacientes);

     } catch (error) {

         console.error("Error al cargar pacientes:", error);
         mostrarMensajeTabla(error.message);

     }
 }

 // =====================================================
 // MOSTRAR PACIENTES EN LA TABLA
 // =====================================================

 function mostrarPacientes(pacientes) {

     patientsTableBody.textContent = "";

     if (!pacientes || pacientes.length === 0) {
         mostrarMensajeTabla("No hay pacientes registrados.");
         return;
     }

     pacientes.forEach(paciente => {

         const fila = document.createElement("tr");

         agregarCelda(fila, paciente.pacienteId);
         agregarCelda(fila, paciente.cedula);
         agregarCelda(fila, paciente.nombres);
         agregarCelda(fila, paciente.apellidos);
         agregarCelda(fila, paciente.telefono);
         agregarCelda(fila, paciente.correo);

         // Muestra el estado actual del paciente.
         const celdaEstado = document.createElement("td");
         const estado = document.createElement("span");

         const estaActivo = paciente.activo === true;

         estado.className = estaActivo
             ? "status-indicator status-active"
             : "status-indicator status-inactive";

         estado.textContent = estaActivo ? "Activo" : "Inactivo";

         celdaEstado.appendChild(estado);
         fila.appendChild(celdaEstado);

         // Crea los botones de acciones.
         const celdaAcciones = document.createElement("td");

         if (estaActivo) {

             const botonEditar = document.createElement("button");
             botonEditar.type = "button";
             botonEditar.textContent = "Editar";
             botonEditar.className = "patient-edit-button";

             botonEditar.addEventListener("click", () => {
                 editarPaciente(paciente.pacienteId);
             });

             const botonDesactivar = document.createElement("button");
             botonDesactivar.type = "button";
             botonDesactivar.textContent = "Desactivar";
             botonDesactivar.className = "patient-delete-button";

             botonDesactivar.addEventListener("click", () => {
                 eliminarPaciente(paciente.pacienteId);
             });

             celdaAcciones.append(botonEditar, botonDesactivar);

         } else {

             // Los pacientes inactivos solo pueden reactivarse.
             const botonActivar = document.createElement("button");
             botonActivar.type = "button";
             botonActivar.textContent = "Activar";
             botonActivar.className = "patient-edit-button";

             botonActivar.addEventListener("click", () => {
                 activarPaciente(paciente);
             });

             celdaAcciones.appendChild(botonActivar);

         }

         fila.appendChild(celdaAcciones);
         patientsTableBody.appendChild(fila);

     });

 }

 // Agrega una celda de forma segura.
 function agregarCelda(fila, valor) {

     const celda = document.createElement("td");
     celda.textContent = valor ?? "—";

     fila.appendChild(celda);

 }

 // Muestra mensajes dentro de la tabla.
 function mostrarMensajeTabla(mensaje) {

     patientsTableBody.textContent = "";

     const fila = document.createElement("tr");
     const celda = document.createElement("td");

     celda.colSpan = 8;
     celda.className = "table-empty";
     celda.textContent = mensaje;

     fila.appendChild(celda);
     patientsTableBody.appendChild(fila);

 }

 // =====================================================
 // REGISTRAR PACIENTES
 // =====================================================

 function abrirFormularioNuevo() {

     patientForm.reset();

     patientId.value = "";

     modalTitle.textContent = "Nuevo paciente";
     savePatientButton.textContent = "Guardar paciente";

     patientFormMessage.textContent = "";

     patientModal.hidden = false;

 }

 // Cierra y limpia el formulario.
 function cerrarFormulario() {

     patientModal.hidden = true;
     patientForm.reset();
     patientFormMessage.textContent = "";

 }

 // =====================================================
 // EDITAR PACIENTES
 // =====================================================

 async function editarPaciente(id) {

     try {

         const paciente = await solicitarAPI(`${API_URL}/${id}`);

         patientForm.reset();

         patientId.value = paciente.pacienteId;
         cedula.value = paciente.cedula || "";
         nombres.value = paciente.nombres || "";
         apellidos.value = paciente.apellidos || "";

         fechaNacimiento.value = paciente.fechaNacimiento
             ? paciente.fechaNacimiento.substring(0, 10)
             : "";

         telefono.value = paciente.telefono || "";
         correo.value = paciente.correo || "";
         direccion.value = paciente.direccion || "";

         modalTitle.textContent = "Editar paciente";
         savePatientButton.textContent = "Guardar cambios";

         patientFormMessage.textContent = "";
         patientModal.hidden = false;

     } catch (error) {

         await mostrarNotificacion({
             titulo: "No se pudo cargar",
             mensaje: error.message,
             tipo: "error"
         });

     }

 }

 // =====================================================
 // GUARDAR PACIENTES: REGISTRO Y ACTUALIZACIÓN
 // =====================================================

 async function guardarPaciente(event) {

     event.preventDefault();

     if (
         !cedula.value.trim() ||
         !nombres.value.trim() ||
         !apellidos.value.trim() ||
         !telefono.value.trim()
     ) {

         patientFormMessage.textContent =
             "Completa todos los campos obligatorios.";

         return;
     }

     const paciente = {
         cedula: cedula.value.trim(),
         nombres: nombres.value.trim(),
         apellidos: apellidos.value.trim(),
         fechaNacimiento: fechaNacimiento.value || null,
         telefono: telefono.value.trim(),
         correo: correo.value.trim() || null,
         direccion: direccion.value.trim() || null,
         activo: true
     };

     const id = patientId.value;
     const esEdicion = Boolean(id);

     savePatientButton.disabled = true;
     savePatientButton.textContent = "Guardando...";

     try {

         await solicitarAPI(
             esEdicion ? `${API_URL}/${id}` : API_URL,
             {
                 method: esEdicion ? "PUT" : "POST",
                 body: JSON.stringify(paciente)
             }
         );

         cerrarFormulario();

         await cargarPacientes();
         await cargarEstadisticas();

         await mostrarNotificacion({
             titulo: esEdicion
                 ? "Paciente actualizado"
                 : "Paciente registrado",
             mensaje: esEdicion
                 ? "Los datos del paciente se actualizaron correctamente."
                 : "El paciente se registró correctamente.",
             tipo: "success"
         });

     } catch (error) {

         console.error("Error al guardar paciente:", error);
         patientFormMessage.textContent = error.message;

     } finally {

         savePatientButton.disabled = false;

         savePatientButton.textContent = esEdicion
             ? "Guardar cambios"
             : "Guardar paciente";

     }

 }

 // =====================================================
 // DESACTIVAR PACIENTES
 // =====================================================

 async function eliminarPaciente(id) {

     const paciente = listaPacientes.find(
         p => p.pacienteId === id
     );

     const confirmar = await mostrarNotificacion({
         titulo: "¿Desactivar paciente?",
         mensaje: `¿Estás seguro de que deseas desactivar a ${paciente?.nombres || "este paciente"}? Podrás activarlo nuevamente después.`,
         tipo: "warning",
         confirmar: true
     });

     if (!confirmar) {
         return;
     }

     try {

         await solicitarAPI(`${API_URL}/${id}`, {
             method: "DELETE"
         });

         await cargarPacientes();
         await cargarEstadisticas();

         await mostrarNotificacion({
             titulo: "Paciente desactivado",
             mensaje: "El paciente fue desactivado correctamente.",
             tipo: "success"
         });

     } catch (error) {

         console.error("Error al desactivar paciente:", error);

         await mostrarNotificacion({
             titulo: "Error al desactivar",
             mensaje: error.message,
             tipo: "error"
         });

     }

 }

 // =====================================================
 // REACTIVAR PACIENTES
 // =====================================================

 async function activarPaciente(paciente) {

     const confirmar = await mostrarNotificacion({
         titulo: "¿Activar paciente?",
         mensaje: `¿Deseas volver a activar a ${paciente.nombres} ${paciente.apellidos}?`,
         tipo: "warning",
         confirmar: true
     });

     if (!confirmar) {
         return;
     }

     try {

         // Reactiva el registro existente mediante su ID.
         await solicitarAPI(`${API_URL}/${paciente.pacienteId}/activar`, {
             method: "PUT"
         });

         await cargarPacientes();
         await cargarEstadisticas();

         await mostrarNotificacion({
             titulo: "Paciente activado",
             mensaje: `${paciente.nombres} ${paciente.apellidos} fue activado correctamente.`,
             tipo: "success"
         });

     } catch (error) {

         console.error("Error al activar paciente:", error);

         await mostrarNotificacion({
             titulo: "No se pudo activar",
             mensaje: error.message,
             tipo: "error"
         });

     }

 }

 // =====================================================
 // BUSCAR PACIENTES
 // =====================================================

 async function buscarPacientes() {

     const termino = searchPatient.value.trim();

     if (!termino) {
         await cargarPacientes();
         return;
     }

     mostrarMensajeTabla("Buscando pacientes...");

     try {

         // Busca en la lista completa, incluyendo inactivos.
         if (listaPacientes.length === 0) {
             await cargarPacientes();
         }

         const busqueda = termino.toLowerCase();

         const resultados = listaPacientes.filter(paciente => {

             const texto = [
                 paciente.pacienteId,
                 paciente.cedula,
                 paciente.nombres,
                 paciente.apellidos,
                 paciente.telefono,
                 paciente.correo,
                 `PAC-${paciente.pacienteId}`
             ].join(" ").toLowerCase();

             return texto.includes(busqueda);

         });

         mostrarPacientes(resultados);

         if (resultados.length === 0) {
             mostrarMensajeTabla("No se encontraron pacientes con ese término.");
         }

     } catch (error) {

         console.error("Error al buscar pacientes:", error);
         mostrarMensajeTabla(error.message);

     }

 }

 // =====================================================
 // EVENTOS DE LA INTERFAZ
 // =====================================================

 document.getElementById("newPatientButton")
     .addEventListener("click", abrirFormularioNuevo);

 document.getElementById("closePatientModal")
     .addEventListener("click", cerrarFormulario);

 document.getElementById("cancelPatientButton")
     .addEventListener("click", cerrarFormulario);

 patientForm.addEventListener("submit", guardarPaciente);

 searchPatientButton.addEventListener("click", buscarPacientes);

 // Permite buscar presionando Enter.
 searchPatient.addEventListener("keydown", event => {

     if (event.key === "Enter") {
         event.preventDefault();
         buscarPacientes();
     }

 });

 // Cierra el formulario al pulsar fuera de su contenido.
 patientModal.addEventListener("click", event => {

     if (event.target === patientModal) {
         cerrarFormulario();
     }

 });

 // =====================================================
 // CARGA INICIAL
 // =====================================================

 cargarEstadisticas();
 cargarPacientes();
