# Fiuu Mobile XDK for .NET MAUI

This repository contains:

- `Fiuu.Maui.Xdk/` — the reusable .NET MAUI library
- `MauiTester` — the demo app for this GitHub repository

The public source repository is [https://github.com/fiuu-mobile/Mobile_XDK_Fiuu_DotNetMAUI](https://github.com/fiuu-mobile/Mobile_XDK_Fiuu_DotNetMAUI). Merchant apps consume `Fiuu.Maui.Xdk` from nuget.org. The demo in this repository references the library project so it can build before the package is published. Publishing to nuget.org is documented in [`docs/nuget-publish.md`](docs/nuget-publish.md).

A .NET MAUI (.NET 9) sample takes a payment with the native Fiuu Mobile XDK on Android and iOS.

| Platform | SDK | Version | How it is used |
|---|---|---|---|
| Android | Fiuu Mobile XDK (Android) | 3.34.49 | Library starts `com.fiuu.xdk.PaymentActivity`. `FiuuXdkWrapper/` downloads the SDK and its dependencies. |
| iOS | Fiuu Mobile XDK (Swift) `FiuuXDKSwift` | 1.1.4 | Library calls a Swift `@objc` bridge (`FiuuXdkBridgeIos/`) + .NET binding, because the SDK is not visible to Objective-C/.NET. Building that bridge needs Xcode 27 / Swift 6.4. |

## Where to get the native libraries

| | Android | iOS |
|---|---|---|
| Source / docs / sample app | https://github.com/FiuuPayment/Mobile-XDK-Fiuu_Android_Library | https://github.com/FiuuPayment/Mobile-XDK-Fiuu_Swift |
| Binary | JitPack: https://jitpack.io/#FiuuPayment/Mobile-XDK-Fiuu_Android_Library | GitHub release asset (xcframework zip) |
| Coordinates | `com.github.FiuuPayment:Mobile-XDK-Fiuu_Android_Library:3.34.49` | `https://github.com/FiuuPayment/Mobile-XDK-Fiuu_Swift/releases/download/1.1.4/FiuuXDKSwift.xcframework.zip` |
| Direct file | `https://jitpack.io/com/github/FiuuPayment/Mobile-XDK-Fiuu_Android_Library/3.34.49/Mobile-XDK-Fiuu_Android_Library-3.34.49.aar` (+ `.pom` lists the dependencies); SHA-256 `658a4ac1370a0c3c70152c7b4febe66bf8d44c27a85b45a416793d8043e7f827` | same URL as above; SHA-256 `a06fa823df67bddde31cc0e969ceaefedca4fc8d05433eccf476aba0c4ce5690` |
| Minimum OS | Android 8.0 (API 26) | iOS 16.0 (Xcode 16+) |

General product information: https://fiuu.com/mobile-xdk

Notes
- The Android library is published on JitPack under the **`FiuuPayment`** group for 3.34.x. The 4.x line is published under
  `fiuu-mobile`, is a Jetpack Compose SDK and needs a Kotlin host activity; it is **not** used here.
- Neither native SDK is on NuGet yet. The scripts in this repo download them. `exportForMaui` checks the Android AAR SHA-256 before copying it.
- You need Fiuu merchant credentials (username, password, merchant ID, app name, verification key) from Fiuu.

## Merchant credentials
`Helpers/FiuuMerchantConfig.cs` is **git-ignored** (created from `FiuuMerchantConfig.template.cs.txt` on first build).
Put your username and password there. Merchant ID and app name are pre-filled from the same file. Type the verification key on the main page. Never commit the credentials file.

The Fiuu Mobile XDK requires those merchant credentials in the app at runtime. They compile into the APK/IPA and can be recovered from a built binary. Use sandbox credentials in this demo, keep production secrets off source control, and keep the merchant secret key on your server only.

## Build and run the demo

Open `Fiuu.Maui.Xdk.sln`, or build `MauiTester.csproj`. The demo references the library project.

To create the NuGet package locally:

```bash
cd FiuuXdkWrapper && ./gradlew exportForMaui
./FiuuXdkBridgeIos/build.sh
dotnet pack Fiuu.Maui.Xdk/Fiuu.Maui.Xdk.csproj -c Release
```

To pack, publish to a local feed, and restore a test app, run `./scripts/test-publish-local.sh`. Packing the iOS bridge needs Xcode 27 / Swift 6.4.

### Android (Windows or Mac)
1. Prerequisites: JDK 17 (`JAVA_HOME`), Android SDK (`ANDROID_HOME`), .NET 9 + the MAUI Android workload.
2. Download the SDK and its dependencies into the library:
   `cd FiuuXdkWrapper && gradlew exportForMaui`
   (output goes to `Fiuu.Maui.Xdk/Platforms/Android/libs`, git-ignored; Gradle fetches the SDK from JitPack and checks every exported AAR/JAR against `FiuuXdkWrapper/exported-libs.sha256`)
3. Run the demo: `dotnet build MauiTester.csproj -f net9.0-android -t:Run`

### iOS (needs a Mac with Xcode 27+ and the MAUI iOS workload)
1. `./FiuuXdkBridgeIos/build.sh` - downloads FiuuXDKSwift 1.1.4 (checksum verified), builds `FiuuXDKBridge.xcframework`
   from the Swift bridge, and writes both to `FiuuXdkBridgeIos/output/` (git-ignored).
2. Run the demo: `dotnet build MauiTester.csproj -f net9.0-ios -t:Run` (simulator), or sign and run on a device.
   The iOS target is only added to the project on macOS; from Visual Studio on Windows with a paired Mac use `-p:IncludeIos=true`.
3. If the build says your Xcode is newer than the .NET iOS workload expects, either use the Xcode version the workload asks for or,
   for local testing only, create a git-ignored `MauiTester.csproj.user` with
   `<Project><PropertyGroup><ValidateXcodeVersion>false</ValidateXcodeVersion></PropertyGroup></Project>` (not an officially supported combination).

## Use the library in your own MAUI app

The merchant integration guide for the `Fiuu.Maui.Xdk` NuGet package is in [`docs/integration-guide.md`](docs/integration-guide.md).

```bash
dotnet add package Fiuu.Maui.Xdk --version 0.1.0
```

1. On Android, forward activity results from your `MainActivity`:
   ```csharp
   protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
   {
       base.OnActivityResult(requestCode, resultCode, data);
       Fiuu.Maui.Xdk.FiuuPayment.HandleActivityResult(requestCode, resultCode, data);
   }
   ```
2. Start a payment:
   ```csharp
   FiuuPayment.PaymentCompleted += result => { /* result.IsSuccess, result.StatusCode, result.RawResult, result.Error, result.IsCancelled, result.IsPending */ };
   FiuuPayment.StartPayment(new Dictionary<string, object?>
   {
       ["mp_username"] = "...",
       ["mp_password"] = "...",
       ["mp_merchant_ID"] = "...",
       ["mp_app_name"] = "...",
       ["mp_verification_key"] = "...",
       ["mp_order_ID"] = "<unique order id>",
       ["mp_amount"] = "1.10",
       ["mp_currency"] = "MYR",
       ["mp_country"] = "MY",
       ["mp_channel"] = "multi",
       ["mp_bill_name"] = "...",
       ["mp_bill_email"] = "...",
       ["mp_bill_mobile"] = "...",
       ["mp_bill_description"] = "...",
       ["mp_core_env"] = "4",   // "1" prod V1, "2" prod V2, "3" UAT, "4" sandbox
   });
   ```
3. Confirm the final payment status on your server. Do not fulfill an order from the mobile result alone.
   `result.IsSuccess` is a client-side hint. It is true only when the SDK JSON reports status `00` and the result is final.
   Use `result.OrderId`, `result.TransactionId`, `result.Amount`, and `result.Checksum` in the server requery.
   Verify the checksum on the server with the merchant secret key. Do not put that secret key in the app.
   Failed (`11`), pending (`22`), Fiuu Cash `pInstruction` = 1, and "Transaction status unknown" are not success.
   - **Fiuu Cash (iOS):** a result with `pInstruction` = 1 is not final, so the bridge keeps the instruction screen open and does
     not raise `PaymentCompleted` yet. It fires once, with the final result or error, or with the instruction result if the user
     closes the screen first.
   - **Apple Pay (iOS, optional):** enable the Apple Pay capability, create a Merchant ID in the Apple Developer portal, and pass
     `mp_channel = "ApplePay"`, `mp_allowed_channels`, and `mp_ap_merchant_ID` as described in the SDK README. Not enabled in this demo.
   - **Wallet app returns:** if you enable channels that leave the app (Touch 'n Go, ShopeePay, and similar), register the merchant return URL scheme on the host app. Android needs a matching intent filter; iOS needs the matching URL type. FiuuXDKSwift 1.1.4 then raises `onFinishDeepLink`, and this library closes the payment screen.
   - **Real iOS devices:** need your own bundle ID and signing set up in the project or Visual Studio.

The demo uses sandbox (`mp_core_env = "4"`) on both Android and iOS.

## Project layout

| Path | What |
|---|---|
| `Fiuu.Maui.Xdk/` | Reusable MAUI library: `FiuuPayment.StartPayment()` and native launchers |
| `MauiTester.csproj`, `MainPage.*` | GitHub demo app |
| `Helpers/` | Demo credentials template |
| `Platforms/Android/MainActivity.cs` | Demo host activity; forwards payment results to the library |
| `Platforms/iOS/` | Demo iOS app files |
| `FiuuXdkWrapper/` | Gradle module that downloads the Android SDK + dependencies (`gradlew exportForMaui`) |
| `FiuuXdkBridgeIos/` | Swift bridge, .NET binding project, `build.sh` |
| `docs/integration-guide.md` | Merchant guide for integrating a .NET MAUI app with the NuGet package |
| `docs/nuget-publish.md` | nuget.org trusted publishing setup for the GitHub repository |
| `.github/workflows/pack.yml` | Packs `Fiuu.Maui.Xdk` on GitHub pull requests, `main`, and `dotnet-xdk` |
| `.github/workflows/publish-nuget.yml` | Packs and publishes `Fiuu.Maui.Xdk` to nuget.org |
| `scripts/verify-nupkg.py` | Checks that the packed NuGet file contains the native SDKs |
| `scripts/test-publish-local.sh` | Packs the library, publishes it to `artifacts/local-feed`, and restores a test MAUI app |
| `LICENSE` | MIT license for this repository and the NuGet package |
| `THIRD-PARTY-NOTICES.md` | Licenses for the native libraries packed with `Fiuu.Maui.Xdk` |
