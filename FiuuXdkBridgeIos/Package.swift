// swift-tools-version:5.9
import PackageDescription

// Thin @objc bridge around Fiuu Mobile XDK (Swift) 1.1.4. The SDK's FiuuXDKController is not exposed to
// Objective-C (and therefore not to .NET), so this dynamic framework adds an @objc entry point.
let package = Package(
    name: "FiuuXDKBridge",
    platforms: [.iOS(.v16)],
    products: [
        .library(name: "FiuuXDKBridge", type: .dynamic, targets: ["FiuuXDKBridge"]),
    ],
    targets: [
        .binaryTarget(
            name: "FiuuXDKSwift",
            url: "https://github.com/FiuuPayment/Mobile-XDK-Fiuu_Swift/releases/download/1.1.4/FiuuXDKSwift.xcframework.zip",
            checksum: "a06fa823df67bddde31cc0e969ceaefedca4fc8d05433eccf476aba0c4ce5690"
        ),
        .target(name: "FiuuXDKBridge", dependencies: ["FiuuXDKSwift"]),
    ]
)
