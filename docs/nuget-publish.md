# Publish Fiuu.Maui.Xdk to nuget.org

The public GitHub repository for this package is:

[https://github.com/fiuu-mobile/Mobile_XDK_Fiuu_DotNetMAUI](https://github.com/fiuu-mobile/Mobile_XDK_Fiuu_DotNetMAUI)

Publishing uses nuget.org Trusted Publishing from GitHub Actions. The workflow file is `.github/workflows/publish-nuget.yml`.

## nuget.org trusted publishing policy

Sign in to nuget.org as `MobileFiuu`, open Trusted Publishing, and fill the form with these values:

| Field | Value |
|---|---|
| Policy Name | `Fiuu.Maui.Xdk GitHub publish` |
| Package Owner | `MobileFiuu` |
| CI/CD Provider | `GitHub Actions` |
| Repository Owner | `fiuu-mobile` |
| Repository | `Mobile_XDK_Fiuu_DotNetMAUI` |
| Workflow File | `publish-nuget.yml` |
| Environment | leave empty |
| Scopes | Push, and Push new packages and package versions |
| Glob pattern | `Fiuu.Maui.Xdk` |

`Workflow File` is the filename only. Enter `publish-nuget.yml`.

The repository is public, so a successful first publish permanently activates the policy.

## Test publish first

Do a local test publish before nuget.org:

```bash
cd FiuuXdkWrapper && ./gradlew exportForMaui
./FiuuXdkBridgeIos/build.sh
./scripts/test-publish-local.sh
```

That packs `Fiuu.Maui.Xdk`, checks the `.nupkg`, publishes it to `artifacts/local-feed`, then restores and builds a temporary copy of the demo app for Android and iOS from that local feed.

Packing the iOS bridge needs Xcode 27 / Swift 6.4, because `FiuuXDKSwift` 1.1.4 was built with that compiler.

To try nuget.org validation without publishing to the public gallery, create an account and API key on https://int.nugettest.org and push there:

```bash
dotnet nuget push artifacts/Fiuu.Maui.Xdk.0.1.0.nupkg \
  --api-key "$NUGETTEST_API_KEY" \
  --source https://apiint.nugettest.org/v3/index.json
```

## GitHub setup

1. Use the `dotnet-xdk` branch on `fiuu-mobile/Mobile_XDK_Fiuu_DotNetMAUI`. GitHub `main` still contains the 2024 MAUI sample (`FiuuXDKExample`).
2. Enable GitHub Actions on the fork if GitHub asks for that.
3. Merge `dotnet-xdk` into `main` when this library should become the repository default. GitHub only shows **Run workflow** for `publish-nuget.yml` after that file is on the default branch.
4. Create the trusted publishing policy on nuget.org with the values above.
5. Open GitHub Actions and run **Publish NuGet**, or push a tag such as `v0.1.0`.

The publish job:

1. Restores the Android SDK with `FiuuXdkWrapper`.
2. Restores the iOS SDK with `FiuuXdkBridgeIos/build.sh`.
3. Packs `Fiuu.Maui.Xdk`.
4. Checks the `.nupkg` with `scripts/verify-nupkg.py`.
5. Exchanges the GitHub OIDC token for a short-lived nuget.org API key.
6. Pushes the package as `MobileFiuu`.

Pull requests, pushes to `main`, and pushes to `dotnet-xdk` run `.github/workflows/pack.yml`, which packs the library, verifies the package, and uploads the `.nupkg` as a workflow artifact.
