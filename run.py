"""Uygulamayi baslatir ve tarayiciyi acar.

Kullanim:  python run.py            (tarayici otomatik acilir)
           python run.py --no-browser
"""

import sys
import threading
import webbrowser

import uvicorn

from app import config


def main() -> None:
    url = f"http://127.0.0.1:{config.PORT}"
    print(f"\nUygulama baslatiliyor: {url}")
    print("Durdurmak icin bu pencerede Ctrl+C tuslarina basin.\n")
    if "--no-browser" not in sys.argv:
        threading.Timer(1.5, webbrowser.open, args=(url,)).start()
    uvicorn.run("app.main:app", host="127.0.0.1", port=config.PORT)


if __name__ == "__main__":
    main()
