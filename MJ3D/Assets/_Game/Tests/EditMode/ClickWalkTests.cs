using Ashvale.Player;
using NUnit.Framework;

namespace Ashvale.Tests
{
    public class ClickWalkTests
    {
        [Test] public void StraightWalk_IsAllowed() => Assert.IsFalse(PlayerMovement.IsBigDetour(30f, 28f));
        [Test] public void ShortClick_WithAKink_IsAllowed() => Assert.IsFalse(PlayerMovement.IsBigDetour(18f, 6f));   // 3× but only 12 m extra
        [Test] public void FarBankOfTheRiver_IsRefused() => Assert.IsTrue(PlayerMovement.IsBigDetour(120f, 14f));    // round by a bridge
        [Test] public void ModerateDetour_IsAllowed() => Assert.IsFalse(PlayerMovement.IsBigDetour(55f, 30f));        // under 2×
    }
}
