using Ashvale.Combat;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// How much the Water Gate's bars take before they give (Ezra's greatsword; design §4: "he smashes the Water Gate").
    /// Sets its <see cref="Damageable"/> up at start; the bars are no one's friend, so his blows land on them.
    /// </summary>
    [RequireComponent(typeof(Damageable))]
    public class GateHealth : MonoBehaviour
    {
        public float health = 9000f;

        void Awake()
        {
            var d = GetComponent<Damageable>();
            d.Configure(health, 0f, 0f, null, CreatureTag.None);
            d.Friendly = false;
        }
    }
}
