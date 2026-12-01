"""Ayarlar: .env dosyasini ve providers.json listesini okur.

API anahtarlari yalnizca burada, sunucu tarafinda okunur.
Tarayiciya giden bilgilerde (public_info) anahtar ASLA yer almaz.
"""

import json
import os
import re
from dataclasses import dataclass
from pathlib import Path

from dotenv import load_dotenv

ROOT = Path(__file__).resolve().parent.parent
load_dotenv(ROOT / ".env")

PORT = int(os.getenv("PORT", "8000"))
MAX_QUESTION_CHARS = int(os.getenv("MAX_QUESTION_CHARS", "4000"))
DB_PATH = ROOT / "data" / "app.db"
PROVIDERS_FILE = ROOT / "providers.json"

# base_url icindeki {CLOUDFLARE_ACCOUNT_ID} gibi ifadeler
_PLACEHOLDER = re.compile(r"\{([A-Z0-9_]+)\}")


def _env(name: str) -> str:
    return os.getenv(name, "").strip()


@dataclass
class Provider:
    id: str
    name: str
    company: str
    model: str
    base_url: str
    api_key_env: str | None = None
    type: str = "openai_compat"
    paid: bool = False
    enabled: bool = True
    timeout: int = 60

    def required_env(self) -> list[str]:
        """Bu sistemin calismasi icin .env dosyasinda dolu olmasi gereken degiskenler."""
        names = _PLACEHOLDER.findall(self.base_url)
        if self.api_key_env:
            names.append(self.api_key_env)
        return names

    def missing_env(self) -> list[str]:
        return [name for name in self.required_env() if not _env(name)]

    @property
    def api_key(self) -> str:
        return _env(self.api_key_env) if self.api_key_env else ""

    @property
    def resolved_base_url(self) -> str:
        return _PLACEHOLDER.sub(lambda m: _env(m.group(1)), self.base_url)

    def config_status(self) -> tuple[str, str]:
        """Yalnizca ayarlara bakar; gercek baglanti testi ayri yapilir."""
        if not self.enabled:
            return "disabled", "providers.json dosyasinda kapali"
        missing = self.missing_env()
        if missing:
            return "missing_key", "Anahtar tanimli degil (" + ", ".join(missing) + ")"
        if not self.api_key_env:
            return "no_key_needed", "Anahtar gerekmez"
        return "configured", "Anahtar tanimli"

    def public_info(self) -> dict:
        status, status_text = self.config_status()
        return {
            "id": self.id,
            "name": self.name,
            "company": self.company,
            "model": self.model,
            "paid": self.paid,
            "status": status,
            "status_text": status_text,
        }


def load_providers() -> list[Provider]:
    """providers.json dosyasini okuyup Provider listesine cevirir."""
    data = json.loads(PROVIDERS_FILE.read_text(encoding="utf-8"))
    providers = []
    for item in data["providers"]:
        fields = {k: v for k, v in item.items() if k in Provider.__dataclass_fields__}
        providers.append(Provider(**fields))
    return providers
