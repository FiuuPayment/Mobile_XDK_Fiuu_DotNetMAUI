using Android.App;
using Android.Content;
using Android.Util;

namespace Fiuu.Maui.Xdk;

public static partial class FiuuPayment
{
    const string Tag = "FiuuPayment";
    const string PaymentActivityClass = "com.fiuu.xdk.PaymentActivity";
    const string PaymentDetailsExtra = "paymentDetails";
    const string TransactionResultExtra = "transactionResult";

    private static partial void StartPaymentCore(IReadOnlyDictionary<string, object?> paymentDetails)
    {
        if (Platform.CurrentActivity is not Activity activity)
        {
            Complete(new FiuuPaymentResult { Error = "Unable to start payment: activity not found." });
            return;
        }

        try
        {
            var details = new Java.Util.HashMap();
            foreach (var pair in paymentDetails)
            {
                if (pair.Value == null)
                    continue;
                details.Put(pair.Key, ToJavaValue(pair.Value));
            }

            var intent = new Intent();
            intent.SetClassName(activity, PaymentActivityClass);
            intent.PutExtra(PaymentDetailsExtra, details);
            activity.StartActivityForResult(intent, PaymentRequestCode);
            Log.Info(Tag, "Started " + PaymentActivityClass);
        }
        catch (Exception ex)
        {
            Log.Error(Tag, "Failed to start payment: " + ex);
            Complete(new FiuuPaymentResult { Error = "Failed to start payment: " + ex.Message });
        }
    }

    /// <summary>
    /// Forward Android activity results from the host <c>MainActivity</c>.
    /// Returns true when the result belonged to a Fiuu payment.
    /// </summary>
    public static bool HandleActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        if (requestCode != PaymentRequestCode)
            return false;

        if (!IsPaymentInProgress)
            return true;

        var transactionResult = data?.GetStringExtra(TransactionResultExtra);
        if (!string.IsNullOrWhiteSpace(transactionResult))
        {
            Complete(new FiuuPaymentResult { RawResult = transactionResult });
            return true;
        }

        Complete(new FiuuPaymentResult
        {
            IsCancelled = resultCode != Result.Ok || data?.Extras == null,
            Error = resultCode == Result.Ok ? "Payment finished without a transaction result." : null
        });
        return true;
    }

    static Java.Lang.Object ToJavaValue(object value) => value switch
    {
        bool b => new Java.Lang.Boolean(b),
        int i => new Java.Lang.Integer(i),
        long l => new Java.Lang.Long(l),
        float f => new Java.Lang.Float(f),
        double d => new Java.Lang.Double(d),
        string s => new Java.Lang.String(s),
        Java.Lang.Object java => java,
        _ => new Java.Lang.String(value.ToString() ?? string.Empty)
    };
}
