using System.Linq;
using Content.Server.Administration.Managers;
using Content.Server.Fax;
using Content.Server.GameTicking;
using Content.Shared._SV.Licences;
using Content.Shared._SV.Licences.Events;
using Content.Shared.Administration;
using Content.Shared.Cargo.Components;
using Content.Shared.Cargo.Prototypes;
using Content.Shared.Database;
using Content.Shared.Fax.Components;
using Content.Shared.Paper;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Server.Cargo.Systems;

/// <summary>
///     SV - Cargo licences: a department requests a licence for free, Central Command (the admins) approves
///     or denies it from the AHELP menu, and an approved licence unlocks its hidden cargo products for the station.
/// </summary>
public sealed partial class CargoSystem
{
    [Dependency] private IAdminManager _adminManager = default!;
    [Dependency] private FaxSystem _fax = default!;
    [Dependency] private GameTicker _gameTicker = default!;

    /// <summary>
    ///     Request and answer forms print here, so CentComm can file them in character.
    /// </summary>
    private static readonly EntProtoId CentcomFax = "FaxMachineCentcom";

    private void InitializeLicences()
    {
        SubscribeLocalEvent<CargoOrderConsoleComponent, CargoConsoleBuyLicenceMessage>(OnRequestLicence);
    }

    private void OnRequestLicence(Entity<CargoOrderConsoleComponent> ent, ref CargoConsoleBuyLicenceMessage args)
    {
        if (_station.GetOwningStation(ent) is not { } station ||
            !ProtoMan.Resolve(args.Licence, out var licence) ||
            !ProtoMan.Resolve(ent.Comp.Account, out var account))
            return;

        // Client-sent, so check it really is this console's licence
        if (licence.CargoAccount != ent.Comp.Account)
            return;

        var licences = EnsureComp<StationLicencesComponent>(station);
        if (licences.Bought.Contains(licence.ID) || GetPendingRequest(licences, licence.ID) != null)
            return;

        if (!_accessReaderSystem.IsAllowed(args.Actor, ent))
        {
            _popup.PopupCursor(Loc.GetString("cargo-console-order-not-allowed"), args.Actor);
            PlayDenySound(ent, ent.Comp);
            return;
        }

        var requester = _identity.GetIdentityShortInfo(args.Actor, ent)
                        ?? Loc.GetString("cargo-console-fund-transfer-user-unknown");
        var request = new LicenceRequest
        {
            Licence = licence.ID,
            Requester = requester,
            RequestedAt = _gameTicker.RoundDuration(),
        };
        licences.Requests.Add(request);
        Dirty(station, licences);
        FaxLicenceForm(station, licence, request);
        _audio.PlayPvs(ApproveSound, ent);

        _adminLogger.Add(LogType.Action,
            LogImpact.Medium,
            $"{ToPrettyString(args.Actor):user} requested cargo licence {licence.ID} for account {ent.Comp.Account}");

        // Ping the admins in the requester's AHELP channel; only admins see it
        if (TryComp(args.Actor, out ActorComponent? actor))
        {
            var text = Loc.GetString("sv-cargo-licence-request-ahelp",
                ("requester", requester),
                ("account", Loc.GetString(account.Name)),
                ("licence", licence.Name),
                ("station", Name(station)));
            var msg = new SharedBwoinkSystem.BwoinkTextMessage(actor.PlayerSession.UserId,
                SharedBwoinkSystem.SystemUserId,
                text,
                adminOnly: true);

            foreach (var admin in _adminManager.ActiveAdmins)
            {
                if (_adminManager.GetAdminData(admin)?.HasFlag(AdminFlags.Adminhelp) ?? false)
                    RaiseNetworkEvent(msg, admin.Channel);
            }
        }

        UpdateOrders(station);
    }

    /// <summary>
    ///     Central Command approves a pending licence: its products unlock and the department hears about it.
    /// </summary>
    public bool ApproveLicence(EntityUid station, ProtoId<CargoLicencePrototype> licenceId)
    {
        if (!TryComp<StationLicencesComponent>(station, out var licences) ||
            GetPendingRequest(licences, licenceId) is not { } request ||
            !ProtoMan.Resolve(licenceId, out var licence))
            return false;

        request.Status = LicenceRequestStatus.Approved;
        licences.Bought.Add(licenceId);
        Dirty(station, licences);
        FaxLicenceForm(station, licence, request);
        AnnounceLicence(station, licence, Loc.GetString("sv-cargo-licence-approved-radio", ("licence", licence.Name)));
        UpdateOrders(station);
        return true;
    }

