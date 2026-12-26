import logging

from py_eureka_client import eureka_client, netint_utils

from app.config import Settings

log = logging.getLogger(__name__)


async def register(settings: Settings) -> None:
    try:
        # Comme prefer-ip-address=true côté Spring : un nom de machine ou de conteneur
        # n'est pas forcément résolu par les appelants.
        address = netint_utils.get_first_non_loopback_ip()
        await eureka_client.init_async(
            eureka_server=settings.eureka_url,
            app_name=settings.app_name,
            instance_ip=address,
            instance_host=address,
            instance_port=settings.server_port,
            should_discover=False,
        )
    except Exception:
        # Le service reste utilisable sans le registre.
        log.exception("Enregistrement Eureka impossible")


async def unregister() -> None:
    try:
        await eureka_client.stop_async()
    except Exception:
        log.exception("Désinscription Eureka impossible")
