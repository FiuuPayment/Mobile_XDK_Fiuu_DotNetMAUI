using System.Text.Json;

namespace Fiuu.Maui.Xdk;

/// <summary>Outcome of a Fiuu payment started through <see cref="FiuuPayment"/>.</summary>
public sealed class FiuuPaymentResult
{
    public bool IsCancelled { get; init; }

    public string? RawResult { get; init; }

    public string? Error { get; init; }

    /// <summary>Fiuu <c>status_code</c> / <c>StatCode</c> when the SDK returned JSON. <c>00</c> is paid, <c>11</c> failed, <c>22</c> pending.</summary>
    public string? StatusCode { get; init; }

    /// <summary>True when the payment is not final, including Fiuu Cash <c>pInstruction</c> = 1 and status <c>22</c>.</summary>
    public bool IsPending { get; init; }

    public string? OrderId { get; init; }

    public string? TransactionId { get; init; }

    public string? Amount { get; init; }

    public string? Currency { get; init; }

    public string? Channel { get; init; }

    public string? Checksum { get; init; }

    public string? MsgType { get; init; }

    public string? Domain { get; init; }

    public string? AppCode { get; init; }

    public string? PayDate { get; init; }

    /// <summary>
    /// Always true when the SDK returned a transaction payload. The mobile result is a client-side hint.
    /// Confirm status, amount, order ID, and checksum on your server with the merchant secret key.
    /// </summary>
    public bool RequiresServerConfirmation =>
        !IsCancelled && (!string.IsNullOrWhiteSpace(RawResult) || IsPending || !string.IsNullOrEmpty(StatusCode));

    /// <summary>
    /// Client-side hint only. True when the SDK JSON reports status <c>00</c> and the result is final.
    /// Confirm every payment on your server before fulfilling the order. Do not place the merchant secret key in the app.
    /// </summary>
    public bool IsSuccess =>
        !IsCancelled
        && !IsPending
        && string.IsNullOrEmpty(Error)
        && string.Equals(StatusCode, "00", StringComparison.Ordinal);

    public override string ToString()
    {
        if (IsCancelled)
            return "Payment cancelled or no result.";
        if (!string.IsNullOrEmpty(Error) && string.IsNullOrEmpty(StatusCode))
            return Error;
        if (IsPending)
            return $"Payment pending. Status {StatusCode ?? "unknown"}. Order {OrderId ?? "-"}. Confirm on your server.";
        if (IsSuccess)
            return $"SDK reported paid. Order {OrderId ?? "-"}. Transaction {TransactionId ?? "-"}. Confirm on your server.";
        if (!string.IsNullOrEmpty(Error))
            return Error;
        if (!string.IsNullOrEmpty(StatusCode))
            return $"Payment status {StatusCode}. Order {OrderId ?? "-"}. Confirm on your server.";
        return "No result";
    }

    internal static FiuuPaymentResult Normalize(FiuuPaymentResult result)
    {
        if (result.IsCancelled || !string.IsNullOrEmpty(result.Error) || string.IsNullOrWhiteSpace(result.RawResult))
            return result;

        return FromRawResult(result.RawResult);
    }

    internal static FiuuPaymentResult FromRawResult(string rawResult)
    {
        try
        {
            using var document = JsonDocument.Parse(rawResult);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return new FiuuPaymentResult { RawResult = rawResult };
            }

            var error = ReadString(root, "Error", "error", "err_desc", "ErrorDesc");
            var status = ReadString(root, "status_code", "StatCode", "status");
            var instruction = IsInstruction(root);
            var unknown = ContainsUnknownStatus(rawResult, root);
            var pending = instruction || status == "22" || unknown;

            if (string.IsNullOrWhiteSpace(error) && status is "11")
                error = ReadString(root, "err_desc", "ErrorDesc") ?? "Payment failed.";

            return new FiuuPaymentResult
            {
                RawResult = rawResult,
                StatusCode = status,
                IsPending = pending,
                Error = string.IsNullOrWhiteSpace(error) ? null : error,
                OrderId = ReadString(root, "order_id", "OrderID", "mp_order_ID", "orderid"),
                TransactionId = ReadString(root, "txn_ID", "TranID", "txnID", "tranID", "mp_transaction_id"),
                Amount = ReadString(root, "amount", "Amount", "mp_amount"),
                Currency = ReadString(root, "currency", "Currency"),
                Channel = ReadString(root, "channel", "Channel"),
                Checksum = ReadString(root, "chksum", "skey", "VrfKey"),
                MsgType = ReadString(root, "msgType", "MsgType"),
                Domain = ReadString(root, "Domain", "domain", "mp_merchant_ID"),
                AppCode = ReadString(root, "app_code", "AppCode", "appcode"),
                PayDate = ReadString(root, "paydate", "Paydate", "PayDate")
            };
        }
        catch (JsonException)
        {
            return new FiuuPaymentResult { RawResult = rawResult };
        }
    }

    static bool IsInstruction(JsonElement root)
    {
        if (!root.TryGetProperty("pInstruction", out var value))
            return false;

        return value.ValueKind switch
        {
            JsonValueKind.Number => value.TryGetInt32(out var number) && number == 1,
            JsonValueKind.String => value.GetString()?.Trim() == "1",
            _ => false
        };
    }

    static bool ContainsUnknownStatus(string rawResult, JsonElement root)
    {
        if (rawResult.Contains("Transaction status unknown", StringComparison.OrdinalIgnoreCase))
            return true;

        var message = ReadString(root, "msgType", "message", "Error", "error");
        return message?.Contains("unknown", StringComparison.OrdinalIgnoreCase) == true
            && message.Contains("status", StringComparison.OrdinalIgnoreCase);
    }

    static string? ReadString(JsonElement root, params string[] names)
    {
        foreach (var name in names)
        {
            if (!root.TryGetProperty(name, out var value))
                continue;

            var text = value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Number => value.GetRawText(),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                _ => null
            };

            if (!string.IsNullOrWhiteSpace(text))
                return text.Trim();
        }

        return null;
    }
}
