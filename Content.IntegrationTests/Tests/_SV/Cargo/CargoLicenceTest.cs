using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.Cargo.Systems;
using Content.Shared._SV.Licences;
using Content.Shared.Cargo.Prototypes;
using Content.Shared.Fax.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._SV.Cargo;

public sealed class CargoLicenceTest : GameTest
{
    [SidedDependency(Side.Server)]
    private readonly CargoSystem _sCargo = null!;

    [Test]
    public async Task LicenceRequestApproveAndDeny()
    {
        var server = Pair.Server;
        var entMan = server.ResolveDependency<IEntityManager>();
        var protoMan = server.ResolveDependency<IPrototypeManager>();
        var map = await Pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var station = entMan.SpawnEntity(null, MapCoordinates.Nullspace);
            var fax = entMan.SpawnEntity("FaxMachineCentcom", map.MapCoords);
            var faxComp = entMan.GetComponent<FaxMachineComponent>(fax);
            var hidden = protoMan.Index<CargoProductPrototype>("SVAtmosphericsAir");
            var licences = entMan.AddComponent<StationLicencesComponent>(station);

            Assert.That(hidden.Visible, Is.False);
            Assert.That(_sCargo.IsProductUnlocked(station, hidden), Is.False, "Hidden product unlocked without any licence");
            Assert.That(_sCargo.ApproveLicence(station, "t1_armory"), Is.False, "Approved a licence nobody requested");

            // Deny keeps the request in the history as denied, with the reason, and unlocks nothing
            licences.Requests.Add(new LicenceRequest { Licence = "t1_armory", Requester = "Test" });
            Assert.That(_sCargo.DenyLicence(station, "t1_armory", " no "), Is.True);
            Assert.That(licences.Requests[0].Status, Is.EqualTo(LicenceRequestStatus.Denied));
            Assert.That(licences.Requests[0].Reason, Is.EqualTo("no"));
            Assert.That(_sCargo.IsProductUnlocked(station, hidden), Is.False);

            // Approve marks the new request approved and unlocks its products
            licences.Requests.Add(new LicenceRequest { Licence = "t1_armory", Requester = "Test" });
            Assert.That(_sCargo.ApproveLicence(station, "t1_armory"), Is.True);
            Assert.That(licences.Requests.Select(r => r.Status),
                Is.EqualTo(new[] { LicenceRequestStatus.Denied, LicenceRequestStatus.Approved }));
            Assert.That(_sCargo.IsProductUnlocked(station, hidden), Is.True, "Approved licence did not unlock its product");

            // Both answers were faxed to CentComm
            Assert.That(faxComp.PrintingQueue, Has.Count.EqualTo(2));
            Assert.That(faxComp.PrintingQueue.Last().StampState, Is.EqualTo("paper_stamp-ok"));
            // A Fluent parse error prints the raw key instead of the form
            Assert.That(faxComp.PrintingQueue.Select(p => p.Content), Has.None.StartsWith("sv-licence-fax"));

            entMan.DeleteEntity(station);
        });
    }
}
