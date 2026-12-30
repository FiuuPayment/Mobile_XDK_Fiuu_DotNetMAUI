#!/usr/bin/env bash
# Builds FiuuXDKBridge.xcframework (+ downloads the Fiuu XDK 1.1.4 xcframework) into ./output.
# Requires macOS with Xcode 16+. Run from anywhere:  ./FiuuXdkBridgeIos/build.sh
set -euo pipefail
cd "$(dirname "$0")"

SDK_VERSION="1.1.4"
SDK_URL="https://github.com/FiuuPayment/Mobile-XDK-Fiuu_Swift/releases/download/${SDK_VERSION}/FiuuXDKSwift.xcframework.zip"
SDK_SHA256="a06fa823df67bddde31cc0e969ceaefedca4fc8d05433eccf476aba0c4ce5690"

rm -rf output .derived && mkdir -p output .derived

echo "==> Downloading Fiuu XDK ${SDK_VERSION}"
curl -fsSL "$SDK_URL" -o .derived/FiuuXDKSwift.xcframework.zip
echo "${SDK_SHA256}  .derived/FiuuXDKSwift.xcframework.zip" | shasum -a 256 -c -
unzip -q .derived/FiuuXDKSwift.xcframework.zip -d output
rm -rf output/__MACOSX

for SDK in iphoneos iphonesimulator; do
  echo "==> Building FiuuXDKBridge for $SDK"
  xcodebuild build \
    -scheme FiuuXDKBridge \
    -destination "generic/platform=$( [ $SDK = iphoneos ] && echo iOS || echo 'iOS Simulator' )" \
    -configuration Release \
    -derivedDataPath ".derived/$SDK" \
    BUILD_LIBRARY_FOR_DISTRIBUTION=YES SKIP_INSTALL=NO
done

frameworkPath() { find ".derived/$1/Build/Products" -type d -name FiuuXDKBridge.framework | head -n1; }

echo "==> Creating FiuuXDKBridge.xcframework"
xcodebuild -create-xcframework \
  -framework "$(frameworkPath iphoneos)" \
  -framework "$(frameworkPath iphonesimulator)" \
  -output output/FiuuXDKBridge.xcframework

echo "Done. Outputs in $(pwd)/output:"; ls output
