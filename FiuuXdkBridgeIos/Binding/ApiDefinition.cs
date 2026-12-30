using System;
using Foundation;
using UIKit;

namespace FiuuXdkBridgeIos
{
	// Swift: @objc(FiuuXDKBridge) final class FiuuXDKBridge : NSObject
	[BaseType(typeof(NSObject), Name = "FiuuXDKBridge")]
	interface FiuuXDKBridge
	{
		// resultJson / error: exactly one of them is non-null.
		[Export("presentPaymentFrom:details:completion:")]
		void PresentPayment(UIViewController presenter, NSDictionary details, Action<NSString?, NSString?> completion);
	}
}
