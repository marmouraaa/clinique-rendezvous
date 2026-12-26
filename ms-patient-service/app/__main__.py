"""Point d'entrée : python -m app."""
import uvicorn

from app import config_server
from app.config import Settings

config_server.load(Settings.app_name)

# 0.0.0.0 : le service doit être joignable à l'adresse qu'il déclare à Eureka.
uvicorn.run("app.main:app", host="0.0.0.0", port=Settings().server_port)
