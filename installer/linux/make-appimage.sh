#!/usr/bin/env bash
# YA-HISTO - AppImage (un solo file, gira su quasi tutte le distribuzioni Linux con glibc).
# L'AppImage e' in sola lettura: al primo avvio (e a ogni nuova versione) copia il programma in ~/YA-HISTO e lo avvia da li',
# cosi' la cartella data resta accanto al programma come negli altri pacchetti. La copia si aggiorna scaricando il nuovo AppImage
# (file installato-da-pacchetto: niente aggiornamento automatico). (1.3.1, come installer/make-appimage.sh di YA-MS)
# Uso: make-appimage.sh <arch: x86_64|aarch64> <versione> <cartella YA-HISTO estratta> <cartella di uscita>
set -euo pipefail
ARCH="$1"; VERSION="$2"; SRC="$3"; OUT="$4"
QUI="$(cd "$(dirname "$0")" && pwd)"; RADICE="$(cd "$QUI/../.." && pwd)"
A="$(mktemp -d)/YA-HISTO.AppDir"
mkdir -p "$A/opt/YA-HISTO" "$A/usr/share/icons/hicolor/256x256/apps"
cp -R "$SRC/." "$A/opt/YA-HISTO/"
chmod 755 "$A/opt/YA-HISTO/YA-HISTO"
echo "$VERSION" > "$A/opt/YA-HISTO/VERSIONE_PACCHETTO"
touch "$A/opt/YA-HISTO/installato-da-pacchetto"
cp "$RADICE/assets/ya-histo-256.png" "$A/ya-histo.png"
cp "$RADICE/assets/ya-histo-256.png" "$A/usr/share/icons/hicolor/256x256/apps/ya-histo.png"
cat > "$A/ya-histo.desktop" <<'EOF'
[Desktop Entry]
Type=Application
Name=YA-HISTO
Comment=QSO counter and ADIF statistics (IC8TEM)
Exec=AppRun
Icon=ya-histo
Terminal=false
Categories=HamRadio;Utility;
EOF
cat > "$A/AppRun" <<'EOF'
#!/bin/sh
# YA-HISTO: copia il programma in ~/YA-HISTO (solo la prima volta o con una versione nuova) e lo avvia.
HERE="$(dirname "$(readlink -f "$0")")"
DEST="$HOME/YA-HISTO"
NEW="$(cat "$HERE/opt/YA-HISTO/VERSIONE_PACCHETTO" 2>/dev/null)"
OLD="$(cat "$DEST/VERSIONE_PACCHETTO" 2>/dev/null)"
if [ ! -x "$DEST/YA-HISTO" ] || [ "$NEW" != "$OLD" ]; then
  mkdir -p "$DEST"
  cp -R "$HERE/opt/YA-HISTO/." "$DEST/"
  chmod +x "$DEST/YA-HISTO"
fi
cd "$DEST" && exec "$DEST/YA-HISTO" "$@"
EOF
chmod 755 "$A/AppRun"
T="$(mktemp -d)"
curl -fsSL -o "$T/appimagetool" "https://github.com/AppImage/appimagetool/releases/download/continuous/appimagetool-$(uname -m).AppImage"
chmod +x "$T/appimagetool"
mkdir -p "$OUT"
ARCH=$ARCH "$T/appimagetool" --appimage-extract-and-run "$A" "$OUT/YA-HISTO-${VERSION}-${ARCH}.AppImage"
ls -la "$OUT/YA-HISTO-${VERSION}-${ARCH}.AppImage"
