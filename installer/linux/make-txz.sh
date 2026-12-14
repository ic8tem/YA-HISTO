#!/usr/bin/env bash
# YA-HISTO - pacchetto Slackware (.txz), ricavato dal .deb della stessa architettura: stessi file (/opt/YA-HISTO, /usr/bin/ya-histo,
# voce di menu e icone). Si installa da root con: installpkg ya-histo-<versione>-<arch>-1_ic8tem.txz
# (1.3.1, come installer/make-txz.sh di YA-MS)
# Uso: make-txz.sh <arch: x86_64|aarch64> <versione> <file .deb> <cartella di uscita>
set -euo pipefail
ARCH="$1"; VERSION="$2"; DEB="$3"; OUT="$4"
T="$(mktemp -d)"
dpkg-deb -x "$DEB" "$T"
mkdir -p "$T/install"
cat > "$T/install/slack-desc" <<'EOF'
      |-----handy-ruler------------------------------------------------------|
ya-histo: ya-histo (statistiche QSO dai file ADIF)
ya-histo:
ya-histo: YA-HISTO - contatore QSO e statistiche ADIF: QSO/ora, mesi, anni,
ya-histo: bande, quadrati, DX Marathon.
ya-histo: Impostazioni in /opt/YA-HISTO/data.
ya-histo: A cura di Costantino Cerrotta IC8TEM.
ya-histo:
ya-histo: https://github.com/ic8tem/YA-HISTO
ya-histo:
ya-histo:
ya-histo:
EOF
cat > "$T/install/doinst.sh" <<'EOF'
mkdir -p opt/YA-HISTO/data && chmod -R a+rwX opt/YA-HISTO/data
if [ -x /usr/bin/update-desktop-database ]; then /usr/bin/update-desktop-database -q usr/share/applications >/dev/null 2>&1; fi
if [ -x /usr/bin/gtk-update-icon-cache ]; then /usr/bin/gtk-update-icon-cache -q usr/share/icons/hicolor >/dev/null 2>&1; fi
EOF
SV="${VERSION//-/_}"
mkdir -p "$OUT"
tar -C "$T" --owner=0 --group=0 -cJf "$OUT/ya-histo-${SV}-${ARCH}-1_ic8tem.txz" install opt usr
ls -la "$OUT/ya-histo-${SV}-${ARCH}-1_ic8tem.txz"
