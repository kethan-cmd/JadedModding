using BepInEx;
using HarmonyLib;
using UnityEngine.UI;

namespace JadedLoader
{
    [BepInPlugin(Id, "Jaded Loader", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        private const string Id = "jadedmodding.loader";

        private void Awake() => new Harmony(Id).PatchAll();
    }

    [HarmonyPatch(typeof(UIControllerCW), "Start")]
    internal static class Interface
    {
        private static void Postfix(UIControllerCW __instance)
        {
            for (int i = 0; i < 3; i++)
            {
                var image = __instance.hearts[i].GetComponent<Image>();
                var c = image.color;
                c[2] -= (i >> 1) / 25f;
                image.color = c;
            }
        }
    }
}
