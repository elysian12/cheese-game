#!/bin/sh
# Google's Unity packages, too big for the repository. Run once after cloning, before opening Unity.
cd "$(dirname "$0")/../UnityCheese/Packages" && mkdir -p Google && cd Google || exit 1
for p in app analytics crashlytics remote-config; do f=com.google.firebase.$p-14.3.0.tgz; [ -f $f ] || curl -fLO https://dl.google.com/games/registry/unity/com.google.firebase.$p/$f || exit 1; done
f=com.google.ads.mobile-11.8.0.tgz; [ -f $f ] || curl -fLO https://github.com/googleads/googleads-mobile-unity/releases/download/v11.8.0/$f
[ -d ../../Assets/Photon ] || echo "Photon Fusion 2.1.4 is still missing. It needs your own Photon account: see \"Run it\" in README.md."
