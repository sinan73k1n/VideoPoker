#!/usr/bin/env bash
# Firebase Unity paketleri (71 MB) depoda tutulmaz; depoyu yeni klonlayınca projeyi
# Unity'de açmadan ÖNCE bir kez çalıştır: bash FirebasePaketleri/indir.sh
# Sürüm değişirse: buradaki satırlar + Packages/manifest.json birlikte güncellenir.
set -euo pipefail
cd "$(dirname "$0")"
KAYNAK=https://dl.google.com/games/registry/unity
while read -r ozet ad surum; do
  f="$ad-$surum.tgz"
  [ -f "$f" ] || curl -fL --progress-bar -o "$f" "$KAYNAK/$ad/$f"
  echo "$ozet  $f" | shasum -a 256 -c -
done <<'LISTE'
9a326599dab4e6bcaf13cd267689cec9e302abe213929335b3d0f93083b998de com.google.external-dependency-manager 1.2.190
d11b25998fcaeab112868d6105aaa3adcc370742823b9c9cc6bd3bd50d21cddc com.google.firebase.app 14.3.0
c5cfb9a1bf9c8f0e7c10e98cae487e74db4ea5080d546114b138f011966cfc39 com.google.firebase.auth 14.3.0
f87c3b90f6b3f9d0d8b7cc8de56e1db5f2ced0146cfbc8fd79e7f7540583e27e com.google.firebase.firestore 14.3.0
LISTE
