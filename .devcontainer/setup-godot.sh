#!/usr/bin/env bash
set -euo pipefail

GODOT_VERSION="4.8-stable"
ZIP_NAME="Godot_v${GODOT_VERSION}_mono_linux_x86_64.zip"
URL="https://github.com/godotengine/godot/releases/download/${GODOT_VERSION}/${ZIP_NAME}"

mkdir -p /opt/godot
curl -fsSL "$URL" -o "/tmp/${ZIP_NAME}"
unzip -q "/tmp/${ZIP_NAME}" -d /opt/godot
mv /opt/godot/Godot_v${GODOT_VERSION}_mono_linux_x86_64 /opt/godot/godot
chmod +x /opt/godot/godot
ln -sf /opt/godot/godot /usr/local/bin/godot
rm -f "/tmp/${ZIP_NAME}"
godot --version