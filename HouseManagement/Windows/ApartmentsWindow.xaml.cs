using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;

namespace HouseManagement.Windows
{
    public partial class ApartmentsWindow : Window, INotifyPropertyChanged
    {
        private MainWindow _mainWindow;
        private Buildings _building;
        private string _buildingInfo;
        private string _apartmentCountInfo;

        public event PropertyChangedEventHandler PropertyChanged;

        public string BuildingInfo
        {
            get => _buildingInfo;
            set
            {
                _buildingInfo = value;
                OnPropertyChanged(nameof(BuildingInfo));
            }
        }

        public string ApartmentCountInfo
        {
            get => _apartmentCountInfo;
            set
            {
                _apartmentCountInfo = value;
                OnPropertyChanged(nameof(ApartmentCountInfo));
            }
        }

        public class ApartmentViewModel
        {
            public int ApartmentNumber { get; set; }
            public string OwnerName { get; set; }
            public string OwnerPhone { get; set; }
        }

        public ApartmentsWindow(MainWindow mainWindow, Buildings building)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
            _building = building;

            DataContext = this;
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                using (var context = new Entities())
                {
                    var building = context.Buildings
                        .Include("Apartments.Users")
                        .FirstOrDefault(b => b.BuildingId == _building.BuildingId);

                    if (building != null)
                    {
                        BuildingInfo = $"Адрес: {building.Address}";
                        ApartmentCountInfo = $"Количество квартир: {building.Apartments?.Count ?? 0}";

                        var apartments = building.Apartments
                            ?.Select(a => new ApartmentViewModel
                            {
                                ApartmentNumber = a.ApartmentNumber,
                                OwnerName = a.Users?.FullName ?? "Не назначен",
                                OwnerPhone = a.Users?.Phone ?? "Не указан"
                            })
                            .OrderBy(a => a.ApartmentNumber)
                            .ToList() ?? new List<ApartmentViewModel>();

                        ApartmentsDataGrid.ItemsSource = apartments;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке квартир: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}