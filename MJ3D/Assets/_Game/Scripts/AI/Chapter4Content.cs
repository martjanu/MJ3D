using UnityEngine;

namespace Ashvale.AI
{
    /// <summary>
    /// Chapter IV content the runtime needs without a scene reference (Resources/Chapter4Content): the shared enemy
    /// prefab, the phantom of a broken mind, the hauntings of the hold (for the sanity test panel) and Salt Tea.
    /// Built by the Chapter IV builder.
    /// </summary>
    [CreateAssetMenu(fileName = "Chapter4Content", menuName = "Ashvale/Chapter IV Content")]
    public class Chapter4Content : ScriptableObject
    {
        public EnemyAI enemyPrefab;
        public EnemyDefinition phantom;
        [Tooltip("Every haunting of the hold, in the order the test panel lists them.")]
        public EnemyDefinition[] hold;
        public Items.ItemDefinition saltTea;
        [Tooltip("The man in the chains of the Chained Hall.")]
        public Npc.NpcDefinition ezra;
        [Tooltip("The Kittiwake's survivors as their Chapter IV selves (npc_c4_*): the harbour scene in Vellmark finds the buddy here by id.")]
        public Npc.NpcDefinition[] buddies;
        [Tooltip("A shadow of the hero's fear (the Dead Men's decks at low sanity).")]
        public EnemyDefinition shadow;
        [Tooltip("What the Captain raises from the graves of his hall.")]
        public EnemyDefinition risen;
        public EnemyDefinition captain;
        [Tooltip("The hold's dungeon config: the Hold Chart draws its decks on deck too.")]
        public Dungeon.DungeonConfig holdConfig;

        static Chapter4Content cached;
        public static Chapter4Content Get() { if (cached == null) cached = Resources.Load<Chapter4Content>("Chapter4Content"); return cached; }
    }
}
