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
        Component last;

        public static void Ensure()
        {
            if (instance != null) return;
            instance = new GameObject("Vein Hover").AddComponent<VeinHover>();
        }

        void OnDestroy() { if (instance == this) instance = null; if (showing) UI.ItemTooltip.Hide(); }

        void Update()
        {
            var cam = Camera.main; var mouse = Mouse.current;
            Component vein = null; string label = null;
            bool overUI = UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            if (cam != null && mouse != null && Hero.Current != null && !overUI)
            {
                var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
                if (Physics.Raycast(ray, out var hit, 200f, LayerMask.GetMask("Interactable"), QueryTriggerInteraction.Ignore))
                {
                    var ore = hit.collider.GetComponentInParent<OreVein>();
                    var sticks = hit.collider.GetComponentInParent<StickPile>();
                    var wood = hit.collider.GetComponentInParent<SmashableWood>();
                    if (ore != null && ore.CanInteract) { vein = ore; label = ore.Label(); }
                    else if (sticks != null && sticks.CanInteract) { vein = sticks; label = sticks.Label(); }   // (the stick piles too, 2026-11-18)
                    else if (wood != null && wood.CanInteract) { vein = wood; label = wood.Label(); }   // (and the mine's woodwork)
                }
            }
            if (vein == last) return;
            last = vein;
            if (vein != null) { UI.ItemTooltip.ShowText(label); showing = true; }
            else if (showing) { UI.ItemTooltip.Hide(); showing = false; }
        }
    }
}
