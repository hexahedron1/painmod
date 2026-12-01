using BepInEx;
using BepInEx.Logging;
using System.Security.Permissions;

#pragma warning disable CS0618
[assembly: SecurityPermission(SecurityAction.RequestMinimum, SkipVerification = true)]
#pragma warning restore CS0618

namespace PainMod;

[BepInPlugin("hexahedron1.pain", "Pain mod", "1.1.0.1")]
sealed class Plugin : BaseUnityPlugin {
    public new static ManualLogSource Logger;
    public void OnEnable() {
        Logger = base.Logger;
        Hooks.Apply();
    }
    public void OnDisable() {
        Hooks.Unapply();
    }
}
