using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HouseManagement.Windows;

namespace HouseManagement.Pages
{
    public partial class HistoryPage : Page
    {
        private MainWindow _mainWindow;
        private List<RequestHistoryViewModel> _allRequests;
        private List<RequestHistoryViewModel> _filteredRequests;
        private List<Users> _allExecutors;
        private List<Users> _allRequesters;
        private List<BuildingAddressViewModel> _allAddresses;
        private int? _selectedExecutorId;
        private int? _selectedRequesterId;
        private int? _selectedStatusId;
        private int? _selectedAddressId;

        public class RequestHistoryViewModel
        {
            public int RequestId { get; set; }
            public string ProblemDescription { get; set; }
            public int StatusId { get; set; }
            public string StatusName { get; set; }
            public Brush StatusColor { get; set; }
            public string FullAddress { get; set; }
            public string BuildingAddress { get; set; }
            public int? BuildingId { get; set; }
            public int? ApartmentNumber { get; set; }
            public string CreatedByUser { get; set; }
            public DateTime CreatedDate { get; set; }
            public string AssignedToUser { get; set; }
            public DateTime? ClosedDate { get; set; }
        }

        public class BuildingAddressViewModel
        {
            public int BuildingId { get; set; }
            public string Address { get; set; }
            public override string ToString() => Address;
        }

        public HistoryPage(MainWindow mainWindow)
        {
            InitializeComponent();
            _mainWindow = mainWindow;

            InitializePage();
            LoadData();
        }

        private void InitializePage()
        {
            if (_mainWindow.IsResident())
            {
                PageTitleTextBlock.Text = "Мои заявки";
            }
            else if (_mainWindow.IsEmployee())
            {
                PageTitleTextBlock.Text = "История заявок";

                ExecutorFilterPanel.Visibility = Visibility.Visible;
                RequesterFilterPanel.Visibility = Visibility.Visible;
            }
        }

        private void LoadData()
        {
            try
            {
                using (var context = new Entities())
                {
                    IQueryable<Requests> query = context.Requests
                        .Include("Apartments.Buildings")
                        .Include("Users")   
                        .Include("Users1")  
                        .Include("RequestStatuses");

                    if (_mainWindow.IsResident() && _mainWindow.CurrentUser != null)
                    {
                        int currentUserId = _mainWindow.CurrentUser.UserId;
                        query = query.Where(r => r.CreatedByUserId == currentUserId);

                        LoadAddressesForResident(context);
                    }
                    else if (_mainWindow.IsEmployee())
                    {
                        LoadFilterData(context);
                        LoadAllAddresses(context);
                    }

                    var requestsList = query.ToList();

                    _allRequests = requestsList
                        .OrderByDescending(r => r.CreatedDate)
                        .Select(r => new RequestHistoryViewModel
                        {
                            RequestId = r.RequestId,
                            ProblemDescription = r.ProblemDescription ?? "Нет описания",
                            StatusId = r.StatusId ?? 0,
                            StatusName = r.RequestStatuses?.StatusName ?? "Не указан",
                            StatusColor = GetStatusColor(r.StatusId ?? 0),
                            FullAddress = (r.Apartments?.Buildings?.Address ?? "Адрес не указан") +
                                         (r.Apartments?.ApartmentNumber != null ?
                                          $", кв. {r.Apartments.ApartmentNumber}" : ""),
                            BuildingAddress = r.Apartments?.Buildings?.Address ?? "Адрес не указан",
                            BuildingId = r.Apartments?.Buildings?.BuildingId,
                            ApartmentNumber = r.Apartments?.ApartmentNumber,
                            CreatedByUser = r.Users1?.FullName ?? "Не указан",
                            CreatedDate = r.CreatedDate ?? DateTime.Now,
                            AssignedToUser = r.Users?.FullName ?? "Не назначен",
                            ClosedDate = GetClosedDate(r)
                        })
                        .ToList();

                    ApplyFilters();
                }
            }
            catch (Exception ex)
            {
                _mainWindow.ShowError($"Ошибка при загрузке истории заявок: {ex.Message}");
            }
        }

        private DateTime? GetClosedDate(Requests request)
        {
            return request.StatusId == 3 ?
                (request.CreatedDate?.AddHours(2) ?? request.CreatedDate) : null;
        }

        private void LoadFilterData(Entities context)
        {
            _allExecutors = context.Users
                .Where(u => u.RoleId == 3) 
                .OrderBy(u => u.FullName)
                .ToList();

            var emptyExecutor = new Users { UserId = 0, FullName = "Все исполнители" };
            var executorList = new List<Users> { emptyExecutor };
            executorList.AddRange(_allExecutors);

            ExecutorFilterComboBox.ItemsSource = executorList;
            ExecutorFilterComboBox.SelectedItem = emptyExecutor;

            _allRequesters = context.Users
                .Where(u => u.RoleId == 4)
                .OrderBy(u => u.FullName)
                .ToList();

            var emptyRequester = new Users { UserId = 0, FullName = "Все заявители" };
            var requesterList = new List<Users> { emptyRequester };
            requesterList.AddRange(_allRequesters);

            RequesterFilterComboBox.ItemsSource = requesterList;
            RequesterFilterComboBox.SelectedItem = emptyRequester;
        }

