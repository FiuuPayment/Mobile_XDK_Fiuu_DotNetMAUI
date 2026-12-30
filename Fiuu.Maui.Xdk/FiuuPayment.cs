namespace Fiuu.Maui.Xdk;

/// <summary>
/// Starts a Fiuu payment with the native Android or iOS SDK and raises <see cref="PaymentCompleted"/>.
/// </summary>
public static partial class FiuuPayment
{
    public const int PaymentRequestCode = 2001;

    static int _inProgress;

    public static event Action<FiuuPaymentResult>? PaymentCompleted;

    public static bool IsPaymentInProgress => Volatile.Read(ref _inProgress) == 1;

    /// <summary>
    /// Starts a payment using the native SDK of the current platform.
    /// Keys match the Fiuu XDK payment-details dictionary (`mp_username`, `mp_amount`, ...).
    /// </summary>
    public static void StartPayment(IReadOnlyDictionary<string, object?> paymentDetails)
    {
        ArgumentNullException.ThrowIfNull(paymentDetails);

        if (Interlocked.CompareExchange(ref _inProgress, 1, 0) != 0)
        {
            NotifyCompleted(new FiuuPaymentResult { Error = "A payment is already in progress." });
            return;
        }

        try
        {
            StartPaymentCore(paymentDetails);
        }
        catch (Exception ex)
        {
            Complete(new FiuuPaymentResult { Error = "Failed to start payment: " + ex.Message });
        }
    }

    private static partial void StartPaymentCore(IReadOnlyDictionary<string, object?> paymentDetails);

    internal static void Complete(FiuuPaymentResult result)
    {
        if (Interlocked.CompareExchange(ref _inProgress, 0, 1) != 1)
            return;

        NotifyCompleted(FiuuPaymentResult.Normalize(result));
    }

    static void NotifyCompleted(FiuuPaymentResult result)
    {
        var handler = PaymentCompleted;
        if (handler == null)
            return;

        if (MainThread.IsMainThread)
            handler(result);
        else
            MainThread.BeginInvokeOnMainThread(() => handler(result));
    }
}
