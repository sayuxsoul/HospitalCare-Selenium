
import os
import time

from selenium.webdriver.common.by import By
from selenium.webdriver.support.ui import WebDriverWait
from selenium.webdriver.support import expected_conditions as EC


# Frontend URLs.
LOGIN_URL = "http://127.0.0.1:5500/login.html"
PATIENTS_URL = "http://127.0.0.1:5500/pacientes.html"

# Generate unique information for the registration test.
TEST_ID = str(time.time_ns())[-8:]
TEST_PATIENT_NAME = f"Selenium{TEST_ID}"
TEST_PATIENT_ID = "999" + TEST_ID


def login(driver):
    """Log in using the administrator account."""
    password = os.environ.get("HOSPITALCARE_PASSWORD")

    if not password:
        raise RuntimeError("HOSPITALCARE_PASSWORD is not configured.")

    driver.get(LOGIN_URL)
    driver.find_element(By.ID, "username").send_keys("admin")
    driver.find_element(By.ID, "password").send_keys(password)
    driver.find_element(By.ID, "loginForm").submit()

    WebDriverWait(driver, 20).until(
        EC.url_contains("index.html")
    )


def open_patients_module(driver):
    """Log in and open the patients module."""
    login(driver)
    driver.get(PATIENTS_URL)

    WebDriverWait(driver, 20).until(
        EC.presence_of_element_located((By.ID, "patientsTableBody"))
    )


def search_patient(driver, patient_name):
    """Search for a specific patient."""
    search = driver.find_element(By.ID, "searchPatient")
    search.clear()
    search.send_keys(patient_name)

    driver.find_element(By.ID, "searchPatientButton").click()

    WebDriverWait(driver, 15).until(
        EC.text_to_be_present_in_element(
            (By.ID, "patientsTableBody"),
            patient_name
        )
    )


def close_notification(driver):
    """Close the success notification when it appears."""
    button = WebDriverWait(driver, 15).until(
        EC.element_to_be_clickable(
            (By.CSS_SELECTOR, ".hc-notification-button")
        )
    )
    button.click()


def create_patient(driver):
    """Create a unique patient for an independent test."""
    unique_id = str(time.time_ns())[-8:]

    patient_name = f"Selenium{unique_id}"
    patient_id = "999" + unique_id

    open_patients_module(driver)

    driver.find_element(By.ID, "newPatientButton").click()

    driver.find_element(By.ID, "cedula").send_keys(patient_id)
    driver.find_element(By.ID, "nombres").send_keys(patient_name)
    driver.find_element(By.ID, "apellidos").send_keys(
        "Prueba Automatizada"
    )
    driver.find_element(By.ID, "telefono").send_keys("8095550199")

    driver.find_element(By.ID, "savePatientButton").click()

    WebDriverWait(driver, 20).until(
        EC.text_to_be_present_in_element(
            (By.ID, "patientsTableBody"),
            patient_name
        )
    )

    close_notification(driver)

    return patient_name


def test_patients_page_loads(driver):
    """Verify that the patients module loads correctly."""
    open_patients_module(driver)

    assert "Pacientes" in driver.title
    assert driver.find_element(
        By.ID, "patientsTableBody"
    ).is_displayed()


def test_open_new_patient_form(driver):
    """Verify that the new patient form opens."""
    open_patients_module(driver)

    driver.find_element(By.ID, "newPatientButton").click()

    assert driver.find_element(
        By.ID, "patientModal"
    ).is_displayed()


def test_patient_form_required_fields(driver):
    """Verify that required patient fields are configured."""
    open_patients_module(driver)

    driver.find_element(By.ID, "newPatientButton").click()

    required_fields = [
        "cedula",
        "nombres",
        "apellidos",
        "telefono"
    ]

    for field_id in required_fields:
        field = driver.find_element(By.ID, field_id)
        assert field.get_attribute("required") is not None


def test_patient_search(driver):
    """Verify that the patient search field accepts a search."""
    open_patients_module(driver)

    search = driver.find_element(By.ID, "searchPatient")
    search.send_keys("Juan")

    driver.find_element(By.ID, "searchPatientButton").click()

    WebDriverWait(driver, 10).until(
        lambda d: d.find_element(
            By.ID, "patientsTableBody"
        ).text != "Cargando pacientes..."
    )

    assert search.get_attribute("value") == "Juan"


def test_register_new_patient(driver):
    """Verify that a new patient can be registered successfully."""
    open_patients_module(driver)

    driver.find_element(By.ID, "newPatientButton").click()

    driver.find_element(By.ID, "cedula").send_keys(TEST_PATIENT_ID)
    driver.find_element(By.ID, "nombres").send_keys(TEST_PATIENT_NAME)
    driver.find_element(By.ID, "apellidos").send_keys(
        "Prueba Automatizada"
    )
    driver.find_element(By.ID, "telefono").send_keys("8095550199")

    driver.find_element(By.ID, "savePatientButton").click()

    WebDriverWait(driver, 20).until(
        EC.text_to_be_present_in_element(
            (By.ID, "patientsTableBody"),
            TEST_PATIENT_NAME
        )
    )

    assert TEST_PATIENT_NAME in driver.find_element(
        By.ID, "patientsTableBody"
    ).text


def test_edit_patient(driver):
    """Verify that an independently created patient can be edited."""
    patient_name = create_patient(driver)
    edited_name = f"Editado{patient_name}"

    search_patient(driver, patient_name)

    patient_row = driver.find_element(
        By.XPATH,
        f"//tr[contains(., '{patient_name}')]"
    )

    patient_row.find_element(
        By.CSS_SELECTOR,
        ".patient-edit-button"
    ).click()

    WebDriverWait(driver, 15).until(
        EC.visibility_of_element_located((By.ID, "patientModal"))
    )

    name_field = driver.find_element(By.ID, "nombres")
    name_field.clear()
    name_field.send_keys(edited_name)

    driver.find_element(By.ID, "savePatientButton").click()

    WebDriverWait(driver, 20).until(
        EC.text_to_be_present_in_element(
            (By.ID, "patientsTableBody"),
            edited_name
        )
    )

    close_notification(driver)

    assert edited_name in driver.find_element(
        By.ID, "patientsTableBody"
    ).text


def test_deactivate_patient(driver):
    """Verify that an independently created patient can be deactivated."""
    patient_name = create_patient(driver)

    search_patient(driver, patient_name)

    patient_row = driver.find_element(
        By.XPATH,
        f"//tr[contains(., '{patient_name}')]"
    )

    patient_row.find_element(
        By.CSS_SELECTOR,
        ".patient-delete-button"
    ).click()

    confirm_button = WebDriverWait(driver, 10).until(
        EC.element_to_be_clickable(
            (By.XPATH, "//button[contains(text(), 'Confirmar')]")
        )
    )
    confirm_button.click()

    WebDriverWait(driver, 15).until(
        EC.visibility_of_element_located(
            (By.CLASS_NAME, "hc-notification-box")
        )
    )

    close_notification(driver)

    patient_row = WebDriverWait(driver, 15).until(
        EC.visibility_of_element_located(
            (By.XPATH, f"//tr[contains(., '{patient_name}')]")
        )
    )

    activate_button = patient_row.find_element(
        By.XPATH,
        ".//button[contains(text(), 'Activar')]"
    )

    assert activate_button.is_displayed()
