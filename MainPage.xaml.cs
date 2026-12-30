using Fiuu.Maui.Xdk;

namespace MauiTester;

public partial class MainPage : ContentPage
{
	public MainPage()
	{
		InitializeComponent();

		// Pre-fill non-secret defaults from Helpers/FiuuMerchantConfig.cs (git-ignored).
		// The verification key is typed on this page and is not pre-filled.
		MerchantIdEntry.Text = FiuuMerchantConfig.MerchantId;
		AppNameEntry.Text = FiuuMerchantConfig.AppName;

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

	void OnPaymentCompleted(FiuuPaymentResult result)
	{
		StatusLabel.Text = FormatResult(result);
	}

	private void OnPayClicked(object? sender, EventArgs e)
	{
		var merchantId = MerchantIdEntry.Text?.Trim();
		var appName = AppNameEntry.Text?.Trim();
		var verificationKey = VerificationKeyEntry.Text?.Trim();

		if (string.IsNullOrEmpty(merchantId) || string.IsNullOrEmpty(appName) || string.IsNullOrEmpty(verificationKey))
		{
			StatusLabel.Text = "Please enter Merchant ID, App name and Verification key.";
			return;
		}

		if (IsPlaceholder(FiuuMerchantConfig.Username) || IsPlaceholder(FiuuMerchantConfig.Password)
			|| IsPlaceholder(merchantId) || IsPlaceholder(appName) || IsPlaceholder(verificationKey))
		{
			StatusLabel.Text = "Replace the YOUR_* placeholders in Helpers/FiuuMerchantConfig.cs and on this page before starting a payment.";
			return;
		}

		StatusLabel.Text = "";
		FiuuPayment.StartPayment(new Dictionary<string, object?>
		{
			["mp_username"] = FiuuMerchantConfig.Username,
			["mp_password"] = FiuuMerchantConfig.Password,
			["mp_app_name"] = appName,
			["mp_merchant_ID"] = merchantId,
			["mp_verification_key"] = verificationKey,
			["mp_amount"] = "1.10",
			["mp_order_ID"] = "ORD-" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
			["mp_currency"] = "MYR",
			["mp_country"] = "MY",
			["mp_channel"] = "multi",
			["mp_bill_description"] = "Sample",
			["mp_bill_name"] = "Test User",
			["mp_bill_email"] = "test@example.com",
			["mp_bill_mobile"] = "0123456789",
			["mp_core_env"] = "4",
			["mp_enable_fullscreen"] = true,
			["mp_closebutton_display"] = true,
		});
	}

	static string FormatResult(FiuuPaymentResult result)
	{
		var lines = new List<string> { result.ToString() };
		if (!string.IsNullOrEmpty(result.Amount))
			lines.Add($"Amount: {result.Amount} {result.Currency}".Trim());
		if (result.RequiresServerConfirmation)
			lines.Add("Confirm this payment on your server before fulfilling the order.");
#if DEBUG
		if (!string.IsNullOrWhiteSpace(result.RawResult))
			lines.Add(result.RawResult);
#endif
		return string.Join('\n', lines);
	}

	static bool IsPlaceholder(string? value) =>
		string.IsNullOrWhiteSpace(value) || value.StartsWith("YOUR_", StringComparison.Ordinal);
}
