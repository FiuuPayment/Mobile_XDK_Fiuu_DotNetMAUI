# Fiuu.Maui.Xdk

Fiuu Mobile XDK for .NET MAUI (Android + iOS).

Source: [https://github.com/fiuu-mobile/Mobile_XDK_Fiuu_DotNetMAUI](https://github.com/fiuu-mobile/Mobile_XDK_Fiuu_DotNetMAUI)

Full integration guide: `docs/integration-guide.md`

## Install

```bash
dotnet add package Fiuu.Maui.Xdk --version 0.1.0
```

The package includes the native Android libraries and iOS frameworks. Target `net9.0-android` and/or `net9.0-ios`. Android requires API 26+. iOS requires 16.0+.

License: MIT. Third-party native libraries are listed in `THIRD-PARTY-NOTICES.md`.

## Start a payment

On Android, forward activity results from `MainActivity`:

```csharp
protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
{
    base.OnActivityResult(requestCode, resultCode, data);
    Fiuu.Maui.Xdk.FiuuPayment.HandleActivityResult(requestCode, resultCode, data);
}
```

Then start a payment from shared MAUI code:

```csharp
FiuuPayment.PaymentCompleted += result =>
{
    // result.IsSuccess is a client-side hint for a final status 00. Confirm on your server.
    // result.OrderId, result.TransactionId, result.Amount, result.Checksum, result.RequiresServerConfirmation
    // result.StatusCode, result.IsPending, result.RawResult, result.Error, result.IsCancelled
};

FiuuPayment.StartPayment(new Dictionary<string, object?>
{
    ["mp_username"] = "...",
    ["mp_password"] = "...",
    ["mp_merchant_ID"] = "...",
    ["mp_app_name"] = "...",
    ["mp_verification_key"] = "...",
    ["mp_amount"] = "1.10",
    ["mp_order_ID"] = "ORD-1",
    ["mp_currency"] = "MYR",
    ["mp_country"] = "MY",
    ["mp_channel"] = "multi",
    ["mp_core_env"] = "4" // 1 prod V1, 2 prod V2, 3 UAT, 4 sandbox
});
```

Set `mp_core_env` explicitly. If it is omitted, the native SDK uses Production V2.

Confirm the final payment status on your server. Verify `chksum` / `skey` / `VrfKey` with the merchant secret key on the server. Keep the secret key off the device.
