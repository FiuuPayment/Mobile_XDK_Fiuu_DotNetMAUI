# Fiuu Mobile XDK for .NET MAUI — Integration Guide

This guide is for .NET developers who add Fiuu payments to a .NET MAUI app with the `Fiuu.Maui.Xdk` NuGet package.

`Fiuu.Maui.Xdk` starts the native Fiuu Mobile XDK checkout and returns one payment result to shared MAUI code.

| Platform | Native SDK | Version | Minimum OS |
|---|---|---|---|
| Android | Fiuu Mobile XDK (Android) | 3.34.49 | Android 8.0 (API 26) |
| iOS | Fiuu Mobile XDK (Swift) `FiuuXDKSwift` | 1.1.4 | iOS 16.0 |

Shared API:

- `FiuuPayment.StartPayment(...)`
- `FiuuPayment.PaymentCompleted`
- `FiuuPayment.IsPaymentInProgress`

Product overview: [https://fiuu.com/mobile-xdk](https://fiuu.com/mobile-xdk)

## 1. Package status for version 0.1.0

Package ID: `Fiuu.Maui.Xdk`  
Version: `0.1.0`

Version `0.1.0` ships the managed library together with the native Android libraries, the iOS binding, and the iOS xcframeworks. A consuming MAUI app references the NuGet package and does not restore those native SDKs separately.

A sample app, `MauiTester`, is included in this repository. Merchant apps should install the NuGet package as shown in section 4.

## 2. Before you start

Collect these values from the Fiuu merchant portal:

| Value | Payment key | Where it is used |
|---|---|---|
| Username | `mp_username` | XDK login |
| Password | `mp_password` | XDK login |
| Merchant ID | `mp_merchant_ID` | Merchant account |
| App name | `mp_app_name` | App registered with Fiuu |
| Verification key | `mp_verification_key` | Request signing |
| Secret key | none | Server-side checksum, requery, and IPN verification |

Keep the merchant **secret key** on your server.

Use sandbox credentials with sandbox (`mp_core_env = "4"`). Use production credentials with production.

The Fiuu Mobile XDK needs merchant username, password, and verification key in the app at runtime. Those values can be recovered from a built APK or IPA. Use sandbox credentials during development, keep production secrets out of source control, and confirm every payment on your server.

Contact Fiuu for credentials if you do not have a merchant account yet: [sales@fiuu.com](mailto:sales@fiuu.com). Portal: [https://portal.fiuu.com](https://portal.fiuu.com).

## 3. Requirements

- .NET 9 SDK
- .NET MAUI workload
- A MAUI app that targets `net9.0-android`, `net9.0-ios`, or both
- Android: JDK 17, Android SDK, `SupportedOSPlatformVersion` 26.0
- iOS: macOS with Xcode 27 or later, Apple developer signing for device builds

Visual Studio 2022 or later can build the same project on Windows. iOS device builds still need a paired Mac. From Visual Studio on Windows with a paired Mac, pass `-p:IncludeIos=true`.

## 4. Add the NuGet package

```bash
dotnet add package Fiuu.Maui.Xdk --version 0.1.0
```

Or add this to the app `.csproj`:

```xml
<ItemGroup>
  <PackageReference Include="Fiuu.Maui.Xdk" Version="0.1.0" />
</ItemGroup>
```

Then restore:

```bash
dotnet restore
```

Set the app minimum OS versions to match the library:

```xml
<SupportedOSPlatformVersion Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'android'">26.0</SupportedOSPlatformVersion>
<SupportedOSPlatformVersion Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'ios'">16.0</SupportedOSPlatformVersion>
```

The package includes:

- Android: Fiuu XDK 3.34.49 and the runtime AAR/JAR files used by that SDK
- iOS: `FiuuXdkBridgeIos.Binding.dll` plus `FiuuXDKSwift.xcframework` and `FiuuXDKBridge.xcframework`

The Android AAR already declares:

- `INTERNET`
- `ACCESS_NETWORK_STATE`
- `WRITE_EXTERNAL_STORAGE` with `maxSdkVersion` 28
- `com.fiuu.xdk.PaymentActivity`
- Google Pay activities and wallet metadata
- package visibility queries for Touch 'n Go and Custom Tabs / Payment Request

The host app should still declare network permissions and keep backup plus cleartext traffic disabled, as shown in section 5.

Building this library from source still uses `FiuuXdkWrapper` and `FiuuXdkBridgeIos/build.sh`. App developers who install the NuGet package skip those restore steps.

## 5. Android setup

### 5.1 Manifest

```xml
<manifest xmlns:android="http://schemas.android.com/apk/res/android">
  <uses-permission android:name="android.permission.ACCESS_NETWORK_STATE" />
  <uses-permission android:name="android.permission.INTERNET" />
  <application
      android:allowBackup="false"
      android:usesCleartextTraffic="false">
  </application>
</manifest>
```

Keep `MainActivity` on `LaunchMode.SingleTop`.

### 5.2 Forward activity results

The library starts `com.fiuu.xdk.PaymentActivity` with request code `2001`. Forward every Android activity result from `MainActivity`:

```csharp
using Android.App;
using Android.Content;
using Android.Content.PM;
using Fiuu.Maui.Xdk;

namespace YourApp;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize
        | ConfigChanges.Orientation
        | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout
        | ConfigChanges.SmallestScreenSize
        | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        FiuuPayment.HandleActivityResult(requestCode, resultCode, data);
    }
}
```

`HandleActivityResult` is the Android host API. It returns `true` when the result belongs to a Fiuu payment. Shared MAUI pages call `StartPayment` and handle `PaymentCompleted`.

## 6. iOS setup

The library presents the native checkout from the current `UIViewController`. `AppDelegate` does not need an extra start call.

1. Set the iOS deployment target to 16.0 or later.
2. Use your own bundle ID and signing for device builds.
3. Build on a Mac, or from Visual Studio on Windows with a paired Mac.

For Apple Pay, enable the Apple Pay capability on the app target and create an Apple Pay merchant ID in the Apple Developer portal. That Apple merchant ID is separate from the Fiuu merchant ID.

## 7. Start a payment

Subscribe to `PaymentCompleted` before starting checkout. Start one payment at a time.

`StartPayment` currently forwards these dictionary value types to the native SDK:

- `string`
- `bool`
- `int`, `long`
- `float`, `double`

Pass amounts and environment values as strings. Version `0.1.0` converts other value types with `ToString()`. Channel-list keys such as `mp_allowed_channels`, `mp_disabled_channels`, `mp_gpay_channel`, and `mp_bin_lock` need native array values in the Fiuu SDK, so use string and boolean keys for the first integration.

```csharp
using Fiuu.Maui.Xdk;

public partial class CheckoutPage : ContentPage
{
    public CheckoutPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    void OnLoaded(object? sender, EventArgs e)
    {
        FiuuPayment.PaymentCompleted -= OnPaymentCompleted;
        FiuuPayment.PaymentCompleted += OnPaymentCompleted;
    }

    void OnUnloaded(object? sender, EventArgs e)
    {
        FiuuPayment.PaymentCompleted -= OnPaymentCompleted;
    }

    void OnPayClicked(object? sender, EventArgs e)
    {
        if (FiuuPayment.IsPaymentInProgress)
            return;

        FiuuPayment.StartPayment(new Dictionary<string, object?>
        {
            ["mp_username"] = "YOUR_USERNAME",
            ["mp_password"] = "YOUR_PASSWORD",
            ["mp_merchant_ID"] = "YOUR_MERCHANT_ID",
            ["mp_app_name"] = "YOUR_APP_NAME",
            ["mp_verification_key"] = "YOUR_VERIFICATION_KEY",
            ["mp_order_ID"] = "ORD-" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            ["mp_amount"] = "1.10",
            ["mp_currency"] = "MYR",
            ["mp_country"] = "MY",
            ["mp_channel"] = "multi",
            ["mp_bill_name"] = "Test User",
            ["mp_bill_email"] = "test@example.com",
            ["mp_bill_mobile"] = "0123456789",
            ["mp_bill_description"] = "Sample order",
            ["mp_core_env"] = "4",
            ["mp_closebutton_display"] = true,
        });
    }

    void OnPaymentCompleted(FiuuPaymentResult result)
    {
        // Show a pending or received message, then confirm on your server.
    }
}
```

Replace the sample credential values with the merchant account values. Load them from app configuration. Keep them out of git.

A second `StartPayment` while checkout is open raises `PaymentCompleted` with `A payment is already in progress.`

### Required payment keys

| Key | Notes |
|---|---|
| `mp_username` | Merchant username |
| `mp_password` | Merchant password |
| `mp_merchant_ID` | Merchant ID |
| `mp_app_name` | App name registered with Fiuu |
| `mp_verification_key` | Verification key |
| `mp_amount` | String with two decimal places. Fiuu minimum is `1.01`. Example: `"1.10"`. |
| `mp_order_ID` | Unique for every payment attempt |
| `mp_currency` | For example `"MYR"` |
| `mp_country` | For example `"MY"` |

### Common optional keys

| Key | Notes |
|---|---|
| `mp_channel` | `"multi"` shows the subscribed channels. A channel code such as `"credit"` preselects one channel. |
| `mp_bill_name`, `mp_bill_email`, `mp_bill_mobile`, `mp_bill_description` | Billing details. The SDK asks for any value that is omitted. |
| `mp_core_env` | Environment. See [Environments](#8-environments). |
| `mp_closebutton_display` | `true` shows the close button. Default is `false`. |
| `mp_express_mode` | `true` skips channel selection. Requires a subscribed `mp_channel`. Credit channels cannot use express mode. |
| `mp_channel_editing` | `true` lets the customer change a preselected channel. |
| `mp_extended_vcode` | Set `true` when extended Verify Payment is enabled on the Fiuu account. |
| `mp_language` | For example `"EN"`. |

Channel codes: [https://github.com/RazerMS/molpay-mobile-xdk-examples/blob/master/channel_list.tsv](https://github.com/RazerMS/molpay-mobile-xdk-examples/blob/master/channel_list.tsv)

## 8. Environments

Set `mp_core_env` as a string.

| Value | Environment | Base URL |
|---|---|---|
| `"1"` | Production V1 | `https://pay.fiuu.com/RMS/API/xdk/` |
| `"2"` | Production V2 | `https://xdk.fiuu.com/` |
| `"3"` | UAT V2 | `https://uat-xdk.fiuu.com/` |
| `"4"` | Sandbox V2 | `https://sandbox-xdk.fiuu.com/` |

If `mp_core_env` is omitted, the native SDK uses Production V2. Set `"4"` for sandbox tests. Match the credentials to the environment.

The sample app uses sandbox (`"4"`).

## 9. Handle the payment result

`PaymentCompleted` runs on the MAUI main thread.

| Property | Meaning |
|---|---|
| `IsSuccess` | Client-side hint. `true` only for a final status `00`. |
| `IsPending` | Payment is still open. Includes status `22`, Fiuu Cash `pInstruction = 1`, and unknown status. |
| `IsCancelled` | Android checkout closed with no transaction result. |
| `StatusCode` | `00` paid, `11` failed, `22` pending. |
| `OrderId` | Merchant order ID from the SDK result. |
| `TransactionId` | Fiuu transaction ID. |
| `Amount`, `Currency`, `Channel` | Payment details from the SDK result. |
| `Checksum` | `chksum`, `skey`, or `VrfKey` when the SDK returned one. |
| `MsgType`, `Domain`, `AppCode`, `PayDate` | Extra fields from the SDK result when present. |
| `Error` | Error text when checkout failed or returned an error payload. |
| `RawResult` | Original SDK JSON. Send it to your server. Keep it out of production UI. |
| `RequiresServerConfirmation` | `true` when the SDK returned a transaction payload. |

Example:

```csharp
void OnPaymentCompleted(FiuuPaymentResult result)
{
    if (result.IsCancelled)
    {
        StatusLabel.Text = "Payment cancelled.";
        return;
    }

    if (result.IsPending)
    {
        StatusLabel.Text = $"Payment pending. Order {result.OrderId}. Confirm on the server.";
        return;
    }

    if (result.IsSuccess)
    {
        StatusLabel.Text = $"Checkout reported paid. Order {result.OrderId}. Confirm on the server.";
        return;
    }

    StatusLabel.Text = result.Error ?? $"Payment status {result.StatusCode}.";
}
```

Status `00` on the device is a hint. Fulfill the order only after the server confirms the payment.

Failed (`11`), pending (`22`), Fiuu Cash `pInstruction = 1`, and `"Transaction status unknown"` need server follow-up or a later requery. Treat them as unpaid on the device.

## 10. Confirm the payment on your server

After `PaymentCompleted`:

1. Send `OrderId`, `TransactionId`, `Amount`, `Currency`, `StatusCode`, `Checksum`, and `RawResult` to your server.
2. Requery the transaction with Fiuu, or wait for the Fiuu IPN / callback.
3. Verify the checksum on the server with the merchant secret key.
4. Compare order ID, amount, and currency with the order in your system.
5. Fulfill the order only when the server confirms a paid status.

Checksum formulas:

Standard payment (`chksum`):

```text
chksum = MD5(mp_merchant_ID + msgType + txn_ID + amount + status_code + secret_key)
```

Private secret key (recommended):

```text
chksum = MD5(mp_merchant_ID + msgType + txn_ID + amount + status_code + merchant_private_secret_key)
```

Google Pay / Apple Pay style result (`VrfKey`):

```text
VrfKey = MD5(Amount + secret_key + Domain + TranID + StatCode)
```

If the account uses a private secret key, `mp_secured_verified` in the client result is always `false`. Ignore that flag and validate on the server.

When the SDK returns `"Transaction status unknown"`, requery by order ID before asking the customer to pay again. The payment may already have succeeded.

The server IPN / callback is the source of truth for wallet payments.

## 11. Channel notes

### Fiuu Cash

A result with `pInstruction = 1` is an instruction screen. The payment is pending.

- On iOS, the library keeps that screen open. `PaymentCompleted` fires with the later final result, or with the instruction result if the customer closes the screen first.
- On Android, `PaymentCompleted` fires when `PaymentActivity` returns. If the customer closed from the instruction screen, expect a pending result.

To show the same cash instruction later, start checkout again with the original payment details and `mp_transaction_id` set to the earlier `TransactionId`.

After the customer pays at the counter, confirm the paid status from your server.

### Google Pay (Android)

Use sandbox first:

- `mp_core_env = "4"`
- sandbox merchant ID and verification key
- `mp_sandbox_mode = true`

Official Fiuu samples omit `mp_channel` for Google Pay and may pass `mp_gpay_channel` as a list. Version `0.1.0` of this package forwards list values with `ToString()`, so start with the boolean and string keys above.

Production Google Pay needs Google production access, a registered application ID, and the app signing SHA-1. Test production Google Pay from a signed release build.

### Apple Pay (iOS)

Official Fiuu iOS parameters:

- `mp_channel = "ApplePay"`
- `mp_ap_merchant_ID` set to the Apple Pay merchant ID
- optional `mp_express_mode = true`
- `mp_allowed_channels` as a list of `"ApplePay"`

Enable the Apple Pay capability on the iOS target. Test Apple Pay on a physical device.

Version `0.1.0` of this package forwards list values with `ToString()`. Pass the string and boolean Apple Pay keys, and confirm the channel on a device before go-live.

### Wallet apps

Channels such as Touch 'n Go, GrabPay, ShopeePay, and Boost can leave the app and return later.

1. Register the merchant return URL scheme on the Fiuu account, for example `yourappscheme://`.
2. Register the same scheme in the host app.

Android, on `MainActivity`:

```csharp
[IntentFilter(
    new[] { Intent.ActionView },
    Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
    DataScheme = "yourappscheme")]
```

Keep `LaunchMode.SingleTop`.

iOS `Info.plist`:

```xml
<key>CFBundleURLTypes</key>
<array>
  <dict>
    <key>CFBundleURLSchemes</key>
    <array>
      <string>yourappscheme</string>
    </array>
  </dict>
</array>
```

On iOS, FiuuXDKSwift 1.1.4 raises the deep-link completion callback, and this library closes the payment screen.

Without a working deeplink, the customer can be left in the wallet app and the in-app result may not arrive. Confirm wallet payments from the server IPN / callback.

## 12. Security checklist

- Keep the merchant secret key on the server.
- Confirm every payment on the server before fulfillment.
- Use a unique `mp_order_ID` for every attempt.
- Keep production credentials out of source control.
- Keep Android `allowBackup` and cleartext traffic disabled unless the app has a separate requirement.
- Treat `RawResult` as sensitive transaction data.
- Start the next payment only after the current one finishes.

## 13. Troubleshooting

| Symptom | What to check |
|---|---|
| `Unable to start payment: activity not found` | Android `MainActivity` is the current activity. |
| Checkout never returns a result on Android | `OnActivityResult` forwards to `FiuuPayment.HandleActivityResult`. |
| `A payment is already in progress.` | Wait for `PaymentCompleted` before starting another payment. |
| Android build cannot find Fiuu AARs | Restore `Fiuu.Maui.Xdk` 0.1.0 so the packed Android libraries are present. |
| iOS build cannot find native frameworks | Restore `Fiuu.Maui.Xdk` 0.1.0 so the package `ios-native` files and transitive targets are present. |
| Communication error | Device network, username, password, merchant ID, app name, verification key, and environment. |
| Format error `P03` | Required fields, amount format, and `mp_extended_vcode` when the account uses extended verify. |
| Sandbox credentials fail on production, or production credentials fail on sandbox | `mp_core_env` matches the credential set. Omitting the key uses Production V2. |
| Google Pay signing-key error | Register the signing SHA-1, or test a signed release build. |
| Apple Pay fails on simulator | Test on a physical device with Apple Pay set up. |
| Wallet payment never returns to the app | Return URL scheme is registered on the merchant account and in the host app. |
| `Transaction status unknown` | Requery by order ID before retrying payment. |

## 14. Integration checklist

**Account**

- [ ] Sandbox merchant username, password, merchant ID, app name, and verification key
- [ ] Secret key stored on the server
- [ ] Return URL scheme registered if wallet channels are enabled

**App**

- [ ] `Fiuu.Maui.Xdk` 0.1.0 referenced from NuGet
- [ ] Android `MainActivity` forwards activity results
- [ ] `PaymentCompleted` subscribed for the page lifetime
- [ ] Unique order ID and amount with two decimal places
- [ ] `mp_core_env = "4"` and sandbox credentials used for first tests

**Go-live**

- [ ] Server requery, IPN, and checksum verification implemented
- [ ] Production credentials and production `mp_core_env` set together
- [ ] Release builds use production signing
- [ ] Google Pay SHA-1 and Apple Pay merchant ID configured if those channels are enabled

## 15. Sample result payloads

Successful Android-style payload:

```json
{
  "status_code": "00",
  "amount": "1.01",
  "chksum": "…",
  "pInstruction": 0,
  "msgType": "C6",
  "paydate": 1459240430,
  "order_id": "ORD-1",
  "err_desc": "",
  "channel": "Credit",
  "app_code": "439187",
  "txn_ID": "123456"
}
```

Google Pay / Apple Pay style payload:

```json
{
  "StatCode": "00",
  "Amount": "1.10",
  "TranID": "123456",
  "OrderID": "ORD-1",
  "Currency": "MYR",
  "Domain": "YOUR_MERCHANT_ID",
  "VrfKey": "…"
}
```

Error payloads:

```json
{ "Error": "Communication Error" }
```

```json
{
  "status": false,
  "error_code": "P03",
  "error_desc": "Your payment info format not correct."
}
```

## Support

- Merchant support: [support@fiuu.com](mailto:support@fiuu.com)
- Sales: [sales@fiuu.com](mailto:sales@fiuu.com)
- Portal: [https://portal.fiuu.com](https://portal.fiuu.com)
- Core XDK concepts: [https://fiuupayment.github.io/XDK-Webview/docs/core-integration/](https://fiuupayment.github.io/XDK-Webview/docs/core-integration/)
- Response handling: [https://fiuupayment.github.io/XDK-Webview/docs/response-handling/](https://fiuupayment.github.io/XDK-Webview/docs/response-handling/)
- Android SDK: [https://github.com/FiuuPayment/Mobile-XDK-Fiuu_Android_Library](https://github.com/FiuuPayment/Mobile-XDK-Fiuu_Android_Library)
- iOS SDK: [https://github.com/FiuuPayment/Mobile-XDK-Fiuu_Swift](https://github.com/FiuuPayment/Mobile-XDK-Fiuu_Swift)
