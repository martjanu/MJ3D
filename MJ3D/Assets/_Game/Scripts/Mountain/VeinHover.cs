using Ashvale.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The name of an ore vein under the mouse, and what digs it (Chapter VIII; the user, 2026-11-17: "the ores must
    /// plainly show that they can be mined"; asked: glints and a label on hover). One per scene, made by the first
    /// <see cref="OreVein"/> that wakes: each frame it looks under the cursor and shows the game's tooltip while a vein
    /// is there.
    /// </summary>
    public class VeinHover : MonoBehaviour
    {
        static VeinHover instance;
        bool showing;
        OreVein last;

        public static void Ensure()
        {
            if (instance != null) return;
            instance = new GameObject("Vein Hover").AddComponent<VeinHover>();
        }

        void OnDestroy() { if (instance == this) instance = null; if (showing) UI.ItemTooltip.Hide(); }

        void Update()
        {
            var cam = Camera.main; var mouse = Mouse.current;
            OreVein vein = null;
            bool overUI = UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            if (cam != null && mouse != null && Hero.Current != null && !overUI)
            {
                var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
                if (Physics.Raycast(ray, out var hit, 200f, LayerMask.GetMask("Interactable"), QueryTriggerInteraction.Ignore))
                    vein = hit.collider.GetComponentInParent<OreVein>();
            }
            if (vein != null && !vein.CanInteract) vein = null;
            if (vein == last) return;
            last = vein;
            if (vein != null) { UI.ItemTooltip.ShowText(vein.Label()); showing = true; }
            else if (showing) { UI.ItemTooltip.Hide(); showing = false; }
        }
    }
}
