using System.Collections.Generic;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Robust.Packaging.AssetProcessing;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._SV.Damage;

/// <summary>
/// A separate test that handles various armor piercing values on a target.
///
/// The entity being targeted has a range of armor values of 0/.5/1/0/0/0 with flat values of 0/0/0/3/-3/5, and each damage that is being applied is 5 damage each. The test ranges 0%, 15%, 25%, 50%, 75%, 85%, and 100% for IgnoreResists
/// </summary>
[Parallelizable]
[TestFixture]
[TestOf(typeof(DamageableComponent))]
[TestOf(typeof(DamageableSystem))]
public sealed class ArmorPiercingDamageTest : GameTest
{
    private const string ArmoredTestEntityID = "ArmoredTestEntityID";

    private const string DamageType1 = "DamageType1";
    private const string DamageType2 = "DamageType2";
    private const string DamageType3 = "DamageType3";
    private const string DamageType4 = "DamageType4";
    private const string DamageType5 = "DamageType5";
    private const string DamageType6 = "DamageType6";

    private const string TestModifier = "TestModifier";

    private const string TestGroup = "TestGroup";
    private const string BlockedTestGroup = "BlockedTestGroup";

    [TestPrototypes]
    private const string Prototypes = $@"
- type: damageType
  id: {DamageType1}
  name: damage-type-blunt

- type: damageType
  id: {DamageType2}
  name: damage-type-blunt

- type: damageType
  id: {DamageType3}
  name: damage-type-blunt

- type: damageType
  id: {DamageType4}
  name: damage-type-blunt

- type: damageType
  id: {DamageType5}
  name: damage-type-blunt

- type: damageType
  id: {DamageType6}
  name: damage-type-blunt

- type: damageGroup
  id: {TestGroup}
  name: damage-group-brute
  damageTypes:
    - {DamageType1}
    - {DamageType2}
    - {DamageType3}
    - {DamageType4}
    - {DamageType5}
    - {DamageType6}

- type: damageGroup
  id: {BlockedTestGroup}
  name: damage-group-brute
  damageTypes:
    - {DamageType3}
    - {DamageType6}

- type: damageModifierSet
  id: {TestModifier}
  coefficients:
    {DamageType1}: 1  # WEIRD EDGE CASE ALERT! WEIRD EDGE CASE ALERT! In theory, this should never need to be specified, but if it does for whatever reason get specified, it causes negative ignoreResistances to add damage.
    {DamageType2}: .5
    {DamageType3}: 0
  flatReductions:
    {DamageType4}: 2.5
    {DamageType5}: -2.5
    {DamageType6}: 5

- type: entity
  id: {ArmoredTestEntityID}
  name: {ArmoredTestEntityID}
  components:
  - type: Damageable
    damageModifierSet: TestModifier
  - type: Injurable
";

