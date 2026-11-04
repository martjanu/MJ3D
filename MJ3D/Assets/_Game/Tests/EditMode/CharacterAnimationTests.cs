using System.IO;
using System.Linq;
using Ashvale.Items;
using Ashvale.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>The KayKit people's moves (2026-11-04): every upgraded character has the full set, bound to its rig.</summary>
    public class CharacterAnimationTests
    {
        static readonly string[] States =
        {
            "Idle", "Walk", "Run", "Attack", "Interact", "Hit", "Cast", "UseItem", "PickUp", "Dodge", "Chop",
            "SitDown", "Sit", "SitUp", "FloorDown", "SitFloor", "FloorUp", "Die", "DieB", "LieDown", "Lie", "GetUp",
        };

        static string[] Upgraded() => Directory.GetFiles("Assets/_Game/Prefabs/Resources/Visuals", "V5_*.prefab")
            .Select(p => p.Replace("\\", "/"))
            .Where(p => { var g = AssetDatabase.LoadAssetAtPath<GameObject>(p); var m = g != null ? g.transform.Find("Model") : null; return m != null && m.Find("Rig") != null; })
            .ToArray();

        [Test]
        public void MostPeople_AreUpgraded()
        {
            Assert.GreaterOrEqual(Upgraded().Length, 140, "the KayKit people should share the full set of moves");
        }

        [Test]
        public void EveryUpgradedController_HasEveryMove_WithAClip()
        {
            foreach (var p in Upgraded())
            {
                var anim = AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponentInChildren<Animator>(true);
                var ac = anim != null ? anim.runtimeAnimatorController as AnimatorController : null;
                Assert.IsNotNull(ac, p + " has no controller");
                var states = ac.layers[0].stateMachine.states.Select(s => s.state).ToList();
                foreach (var n in States)
                {
                    var st = states.FirstOrDefault(s => s.name == n);
                    Assert.IsNotNull(st, p + " lacks the " + n + " state");
                    Assert.IsNotNull(st.motion, p + "'s " + n + " has no clip");
                }
                Assert.IsTrue(states.First(s => s.name == "Walk").speedParameterActive, p + ": the walk must follow the body's speed");
            }
        }

        [Test]
        public void SharedClips_BindToTheRig()
        {
            var p = Upgraded().First();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(p).transform.Find("Model");
            var ac = model.GetComponent<Animator>().runtimeAnimatorController;
            var walk = ac.animationClips.First(c => c.name == "Walking_A");
            var bindings = AnimationUtility.GetCurveBindings(walk);
            Assert.Greater(bindings.Length, 20);
            int found = bindings.Count(b => model.Find(b.path) != null);
            Assert.AreEqual(bindings.Length, found, "every curve of the shared walk must find its bone in " + p);
        }

        [Test]
        public void TheWeapon_PicksTheAttack()
        {
            ItemDefinition W(string id, bool two = false) { var d = ScriptableObject.CreateInstance<ItemDefinition>(); d.id = id; d.category = ItemCategory.Weapon; d.twoHanded = two; return d; }
            Assert.AreEqual(CharacterAnimator.AttackKind.Own, CharacterAnimator.AttackKindFor(null));
            Assert.AreEqual(CharacterAnimator.AttackKind.Blade, CharacterAnimator.AttackKindFor(W("item_worn_shortsword")));
            Assert.AreEqual(CharacterAnimator.AttackKind.Dagger, CharacterAnimator.AttackKindFor(W("item_rondel_dagger")));
            Assert.AreEqual(CharacterAnimator.AttackKind.Spear, CharacterAnimator.AttackKindFor(W("item_hunting_spear")));
            Assert.AreEqual(CharacterAnimator.AttackKind.TwoHanded, CharacterAnimator.AttackKindFor(W("item_warhammer")));
            Assert.AreEqual(CharacterAnimator.AttackKind.TwoHanded, CharacterAnimator.AttackKindFor(W("item_big_thing", true)));
            Assert.AreEqual(CharacterAnimator.AttackKind.Staff, CharacterAnimator.AttackKindFor(W("item_ember_staff")));
            Assert.AreEqual(CharacterAnimator.AttackKind.Bow, CharacterAnimator.AttackKindFor(W("item_hunting_bow")));
        }

        [Test]
        public void RunningStarts_AboveAWalkingPace()
        {
            Assert.Greater(CharacterAnimator.RunFrom, 1.5f, "a person walking at 1.4 m/s must walk, not run");
        }
    }
}
