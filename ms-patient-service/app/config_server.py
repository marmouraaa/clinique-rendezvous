"""Lecture du Spring Cloud Config Server (facultative)."""
import json
import logging
import os
import time
import urllib.request

log = logging.getLogger(__name__)


def load(app_name: str, attempts: int = 10, delay: float = 3.0) -> None:
    """Ajoute les propriétés distantes à l'environnement si CONFIG_SERVER_URL est défini.

    Une variable déjà définie reste prioritaire.
    """
    url = os.getenv("CONFIG_SERVER_URL")
    if not url:
        return

    address = f"{url.rstrip('/')}/{app_name}/default"
    for attempt in range(1, attempts + 1):
        try:
            with urllib.request.urlopen(address, timeout=5) as response:
                sources = json.load(response)["propertySources"]
            break
        except OSError as error:
            if attempt == attempts:
                raise
            log.warning("Config Server indisponible (%s), essai %d/%d", error, attempt, attempts)
            time.sleep(delay)

    values: dict[str, str] = {}
    # La première source est la plus prioritaire : on l'applique en dernier.
    for source in reversed(sources):
        values.update({key: str(value) for key, value in source["source"].items()})
    for key, value in values.items():
        os.environ.setdefault(key, value)