    /// <summary>
    ///     Central Command denies a pending licence. The department can request it again later.
    /// </summary>
    public bool DenyLicence(EntityUid station, ProtoId<CargoLicencePrototype> licenceId, string reason)
    {
        if (!TryComp<StationLicencesComponent>(station, out var licences) ||
            GetPendingRequest(licences, licenceId) is not { } request ||
            !ProtoMan.Resolve(licenceId, out var licence))
            return false;

        request.Status = LicenceRequestStatus.Denied;
        request.Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        Dirty(station, licences);
        FaxLicenceForm(station, licence, request);
        var message = string.IsNullOrWhiteSpace(reason)
            ? Loc.GetString("sv-cargo-licence-denied-radio", ("licence", licence.Name))
            : Loc.GetString("sv-cargo-licence-denied-reason-radio", ("licence", licence.Name), ("reason", reason.Trim()));
        AnnounceLicence(station, licence, message);
        UpdateOrders(station);
        return true;
    }

    private static LicenceRequest? GetPendingRequest(StationLicencesComponent licences, ProtoId<CargoLicencePrototype> licence)
    {
        return licences.Requests.Find(r => r.Licence == licence && r.Status == LicenceRequestStatus.Pending);
    }

    /// <summary>
    ///     Prints the request, or CentComm's stamped answer, at every CentComm fax.
    /// </summary>
    private void FaxLicenceForm(EntityUid station, CargoLicencePrototype licence, LicenceRequest request)
    {
        if (!ProtoMan.Resolve(licence.CargoAccount, out var account))
            return;

        var status = request.Status.ToString().ToLowerInvariant();
        var content = Loc.GetString($"sv-licence-fax-{status}-content",
            ("licence", FormattedMessage.EscapeText(licence.Name)),
            ("description", FormattedMessage.EscapeText(licence.Description)),
            ("account", Loc.GetString(account.Name)),
            ("station", FormattedMessage.EscapeText(Name(station))),
            ("requester", FormattedMessage.EscapeText(request.Requester)),
            ("requested", request.RequestedAt.ToString(@"hh\:mm")),
            ("time", _gameTicker.RoundDuration().ToString(@"hh\:mm")),
            ("reason", FormattedMessage.EscapeText(request.Reason ?? Loc.GetString("sv-licence-fax-no-reason"))));
        var name = Loc.GetString($"sv-licence-fax-{status}-name", ("licence", licence.Name));

        // Answers get CentComm's stamp plus approved/denied; colors copied from RubberStampCentcom/Approved/Denied
        FaxPrintout printout = request.Status switch
        {
            LicenceRequestStatus.Approved => new FaxPrintout(content, name, stampState: "paper_stamp-ok", stampedBy:
            [
                new StampDisplayInfo { StampedName = Loc.GetString("stamp-component-stamped-name-centcom"), StampedColor = Color.FromHex("#006600") },
                new StampDisplayInfo { StampedName = Loc.GetString("stamp-component-stamped-name-approved"), StampedColor = Color.FromHex("#00be00") },
            ]),
            LicenceRequestStatus.Denied => new FaxPrintout(content, name, stampState: "paper_stamp-deny", stampedBy:
            [
                new StampDisplayInfo { StampedName = Loc.GetString("stamp-component-stamped-name-centcom"), StampedColor = Color.FromHex("#006600") },
                new StampDisplayInfo { StampedName = Loc.GetString("stamp-component-stamped-name-denied"), StampedColor = Color.FromHex("#a23e3e") },
            ]),
            _ => new FaxPrintout(content, name),
        };

        var faxes = EntityQueryEnumerator<FaxMachineComponent, MetaDataComponent>();
        while (faxes.MoveNext(out var faxUid, out var fax, out var meta))
        {
            if (meta.EntityPrototype?.ID == CentcomFax.Id)
                _fax.Receive(faxUid, printout, null, fax);
        }
    }

    /// <summary>
    ///     Says the outcome over the department's radio, from one of its cargo consoles on the station.
    /// </summary>
    private void AnnounceLicence(EntityUid station, CargoLicencePrototype licence, string message)
    {
        if (!ProtoMan.Resolve(licence.CargoAccount, out var account))
            return;

        var query = EntityQueryEnumerator<CargoOrderConsoleComponent>();
        while (query.MoveNext(out var uid, out var console))
        {
            if (console.Account != licence.CargoAccount || _station.GetOwningStation(uid) != station)
                continue;

            _radio.SendRadioMessage(uid, message, account.RadioChannel, uid);
            return;
        }
    }

    /// <summary>
    ///     Visible products are always unlocked; hidden ones only when an approved licence lists them.
    /// </summary>
    public bool IsProductUnlocked(EntityUid station, CargoProductPrototype product)
    {
        if (product.Visible)
            return true;

        if (!TryComp<StationLicencesComponent>(station, out var licences))
            return false;

        return licences.Bought.Any(id => ProtoMan.Resolve(id, out var licence) && licence.Products.Contains(product.ID));
    }
}
