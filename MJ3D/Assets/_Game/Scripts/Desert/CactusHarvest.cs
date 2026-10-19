using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Desert
{
    /// <summary>A cactus you can cut for cooling pulp; it grows back after a day.</summary>
    public class CactusHarvest : MonoBehaviour, Interaction.IInteractable
    {
        float readyAtHour = -1f;
        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        static float Now() { var s = World.GameSession.Current; return s != null && s.Clock != null ? (s.Clock.Day - 1) * 24f + s.Clock.Hour : Time.time / 37.5f; }

        public void Interact(Player.Hero hero)
        {
            if (Now() < readyAtHour) { Core.UIMessageEvent.Show("This cactus has already been cut. It needs a day to grow back."); return; }
            if (!Core.Services.TryGet(out Items.GameDatabase db)) return;
            var def = db.FindItem("item_cactus_pulp");
            var inv = hero.GetComponent<Player.HeroInventory>();
            if (def == null || inv == null) return;
            if (inv.Add(new Items.ItemInstance(def, 2)) <= 0) return;
            readyAtHour = Now() + 24f;
            Core.UIMessageEvent.Show("You cut away the spines and take two handfuls of cold pulp.", new Color(0.6f, 0.9f, 0.5f));
            Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.6f, 1.1f);
        }
    }
}
