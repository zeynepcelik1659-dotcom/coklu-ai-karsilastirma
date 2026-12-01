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

ROOT = Path(__file__).resolve().parent
EXCLUDED_DIRS = {".venv", "data", "logs", "teslim", "__pycache__", ".pytest_cache", ".claude", ".vscode", ".idea"}
FOLDER_IN_ZIP = "coklu-ai"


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
    with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as archive:
        for path in sorted(ROOT.rglob("*")):
            rel = path.relative_to(ROOT)
            if path.is_dir() or any(part in EXCLUDED_DIRS for part in rel.parts):
                continue
            if rel.suffix == ".pyc" or (rel.name == ".env" and not with_keys):
                continue
            archive.write(path, Path(FOLDER_IN_ZIP) / rel)
            count += 1

    print(f"\nTeslim paketi olusturuldu ({count} dosya):\n  {out}\n")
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
