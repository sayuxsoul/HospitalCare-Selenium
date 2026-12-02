
// Elementos del formulario de inicio de sesión.
const loginForm = document.getElementById("loginForm");
const usernameInput = document.getElementById("username");
const passwordInput = document.getElementById("password");
const loginMessage = document.getElementById("loginMessage");

// Dirección de nuestra API de Clínica Multiespecialidad.
const API_URL = "https://localhost:7058/api/Auth/login";

// Crea los espacios donde se mostrarán los errores de validación.
function createErrorMessage(input, id) {
    let message = document.getElementById(id);

    if (!message) {
        message = document.createElement("small");
        message.id = id;
        message.style.color = "#dc3545";
        message.style.display = "block";
        message.style.marginTop = "6px";
        message.style.fontSize = "12px";

        input.insertAdjacentElement("afterend", message);
    }

    return message;
}

// Elementos para mostrar los errores de cada campo.
const usernameError = createErrorMessage(usernameInput, "usernameError");
const passwordError = createErrorMessage(passwordInput, "passwordError");

// Valida el nombre de usuario mientras se escribe.
usernameInput.addEventListener("input", () => {
    if (usernameInput.value.trim().length < 3) {
        usernameError.textContent =
            "El usuario debe tener al menos 3 caracteres.";
    } else {
        usernameError.textContent = "";
    }
});

// Valida la contraseña mientras se escribe.
passwordInput.addEventListener("input", () => {
    if (passwordInput.value.length < 8) {
        passwordError.textContent =
            "La contraseña debe tener al menos 8 caracteres.";
    } else {
        passwordError.textContent = "";
    }
});

// Procesa el inicio de sesión y consulta la API.
loginForm.addEventListener("submit", async (event) => {
    event.preventDefault();

    const username = usernameInput.value.trim();
    const password = passwordInput.value;

    // Comprueba que ambos campos cumplan las reglas mínimas.
    usernameError.textContent = username.length < 3
        ? "El usuario debe tener al menos 3 caracteres."
        : "";

    passwordError.textContent = password.length < 8
        ? "La contraseña debe tener al menos 8 caracteres."
        : "";

    if (username.length < 3 || password.length < 8) {
        loginMessage.textContent = "Revisa los datos ingresados.";
        loginMessage.style.color = "#dc3545";
        return;
    }

    // Informa que se están verificando las credenciales.
    loginMessage.textContent = "Verificando credenciales...";
    loginMessage.style.color = "#147d55";

    const submitButton = loginForm.querySelector("button");

    submitButton.disabled = true;
    submitButton.textContent = "Iniciando sesión...";

    try {
        // Envía las credenciales con los nombres que espera la API.
        const response = await fetch(API_URL, {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                nombreUsuario: username,
                contrasena: password
            })
        });

        // Recupera la respuesta de la API.
        const data = await response.json();

        // Comprueba si las credenciales fueron rechazadas.
        if (!response.ok) {
            throw new Error(
                data.mensaje ||
                data.message ||
                "Usuario o contraseña incorrectos."
            );
        }

        // Recupera el token JWT generado por la API.
        const token = data.token || data.Token;

        if (!token) {
            throw new Error(
                "La API no devolvió un token de autenticación."
            );
        }

        // Guarda el token durante la sesión del navegador.
        sessionStorage.setItem("token", token);

        // Muestra el mensaje de inicio de sesión exitoso.
        loginMessage.textContent = "¡Inicio de sesión exitoso!";
        loginMessage.style.color = "#147d55";

        // Redirige al panel principal.
        setTimeout(() => {
            window.location.href = "index.html";
        }, 800);

    } catch (error) {
        // Muestra cualquier error ocurrido durante el proceso.
        loginMessage.textContent = error.message;
        loginMessage.style.color = "#dc3545";

    } finally {
        // Reactiva el botón después de finalizar la solicitud.
        submitButton.disabled = false;
        submitButton.textContent = "Iniciar sesión";
    }
});
