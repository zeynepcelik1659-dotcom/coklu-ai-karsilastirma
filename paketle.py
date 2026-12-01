"""Hocaya / baska bir bilgisayara verilecek temiz teslim paketini (zip) olusturur.

Pakete GIRMEYENLER: .venv (her bilgisayarda yeniden kurulur), data, logs,
gecici dosyalar ve - aksi istenmedikce - .env (API anahtarlari).

Kullanim:
  .venv\\Scripts\\python paketle.py                 anahtarsiz paket (GitHub'a da konabilir)
  .venv\\Scripts\\python paketle.py --anahtarlarla  .env de eklenir; YALNIZCA hocaya ozel teslim icin
"""

import datetime
import sys
import zipfile
from pathlib import Path

from app import config

ROOT = Path(__file__).resolve().parent
EXCLUDED_DIRS = {".venv", "data", "logs", "teslim", "__pycache__", ".pytest_cache", ".claude", ".vscode", ".idea"}
FOLDER_IN_ZIP = "coklu-ai"
APP_SETTINGS = {"PORT", "MAX_QUESTION_CHARS", "SUMMARY_PROVIDERS"}


def clean_env() -> tuple[str, list[str], list[str]]:
    """.env'den yalnizca uygulamanin kullandigi ve dolu olan degiskenleri alir.

    Kullanilmayan anahtarlar (or. artik gerekmeyen bir servisin anahtari) pakete girmez.
    """
    used = set(APP_SETTINGS)
    for provider in config.load_providers():
        used.update(provider.required_env())
    kept, dropped, out = [], [], []
    for line in (ROOT / ".env").read_text(encoding="utf-8").splitlines():
        if "=" not in line or line.lstrip().startswith("#"):
            continue
        name, value = line.split("=", 1)
        name, value = name.strip(), value.strip()
        if name in used and value:
            out.append(f"{name}={value}")
            kept.append(name)
        elif value:
            dropped.append(name)
    return "\n".join(out) + "\n", kept, dropped


def main() -> None:
    with_keys = "--anahtarlarla" in sys.argv
    if with_keys and not (ROOT / ".env").exists():
        print("[HATA] .env dosyasi yok. Once kurulum.bat calistirip anahtarlari yazin.")
        sys.exit(1)

    out_dir = ROOT / "teslim"
    out_dir.mkdir(exist_ok=True)
    stamp = datetime.datetime.now().strftime("%Y%m%d-%H%M")
    out = out_dir / f"CokluAI_teslim_{stamp}{'_ANAHTARLI' if with_keys else ''}.zip"

    count = 0
    kept, dropped = [], []
    with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as archive:
        for path in sorted(ROOT.rglob("*")):
            rel = path.relative_to(ROOT)
            if path.is_dir() or any(part in EXCLUDED_DIRS for part in rel.parts):
                continue
            if rel.suffix == ".pyc" or rel.name == ".env":
                continue
            archive.write(path, Path(FOLDER_IN_ZIP) / rel)
            count += 1
        if with_keys:
            env_text, kept, dropped = clean_env()
            archive.writestr(f"{FOLDER_IN_ZIP}/.env", env_text)
            count += 1

    print(f"\nTeslim paketi olusturuldu ({count} dosya):\n  {out}\n")
    if with_keys:
        print("Pakete konan ayarlar : " + ", ".join(kept))
        if dropped:
            print("Kullanilmadigi icin pakete KONMAYANLAR: " + ", ".join(dropped))
        print()
    print("Karsi bilgisayarda: zip'i kisa bir yola cikarin (or. C:\\Projeler), sonra")
    print("coklu-ai klasorundeki kurulum.bat ve baslat.bat dosyalarini calistirin.")
    if with_keys:
        print("\n[DIKKAT] Bu paket API anahtarlarinizi iceriyor. GitHub'a veya herkese acik bir yere")
        print("yuklemeyin; yalnizca hocaya ozel olarak verin. Degerlendirme bitince anahtarlari yenileyin.")
    else:
        print("\nBu pakette API anahtari yok. Karsi tarafta .env dosyasina anahtar yazilmalidir")
        print("(Word dokumani, Bolum 7 ve 11).")


if __name__ == "__main__":
    main()
