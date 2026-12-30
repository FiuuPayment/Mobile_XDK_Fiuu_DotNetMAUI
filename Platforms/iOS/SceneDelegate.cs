using Foundation;

namespace MauiTester;

// Apps built with the iOS 27 SDK (Xcode 27) don't launch without the UIScene life cycle. Registered in Info.plist.
[Register("SceneDelegate")]
public class SceneDelegate : MauiUISceneDelegate
{
}
