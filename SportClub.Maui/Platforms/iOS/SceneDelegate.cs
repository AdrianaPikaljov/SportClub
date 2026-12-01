using Foundation;

namespace SportClub.Maui
{
    /// <summary>
    /// iOS 27 nõuab, et rakendus kasutaks UIScene elutsüklit (vt Info.plist → UIApplicationSceneManifest).
    /// MAUI teeb kogu töö ise, siin on ainult klass, millele Info.plist viitab.
    /// </summary>
    [Register("SceneDelegate")]
    public class SceneDelegate : MauiUISceneDelegate
    {
    }
}
