// UISkinDirector.cs
// Puts the interface in the look of the side the screen belongs to: hide and
// scratched stone in Age 0, the culture's own metal from the moment its age-up
// is done (docs/Design/UI_Skins.md). A spectator sees the look of the player
// they are watching. When the match is left, the menus get their own back.

using UnityEngine;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.UI.Skin
{
    public sealed class UISkinDirector : MonoBehaviour
    {
        private const float Interval = 0.25f;
        private float _next;

        private void Awake() => Look();
        private void OnDestroy() => UISkins.Use(UISkins.MenuCulture);

        private void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + Interval;
            Look();
        }

        private static void Look()
        {
            var world = EntityWorld.DefaultGameObjectInjectionWorld;
            byte culture = world != null && world.IsCreated
                ? CultureConfig.GetCompletedCulture(world.EntityManager, GameSettings.ViewFactionOrLocal)
                : Cultures.None;
            UISkins.Use(culture);
        }
    }
}
