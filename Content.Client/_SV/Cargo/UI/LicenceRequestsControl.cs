using Content.Client._SV.Cargo.Systems;
using Content.Client.Stylesheets;
using Content.Shared._SV.Licences;
using Robust.Client.Console;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.Client._SV.Cargo.UI;

/// <summary>
///     SV - Pending cargo licence requests in the admin AHELP (F1) menu, one card each.
///     Admins are Central Command here. Hidden while nothing is pending.
/// </summary>
public sealed class LicenceRequestsControl : BoxContainer
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPrototypeManager _protoMan = default!;
    [Dependency] private IClientConsoleHost _console = default!;

    private readonly Label _title = new() { StyleClasses = { StyleClass.LabelHeading } };
    private readonly BoxContainer _cards = new() { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4 };

    public LicenceRequestsControl()
    {
        IoCManager.InjectDependencies(this);
        Orientation = LayoutOrientation.Vertical;
        Margin = new Thickness(4, 4, 4, 6);
        SeparationOverride = 4;
        AddChild(_title);
        AddChild(_cards);
    }

    protected override void EnteredTree()
    {
        base.EnteredTree();
        _entMan.System<CargoLicenceSystem>().LicencesUpdated += Populate;
        Populate();
    }

    protected override void ExitedTree()
    {
        base.ExitedTree();
        _entMan.System<CargoLicenceSystem>().LicencesUpdated -= Populate;
    }

    private void Populate()
    {
        _cards.RemoveAllChildren();

        var query = _entMan.EntityQueryEnumerator<StationLicencesComponent, MetaDataComponent>();
        while (query.MoveNext(out var station, out var comp, out var meta))
        {
            foreach (var request in comp.Requests)
            {
                if (request.Status != LicenceRequestStatus.Pending ||
                    !_protoMan.Resolve(request.Licence, out var licence) ||
                    !_protoMan.Resolve(licence.CargoAccount, out var account))
                    continue;

                var requestedBy = Loc.GetString("sv-licence-requests-requester",
                    ("requester", request.Requester),
                    ("time", request.RequestedAt.ToString(@"hh\:mm")));
                var where = Loc.GetString("sv-licence-requests-detail",
                    ("station", meta.EntityName),
                    ("account", Loc.GetString(account.Name)));
                _cards.AddChild(MakeCard(_entMan.GetNetEntity(station), licence, requestedBy, where));
            }
        }

        _title.Text = Loc.GetString("sv-licence-requests-title", ("count", _cards.ChildCount));
        Visible = _cards.ChildCount > 0;
    }

    private Control MakeCard(NetEntity station, CargoLicencePrototype licence, string requestedBy, string where)
    {
        var icon = new TextureRect
        {
            Texture = _entMan.System<SpriteSystem>().Frame0(licence.Icon),
            MinSize = new(32, 32),
            Stretch = TextureRect.StretchMode.KeepCentered,
            VerticalAlignment = VAlignment.Center,
        };

        var text = new BoxContainer { Orientation = LayoutOrientation.Vertical, HorizontalExpand = true };
        text.AddChild(new Label { Text = licence.Name, StyleClasses = { StyleClass.LabelKeyText }, ClipText = true });
        // No ClipText: these lines must stay fully readable
        text.AddChild(new Label { Text = requestedBy, StyleClasses = { StyleClass.LabelWeak } });
        text.AddChild(new Label { Text = where, StyleClasses = { StyleClass.LabelWeak } });

        var header = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6 };
        header.AddChild(icon);
        header.AddChild(text);

        var reason = new LineEdit { PlaceHolder = Loc.GetString("sv-licence-requests-reason"), HorizontalExpand = true };
        var approve = new Button { Text = Loc.GetString("sv-licence-requests-approve"), MinWidth = 80, StyleClasses = { StyleClass.Positive } };
        var deny = new Button { Text = Loc.GetString("sv-licence-requests-deny"), MinWidth = 80, StyleClasses = { StyleClass.Negative } };

        approve.OnPressed += _ => _console.ExecuteCommand($"licence_approve {station} {licence.ID}");
        // Quotes would break the command's argument parsing
        deny.OnPressed += _ => _console.ExecuteCommand($"licence_deny {station} {licence.ID} {reason.Text.Replace("\"", "")}");

        var actions = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
        actions.AddChild(reason);
        actions.AddChild(deny);
        actions.AddChild(approve);

        var body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4, Margin = new Thickness(6) };
        body.AddChild(header);
        body.AddChild(actions);

        var card = new PanelContainer { StyleClasses = { StyleClass.PanelDark } };
        card.AddChild(body);
        return card;
    }
}
