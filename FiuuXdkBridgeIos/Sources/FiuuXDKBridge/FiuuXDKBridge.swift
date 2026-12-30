import Foundation
import UIKit
import FiuuXDKSwift

/// Objective-C visible entry point for the Fiuu XDK (iOS) so it can be used from .NET MAUI.
@objc(FiuuXDKBridge)
public final class FiuuXDKBridge: NSObject {

    /// Presents the Fiuu payment UI full screen on top of `presenter`.
    ///
    /// `completion` is called exactly once: (resultJson, nil) on success or (nil, errorDescription) on failure.
    ///
    /// Fiuu Cash: the SDK can first report a result with `pInstruction` = 1 (a number or the string "1"). That is
    /// not the final result - the user still has to read the payment instructions - so the screen stays open and
    /// the call is not completed. A later terminal result or error completes it as usual. If the user closes the
    /// instruction screen instead, the call completes once with the instruction result.
    @objc(presentPaymentFrom:details:completion:)
    @MainActor
    public func presentPayment(
        from presenter: UIViewController,
        details: [String: Any],
        completion: @escaping (String?, String?) -> Void
    ) {
        let controller = FiuuXDKController(with: details)
        let nav = PaymentNavigationController(rootViewController: controller)
        nav.modalPresentationStyle = .fullScreen

        let session = PaymentSession()

        let finish: (String?, String?) -> Void = { result, error in
            guard !session.finished else { return }
            session.finished = true
            if presenter.presentedViewController != nil {
                presenter.dismiss(animated: true) { completion(result, error) }
            } else {
                completion(result, error)
            }
        }

        // The user closed the screen (e.g. the instruction screen) without a terminal result: report what we have.
        // `finish` sets `finished` before dismissing, so this does not fire a second time on its own dismissal.
        nav.onDismissed = {
            guard !session.finished, let instruction = session.pendingInstruction else { return }
            session.finished = true
            completion(instruction, nil)
        }

        presenter.present(nav, animated: true) {
            controller.startXDK(completion: { result in
                switch result {
                case .success(let json):
                    if FiuuXDKBridge.isPaymentInstruction(json) {
                        // Keep the screen open; do not set `finished`.
                        if !session.finished { session.pendingInstruction = json }
                    } else {
                        finish(json, nil)
                    }
                case .failure(let err):
                    finish(nil, err.localizedDescription)
                }
            }, onFinishDeepLink: { [weak controller] in
                // TNG eWallet returns to the app through a deep link. The SDK expects the host to close the
                // payment screen then, otherwise it stays open until the user closes it manually.
                DispatchQueue.main.async { controller?.closePayment() }
            })
        }
    }

    /// True when the result JSON has `pInstruction` equal to 1, as a number or the string "1".
    private static func isPaymentInstruction(_ json: String) -> Bool {
        guard let data = json.data(using: .utf8),
              let object = try? JSONSerialization.jsonObject(with: data) as? [String: Any],
              let value = object["pInstruction"] else { return false }
        if let number = value as? NSNumber { return number.intValue == 1 }
        if let text = value as? String { return text.trimmingCharacters(in: .whitespaces) == "1" }
        return false
    }
}

/// State shared by the callbacks of one payment.
private final class PaymentSession {
    var finished = false
    var pendingInstruction: String?
}

/// Reports when the payment screen is actually dismissed (not when another screen is shown over it).
private final class PaymentNavigationController: UINavigationController {
    var onDismissed: (() -> Void)?

    override func viewDidDisappear(_ animated: Bool) {
        super.viewDidDisappear(animated)
        if isBeingDismissed { onDismissed?() }
    }
}
