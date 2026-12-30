#!/usr/bin/env bash
# Packs Fiuu.Maui.Xdk and publishes it to a local folder feed for a restore test.
# This does not push to nuget.org.
set -euo pipefail
cd "$(dirname "$0")/.."

FEED="$(pwd)/artifacts/local-feed"
VERSION="$(python3 - <<'PY'
import re
from pathlib import Path
text = Path("Fiuu.Maui.Xdk/Fiuu.Maui.Xdk.csproj").read_text()
match = re.search(r"<Version>([^<]+)</Version>", text)
if match is None:
    raise SystemExit("Could not read <Version> from Fiuu.Maui.Xdk.csproj")
print(match.group(1))
PY
)"

if [[ ! -f "Fiuu.Maui.Xdk/Platforms/Android/libs/fiuu-sdk.version" ]]; then
  echo "Android SDK libraries are missing. Run: (cd FiuuXdkWrapper && ./gradlew exportForMaui)" >&2
  exit 1
fi

if [[ ! -d "FiuuXdkBridgeIos/output/FiuuXDKBridge.xcframework" ]]; then
  echo "iOS frameworks are missing. Run: ./FiuuXdkBridgeIos/build.sh" >&2
  exit 1
fi

dotnet pack Fiuu.Maui.Xdk/Fiuu.Maui.Xdk.csproj -c Release -p:ValidateXcodeVersion=false
python3 scripts/verify-nupkg.py

rm -rf "$FEED"
mkdir -p "$FEED"
dotnet nuget push "artifacts/Fiuu.Maui.Xdk.${VERSION}.nupkg" --source "$FEED"

WORKDIR="$(mktemp -d)"
# Resolve /var -> /private/var. MAUI XamlC fails XC0124 when the project path
# still goes through the macOS /var symlink.
WORKDIR="$(cd "$WORKDIR" && pwd -P)"
cleanup() { rm -rf "$WORKDIR"; }
trap cleanup EXIT

# Use the demo app as the consumer. The default `dotnet new maui` template currently
# fails on this SDK with CS1508, which would hide a real package restore result.
rsync -a \
  --exclude bin --exclude obj \
  MauiTester.csproj App.xaml App.xaml.cs AppShell.xaml AppShell.xaml.cs \
  MainPage.xaml MainPage.xaml.cs MauiProgram.cs \
  "$WORKDIR/"
rsync -a --exclude bin --exclude obj Platforms/ "$WORKDIR/Platforms/"
rsync -a --exclude bin --exclude obj Resources/ "$WORKDIR/Resources/"
mkdir -p "$WORKDIR/Helpers"
rsync -a Helpers/FiuuMerchantConfig.template.cs.txt "$WORKDIR/Helpers/"
if [[ -f global.json ]]; then
  cp global.json "$WORKDIR/global.json"
fi

if [[ ! -f "$WORKDIR/Resources/Styles/Colors.xaml" ]]; then
  echo "Consumer copy is missing Resources/Styles/Colors.xaml" >&2
  exit 1
fi

export WORKDIR VERSION
python3 - <<'PY'
import os
import re
from pathlib import Path

csproj = Path(os.environ["WORKDIR"]) / "MauiTester.csproj"
text = csproj.read_text()
version = os.environ["VERSION"]
text = text.replace(
    '<ProjectReference Include="Fiuu.Maui.Xdk\\Fiuu.Maui.Xdk.csproj" />',
    f'<PackageReference Include="Fiuu.Maui.Xdk" Version="{version}" />',
)
text = re.sub(
    r"\s*<!-- Native iOS frameworks[\s\S]*?</ItemGroup>\s*",
    "\n",
    text,
    count=1,
)
if "ProjectReference" in text or "Fiuu.Maui.Xdk.csproj" in text:
    raise SystemExit("Consumer csproj still references local library projects")
if 'PackageReference Include="Fiuu.Maui.Xdk"' not in text:
    raise SystemExit("Consumer csproj is missing the Fiuu.Maui.Xdk package reference")
csproj.write_text(text)
PY

cat > "$WORKDIR/nuget.config" <<EOF
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local-feed" value="$FEED" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
EOF

dotnet restore "$WORKDIR/MauiTester.csproj"
dotnet build "$WORKDIR/MauiTester.csproj" -f net9.0-android -c Release -p:ValidateXcodeVersion=false
dotnet build "$WORKDIR/MauiTester.csproj" -f net9.0-ios -c Release -p:ValidateXcodeVersion=false

echo "Local test publish succeeded: $FEED/Fiuu.Maui.Xdk.${VERSION}.nupkg"
