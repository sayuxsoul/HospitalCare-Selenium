
from selenium import webdriver
from selenium.webdriver.edge.options import Options
from selenium.webdriver.support.ui import WebDriverWait
from getpass import getpass


def test_login_administrador_genera_token():

    # Usuario administrador de la clínica.
    usuario = "admin"

    # Solicita la contraseña sin mostrarla en pantalla.
    contrasena = getpass("Introduce la contraseña del administrador: ")

    # Configura Microsoft Edge.
    options = Options()
    options.add_argument("--start-maximized")
    options.accept_insecure_certs = True

    driver = webdriver.Edge(options=options)

    try:
        # Abre Swagger para acceder a la API.
        driver.get("https://localhost:7058/swagger")

        # Espera a que Swagger termine de cargar.
        wait = WebDriverWait(driver, 15)

        wait.until(
            lambda navegador: navegador.execute_script(
                "return document.readyState"
            ) == "complete"
        )

        # Envía las credenciales al endpoint de autenticación.
        resultado = driver.execute_async_script("""
            const usuario = arguments[0];
            const contrasena = arguments[1];
            const finalizar = arguments[arguments.length - 1];

            fetch('/api/Auth/login', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    nombreUsuario: usuario,
                    contrasena: contrasena
                })
            })
            .then(async respuesta => {
                const datos = await respuesta.json();

                finalizar({
                    status: respuesta.status,
                    datos: datos
                });
            })
            .catch(error => {
                finalizar({
                    error: error.message
                });
            });
        """, usuario, contrasena)

        # Comprueba que no haya ocurrido un error de conexión.
        assert "error" not in resultado, resultado

        # Comprueba que las credenciales sean correctas.
        assert resultado["status"] == 200, resultado

        # Comprueba que la API haya generado un token JWT.
        assert resultado["datos"]["token"]

        # Comprueba el nombre del usuario autenticado.
        assert resultado["datos"]["nombreUsuario"] == usuario

        # Comprueba que el usuario tenga el rol de administrador.
        assert resultado["datos"]["rol"] == "Administrador"

    finally:
        # Cierra el navegador al terminar la prueba.
        driver.quit()
