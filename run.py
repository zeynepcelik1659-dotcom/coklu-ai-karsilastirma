"""Uygulamayi baslatir ve tarayiciyi acar.

Kullanim:  python run.py            (tarayici otomatik acilir)
           python run.py --no-browser
"""

import socket
import sys
import threading
import webbrowser

import uvicorn

from app import config


def find_free_port(start: int, attempts: int = 10) -> int | None:
    """Istenen port doluysa (baska bir program kullaniyorsa) sonraki bos portu bulur."""
    for port in range(start, start + attempts):
        with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as sock:
            try:
                sock.bind(("127.0.0.1", port))
                return port
            except OSError:
                continue
    return None


def main() -> None:
    port = find_free_port(config.PORT)
    if port is None:
        print(f"[HATA] {config.PORT}-{config.PORT + 9} arasindaki portlarin hepsi dolu. "
              f".env dosyasinda PORT degerini degistirin.")
        sys.exit(1)
    if port != config.PORT:
        print(f"\n{config.PORT} portu baska bir program tarafindan kullaniliyor; {port} portu kullanilacak.")

    url = f"http://127.0.0.1:{port}"
    print(f"\nUygulama baslatiliyor: {url}")
    print("Durdurmak icin bu pencerede Ctrl+C tuslarina basin.\n")
    if "--no-browser" not in sys.argv:
        threading.Timer(1.5, webbrowser.open, args=(url,)).start()
    uvicorn.run("app.main:app", host="127.0.0.1", port=port)


if __name__ == "__main__":
    main()
