#!/bin/sh
# YA-HISTO - installazione per Linux dal tar.gz nella cartella personale ~/YA-HISTO (programma e cartella data insieme),
# con la voce nel menu delle applicazioni. Il tar.gz si puo' anche usare senza installare: ./YA-HISTO dalla cartella estratta.
# (1.3.1, come installer/linux-install.sh di YA-MS)
set -e
SRC="$(cd "$(dirname "$0")" && pwd)"
DEST="$HOME/YA-HISTO"
echo "Installo YA-HISTO in $DEST"
mkdir -p "$DEST"
# copia tutto; i file creati dal programma (data/config.ini, registri) restano
cp -R "$SRC/." "$DEST/"
rm -f "$DEST/installa.sh"
chmod +x "$DEST/YA-HISTO"
mkdir -p "$HOME/.local/share/applications" "$HOME/.local/share/icons/hicolor/256x256/apps"
cp "$DEST/ya-histo.png" "$HOME/.local/share/icons/hicolor/256x256/apps/ya-histo.png"
cat > "$HOME/.local/share/applications/ya-histo.desktop" <<DESK
[Desktop Entry]
Type=Application
Name=YA-HISTO
Comment=QSO counter and ADIF statistics (IC8TEM)
Comment[it]=Contatore QSO e statistiche ADIF (IC8TEM)
Exec="$DEST/YA-HISTO"
Path=$DEST
Icon=ya-histo
Terminal=false
Categories=HamRadio;Utility;
DESK
command -v update-desktop-database >/dev/null 2>&1 && update-desktop-database "$HOME/.local/share/applications" || true
echo "Fatto. Avvia YA-HISTO dal menu delle applicazioni oppure con: $DEST/YA-HISTO"
