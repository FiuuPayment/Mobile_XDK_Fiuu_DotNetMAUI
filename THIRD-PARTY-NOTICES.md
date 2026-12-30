# Third-party notices

`Fiuu.Maui.Xdk` is MIT-licensed. The NuGet package also redistributes native libraries that keep their own licenses.

## Fiuu native SDKs

| Component | Version | License | Source |
|---|---|---|---|
| FiuuXDKSwift | 1.1.4 | MIT | https://github.com/FiuuPayment/Mobile-XDK-Fiuu_Swift |
| Fiuu Mobile XDK Android | 3.34.49 | Provided by Fiuu for merchant apps | https://github.com/FiuuPayment/Mobile-XDK-Fiuu_Android_Library |

The iOS MIT notice from FiuuXDKSwift:

```
MIT License
Copyright (c) 2024 Fiuu Mobile Team <mobile@fiuu.com>
```

## Android libraries packed with the NuGet package

| Component | Version | License |
|---|---|---|
| androidx.asynclayoutinflater:asynclayoutinflater | 1.0.0 | Apache-2.0 |
| androidx.databinding:viewbinding | 8.9.1 | Apache-2.0 |
| androidx.media:media | 1.0.0 | Apache-2.0 |
| androidx.webkit:webkit | 1.14.0 | Apache-2.0 |
| com.google.android.gms:play-services-base | 18.5.0 | Android Software Development Kit License |
| com.google.android.gms:play-services-basement | 18.4.0 | Android Software Development Kit License |
| com.google.android.gms:play-services-identity | 18.1.0 | Android Software Development Kit License |
| com.google.android.gms:play-services-maps | 18.0.2 | Android Software Development Kit License |
| com.google.android.gms:play-services-pay | 16.5.0 | Android Software Development Kit License |
| com.google.android.gms:play-services-tasks | 18.2.0 | Android Software Development Kit License |
| com.google.android.gms:play-services-wallet | 19.4.0 | Android Software Development Kit License |
| com.google.zxing:core | 3.5.0 | Apache-2.0 |
| com.squareup.okhttp3:okhttp | 4.12.0 | Apache-2.0 |
| com.squareup.okio:okio-jvm | 3.6.0 | Apache-2.0 |
| org.apache.commons:commons-lang3 | 3.4 | Apache-2.0 |
| org.jetbrains.kotlin:kotlin-stdlib-common | 1.9.10 | Apache-2.0 |
| org.jspecify:jspecify | 1.0.0 | Apache-2.0 |

Google Play services libraries are included so a MAUI app can start the Fiuu Android checkout, including Google Pay. Those libraries remain under the Android Software Development Kit License: https://developer.android.com/studio/terms

Apache-2.0: https://www.apache.org/licenses/LICENSE-2.0
