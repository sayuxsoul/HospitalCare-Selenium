
import pytest
from pathlib import Path
from datetime import datetime

from selenium import webdriver
from selenium.webdriver.chrome.options import Options


# Directory where screenshots from automated tests will be saved.
SCREENSHOTS_DIR = Path(__file__).parent / "reports" / "screenshots"


@pytest.fixture
def driver(request):
    """Create a Chrome browser for each test and save a screenshot afterward."""

    SCREENSHOTS_DIR.mkdir(parents=True, exist_ok=True)

    chrome_options = Options()
    chrome_options.add_argument("--start-maximized")

    browser = webdriver.Chrome(options=chrome_options)

    yield browser

    # Generate a unique filename using the test name and execution time.
    timestamp = datetime.now().strftime("%Y%m%d_%H%M%S")
    test_name = request.node.name.replace("/", "_").replace("\\", "_")

    screenshot_path = SCREENSHOTS_DIR / f"{test_name}_{timestamp}.png"

    # Save the screenshot before closing the browser.
    browser.save_screenshot(str(screenshot_path))

    browser.quit()
