using HouseManagement.Windows;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace HouseManagement.Pages
{
    public partial class RequestsPage : Page
    {
        private MainWindow _mainWindow;
        private List<RequestViewModel> _allRequests;
        private List<RequestViewModel> _filteredRequests;

        public RequestsPage(MainWindow mainWindow)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
            LoadRequests();
        }

        private void LoadRequests()
        {
            try
            {
                using (var context = new Entities())
                {
                    // Загружаем заявки с связанными данными
                    // В модели EDMX:
                    // - Users: создатель заявки (CreatedByUserId)
                    // - Users1: ответственный сотрудник (AssignedUserId)
                    IQueryable<Requests> query = context.Requests
                        .Include("Apartments.Buildings")
                        .Include("Users")   // Создатель (CreatedByUserId) navigation property
                        .Include("Users1")  // Ответственный (AssignedUserId) navigation property  
                        .Include("RequestStatuses");

                    // Фильтр по пользователю: житель видит только свои заявки
                    if (_mainWindow.IsResident() && _mainWindow.CurrentUser != null)
                    {
                        int currentUserId = _mainWindow.CurrentUser.UserId;
                        query = query.Where(r => r.CreatedByUserId == currentUserId);
                    }

                    // Сначала получаем данные из БД
                    var requestsList = query.ToList();

                    // Затем преобразуем в ViewModel
                    _allRequests = requestsList
                        .OrderByDescending(r => r.CreatedDate)
                        .Select(r => new RequestViewModel
                        {
                            RequestId = r.RequestId,
                            ProblemDescription = r.ProblemDescription ?? "Нет описания",
                            StatusId = r.StatusId ?? 0,
                            StatusName = r.RequestStatuses?.StatusName ?? "Не указан",
                            Address = (r.Apartments?.Buildings?.Address ?? "Адрес не указан") +
                                     ", кв. " + (r.Apartments?.ApartmentNumber.ToString() ?? "?"),

                            // Users - создатель (житель, который создал заявку)
                            CreatedByUser = r.Users1?.FullName ?? "Не указан",

                            CreatedDate = r.CreatedDate ?? DateTime.Now,

                            // Users1 - ответственный сотрудник (кто выполняет заявку)
                            AssignedToUser = r.Users?.FullName ?? "Не назначен",

                            // Может закрыть заявку если:
                            // 1. Админ или руководитель И заявка открыта или в работе
                            // 2. Сотрудник является исполнителем этой заявки И заявка в работе
                            CanClose = CanUserCloseRequest(r)
                        })
                        .ToList();

                    // Для отладки: выводим данные в консоль
                    DebugRequests(_allRequests);

                    ApplyFilters();
                }
            }
            catch (Exception ex)
            {
                _mainWindow.ShowError($"Ошибка при загрузке заявок: {ex.Message}");
            }
        }

        private bool CanUserCloseRequest(Requests request)
        {
            if (_mainWindow.CurrentUser == null)
                return false;

            int currentUserId = _mainWindow.CurrentUser.UserId;
            int currentUserRoleId = _mainWindow.CurrentUser.RoleId ?? 0;

            // Проверяем, может ли пользователь закрыть заявку
            if (request.StatusId == 3) // Заявка уже закрыта
                return false;

            // 1. Админ или руководитель может закрыть любую открытую или находящуюся в работе заявку
            if ((currentUserRoleId == 1 || currentUserRoleId == 2) && (request.StatusId == 1 || request.StatusId == 2))
            {
                return true;
            }

            // 2. Сотрудник может закрыть только свою заявку, которая в работе
            if (currentUserRoleId == 3 && request.StatusId == 2 && request.AssignedUserId == currentUserId)
            {
                return true;
            }

            return false;
        }

        // Метод для отладки - показывает данные о заявках в консоли
        private void DebugRequests(List<RequestViewModel> requests)
        {
            Console.WriteLine($"\n=== Загружено {requests.Count} заявок ===");
            foreach (var req in requests)
            {
                Console.WriteLine($"Заявка ID: {req.RequestId}");
                Console.WriteLine($"  Проблема: {req.ProblemDescription}");
                Console.WriteLine($"  Заявитель: {req.CreatedByUser}");
                Console.WriteLine($"  Ответственный: {req.AssignedToUser}");
                Console.WriteLine($"  Статус: {req.StatusName}");
                Console.WriteLine($"  Адрес: {req.Address}");
                Console.WriteLine($"  Дата: {req.CreatedDate}");
                Console.WriteLine($"  CanClose: {req.CanClose}");
                Console.WriteLine("---");
            }
        }

        private void ApplyFilters()
        {
            if (_allRequests == null) return;

            _filteredRequests = _allRequests.ToList();

            // Фильтр по статусу
            if (StatusFilterComboBox.SelectedItem != null)
            {
                var selectedItem = (ComboBoxItem)StatusFilterComboBox.SelectedItem;
                if (selectedItem.Tag != null && selectedItem.Tag.ToString() != "0")
                {
                    int statusId = int.Parse(selectedItem.Tag.ToString());
                    _filteredRequests = _filteredRequests
                        .Where(r => r.StatusId == statusId)
                        .ToList();
                }
            }

            // Фильтр по поиску
            if (!string.IsNullOrWhiteSpace(SearchTextBox.Text))
            {
                string searchText = SearchTextBox.Text.ToLower();
                _filteredRequests = _filteredRequests
                    .Where(r => (r.ProblemDescription?.ToLower() ?? "").Contains(searchText) ||
                               (r.Address?.ToLower() ?? "").Contains(searchText) ||
                               (r.CreatedByUser?.ToLower() ?? "").Contains(searchText) ||
                               (r.AssignedToUser?.ToLower() ?? "").Contains(searchText))
                    .ToList();
            }

            // Обновляем отображение
            RequestsItemsControl.ItemsSource = _filteredRequests;
        }

        private void CreateRequestButton_Click(object sender, RoutedEventArgs e)
        {
            // Открываем окно создания новой заявки
            var addEditWindow = new AddEditRequest(_mainWindow, null);
            addEditWindow.Owner = Window.GetWindow(this);
            addEditWindow.Closed += (s, args) =>
            {
                if (addEditWindow.DialogResult == true)
                {
                    LoadRequests();
                }
            };
            addEditWindow.ShowDialog();
        }

        private void RequestCard_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.Tag != null)
            {
                int requestId = (int)border.Tag;
                OpenRequestForEditing(requestId);
            }
        }

        private void OpenRequestForEditing(int requestId)
        {
            try
            {
                using (var context = new Entities())
                {
                    var request = context.Requests
                        .Include("Apartments.Buildings")
                        .Include("Users")   // Создатель
                        .Include("Users1")  // Ответственный
                        .Include("RequestStatuses")
                        .FirstOrDefault(r => r.RequestId == requestId);

                    if (request != null)
                    {
                        var addEditWindow = new AddEditRequest(_mainWindow, request);
                        addEditWindow.Owner = Window.GetWindow(this);
                        addEditWindow.Closed += (s, args) =>
                        {
                            if (addEditWindow.DialogResult == true)
                            {
                                LoadRequests();
                            }
                        };
                        addEditWindow.ShowDialog();
                    }
                }
            }
            catch (Exception ex)
            {
                _mainWindow.ShowError($"Ошибка при открытии заявки: {ex.Message}");
            }
        }

        private void CloseRequestButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag != null)
            {
                int requestId = (int)button.Tag;
                CloseRequest(requestId);
            }
        }

        private void CloseRequest(int requestId)
        {
            var result = MessageBox.Show("Вы уверены, что хотите закрыть эту заявку?",
                                        "Закрытие заявки",
                                        MessageBoxButton.YesNo,
                                        MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (var context = new Entities())
                    {
                        var request = context.Requests.Find(requestId);
                        if (request != null)
                        {
                            // Закрытая заявка имеет StatusId = 3
                            request.StatusId = 3;
                            context.SaveChanges();

                            _mainWindow.ShowMessage("Заявка успешно закрыта!", "Успех");
                            LoadRequests();
                        }
                    }
                }
                catch (Exception ex)
                {
                    _mainWindow.ShowError($"Ошибка при закрытии заявки: {ex.Message}");
                }
            }
        }

        private void StatusFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }
    }

    // ViewModel для отображения заявки
    public class RequestViewModel
    {
        public int RequestId { get; set; }
        public string ProblemDescription { get; set; }
        public int StatusId { get; set; }
        public string StatusName { get; set; }
        public string Address { get; set; }
        public string CreatedByUser { get; set; }
        public DateTime CreatedDate { get; set; }
        public string AssignedToUser { get; set; }
        public bool CanClose { get; set; }

        // Цвет статуса для индикатора
        public Brush StatusColor
        {
            get
            {
                switch (StatusId)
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
        }
    }
}