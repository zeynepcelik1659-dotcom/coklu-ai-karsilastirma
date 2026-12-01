#!/usr/bin/env bash
# macOS / Linux baslatma
cd "$(dirname "$0")"
if [ ! -x .venv/bin/python ]; then
    echo "Once ./kurulum.sh calistirin."
    exit 1
fi
.venv/bin/python run.py "$@"
