
import os

from selenium.webdriver.common.by import By
from selenium.webdriver.support.ui import WebDriverWait
from selenium.webdriver.support import expected_conditions as EC


# URL of the login page.
LOGIN_URL = "http://127.0.0.1:5500/login.html"


def test_login_page_loads(driver):
    """Verify that the login page loads correctly."""
    driver.get(LOGIN_URL)

    assert "Iniciar sesión" in driver.title
    assert driver.find_element(By.ID, "loginForm").is_displayed()


def test_login_with_empty_fields(driver):
    """Verify that empty fields are rejected."""
    driver.get(LOGIN_URL)

    driver.find_element(By.ID, "loginForm").submit()

    username = driver.find_element(By.ID, "username")
    password = driver.find_element(By.ID, "password")

    assert username.get_attribute("required") is not None
    assert password.get_attribute("required") is not None


def test_login_with_short_credentials(driver):
    """Verify that credentials below the minimum length are rejected."""
    driver.get(LOGIN_URL)

    driver.find_element(By.ID, "username").send_keys("ab")
    driver.find_element(By.ID, "password").send_keys("12345")

    driver.find_element(By.ID, "loginForm").find_element(
        By.TAG_NAME, "button"
    ).click()

    message = WebDriverWait(driver, 5).until(
        EC.visibility_of_element_located((By.ID, "loginMessage"))
    )

    assert "Revisa los datos ingresados" in message.text


def test_login_with_invalid_credentials(driver):
    """Verify that incorrect credentials are rejected."""
    driver.get(LOGIN_URL)

    driver.find_element(By.ID, "username").send_keys("usuario_incorrecto")
    driver.find_element(By.ID, "password").send_keys("clave_incorrecta123")

    driver.find_element(By.TAG_NAME, "button").click()

    # Wait for the error message to appear.
    message = WebDriverWait(driver, 15).until(
        EC.visibility_of_element_located((By.ID, "loginMessage"))
    )

    # Verify that the error is displayed and login does not succeed.
    assert message.text.strip() != ""
    assert "login.html" in driver.current_url


def test_login_with_valid_credentials(driver):
    """Verify that an administrator can log in successfully."""

    # Retrieve the password from the environment.
    password = os.environ.get("HOSPITALCARE_PASSWORD")

    if not password:
        raise RuntimeError("HOSPITALCARE_PASSWORD is not configured.")

    driver.get(LOGIN_URL)

    driver.find_element(By.ID, "username").send_keys("admin")
    driver.find_element(By.ID, "password").send_keys(password)

    driver.find_element(By.ID, "loginForm").submit()

    # Wait until the application redirects to the home page.
    WebDriverWait(driver, 20).until(
        EC.url_contains("index.html")
    )

    assert "index.html" in driver.current_url
