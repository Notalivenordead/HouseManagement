using System;
using System.Linq;
using System.Windows;

namespace HouseManagement.Windows
{
    public partial class AddEditBuildingWindow : Window
    {
        private MainWindow _mainWindow;
        private Buildings _building;
        private bool _isEditMode;

        public AddEditBuildingWindow(MainWindow mainWindow, Buildings building)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
            _building = building;
            _isEditMode = building != null;

            InitializeWindow();
            LoadData();
        }

        private void InitializeWindow()
        {
            WindowTitleTextBlock.Text = _isEditMode ? "Редактирование адреса" : "Добавление нового адреса";

            if (_isEditMode)
            {
                ApartmentCountGrid.Visibility = Visibility.Visible;
            }
        }

        private void LoadData()
        {
            try
            {
                if (_isEditMode)
                {
                    using (var context = new Entities())
                    {
                        var building = context.Buildings
                            .Include("Apartments")
                            .FirstOrDefault(b => b.BuildingId == _building.BuildingId);

                        if (building != null)
                        {
                            AddressTextBox.Text = building.Address ?? "";
                            ApartmentCountTextBlock.Text = building.Apartments?.Count.ToString() ?? "0";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка при загрузке данных: {ex.Message}");
            }
        }

        private bool ValidateForm()
        {
            ClearError();

            if (string.IsNullOrWhiteSpace(AddressTextBox.Text))
            {
                ShowError("Пожалуйста, введите адрес.");
                AddressTextBox.Focus();
                return false;
            }

            if (AddressTextBox.Text.Length > 200)
            {
                ShowError("Адрес не должен превышать 200 символов.");
                AddressTextBox.Focus();
                return false;
            }

            return true;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateForm())
                return;

            try
            {
                using (var context = new Entities())
                {
                    Buildings building;

                    if (_isEditMode)
                    {
                        // Редактирование существующего адреса
                        building = context.Buildings.Find(_building.BuildingId);
                        if (building == null)
                        {
                            ShowError("Адрес не найден!");
                            return;
                        }
                    }
                    else
                    {
                        // Создание нового адреса
                        building = new Buildings();
                        context.Buildings.Add(building);
                    }

                    building.Address = AddressTextBox.Text.Trim();

                    context.SaveChanges();

                    DialogResult = true;
                    Close();
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка при сохранении: {ex.Message}");
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void ShowError(string message)
        {
            ErrorTextBlock.Text = message;
            ErrorTextBlock.Visibility = Visibility.Visible;
        }

        private void ClearError()
        {
            ErrorTextBlock.Text = "";
            ErrorTextBlock.Visibility = Visibility.Collapsed;
        }
    }
}