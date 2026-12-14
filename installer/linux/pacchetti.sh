#!/bin/bash
# YA-HISTO - pacchetti .deb e .rpm da un pacchetto zip gia' compilato (chiamato da .github/workflows/build.yml).
# Uso: pacchetti.sh <cartella YA-HISTO estratta> <versione> <arch deb: amd64|arm64|armhf> <arch rpm: x86_64|aarch64|armv7hl> <cartella di uscita>
# Installazione in /opt/YA-HISTO; data/ resta scrivibile per tutti (impostazioni accanto al programma, niente cartelle
# nascoste nella home: scelta di IC8TEM). Il file installato-da-pacchetto spegne l'aggiornamento automatico (si aggiorna con apt/dnf).
set -e
SRC="$1"; VER="$2"; DEB="$3"; RPM="$4"; OUT="$5"
QUI="$(cd "$(dirname "$0")" && pwd)"; RADICE="$(cd "$QUI/../.." && pwd)"
R=$(mktemp -d); chmod 755 "$R"
mkdir -p "$R/opt" "$R/usr/bin" "$R/usr/share/applications" "$R/usr/share/icons/hicolor/256x256/apps" "$R/usr/share/icons/hicolor/512x512/apps"
cp -a "$SRC" "$R/opt/YA-HISTO"
touch "$R/opt/YA-HISTO/installato-da-pacchetto"
ln -s /opt/YA-HISTO/YA-HISTO "$R/usr/bin/ya-histo"
cp "$QUI/ya-histo.desktop" "$R/usr/share/applications/"
cp "$RADICE/assets/ya-histo-256.png" "$R/usr/share/icons/hicolor/256x256/apps/ya-histo.png"
cp "$RADICE/assets/ya-histo-512.png" "$R/usr/share/icons/hicolor/512x512/apps/ya-histo.png"
POST='#!/bin/sh
mkdir -p /opt/YA-HISTO/data && chmod -R a+rwX /opt/YA-HISTO/data
command -v update-desktop-database >/dev/null 2>&1 && update-desktop-database -q /usr/share/applications || true
exit 0'
# --- .deb
D=$(mktemp -d); chmod 755 "$D"; cp -a "$R/." "$D/"; mkdir -p "$D/DEBIAN"
KB=$(du -sk "$D" | cut -f1)
cat > "$D/DEBIAN/control" <<EOC
Package: ya-histo
Version: $VER
Section: hamradio
Priority: optional
Architecture: $DEB
Installed-Size: $KB
Depends: libc6, libfontconfig1, libice6, libsm6, libx11-6
Maintainer: Costantino Cerrotta IC8TEM <noreply@github.com>
Homepage: https://github.com/ic8tem/YA-HISTO
Description: YA-HISTO - ADIF QSO statistics
 Statistiche dei QSO dai file ADIF (WSJT-X), a cura di Costantino IC8TEM.
 Self-contained: .NET is included.
EOC
printf '%s\n' "$POST" > "$D/DEBIAN/postinst"; chmod 755 "$D/DEBIAN/postinst"
mkdir -p "$OUT"
dpkg-deb --root-owner-group -Zxz --build "$D" "$OUT/ya-histo_${VER}_${DEB}.deb"
# --- .rpm
T=$(mktemp -d); mkdir -p "$T"/{BUILD,RPMS,SOURCES,SPECS,SRPMS,BUILDROOT}
cat > "$T/SPECS/ya-histo.spec" <<EOS
Name: ya-histo
Version: $VER
Release: 1
Summary: YA-HISTO - ADIF QSO statistics
License: GPL-3.0
URL: https://github.com/ic8tem/YA-HISTO
AutoReqProv: no
Requires: fontconfig, libICE, libSM, libX11
%description
Statistiche dei QSO dai file ADIF (WSJT-X), a cura di Costantino IC8TEM. Self-contained: .NET is included.
%global __os_install_post %{nil}
%global debug_package %{nil}
%install
cp -a $R/. %{buildroot}/
%post
$(printf '%s\n' "$POST" | sed 1d)
%files
/opt/YA-HISTO
/usr/bin/ya-histo
/usr/share/applications/ya-histo.desktop
/usr/share/icons/hicolor/256x256/apps/ya-histo.png
/usr/share/icons/hicolor/512x512/apps/ya-histo.png
EOS
rpmbuild --define "_topdir $T" --target "$RPM" -bb "$T/SPECS/ya-histo.spec" >/dev/null
# 1.3.1: nome come in YA-MS (ya-histo-<versione>.<arch>.rpm, senza il "-1" del rilascio)
cp "$T"/RPMS/*/*.rpm "$OUT/ya-histo-${VER}.${RPM}.rpm"
ls -l "$OUT"