        private void LoadAllAddresses(Entities context)
        {
            _allAddresses = context.Buildings
                .OrderBy(b => b.Address)
                .Select(b => new BuildingAddressViewModel
                {
                    BuildingId = b.BuildingId,
                    Address = b.Address
                })
                .ToList();

            AddressFilterComboBox.Items.Clear();
            AddressFilterComboBox.Items.Add(new ComboBoxItem
            {
                Content = "Все адреса",
                Tag = 0
            });

            foreach (var address in _allAddresses)
            {
                AddressFilterComboBox.Items.Add(new ComboBoxItem
                {
                    Content = address.Address,
                    Tag = address.BuildingId
                });
            }

            AddressFilterComboBox.SelectedIndex = 0;
        }

        private void LoadAddressesForResident(Entities context)
        {
            if (_mainWindow.CurrentUser == null) return;

            _allAddresses = context.Apartments
                .Where(a => a.OwnerUserId == _mainWindow.CurrentUser.UserId && a.BuildingId != null)
                .Select(a => a.Buildings)
                .Distinct()
                .OrderBy(b => b.Address)
                .Select(b => new BuildingAddressViewModel
                {
                    BuildingId = b.BuildingId,
                    Address = b.Address
                })
                .ToList();

            AddressFilterComboBox.Items.Clear();
            AddressFilterComboBox.Items.Add(new ComboBoxItem
            {
                Content = "Все адреса",
                Tag = 0
            });

            foreach (var address in _allAddresses)
            {
                AddressFilterComboBox.Items.Add(new ComboBoxItem
                {
                    Content = address.Address,
                    Tag = address.BuildingId
                });
            }

            AddressFilterComboBox.SelectedIndex = 0;
        }

        private Brush GetStatusColor(int statusId)
        {
            switch (statusId)
            {
                case 1: 
                    return Brushes.Orange;
                case 2: 
                    return Brushes.Blue;
                case 3: 
                    return Brushes.Green;
                default:
                    return Brushes.Gray;
            }
        }

        private void ApplyFilters()
        {
            if (_allRequests == null) return;

            _filteredRequests = _allRequests.ToList();

            if (_selectedStatusId.HasValue && _selectedStatusId.Value > 0)
            {
                _filteredRequests = _filteredRequests
                    .Where(r => r.StatusId == _selectedStatusId.Value)
                    .ToList();
            }

            if (_selectedAddressId.HasValue && _selectedAddressId.Value > 0)
            {
                var selectedAddress = _allAddresses
                    .FirstOrDefault(a => a.BuildingId == _selectedAddressId.Value)?.Address;

                if (!string.IsNullOrEmpty(selectedAddress))
                {
                    _filteredRequests = _filteredRequests
                        .Where(r => r.BuildingAddress == selectedAddress)
                        .ToList();
                }
            }

            if (_mainWindow.IsEmployee() && _selectedExecutorId.HasValue && _selectedExecutorId.Value > 0)
            {
                var executorName = _allExecutors
                    .FirstOrDefault(e => e.UserId == _selectedExecutorId.Value)?.FullName;

                if (!string.IsNullOrEmpty(executorName))
                {
                    _filteredRequests = _filteredRequests
                        .Where(r => r.AssignedToUser == executorName)
                        .ToList();
                }
            }

            if (_mainWindow.IsEmployee() && _selectedRequesterId.HasValue && _selectedRequesterId.Value > 0)
            {
                var requesterName = _allRequesters
                    .FirstOrDefault(r => r.UserId == _selectedRequesterId.Value)?.FullName;

                if (!string.IsNullOrEmpty(requesterName))
                {
                    _filteredRequests = _filteredRequests
                        .Where(r => r.CreatedByUser == requesterName)
                        .ToList();
                }
            }

            HistoryDataGrid.ItemsSource = _filteredRequests;
            UpdateTitleWithCount();
        }

        private void UpdateTitleWithCount()
        {
            int totalCount = _allRequests?.Count ?? 0;
            int filteredCount = _filteredRequests?.Count ?? 0;

            string title = _mainWindow.IsResident() ? "Мои заявки" : "История заявок";

            if (filteredCount == totalCount)
                PageTitleTextBlock.Text = $"{title} ({totalCount})";
            else
                PageTitleTextBlock.Text = $"{title} ({filteredCount} из {totalCount})";
        }

        private void StatusFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (StatusFilterComboBox.SelectedItem != null)
            {
                var selectedItem = (ComboBoxItem)StatusFilterComboBox.SelectedItem;
                if (selectedItem.Tag != null)
                {
                    int statusId = int.Parse(selectedItem.Tag.ToString());
                    _selectedStatusId = statusId > 0 ? statusId : (int?)null;
                    ApplyFilters();
                }
            }
        }

        private void AddressFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (AddressFilterComboBox.SelectedItem is ComboBoxItem selectedItem && selectedItem.Tag != null)
            {
                int addressId = int.Parse(selectedItem.Tag.ToString());
                _selectedAddressId = addressId > 0 ? addressId : (int?)null;
                ApplyFilters();
            }
        }

        private void ExecutorFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ExecutorFilterComboBox.SelectedItem is Users selectedUser)
            {
                _selectedExecutorId = selectedUser.UserId > 0 ? selectedUser.UserId : (int?)null;
                ApplyFilters();
            }
        }

        private void RequesterFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (RequesterFilterComboBox.SelectedItem is Users selectedUser)
            {
                _selectedRequesterId = selectedUser.UserId > 0 ? selectedUser.UserId : (int?)null;
                ApplyFilters();
            }
        }
    }
}