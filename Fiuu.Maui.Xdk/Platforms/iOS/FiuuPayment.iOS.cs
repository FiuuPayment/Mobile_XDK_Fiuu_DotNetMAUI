using FiuuXdkBridgeIos;
using Foundation;

namespace Fiuu.Maui.Xdk;

public static partial class FiuuPayment
{
    // Keep the bridge alive while the payment UI is on screen.
    static FiuuXDKBridge? _bridge;

    private static partial void StartPaymentCore(IReadOnlyDictionary<string, object?> paymentDetails)
    {
        var presenter = Platform.GetCurrentUIViewController();
        if (presenter == null)
        {
            Complete(new FiuuPaymentResult { Error = "Unable to start payment: no view controller." });
            return;
        }

        var details = new NSMutableDictionary<NSString, NSObject>();
        foreach (var pair in paymentDetails)
        {
            if (pair.Value == null)
                continue;
            details[pair.Key] = ToNativeValue(pair.Value);
        }

        _bridge = new FiuuXDKBridge();
        _bridge.PresentPayment(presenter, details, (result, error) =>
        {
            _bridge = null;
            if (error != null)
                Complete(new FiuuPaymentResult { Error = "Payment failed: " + error });
            else
                Complete(new FiuuPaymentResult { RawResult = result?.ToString() ?? "No result" });
        });
    }

    static NSObject ToNativeValue(object value) => value switch
    {
        bool b => NSNumber.FromBoolean(b),
        int i => NSNumber.FromInt32(i),
        long l => NSNumber.FromInt64(l),
        float f => NSNumber.FromFloat(f),
        double d => NSNumber.FromDouble(d),
        NSObject native => native,
        _ => new NSString(value.ToString() ?? string.Empty)
    };
}
