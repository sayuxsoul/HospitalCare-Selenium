
from selenium import webdriver
from selenium.webdriver.edge.options import Options
from selenium.webdriver.support.ui import WebDriverWait
from getpass import getpass


# Configura y crea el navegador Microsoft Edge.
def crear_navegador():
    options = Options()
    options.add_argument("--start-maximized")
    options.accept_insecure_certs = True

    return webdriver.Edge(options=options)


def test_swagger_abre_correctamente():
    # Comprueba que la documentación Swagger abra correctamente.
    driver = crear_navegador()

    try:
        driver.get("https://localhost:7058/swagger")

        wait = WebDriverWait(driver, 15)
        wait.until(
            lambda navegador: navegador.title != ""
        )

        assert "swagger" in driver.current_url.lower()
        assert "Swagger UI" in driver.title

    finally:
        driver.quit()


def test_pacientes_rechaza_acceso_sin_token():
    # Comprueba que la API rechace peticiones sin autenticación.
    driver = crear_navegador()

    try:
        driver.get("https://localhost:7058/swagger")

        wait = WebDriverWait(driver, 15)
        wait.until(
            lambda navegador: navegador.execute_script(
                "return document.readyState"
            ) == "complete"
        )

        # Realiza una petición sin enviar el token JWT.
        resultado = driver.execute_async_script("""
            const finalizar = arguments[arguments.length - 1];

            fetch('/api/Pacientes?page=1&pageSize=10')
                .then(respuesta => finalizar({
                    status: respuesta.status
                }))
                .catch(error => finalizar({
                    error: error.message
                }));
        """)

        assert "error" not in resultado, resultado
        assert resultado["status"] == 401, resultado

    finally:
        driver.quit()


def test_administrador_consulta_pacientes_con_token():
    # Credenciales del administrador.
    usuario = "admin"
    contrasena = getpass("Introduce la contraseña del administrador: ")

    driver = crear_navegador()

    try:
        # Abre Swagger para comunicarse con la API.
        driver.get("https://localhost:7058/swagger")

        wait = WebDriverWait(driver, 15)
        wait.until(
            lambda navegador: navegador.execute_script(
                "return document.readyState"
            ) == "complete"
        )

        # Inicia sesión y utiliza el JWT para consultar pacientes.
        resultado = driver.execute_async_script("""
            const usuario = arguments[0];
            const contrasena = arguments[1];
            const finalizar = arguments[arguments.length - 1];

            async function ejecutarPrueba() {
                try {
                    // Solicita el inicio de sesión.
                    const login = await fetch('/api/Auth/login', {
                        method: 'POST',
                        headers: {
                            'Content-Type': 'application/json'
                        },
                        body: JSON.stringify({
                            nombreUsuario: usuario,
                            contrasena: contrasena
                        })
                    });

                    const datosLogin = await login.json();

                    if (!login.ok || !datosLogin.token) {
                        finalizar({
                            loginStatus: login.status,
                            error: 'No se pudo iniciar sesión.'
                        });
                        return;
                    }

                    // Consulta los pacientes utilizando el JWT recibido.
                    const pacientes = await fetch(
                        '/api/Pacientes?page=1&pageSize=10',
                        {
                            method: 'GET',
                            headers: {
                                'Authorization': 'Bearer ' + datosLogin.token,
                                'Accept': 'application/json'
                            }
                        }
                    );

                    finalizar({
                        loginStatus: login.status,
                        pacientesStatus: pacientes.status
                    });

                } catch (error) {
                    finalizar({
                        error: error.message
                    });
                }
            }

            ejecutarPrueba();
        """, usuario, contrasena)

        # Comprueba que no existan errores de conexión.
        assert "error" not in resultado, resultado

        # Comprueba que el inicio de sesión haya sido exitoso.
        assert resultado["loginStatus"] == 200, resultado

        # Comprueba que el administrador pueda consultar pacientes.
        assert resultado["pacientesStatus"] == 200, resultado

    finally:
        driver.quit()
