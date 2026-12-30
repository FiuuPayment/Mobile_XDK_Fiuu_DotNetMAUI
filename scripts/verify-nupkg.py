#!/usr/bin/env python3
"""Fail if the packed Fiuu.Maui.Xdk NuGet package is missing required files."""

import re
import sys
import zipfile
from pathlib import Path

REQUIRED = [
    "lib/net9.0-android35.0/Fiuu.Maui.Xdk.dll",
    "lib/net9.0-android35.0/com.github.FiuuPayment_Mobile-XDK-Fiuu_Android_Library-3.34.49.aar",
    "lib/net9.0-ios18.0/Fiuu.Maui.Xdk.dll",
    "lib/net9.0-ios18.0/FiuuXdkBridgeIos.Binding.dll",
    "ios-native/FiuuXDKSwift.xcframework.zip",
    "ios-native/FiuuXDKBridge.xcframework.zip",
    "buildTransitive/net9.0-ios18.0/Fiuu.Maui.Xdk.targets",
    "README.md",
    "LICENSE",
    "THIRD-PARTY-NOTICES.md",
    "docs/integration-guide.md",
]
GITHUB_URL = "https://github.com/fiuu-mobile/Mobile_XDK_Fiuu_DotNetMAUI"


def package_version() -> str:
    csproj = Path("Fiuu.Maui.Xdk/Fiuu.Maui.Xdk.csproj").read_text()
    match = re.search(r"<Version>([^<]+)</Version>", csproj)
    if match is None:
        raise SystemExit("Could not read <Version> from Fiuu.Maui.Xdk.csproj")
    return match.group(1)


def main() -> int:
    package = Path(f"artifacts/Fiuu.Maui.Xdk.{package_version()}.nupkg")
    if not package.is_file():
        print(f"Expected package is missing: {package}", file=sys.stderr)
        return 1

    with zipfile.ZipFile(package) as archive:
        names = set(archive.namelist())
        nuspec = archive.read("Fiuu.Maui.Xdk.nuspec").decode()

    missing = [name for name in REQUIRED if name not in names]
    if missing:
        print("Package is missing: " + ", ".join(missing), file=sys.stderr)
        return 1

    if GITHUB_URL not in nuspec:
        print("Package nuspec is missing the GitHub repository URL.", file=sys.stderr)
        return 1

    if '<license type="expression">MIT</license>' not in nuspec:
        print("Package nuspec is missing the MIT license expression.", file=sys.stderr)
        return 1

    print("Verified", package)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
