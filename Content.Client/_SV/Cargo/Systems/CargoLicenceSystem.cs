using Content.Shared._SV.Licences;

namespace Content.Client._SV.Cargo.Systems;

/// <summary>
///     SV - Tells open licence UIs (cargo console, admin AHELP bar) when a station's licences change.
/// </summary>
public sealed class CargoLicenceSystem : EntitySystem
{
    public event Action? LicencesUpdated;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<StationLicencesComponent, AfterAutoHandleStateEvent>((_, _, _) => LicencesUpdated?.Invoke());
    }
}
