using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashvale.AI
{
    /// <summary>
    /// The Queen's web bolt wraps the hero in a cocoon: rooted, silk closing around the body, a little
    /// damage every second. Mash SPACE (or click) to tear free; after a few seconds it gives on its own.
    /// </summary>
    public class CocoonBind : MonoBehaviour
    {
        const int PressesNeeded = 8;
        const float MaxSeconds = 6f, DamagePerSecond = 4f;

        Hero hero;
        int presses;
        float start, nextTick;
        Transform shell;
        static Material silk;

        public static bool IsBound(Hero h) => h != null && h.GetComponent<CocoonBind>() != null;

        public static void Bind(Hero h)
        {
            if (h == null || !h.IsAlive || IsBound(h)) return;
            h.gameObject.AddComponent<CocoonBind>();
        }

        void Start()
        {
            hero = GetComponent<Hero>();
            start = Time.time;
            hero.Movement.Stop();
            if (silk == null)
            {
                silk = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                silk.SetColor("_BaseColor", new Color(0.86f, 0.86f, 0.8f));
                silk.SetFloat("_Smoothness", 0.4f);
            }
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(go.GetComponent<Collider>());
            go.name = "Cocoon";
            shell = go.transform;
            shell.SetParent(transform, false);
            shell.localPosition = new Vector3(0f, 0.95f, 0f);
            shell.localScale = new Vector3(0.2f, 0.2f, 0.2f);
            go.GetComponent<Renderer>().sharedMaterial = silk;
            UIMessageEvent.Warn("You're cocooned in web!");
            Audio.AudioDirector.Play(Audio.SfxKind.HurtHero, 0.8f, 0.7f);
        }

        void Update()
        {
            if (hero == null || !hero.IsAlive) { Free(false); return; }
            hero.Status.ApplyRoot(0.25f);
            float age = Time.time - start;
            shell.localScale = Vector3.Lerp(shell.localScale, new Vector3(1.05f, 1.05f, 1.05f) * (1f - presses * 0.035f), Time.deltaTime * 8f);
            var k = Keyboard.current; var m = Mouse.current;
            bool mash = (k != null && k.spaceKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame);
            if (mash)
            {
                presses++;
                shell.localRotation = Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(0f, 360f), Random.Range(-12f, 12f));
                Audio.AudioDirector.Play(Audio.SfxKind.HitPhysical, 0.4f, 1.3f);
            }
            ScreenPrompt.Show("MASH SPACE!", "Tear free of the cocoon  ·  " + Mathf.Max(0, PressesNeeded - presses), new Color(0.95f, 0.95f, 0.9f));
            if (Time.time >= nextTick)
            {
                nextTick = Time.time + 1f;
                if (age > 0.2f) hero.Damageable.ApplyDamage(DamageInfo.Simple(DamagePerSecond, DamageType.Physical, null));
            }
            if (presses >= PressesNeeded || age >= MaxSeconds) Free(true);
        }

        void Free(bool message)
        {
            ScreenPrompt.Hide();
            if (shell != null)
            {
                VFX.SpellVfx.Burst(shell.position, 1.2f, new Color(0.85f, 0.85f, 0.8f));
                Destroy(shell.gameObject);
            }
            if (message && hero != null && hero.IsAlive) UIMessageEvent.Show("You tear free!", new Color(0.9f, 0.9f, 0.8f));
            Destroy(this);
        }

        void OnDestroy() { if (shell != null) Destroy(shell.gameObject); ScreenPrompt.Hide(); }
    }
}