    [Test]
    public async Task TestArmorPiercingDamage()
    {
        var pair = Pair;
        var server = pair.Server;

        var sEntityManager = server.ResolveDependency<IEntityManager>();
        var sPrototypeManager = server.ResolveDependency<IPrototypeManager>();
        var sEntitySystemManager = server.ResolveDependency<IEntitySystemManager>();

        EntityUid sDamageableEntity = default;
        DamageableComponent sDamageableComponent = null;
        DamageableSystem sDamageableSystem = null;

        DamageGroupPrototype testGroup = default!;
        DamageGroupPrototype  blockedTestGroup = default!;

        DamageTypePrototype type1 = default!;
        DamageTypePrototype type2 = default!;
        DamageTypePrototype type3 = default!;
        DamageTypePrototype type4 = default!;
        DamageTypePrototype type5 = default!;
        DamageTypePrototype type6 = default!;

        DamageModifierSetPrototype modSet = default!;

        var map = await pair.CreateTestMap();

        await server.WaitPost(() =>
        {
            var coordinates = map.MapCoords;
            testGroup = sPrototypeManager.Index<DamageGroupPrototype>(TestGroup);
            blockedTestGroup = sPrototypeManager.Index<DamageGroupPrototype>(BlockedTestGroup);

            type1 = sPrototypeManager.Index<DamageTypePrototype>(DamageType1);
            type2 = sPrototypeManager.Index<DamageTypePrototype>(DamageType2);
            type3 = sPrototypeManager.Index<DamageTypePrototype>(DamageType3);
            type4 = sPrototypeManager.Index<DamageTypePrototype>(DamageType4);
            type5 = sPrototypeManager.Index<DamageTypePrototype>(DamageType5);
            type6 = sPrototypeManager.Index<DamageTypePrototype>(DamageType6);

            modSet = sPrototypeManager.Index<DamageModifierSetPrototype>(TestModifier);

            sDamageableEntity = sEntityManager.SpawnEntity(ArmoredTestEntityID, coordinates);
            sDamageableComponent = sEntityManager.GetComponent<DamageableComponent>(sDamageableEntity);
            sDamageableSystem = sEntitySystemManager.GetEntitySystem<DamageableSystem>();
        });


        //Two tests are ran here.
        //The first test, runs through and iterates armor piercing values increasing by 10% every iteration until it reaches complete armor piercing.
        //The second test tests two edge cases.
        //  - If an armor piercing value goes above 100%, it should cap the value so that it doesn't appear health out of thin air.
        //  - if an armor piercing value goes below 0%, it should add armor.

        await server.WaitAssertion(() =>
        {
            var uid = sDamageableEntity;
            var ent = new Entity<DamageableComponent>(uid, sDamageableComponent);
            var typeDamage = FixedPoint2.New(5); //How much each damage should do
            //Because making a new damage specifier spreads damage across each type, you need to take how much damage you want each type to do and then multiply it by how many types there are
            //Example: 5 damage per type, times 6 types, equals a total of 30, then spread across the 6 types, ends up dealing 5 damage per type.
            var totalDamage = testGroup.DamageTypes.Count * typeDamage;

            //First test:
            //Repeatedly damage the ArmoredTestEntityID, check to see if it was damaged properly, and then clear the damage, and increase the armor piercing value.
            for (FixedPoint2 i = 0; i <= 1; i += .1)
            {
                DamageSpecifier damageToDo = new(testGroup, totalDamage, i);

                sDamageableSystem.ChangeDamage(ent, damageToDo);
                var recievedDamage = sDamageableSystem.GetPositiveDamage(ent);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(recievedDamage[type1.ID], Is.EqualTo(typeDamage), "Failed to do base damage");
                    Assert.That(recievedDamage[type2.ID], Is.EqualTo(typeDamage * (1 - (.5 * (1 - i)))), $"Failed penetrating 50% armor at {i*100}% armor pierce");
                    Assert.That(recievedDamage.DamageDict.GetValueOrDefault(type3), Is.EqualTo(typeDamage * (1 - (1 * (1 - i)))), $"Failed penetrating 100% armor at {i*100}% armor pierce"); //if there isn't any damage, it doesn't exist in the damage dictionary.
                }

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(recievedDamage[type4.ID], Is.EqualTo(typeDamage - (2.5 * (1 - i))), $"Failed penetrating a flat 3 damage reduction at {i*100}% armor pierce");
                    Assert.That(recievedDamage[type5.ID], Is.EqualTo(typeDamage + (2.5 * (1 - i))), $"Failed penetrating a flat 3 damage addition at {i*100}% armor pierce");
                    Assert.That(recievedDamage.DamageDict.GetValueOrDefault(type6), Is.EqualTo(typeDamage - (5 * (1 - i))), $"Failed penetrating a flat 5 damage addition at {i*100}% armor pierce");
                }

                sDamageableSystem.ClearAllDamage(ent);
            }

            DamageSpecifier overPenDamage = new (testGroup, totalDamage, 5);   //Create a damage specifier with 500% ignoreResistances modifier. It should not do five times damage
            DamageSpecifier underPenDamage = new (testGroup, totalDamage, -.5);//Create a damage specifier with -50% ignoreResistances modifier. It should not heal you, do more damage, or other weird stuff.
            sDamageableSystem.ChangeDamage(ent, overPenDamage);

            Assert.That(sDamageableSystem.GetTotalDamage(ent), Is.EqualTo(totalDamage), "Failed when ignoreResists was set to 5");
            sDamageableSystem.ClearAllDamage(ent);

            sDamageableSystem.ChangeDamage(ent, new DamageSpecifier(blockedTestGroup, 10, 1)); //What is this? Type3 and Type6 should block all damage, but if it ends up healing this off, then it did something DUMB.

            sDamageableSystem.ChangeDamage(ent, underPenDamage);
            var newDamage = sDamageableSystem.GetPositiveDamage(ent);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(newDamage.DamageDict.GetValueOrDefault(type1), Is.EqualTo(typeDamage), "Failed to do base damage with negative ignoreResists");
                Assert.That(newDamage.DamageDict.GetValueOrDefault(type2), Is.EqualTo(FixedPoint2.New(1.25)), "Failed to add coefficient armor with negative ignoreResists");
                Assert.That(newDamage.DamageDict.GetValueOrDefault(type3), Is.EqualTo(FixedPoint2.New(5)), "Failed to do no damage with negative ignoreResists");
                Assert.That(newDamage.DamageDict.GetValueOrDefault(type4), Is.EqualTo(FixedPoint2.New(1.25)), "Failed to add flat reduction with negative ignoreResists");
                Assert.That(newDamage.DamageDict.GetValueOrDefault(type5), Is.EqualTo(FixedPoint2.New(8.75)), "Failed to add damage with negative ignoreResists");
                Assert.That(newDamage.DamageDict.GetValueOrDefault(type6), Is.EqualTo(FixedPoint2.New(5)), "Failed to do no damage with negative ignoreResists");
            }
        });
    }
}
