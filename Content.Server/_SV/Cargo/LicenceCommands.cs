using Content.Server.Administration;
using Content.Server.Administration.Logs;
using Content.Server.Cargo.Systems;
using Content.Shared.Administration;
using Content.Shared.Database;
using Robust.Shared.Console;

namespace Content.Server._SV.Cargo;

// SV - Used by the licence requests bar in the admin AHELP menu. Also works by hand.

[AdminCommand(AdminFlags.Adminhelp)]
public sealed class LicenceApproveCommand : LocalizedEntityCommands
{
    [Dependency] private CargoSystem _cargo = default!;
    [Dependency] private IAdminLogManager _adminLog = default!;

    public override string Command => "licence_approve";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 2 || !NetEntity.TryParse(args[0], out var net) || !EntityManager.TryGetEntity(net, out var station))
        {
            shell.WriteError(Help);
            return;
        }

        if (!_cargo.ApproveLicence(station.Value, args[1]))
        {
            shell.WriteError(Loc.GetString("cmd-licence-not-pending"));
            return;
        }

        _adminLog.Add(LogType.Action, LogImpact.Medium,
            $"{shell.Player?.Name ?? "Server"} approved cargo licence {args[1]} for {EntityManager.ToPrettyString(station.Value)}");
    }
}

[AdminCommand(AdminFlags.Adminhelp)]
public sealed class LicenceDenyCommand : LocalizedEntityCommands
{
    [Dependency] private CargoSystem _cargo = default!;
    [Dependency] private IAdminLogManager _adminLog = default!;

    public override string Command => "licence_deny";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length < 2 || !NetEntity.TryParse(args[0], out var net) || !EntityManager.TryGetEntity(net, out var station))
        {
            shell.WriteError(Help);
            return;
        }

        var reason = string.Join(' ', args[2..]);
        if (!_cargo.DenyLicence(station.Value, args[1], reason))
        {
            shell.WriteError(Loc.GetString("cmd-licence-not-pending"));
            return;
        }

        _adminLog.Add(LogType.Action, LogImpact.Medium,
            $"{shell.Player?.Name ?? "Server"} denied cargo licence {args[1]} for {EntityManager.ToPrettyString(station.Value)}, reason: {reason}");
    }
}
