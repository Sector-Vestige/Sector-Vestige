using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._SV.Licences;

/// <summary>
///     SV - Added to a station when it first requests a cargo licence. Tracks approved licences and every request made.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
public sealed partial class StationLicencesComponent : Component
{
    /// <summary>
    ///     Licences Central Command approved. Their products are unlocked for the station.
    /// </summary>
    [DataField, AutoNetworkedField]
    public HashSet<ProtoId<CargoLicencePrototype>> Bought = new();

    /// <summary>
    ///     Every licence request this shift, oldest first. Pending ones wait for Central Command (the admins).
    /// </summary>
    [DataField, AutoNetworkedField]
    public List<LicenceRequest> Requests = new();
}

[Serializable, NetSerializable, DataDefinition]
public sealed partial class LicenceRequest
{
    [DataField]
    public ProtoId<CargoLicencePrototype> Licence;

    [DataField]
    public string Requester = string.Empty;

    /// <summary>
    ///     Shift time (round duration) when it was requested.
    /// </summary>
    [DataField]
    public TimeSpan RequestedAt;

    [DataField]
    public LicenceRequestStatus Status = LicenceRequestStatus.Pending;

    /// <summary>
    ///     Why Central Command denied it, if they said.
    /// </summary>
    [DataField]
    public string? Reason;
}

[Serializable, NetSerializable]
public enum LicenceRequestStatus : byte
{
    Pending,
    Approved,
    Denied,
}
