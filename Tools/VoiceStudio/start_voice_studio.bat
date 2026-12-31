@echo off
title All of the Lights - VA Voice Studio
cd /d "%~dp0"
echo Starting All of the Lights VA Voice Studio on http://localhost:8765 ...
echo Keep this window open while recording. Press Ctrl+C to stop.
start "" http://localhost:8765
python -m http.server 8765 --bind 127.0.0.1
pause
