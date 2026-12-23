#!/bin/bash
cd "$(dirname "$0")"
python3 server.py &
SERVER=$!
sleep 1
flatpak run org.chromium.Chromium --app=http://localhost:8094 --start-fullscreen --user-data-dir="$HOME/.enso-chromium" --autoplay-policy=no-user-gesture-required
kill $SERVER

