using CoreAnimation;
using Foundation;
using ObjCRuntime;

namespace CushtyApps;

/// <summary>The layer drawn into. CushtyUI's renderer turns display sync on, which only a Mac's layer has.</summary>
[Register("CushtyLayer")]
internal sealed class CushtyLayer : CAMetalLayer
{
    public CushtyLayer()
    {
    }

    public CushtyLayer(NativeHandle handle) : base(handle)
    {
    }

    [Export("setDisplaySyncEnabled:")]
    public void SetDisplaySyncEnabled(bool enabled)
    {
    }
}
