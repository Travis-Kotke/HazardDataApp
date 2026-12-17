using System.Collections.ObjectModel;
using System.Globalization;
using HazardDataApp.BusinessLogic.Models;
using HazardDataApp.BusinessLogic.Services;

namespace HazardDataApp.UI.Views;

public partial class BuildingPage : ContentPage
{
    private const double CampusLatitude = 44.02796369809483;
    private const double CampusLongitude = -88.55193452323155;
    private const double MetersPerMile = 1609.344;
    private const double EarthRadiusMeters = 6371008.8;

    private readonly IReportService reportService;
    private bool busy;
    private bool updatingSelection;
    private bool changingBuilding;
    private string? selectedBuildingName;
    private string originalName = "";
    private string originalLat = "";
    private string originalLong = "";
    private string originalFloors = "";
    private bool originalBasement;

    public ObservableCollection<CampusBuilding> Buildings { get; } = new();

    public BuildingPage(IReportService reportService)
    {
        InitializeComponent();
        this.reportService = reportService;
        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadBuildingsAsync();
    }

    private async Task LoadBuildingsAsync()
    {
        if (busy) return;
        SetBusy(true);
        try
        {
            ShowBuildings(await reportService.GetCampusBuildingsAsync());
        }
        catch (Exception)
        {
            await AppDialogs.AlertAsync(this, "Couldn't load buildings",
                "Check your connection and try again.", "OK");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void OnSaveBuildingClicked(object sender, EventArgs e)
    {
        if (busy || changingBuilding) return;

        var building = await ReadBuildingAsync();
        if (building is null) return;

        var editingName = selectedBuildingName;
        if (editingName is null && Buildings.Any(existing =>
                string.Equals(existing.Name, building.Name, StringComparison.Ordinal)))
        {
            await AppDialogs.AlertAsync(this, "Duplicate building name",
                "A building with this name already exists.");
            return;
        }

        if (!IsWithinOneMileOfCampus(building.Lat, building.Long))
        {
            changingBuilding = true;
            bool continueSaving;
            try
            {
                var action = editingName is null ? "add this building" : "save these changes";
                continueSaving = await AppDialogs.ConfirmAsync(this,
                    "Outside UW Oshkosh campus?",
                    $"Whoa, this building doesn't appear to be within one mile of the UW Oshkosh campus. Are you sure you want to {action}?",
                    "Continue", "Go back");
            }
            finally
            {
                changingBuilding = false;
            }

            if (!continueSaving) return;
        }

        try
        {
            SetBusy(true);
            var saved = editingName is null
                ? await reportService.AddCampusBuildingAsync(building)
                : await reportService.UpdateCampusBuildingAsync(editingName, building);

            selectedBuildingName = saved.Name;
            ShowBuildings(Buildings.Where(item =>
                    item.Name != saved.Name && (editingName is null || item.Name != editingName))
                .Append(saved)
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .ToList());

            await AppDialogs.AlertAsync(this, "Building saved", "The building has been saved successfully.");
        }
        catch (Exception ex)
        {
            await AppDialogs.AlertAsync(this, "Couldn't save building",
                ex is ArgumentException ? ex.Message : "The building couldn't be saved. Check your connection and try again.");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task<CampusBuilding?> ReadBuildingAsync()
    {
        var name = NameEntry.Text?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(name))
        {
            await AppDialogs.AlertAsync(this, "Missing name", "Please enter a value for Name.");
            return null;
        }

        if (string.IsNullOrWhiteSpace(LatEntry.Text))
        {
            await AppDialogs.AlertAsync(this, "Missing latitude", "Please enter a value for Latitude.");
            return null;
        }

        if (!decimal.TryParse(LatEntry.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var lat))
        {
            await AppDialogs.AlertAsync(this, "Invalid latitude", "Enter a valid numeric latitude.");
            return null;
        }
        if (lat is < -90 or > 90)
        {
            await AppDialogs.AlertAsync(this, "Invalid latitude", "Latitude must be between -90 and 90 degrees.");
            return null;
        }

        if (string.IsNullOrWhiteSpace(LongEntry.Text))
        {
            await AppDialogs.AlertAsync(this, "Missing longitude", "Please enter a value for Longitude.");
            return null;
        }

        if (!decimal.TryParse(LongEntry.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var longitude))
        {
            await AppDialogs.AlertAsync(this, "Invalid longitude", "Enter a valid numeric longitude.");
            return null;
        }
        if (longitude is < -180 or > 180)
        {
            await AppDialogs.AlertAsync(this, "Invalid longitude", "Longitude must be between -180 and 180 degrees.");
            return null;
        }

        if (string.IsNullOrWhiteSpace(FloorsEntry.Text))
        {
            await AppDialogs.AlertAsync(this, "Missing floors", "Please enter a value for Floors.");
            return null;
        }

        if (!long.TryParse(FloorsEntry.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var floors))
        {
            await AppDialogs.AlertAsync(this, "Invalid floors", "Enter a whole number for floors.");
            return null;
        }
        if (floors <= 0)
        {
            await AppDialogs.AlertAsync(this, "Invalid floors", "Floors must be greater than zero.");
            return null;
        }

        return new CampusBuilding
        {
            Name = name,
            Lat = lat,
            Long = longitude,
            Floors = floors,
            Basement = BasementSwitch.IsToggled
        };
    }

    private static bool IsWithinOneMileOfCampus(decimal latitude, decimal longitude)
    {
        static double ToRadians(double degrees) => degrees * Math.PI / 180;

        var latitudeRadians = ToRadians((double)latitude);
        var campusLatitudeRadians = ToRadians(CampusLatitude);
        var latitudeDelta = latitudeRadians - campusLatitudeRadians;
        var longitudeDelta = ToRadians((double)longitude - CampusLongitude);
        var haversine = Math.Pow(Math.Sin(latitudeDelta / 2), 2)
            + Math.Cos(latitudeRadians) * Math.Cos(campusLatitudeRadians)
            * Math.Pow(Math.Sin(longitudeDelta / 2), 2);
        var boundedHaversine = Math.Clamp(haversine, 0, 1);
        var distanceMeters = EarthRadiusMeters
            * 2 * Math.Atan2(Math.Sqrt(boundedHaversine), Math.Sqrt(1 - boundedHaversine));

        return distanceMeters <= MetersPerMile;
    }

    private void ShowBuildings(IReadOnlyList<CampusBuilding> buildings, bool preserveEditorEdits = true)
    {
        var previousName = selectedBuildingName;
        var preserveEdits = preserveEditorEdits && HasUnsavedChanges();
        var editedName = NameEntry.Text;
        var editedLat = LatEntry.Text;
        var editedLong = LongEntry.Text;
        var editedFloors = FloorsEntry.Text;
        var editedBasement = BasementSwitch.IsToggled;

        updatingSelection = true;
        try
        {
            Buildings.Clear();
            for (var index = 0; index < buildings.Count; index++)
            {
                buildings[index].RowColor = index % 2 == 0 ? "#FFFFFF" : "#F3F7FB";
                Buildings.Add(buildings[index]);
            }
            BuildingsList.SelectedItem = Buildings.FirstOrDefault(item => item.Name == selectedBuildingName);
        }
        finally
        {
            updatingSelection = false;
        }

        if (BuildingsList.SelectedItem is CampusBuilding selected)
            ShowBuilding(selected);
        else
            ShowNewBuilding();

        if (preserveEdits && previousName == selectedBuildingName)
        {
            NameEntry.Text = editedName;
            LatEntry.Text = editedLat;
            LongEntry.Text = editedLong;
            FloorsEntry.Text = editedFloors;
            BasementSwitch.IsToggled = editedBasement;
        }
    }

    private async void OnBuildingSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (updatingSelection) return;
        var building = e.CurrentSelection.FirstOrDefault() as CampusBuilding;
        if (building?.Name == selectedBuildingName) return;
        if (busy || changingBuilding)
        {
            RestoreSelection();
            return;
        }

        changingBuilding = true;
        try
        {
            if (!await CanLeaveEditorAsync())
            {
                RestoreSelection();
                return;
            }

            if (building is null) ShowNewBuilding();
            else ShowBuilding(building);
        }
        finally
        {
            changingBuilding = false;
        }
    }

    private void ShowBuilding(CampusBuilding building)
    {
        selectedBuildingName = building.Name;
        PanelHeading.Text = "Edit Building";
        NameEntry.Text = building.Name;
        LatEntry.Text = building.Lat.ToString(CultureInfo.CurrentCulture);
        LongEntry.Text = building.Long.ToString(CultureInfo.CurrentCulture);
        FloorsEntry.Text = building.Floors.ToString(CultureInfo.CurrentCulture);
        BasementSwitch.IsToggled = building.Basement;
        SaveOriginalValues();
        BuildingStatus.Text = "All building fields can be edited.";
        BuildingStatus.IsVisible = true;
        SaveBuildingButton.Text = "Save changes";
        NewBuildingButton.IsVisible = true;
    }

    private async void OnNewBuildingClicked(object? sender, EventArgs e)
    {
        if (busy || changingBuilding) return;
        changingBuilding = true;
        try
        {
            if (await CanLeaveEditorAsync()) ShowNewBuilding();
        }
        finally
        {
            changingBuilding = false;
        }
    }

    private void ShowNewBuilding()
    {
        selectedBuildingName = null;
        RestoreSelection();
        PanelHeading.Text = "Add Building";
        NameEntry.Text = "";
        LatEntry.Text = "";
        LongEntry.Text = "";
        FloorsEntry.Text = "";
        BasementSwitch.IsToggled = false;
        SaveOriginalValues();
        BuildingStatus.IsVisible = false;
        BuildingStatus.Text = "";
        SaveBuildingButton.Text = "Add building";
        NewBuildingButton.IsVisible = false;
    }

    private void SaveOriginalValues()
    {
        originalName = Normalize(NameEntry.Text);
        originalLat = Normalize(LatEntry.Text);
        originalLong = Normalize(LongEntry.Text);
        originalFloors = Normalize(FloorsEntry.Text);
        originalBasement = BasementSwitch.IsToggled;
    }

    private bool HasUnsavedChanges() =>
        Normalize(NameEntry.Text) != originalName
        || Normalize(LatEntry.Text) != originalLat
        || Normalize(LongEntry.Text) != originalLong
        || Normalize(FloorsEntry.Text) != originalFloors
        || BasementSwitch.IsToggled != originalBasement;

    private static string Normalize(string? value) => (value ?? "").Trim();

    private async Task<bool> CanLeaveEditorAsync() => !HasUnsavedChanges()
        || await AppDialogs.ConfirmAsync(this, "Discard changes?",
            "This building has unsaved changes.", "Discard", "Keep editing", destructive: true);

    private void RestoreSelection()
    {
        updatingSelection = true;
        try
        {
            BuildingsList.SelectedItem = Buildings.FirstOrDefault(item => item.Name == selectedBuildingName);
        }
        finally
        {
            updatingSelection = false;
        }
    }

    private void SetBusy(bool value)
    {
        busy = value;
        BuildingsList.IsEnabled = !value;
        NameEntry.IsEnabled = !value;
        LatEntry.IsEnabled = !value;
        LongEntry.IsEnabled = !value;
        FloorsEntry.IsEnabled = !value;
        BasementSwitch.IsEnabled = !value;
        SaveBuildingButton.IsEnabled = !value;
        NewBuildingButton.IsEnabled = !value;
    }

    private async void OnDeleteBuildingClicked(object sender, EventArgs e)
    {
        if (busy || changingBuilding || sender is not ImageButton button ||
            button.CommandParameter is not CampusBuilding building)
            return;

        if (!await AppDialogs.ConfirmAsync(this, "Delete Building",
                $"Are you sure you want to delete '{building.Name}'?", "Delete", "Cancel", destructive: true))
            return;

        try
        {
            SetBusy(true);
            await reportService.DeleteCampusBuildingAsync(building.Name);
            var deletingSelected = selectedBuildingName == building.Name;
            if (deletingSelected)
                selectedBuildingName = null;
            ShowBuildings(Buildings.Where(item => item.Name != building.Name).ToList(),
                preserveEditorEdits: !deletingSelected);
            await AppDialogs.AlertAsync(this, "Building deleted", "Building deleted successfully.", "OK");
        }
        catch (Exception)
        {
            await AppDialogs.AlertAsync(this, "Couldn't delete building",
                "The building couldn't be deleted. Check your connection and try again.", "OK");
        }
        finally
        {
            SetBusy(false);
        }
    }
}
