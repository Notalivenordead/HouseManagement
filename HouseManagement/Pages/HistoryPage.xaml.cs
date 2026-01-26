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
        private int? _selectedExecutorId;
        private int? _selectedRequesterId;
        private int? _selectedStatusId;
        private DateTime? _startDate;
        private DateTime? _endDate;

        public class RequestHistoryViewModel
        {
            public int RequestId { get; set; }
            public string ProblemDescription { get; set; }
            public int StatusId { get; set; }
            public string StatusName { get; set; }
            public Brush StatusColor { get; set; }
            public string Address { get; set; }
            public string CreatedByUser { get; set; }
            public DateTime CreatedDate { get; set; }
            public string AssignedToUser { get; set; }
            public DateTime? ClosedDate { get; set; }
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
            // Настраиваем заголовок в зависимости от роли
            if (_mainWindow.IsResident())
            {
                PageTitleTextBlock.Text = "Мои заявки";
            }
            else if (_mainWindow.IsEmployee())
            {
                PageTitleTextBlock.Text = "История заявок";

                // Для сотрудников показываем дополнительные фильтры
                ExecutorFilterPanel.Visibility = Visibility.Visible;
                RequesterFilterPanel.Visibility = Visibility.Visible;
                PeriodFilterPanel.Visibility = Visibility.Visible;
            }

            // Устанавливаем период по умолчанию (последние 30 дней)
            StartDatePicker.SelectedDate = DateTime.Today.AddDays(-30);
            EndDatePicker.SelectedDate = DateTime.Today;
        }

        private void LoadData()
        {
            try
            {
                using (var context = new Entities())
                {
                    // Загружаем заявки с связанными данными
                    IQueryable<Requests> query = context.Requests
                        .Include("Apartments.Buildings")
                        .Include("Users")   // Создатель (Users - житель)
                        .Include("Users1")  // Ответственный (Users1 - сотрудник)
                        .Include("RequestStatuses");

                    // Фильтр по роли пользователя
                    if (_mainWindow.IsResident() && _mainWindow.CurrentUser != null)
                    {
                        // Житель видит только свои заявки
                        int currentUserId = _mainWindow.CurrentUser.UserId;
                        query = query.Where(r => r.CreatedByUserId == currentUserId);
                    }
                    else if (_mainWindow.IsEmployee())
                    {
                        // Для сотрудников загружаем списки исполнителей и заявителей для фильтров
                        LoadFilterData(context);
                    }

                    // Получаем все заявки
                    var requestsList = query.ToList();

                    // Преобразуем в ViewModel
                    _allRequests = requestsList
                        .OrderByDescending(r => r.CreatedDate)
                        .Select(r => new RequestHistoryViewModel
                        {
                            RequestId = r.RequestId,
                            ProblemDescription = r.ProblemDescription ?? "Нет описания",
                            StatusId = r.StatusId ?? 0,
                            StatusName = r.RequestStatuses?.StatusName ?? "Не указан",
                            StatusColor = GetStatusColor(r.StatusId ?? 0),
                            Address = (r.Apartments?.Buildings?.Address ?? "Адрес не указан") +
                                     ", кв. " + (r.Apartments?.ApartmentNumber.ToString() ?? "?"),
                            CreatedByUser = r.Users?.FullName ?? "Не указан",
                            CreatedDate = r.CreatedDate ?? DateTime.Now,
                            AssignedToUser = r.Users1?.FullName ?? "Не назначен",
                            ClosedDate = r.StatusId == 3 ? (r.CreatedDate?.AddHours(2) ?? r.CreatedDate) : null // Для примера: дата закрытия = дата создания + 2 часа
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

        private void LoadFilterData(Entities context)
        {
            // Загружаем список исполнителей (сотрудники - роли 1-3)
            _allExecutors = context.Users
                .Where(u => u.RoleId == 1 || u.RoleId == 2 || u.RoleId == 3)
                .OrderBy(u => u.FullName)
                .ToList();

            // Добавляем пустой элемент
            var emptyExecutor = new Users { UserId = 0, FullName = "Все исполнители" };
            var executorList = new List<Users> { emptyExecutor };
            executorList.AddRange(_allExecutors);

            ExecutorFilterComboBox.ItemsSource = executorList;
            ExecutorFilterComboBox.SelectedItem = emptyExecutor;

            // Загружаем список заявителей (жители - роль 4)
            _allRequesters = context.Users
                .Where(u => u.RoleId == 4)
                .OrderBy(u => u.FullName)
                .ToList();

            // Добавляем пустой элемент
            var emptyRequester = new Users { UserId = 0, FullName = "Все заявители" };
            var requesterList = new List<Users> { emptyRequester };
            requesterList.AddRange(_allRequesters);

            RequesterFilterComboBox.ItemsSource = requesterList;
            RequesterFilterComboBox.SelectedItem = emptyRequester;
        }

        private Brush GetStatusColor(int statusId)
        {
            switch (statusId)
            {
                case 1: // Открыта
                    return Brushes.Orange;
                case 2: // В работе
                    return Brushes.Blue;
                case 3: // Закрыта
                    return Brushes.Green;
                default:
                    return Brushes.Gray;
            }
        }

        private void ApplyFilters()
        {
            if (_allRequests == null) return;

            _filteredRequests = _allRequests.ToList();

            // Фильтр по статусу
            if (_selectedStatusId.HasValue && _selectedStatusId.Value > 0)
            {
                _filteredRequests = _filteredRequests
                    .Where(r => r.StatusId == _selectedStatusId.Value)
                    .ToList();
            }

            // Фильтр по исполнителю (только для сотрудников)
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

            // Фильтр по заявителю (только для сотрудников)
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

            // Фильтр по периоду (только для сотрудников)
            if (_mainWindow.IsEmployee())
            {
                if (_startDate.HasValue)
                {
                    _filteredRequests = _filteredRequests
                        .Where(r => r.CreatedDate.Date >= _startDate.Value.Date)
                        .ToList();
                }

                if (_endDate.HasValue)
                {
                    _filteredRequests = _filteredRequests
                        .Where(r => r.CreatedDate.Date <= _endDate.Value.Date)
                        .ToList();
                }
            }

            // Обновляем отображение
            HistoryDataGrid.ItemsSource = _filteredRequests;

            // Обновляем заголовок с количеством заявок
            UpdateTitleWithCount();
        }

        private void UpdateTitleWithCount()
        {
            int totalCount = _allRequests?.Count ?? 0;
            int filteredCount = _filteredRequests?.Count ?? 0;

            string title = _mainWindow.IsResident() ? "Мои заявки" : "История заявок";

            if (filteredCount == totalCount)
            {
                PageTitleTextBlock.Text = $"{title} ({totalCount})";
            }
            else
            {
                PageTitleTextBlock.Text = $"{title} ({filteredCount} из {totalCount})";
            }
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

        private void DatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            _startDate = StartDatePicker.SelectedDate;
            _endDate = EndDatePicker.SelectedDate;

            // Проверяем, чтобы начальная дата не была больше конечной
            if (_startDate.HasValue && _endDate.HasValue && _startDate > _endDate)
            {
                _mainWindow.ShowMessage("Дата начала не может быть больше даты окончания.", "Ошибка");
                StartDatePicker.SelectedDate = _endDate;
                return;
            }

            ApplyFilters();
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }
    }
}