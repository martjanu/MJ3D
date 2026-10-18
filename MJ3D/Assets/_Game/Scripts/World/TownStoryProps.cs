using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// Small story props in the village that come and go with flags: the miller's cart with three flour sacks
    /// for Marta (Letter of Trust). Self-spawns in the town scene.
    /// </summary>
    public class TownStoryProps : MonoBehaviour
    {
        public const string FlourTask = "flour_task", TrustMarta = "trust_marta", FlourItem = "item_flour_sack";
        static readonly Vector3 CartSpot = new Vector3(13.2f, 0f, 6.4f);
        GameObject cart;
        bool sacksSpawned;
        float nextCheck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnLoaded;
        }

        static void OnLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m)
        {
            if (s.name == GameSession.TownScene) new GameObject("Town Story Props").AddComponent<TownStoryProps>();
        }

        void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 1f;
            var f = GameSession.Current != null ? GameSession.Current.Flags : null;
            if (f == null) return;
            bool wantCart = !f.Has(TrustMarta);
            if (wantCart && cart == null)
            {
                cart = Dungeon.KitProps.Spawn("Cart", transform, CartSpot, 70f, 1.1f);
                if (cart == null) cart = new GameObject("Cart");
                cart.transform.SetParent(transform, true);
            }
            else if (!wantCart && cart != null) { Destroy(cart); cart = null; }
            if (!sacksSpawned && f.Has(FlourTask) && !f.Has(TrustMarta))
            {
                sacksSpawned = true;
                int have = 0;
                var inv = Hero.Current != null ? Hero.Current.GetComponent<HeroInventory>() : null;
                if (inv != null) foreach (var it in inv.AllItems()) if (it.Definition.id == FlourItem) have += it.Count;
                for (int i = have; i < 3; i++)
                    FlourSack.Create(transform, CartSpot + new Vector3(-1.4f + i * 0.9f, 0f, -1.6f));
            }
        }
    }

    /// <summary>One sack of Marta's flour: right-click to pick it up.</summary>
    public class FlourSack : MonoBehaviour, IInteractable
    {
        public float InteractRange => 2.2f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public static void Create(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Flour Sack");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = Layers.Interactable;
            var col = go.AddComponent<BoxCollider>(); col.center = new Vector3(0f, 0.4f, 0f); col.size = new Vector3(0.9f, 0.8f, 0.9f);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", new Color(0.88f, 0.84f, 0.72f));
            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            body.transform.localScale = new Vector3(0.62f, 0.7f, 0.5f);
            body.GetComponent<Renderer>().sharedMaterial = mat;
            var top = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(top.GetComponent<Collider>());
            top.transform.SetParent(go.transform, false);
            top.transform.localPosition = new Vector3(0f, 0.74f, 0f);
            top.transform.localScale = new Vector3(0.18f, 0.06f, 0.18f);
            top.GetComponent<Renderer>().sharedMaterial = mat;
            go.AddComponent<FlourSack>();
        }

        public void Interact(Hero hero)
        {
            if (!Services.TryGet(out GameDatabase db)) return;
            var def = db.FindItem(TownStoryProps.FlourItem);
            var inv = hero.GetComponent<HeroInventory>();
            if (def == null || inv == null) return;
            if (inv.Add(new ItemInstance(def)) <= 0) return;
            UIMessageEvent.Show("You heave a sack of flour onto your shoulder.", new Color(0.95f, 0.9f, 0.75f));
            Destroy(gameObject);
        }
    }
}
