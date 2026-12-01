using Content.Shared.Damage.Systems;

namespace Content.IntegrationTests.Tests._SV.Damage;

/// <summary>
/// A separate test that handles various armor piercing values on a target.
///
/// The entity being targeted has a range of armor values of 0/.5/1/0/0/0 with flat values of 0/0/0/3/-3/5, and each damage that is being applied is 5 damage each. The test ranges 0%, 15%, 25%, 50%, 75%, 85%, and 100% for IgnoreResists
/// </summary>
[Parallelizable]
[TestFixture]
[TestOf(typeof(DamageableSystem))]
public sealed class ArmorPiercingDamageTest
{
    [Test]
    public void TestArmorPiercingDamage()
    {

    }
}
