#!/bin/bash
# YA-HISTO - immagine .dmg per macOS da un pacchetto zip gia' compilato (chiamato da .github/workflows/build.yml, su macOS).
# Uso: dmg.sh <cartella YA-HISTO estratta> <versione> <nome: mac-apple-silicon|mac-intel> <cartella di uscita>
# 1.3.1 (elenco di YA-MS): oltre al .dmg, YA-HISTO-<versione>-<nome>-app.zip con la stessa cartella YA-HISTO (YA-HISTO.app + data)
# da estrarre dove si vuole.
# Dentro il .dmg c'e' la cartella "YA-HISTO" (da trascinare in Applicazioni) con YA-HISTO.app e, accanto, data/ e i documenti:
# le impostazioni restano accanto al programma come negli zip (niente Library/Application Support, scelta di IC8TEM);
# il programma trova data/ accanto a YA-HISTO.app (src/UI/AppPaths.cs). Firma ad hoc (nessun certificato Apple):
# la prima volta si apre con tasto destro > Apri.
set -e
SRC="$1"; VER="$2"; NOME="$3"; OUT="$4"
QUI="$(cd "$(dirname "$0")" && pwd)"; RADICE="$(cd "$QUI/../.." && pwd)"
W=$(mktemp -d); C="$W/YA-HISTO"; A="$C/YA-HISTO.app/Contents"
mkdir -p "$A/MacOS" "$A/Resources"
# eseguibile e librerie dentro il pacchetto .app, dati e documenti accanto
cp -a "$SRC/YA-HISTO" "$A/MacOS/"; cp -a "$SRC/lib" "$A/MacOS/" 2>/dev/null || true
for f in "$SRC"/*; do b=$(basename "$f"); case "$b" in YA-HISTO|lib) ;; *) cp -a "$f" "$C/";; esac; done
touch "$C/installato-da-pacchetto"
# icona .icns dal PNG 1024
I="$(mktemp -d)/ya-histo.iconset"; mkdir -p "$I"   # 1.10.3: fuori da $W, prima finiva dentro il .dmg (prove-mac del 03/12/2026)
for s in 16 32 128 256 512; do
  sips -z $s $s "$RADICE/assets/ya-histo-1024.png" --out "$I/icon_${s}x${s}.png" >/dev/null
  d=$((s*2)); sips -z $d $d "$RADICE/assets/ya-histo-1024.png" --out "$I/icon_${s}x${s}@2x.png" >/dev/null
done
iconutil -c icns "$I" -o "$A/Resources/ya-histo.icns"
cat > "$A/Info.plist" <<EOP
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleName</key><string>YA-HISTO</string>
<key>CFBundleDisplayName</key><string>YA-HISTO</string>
<key>CFBundleIdentifier</key><string>com.github.ic8tem.ya-histo</string>
<key>CFBundleVersion</key><string>$VER</string>
<key>CFBundleShortVersionString</key><string>$VER</string>
<key>CFBundleExecutable</key><string>YA-HISTO</string>
<key>CFBundleIconFile</key><string>ya-histo</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>NSHighResolutionCapable</key><true/>
<key>LSMinimumSystemVersion</key><string>10.15</string>
<key>NSLocalNetworkUsageDescription</key><string>YA-HISTO can read QSOs from WSJT-X on your local network (UDP).</string>
</dict></plist>
EOP
chmod +x "$A/MacOS/YA-HISTO"
codesign --force --deep -s - "$C/YA-HISTO.app"
ln -s /Applications "$W/Applicazioni - Applications"
cat > "$W/LEGGIMI - README.txt" <<EOT
YA-HISTO $VER

IT: trascina la cartella YA-HISTO in Applicazioni. Al primo avvio: tasto destro su YA-HISTO.app > Apri > Apri
(il programma non e' firmato da Apple). Le impostazioni restano nella cartella YA-HISTO/data.

EN: drag the YA-HISTO folder to Applications. First launch: right-click YA-HISTO.app > Open > Open
(the app is not signed by Apple). Settings stay in the YA-HISTO/data folder.
EOT
mkdir -p "$OUT"
hdiutil create -volname "YA-HISTO $VER" -srcfolder "$W" -ov -format UDZO "$OUT/YA-HISTO-$VER-$NOME.dmg"
(cd "$W" && ditto -c -k --keepParent "YA-HISTO" "$OUT/YA-HISTO-$VER-$NOME-app.zip")
ls -l "$OUT"
