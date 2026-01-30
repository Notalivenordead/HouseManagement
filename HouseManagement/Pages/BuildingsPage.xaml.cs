using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HouseManagement.Windows;

namespace HouseManagement.Pages
{
    public partial class BuildingsPage : Page
    {
        private MainWindow _mainWindow;
        private List<BuildingViewModel> _allBuildings;
        private List<BuildingViewModel> _filteredBuildings;

        public class BuildingViewModel
        {
            public int BuildingId { get; set; }
            public string Address { get; set; }
            public int ApartmentCount { get; set; }
            public Brush AddressColor { get; set; } = Brushes.Black; 
        }

        public BuildingsPage(MainWindow mainWindow)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
            InitializePage();
            LoadBuildings();
        }

        private void InitializePage()
        {
            bool isAdminOrManager = _mainWindow.CurrentUser != null &&
                                   (_mainWindow.CurrentUser.RoleId == 1 || _mainWindow.CurrentUser.RoleId == 2); 

            bool isEmployeeOrResident = _mainWindow.CurrentUser != null &&
                                       (_mainWindow.CurrentUser.RoleId == 3 || _mainWindow.CurrentUser.RoleId == 4); 

            AddBuildingButton.Visibility = isAdminOrManager ? Visibility.Visible : Visibility.Collapsed;

            if (isEmployeeOrResident)
            {
                BuildingsDataGrid.Columns.RemoveAt(BuildingsDataGrid.Columns.Count - 1);

                BuildingsDataGrid.MouseDoubleClick -= BuildingsDataGrid_MouseDoubleClick;

                BuildingsDataGrid.LoadingRow += BuildingsDataGrid_LoadingRow;
            }
        }

        private void BuildingsDataGrid_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            if (e.Row.Item is BuildingViewModel building)
                building.AddressColor = Brushes.Gray;
        }

        private void LoadBuildings()
        {
            try
            {
                using (var context = new Entities())
                {
                    _allBuildings = context.Buildings
                        .Include("Apartments")
                        .Select(b => new BuildingViewModel
                        {
                            BuildingId = b.BuildingId,
                            Address = b.Address ?? "Адрес не указан",
                            ApartmentCount = b.Apartments.Count
                        })
                        .OrderBy(b => b.Address)
                        .ToList();

                    ApplyFilters();
                }
            }
            catch (Exception ex)
            {
                _mainWindow.ShowError($"Ошибка при загрузке адресов: {ex.Message}");
            }
        }

        private void ApplyFilters()
        {
            if (_allBuildings == null) return;

            _filteredBuildings = _allBuildings.ToList();

            if (!string.IsNullOrWhiteSpace(SearchTextBox.Text))
            {
                string searchText = SearchTextBox.Text.ToLower();
                _filteredBuildings = _filteredBuildings
                    .Where(b => (b.Address?.ToLower() ?? "").Contains(searchText))
                    .ToList();
            }

            BuildingsDataGrid.ItemsSource = _filteredBuildings;
        }

        private void AddBuildingButton_Click(object sender, RoutedEventArgs e)
        {
            if (!CanEditBuildings())
            {
                _mainWindow.ShowError("У вас нет прав для добавления адресов.");
                return;
            }

            var addEditWindow = new AddEditBuildingWindow(_mainWindow, null);
            addEditWindow.Owner = Window.GetWindow(this);
            addEditWindow.Closed += (s, args) =>
            {
                if (addEditWindow.DialogResult == true)
                    LoadBuildings();
            };
            addEditWindow.ShowDialog();
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (!CanEditBuildings())
            {
                _mainWindow.ShowError("У вас нет прав для редактирования адресов.");
                return;
            }

            if (sender is Button button && button.Tag != null)
            {
                int buildingId = (int)button.Tag;
                OpenBuildingForEditing(buildingId);
            }
        }

        private void OpenBuildingForEditing(int buildingId)
        {
            if (!CanEditBuildings())
            {
                _mainWindow.ShowError("У вас нет прав для редактирования адресов.");
                return;
            }

            try
            {
                using (var context = new Entities())
                {
                    var building = context.Buildings.Find(buildingId);
                    if (building != null)
                    {
                        var addEditWindow = new AddEditBuildingWindow(_mainWindow, building);
                        addEditWindow.Owner = Window.GetWindow(this);
                        addEditWindow.Closed += (s, args) =>
                        {
                            if (addEditWindow.DialogResult == true)
                                LoadBuildings();
                        };
                        addEditWindow.ShowDialog();
                    }
                }
            }
            catch (Exception ex)
            {
                _mainWindow.ShowError($"Ошибка при открытии адреса: {ex.Message}");
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (!CanEditBuildings())
            {
                _mainWindow.ShowError("У вас нет прав для удаления адресов.");
                return;
            }

            if (sender is Button button && button.Tag != null)
            {
                int buildingId = (int)button.Tag;
                DeleteBuilding(buildingId);
            }
        }

        private void DeleteBuilding(int buildingId)
        {
            if (!CanEditBuildings())
            {
                _mainWindow.ShowError("У вас нет прав для удаления адресов.");
                return;
            }

            try
            {
                using (var context = new Entities())
                {
                    var building = context.Buildings
                        .Include("Apartments")
                        .FirstOrDefault(b => b.BuildingId == buildingId);

                    if (building == null)
                    {
                        _mainWindow.ShowError("Адрес не найден!");
                        return;
                    }

                    if (building.Apartments != null && building.Apartments.Any())
                    {
                        var result = MessageBox.Show(
                            $"В этом доме зарегистрировано {building.Apartments.Count} квартир(а).\n" +
                            "Удаление адреса приведет к удалению всех связанных квартир и заявок.\n" +
                            "Вы уверены, что хотите удалить этот адрес?",
                            "Подтверждение удаления",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Warning);

                        if (result != MessageBoxResult.Yes)
                            return;
                    }
                    else
                    {
                        var result = MessageBox.Show(
                            "Вы уверены, что хотите удалить этот адрес?",
                            "Подтверждение удаления",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Question);

                        if (result != MessageBoxResult.Yes)
                            return;
                    }

                    context.Buildings.Remove(building);
                    context.SaveChanges();

                    _mainWindow.ShowMessage("Адрес успешно удален!", "Успех");
                    LoadBuildings();
                }
            }
            catch (Exception ex)
            {
                _mainWindow.ShowError($"Ошибка при удалении адреса: {ex.Message}");
            }
        }

        private void ViewApartmentsButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag != null)
            {
                int buildingId = (int)button.Tag;
                OpenApartmentsForBuilding(buildingId);
            }
        }

        private void OpenApartmentsForBuilding(int buildingId)
        {
            try
            {
                using (var context = new Entities())
                {
                    var building = context.Buildings.Find(buildingId);
                    if (building != null)
                    {
                        var apartmentsWindow = new ApartmentsWindow(_mainWindow, building);
                        apartmentsWindow.Owner = Window.GetWindow(this);
                        apartmentsWindow.ShowDialog();
                    }
                }
            }
            catch (Exception ex)
            {
                _mainWindow.ShowError($"Ошибка при открытии списка квартир: {ex.Message}");
            }
        }

        private void BuildingsDataGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (!CanEditBuildings())
                return;

            if (BuildingsDataGrid.SelectedItem is BuildingViewModel selectedBuilding)
                OpenBuildingForEditing(selectedBuilding.BuildingId);
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilters();

        private bool CanEditBuildings()
        {
            return _mainWindow.CurrentUser != null &&
                  (_mainWindow.CurrentUser.RoleId == 1 || _mainWindow.CurrentUser.RoleId == 2);
        }
    }
}