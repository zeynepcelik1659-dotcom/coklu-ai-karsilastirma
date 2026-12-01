#!/usr/bin/env bash
# macOS / Linux baslatma
cd "$(dirname "$0")"
if ! .venv/bin/python -c "import fastapi, uvicorn, httpx, dotenv" >/dev/null 2>&1; then
    echo "Uygulama bu bilgisayarda henuz kurulmamis veya kurulum bozuk. Once ./kurulum.sh calistirin."
    exit 1
fi
.venv/bin/python run.py "$@"
