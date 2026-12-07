using System.Linq;
using Content.Client._SV.Cargo.Systems;
using Content.Client._SV.Cargo.UI;
using Content.Client.Stylesheets;
using Content.Client.UserInterface.Controls;
using Content.Shared._SV.Licences;
using Content.Shared.Cargo.Components;
using Robust.Client.UserInterface.Controls;

namespace Content.Client.Cargo.UI
{
    public sealed partial class CargoConsoleMenu : FancyWindow
    {
        public event Action<LicenceProductRow>? OnLicenceSelected;

        private IEnumerable<CargoLicencePrototype> LicencePrototypes =>
            _protoManager.EnumeratePrototypes<CargoLicencePrototype>();

        protected override void EnteredTree()
        {
            base.EnteredTree();
            _entityManager.System<CargoLicenceSystem>().LicencesUpdated += PopulateLicences;
            LicenceSearchBar.OnTextChanged += OnLicenceSearch;
        }

        protected override void ExitedTree()
        {
            base.ExitedTree();
            _entityManager.System<CargoLicenceSystem>().LicencesUpdated -= PopulateLicences;
            LicenceSearchBar.OnTextChanged -= OnLicenceSearch;
        }

        /// <summary>
        ///     The licence tab only shows on consoles whose account has at least one licence.
        /// </summary>
        private void SetupLicenceTab()
        {
            TabContainer.SetTabTitle(2, Loc.GetString("sv-cargo-console-menu-tab-title-licences"));
            TabContainer.SetTabVisible(2,
                _entityManager.TryGetComponent<CargoOrderConsoleComponent>(_owner, out var console) &&
                LicencePrototypes.Any(l => l.CargoAccount == console.Account));
        }

        private void OnLicenceSearch(LineEdit.LineEditEventArgs args) => PopulateLicences();

        /// <summary>
        ///     Left list: every licence this account can request. Right list: this account's requests, newest first.
        /// </summary>
        public void PopulateLicences()
        {
            Licences.RemoveAllChildren();
            Licence_Requests.RemoveAllChildren();

            if (!_entityManager.TryGetComponent<CargoOrderConsoleComponent>(_owner, out var console))
                return;

            _entityManager.TryGetComponent<StationLicencesComponent>(_station, out var station);
            var licences = LicencePrototypes.Where(l => l.CargoAccount == console.Account).ToList();

            licences.Sort((x, y) =>
                string.Compare(x.Name, y.Name, StringComparison.CurrentCultureIgnoreCase));

            var search = LicenceSearchBar.Text.Trim().ToLowerInvariant();
            foreach (var prototype in licences)
            {
                if (search.Length != 0 &&
                    !prototype.Name.ToLowerInvariant().Contains(search) &&
                    !prototype.Description.ToLowerInvariant().Contains(search))
                    continue;

                var row = MakeLicenceRow(prototype);
                row.LicenceDescription.Text = prototype.Description;

                if (station?.Bought.Contains(prototype.ID) == true)
                {
                    SetLicenceStatus(row, LicenceRequestStatus.Approved);
                    row.MainButton.Disabled = true;
                }
                else if (station?.Requests.Any(r => r.Licence == prototype.ID && r.Status == LicenceRequestStatus.Pending) == true)
                {
                    SetLicenceStatus(row, LicenceRequestStatus.Pending);
                    row.MainButton.Disabled = true;
                }
                else
                {
                    row.MainButton.OnPressed += _ => OnLicenceSelected?.Invoke(row);
                }

                Licences.AddChild(row);
            }

            if (station == null)
                return;

            for (var i = station.Requests.Count - 1; i >= 0; i--)
            {
                var request = station.Requests[i];
                if (!_protoManager.Resolve(request.Licence, out var prototype) || prototype.CargoAccount != console.Account)
                    continue;

                var row = MakeLicenceRow(prototype);
                row.LicenceDescription.Text = Loc.GetString("sv-cargo-console-licence-request-line",
                    ("requester", request.Requester),
                    ("time", request.RequestedAt.ToString(@"hh\:mm")));
                row.MainButton.ToolTip = request.Reason;
                SetLicenceStatus(row, request.Status);
                row.MainButton.Disabled = true;
                Licence_Requests.AddChild(row);
            }
        }

        private LicenceProductRow MakeLicenceRow(CargoLicencePrototype prototype)
        {
            return new LicenceProductRow
            {
                Licence = prototype,
                LicenceName = { Text = prototype.Name },
                MainButton = { ToolTip = prototype.Description },
                Icon = { Texture = _spriteSystem.Frame0(prototype.Icon) }
            };
        }

        private static void SetLicenceStatus(LicenceProductRow row, LicenceRequestStatus status)
        {
            var (text, style) = status switch
            {
                LicenceRequestStatus.Approved => ("sv-cargo-console-licence-approved", StyleClass.StatusGood),
                LicenceRequestStatus.Denied => ("sv-cargo-console-licence-denied", StyleClass.StatusBad),
                _ => ("sv-cargo-console-licence-pending", StyleClass.StatusWarning),
            };
            row.LicencePrice.Text = Loc.GetString(text);
            row.LicencePrice.StyleClasses.Add(style);
        }
    }
}
