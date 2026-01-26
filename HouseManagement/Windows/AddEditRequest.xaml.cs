using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace HouseManagement.Windows
{
    public partial class AddEditRequest : Window
    {
        private MainWindow _mainWindow;
        private Requests _request;
        private bool _isEditMode;
        private int? _selectedApartmentId;
        private int? _selectedResidentId;
        private int? _selectedAssignedUserId;
        private List<AddressViewModel> _allAddresses;
        private List<Users> _allResidents;

        // ViewModel для адресов
        public class AddressViewModel
        {
            public int ApartmentId { get; set; }
            public string FullAddress { get; set; }
            public int BuildingId { get; set; }
            public int ApartmentNumber { get; set; }
            public string BuildingAddress { get; set; }
            public int? OwnerUserId { get; set; }
        }

        public AddEditRequest(MainWindow mainWindow, Requests request)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
            _request = request;
            _isEditMode = request != null;

            InitializeWindow();
            LoadData();
        }

        private void InitializeWindow()
        {
            // Настраиваем заголовок окна
            WindowTitleTextBlock.Text = _isEditMode ? "Редактирование заявки" : "Создание новой заявки";

            // Показываем кнопку удаления в режиме редактирования для всех ролей
            // Жители могут удалять только свои заявки (проверка будет при нажатии)
            DeleteButton.Visibility = _isEditMode ? Visibility.Visible : Visibility.Collapsed;

            // Настраиваем видимость элементов в зависимости от роли пользователя
            bool isEmployee = _mainWindow.IsEmployee();
            bool isResident = _mainWindow.IsResident();

            if (isEmployee)
            {
                // Для сотрудников, руководителей и администраторов показываем поле ответственного
                AssignedUserGrid.Visibility = Visibility.Visible;

                if (_isEditMode)
                {
                    // При редактировании показываем информацию только для чтения
                    ReadOnlyInfoGrid.Visibility = Visibility.Visible;

                    // Для сотрудников при редактировании: скрываем TextBlock, показываем ComboBox для изменения адреса
                    if (_isEditMode)
                    {
                        AddressComboBox.Visibility = Visibility.Visible;
                        AddressTextBlock.Visibility = Visibility.Collapsed;
                        ResidentComboBox.IsEnabled = true; // Разрешаем менять заявителя
                    }
                }
            }
            else if (isResident)
            {
                // Для жителей:
                // 1. Скрываем поле ответственного
                AssignedUserGrid.Visibility = Visibility.Collapsed;
                ReadOnlyInfoGrid.Visibility = Visibility.Collapsed;

                // 2. Блокируем адрес и ФИО заявителя (автоподстановка)
                if (_isEditMode)
                {
                    AddressComboBox.Visibility = Visibility.Collapsed;
                    AddressTextBlock.Visibility = Visibility.Visible;
                    ResidentComboBox.IsEnabled = false;
                    PhoneTextBox.IsReadOnly = true;
                }
                else
                {
                    // При создании тоже блокируем - будут автоподставляться
                    AddressComboBox.IsEnabled = false;
                    ResidentComboBox.IsEnabled = false;
                    PhoneTextBox.IsReadOnly = true;
                }
            }

            // Статус всегда только для чтения
            StatusTextBlock.IsEnabled = false;
        }

        private void LoadData()
        {
            try
            {
                using (var context = new Entities())
                {
                    // Загружаем список всех жителей и сохраняем для фильтрации
                    LoadAllResidents(context);

                    // Загружаем список адресов и сохраняем для фильтрации
                    LoadAddresses(context);

                    // Загружаем список сотрудников (только для админа/руководителя/сотрудника)
                    if (_mainWindow.IsEmployee())
                    {
                        LoadEmployees(context);
                    }

                    // Если это режим редактирования, заполняем поля
                    if (_isEditMode)
                    {
                        LoadRequestData(context);
                    }
                    else
                    {
                        // Для новой заявки устанавливаем значения по умолчанию
                        if (_mainWindow.IsResident() && _mainWindow.CurrentUser != null)
                        {
                            // Автовыбор текущего жителя и его квартиры
                            SetupResidentDefaultValues(context);
                        }
                        else if (!_mainWindow.IsResident() && _allAddresses.Any())
                        {
                            // Для сотрудников: при создании новой заявки автоматически фильтруем жителей
                            // по первой выбранной квартире
                            SetupEmployeeDefaultValues(context);
                        }

                        // Устанавливаем статус по умолчанию
                        UpdateStatusText(1); // По умолчанию "Открыта"
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка при загрузке данных: {ex.Message}");
            }
        }

        private void SetupResidentDefaultValues(Entities context)
        {
            var currentUser = context.Users.Find(_mainWindow.CurrentUser.UserId);
            if (currentUser != null)
            {
                // Автоподстановка жителя
                var residentToSelect = _allResidents
                    .FirstOrDefault(u => u.UserId == currentUser.UserId);

                if (residentToSelect != null)
                {
                    ResidentComboBox.SelectedItem = residentToSelect;
                    _selectedResidentId = currentUser.UserId;
                }

                // Автоподстановка телефона
                PhoneTextBox.Text = currentUser.Phone;

                // Автоподстановка квартиры жителя
                var residentApartment = context.Apartments
                    .Include("Buildings")
                    .FirstOrDefault(a => a.OwnerUserId == _mainWindow.CurrentUser.UserId);

                if (residentApartment != null)
                {
                    var addressVM = new AddressViewModel
                    {
                        ApartmentId = residentApartment.ApartmentId,
                        FullAddress = residentApartment.Buildings.Address + ", кв. " + residentApartment.ApartmentNumber,
                        BuildingAddress = residentApartment.Buildings.Address,
                        ApartmentNumber = residentApartment.ApartmentNumber,
                        BuildingId = residentApartment.BuildingId ?? 0,
                        OwnerUserId = residentApartment.OwnerUserId
                    };

                    AddressComboBox.SelectedItem = _allAddresses
                        .FirstOrDefault(a => a.ApartmentId == addressVM.ApartmentId);
                    _selectedApartmentId = residentApartment.ApartmentId;

                    // Показываем адрес как текст (для блокировки)
                    AddressTextBlock.Text = addressVM.FullAddress;
                    AddressTextBlock.Visibility = Visibility.Visible;
                    AddressComboBox.Visibility = Visibility.Collapsed;
                }
            }
        }

        private void SetupEmployeeDefaultValues(Entities context)
        {
            AddressComboBox.SelectedIndex = 0;
            var firstAddress = _allAddresses[0];
            _selectedApartmentId = firstAddress.ApartmentId;

            // Для сотрудников при создании: фильтруем жителей по квартире
            FilterResidentsByApartment(firstAddress.ApartmentId, context);

            // Автоматически выбираем владельца квартиры, если есть
            if (firstAddress.OwnerUserId.HasValue)
            {
                var owner = _allResidents.FirstOrDefault(r => r.UserId == firstAddress.OwnerUserId.Value);
                if (owner != null)
                {
                    ResidentComboBox.SelectedItem = owner;
                    PhoneTextBox.Text = owner.Phone;
                }
            }
        }

        private void LoadAddresses(Entities context)
        {
            // Для жителей показываем только их квартиру
            IQueryable<Apartments> query = context.Apartments;

            if (_mainWindow.IsResident() && _mainWindow.CurrentUser != null)
            {
                query = query.Where(a => a.OwnerUserId == _mainWindow.CurrentUser.UserId);
            }

            _allAddresses = query
                .Include("Buildings")
                .Include("Users")
                .ToList()
                .Select(a => new AddressViewModel
                {
                    ApartmentId = a.ApartmentId,
                    BuildingId = a.BuildingId ?? 0,
                    ApartmentNumber = a.ApartmentNumber,
                    BuildingAddress = a.Buildings?.Address ?? "Не указан",
                    OwnerUserId = a.OwnerUserId,
                    FullAddress = (a.Buildings?.Address ?? "Не указан") + ", кв. " + a.ApartmentNumber
                })
                .OrderBy(a => a.BuildingAddress)
                .ThenBy(a => a.ApartmentNumber)
                .ToList();

            AddressComboBox.ItemsSource = _allAddresses;

            if (!_isEditMode && _allAddresses.Any() && !_mainWindow.IsResident())
            {
                _selectedApartmentId = _allAddresses[0].ApartmentId;
            }
        }

        private void LoadAllResidents(Entities context)
        {
            // Загружаем всех жителей для фильтрации
            _allResidents = context.Users
                .Where(u => u.RoleId == 4) // Только жители
                .OrderBy(u => u.FullName)
                .ToList();

            // Устанавливаем источник данных для ComboBox (для всех случаев)
            ResidentComboBox.ItemsSource = _allResidents;
        }

        private void FilterResidentsByApartment(int apartmentId, Entities context = null)
        {
            bool useExistingContext = context == null;

            if (context == null)
            {
                context = new Entities();
            }

            try
            {
                // Находим квартиру
                var apartment = context.Apartments
                    .Include("Users")
                    .FirstOrDefault(a => a.ApartmentId == apartmentId);

                if (apartment != null)
                {
                    // Фильтруем жителей: показываем только владельца выбранной квартиры
                    var filteredResidents = _allResidents
                        .Where(r => r.UserId == apartment.OwnerUserId)
                        .OrderBy(r => r.FullName)
                        .ToList();

                    ResidentComboBox.ItemsSource = filteredResidents;

                    // Автоматически выбираем владельца, если он есть
                    if (filteredResidents.Any())
                    {
                        ResidentComboBox.SelectedIndex = 0;
                    }
                    else
                    {
                        ResidentComboBox.SelectedItem = null;
                        _selectedResidentId = null;
                        PhoneTextBox.Text = "";
                    }
                }
            }
            finally
            {
                if (useExistingContext)
                {
                    context.Dispose();
                }
            }
        }

        private void LoadEmployees(Entities context)
        {
            // Загружаем только сотрудников (роли 1-3)
            var employees = context.Users
                .Where(u => u.RoleId == 1 || u.RoleId == 2 || u.RoleId == 3)
                .OrderBy(u => u.FullName)
                .ToList();

            // Добавляем пустой элемент для "Не назначен"
            var emptyUser = new Users { UserId = 0, FullName = "Не назначен" };
            var userList = new List<Users> { emptyUser };
            userList.AddRange(employees);

            AssignedUserComboBox.ItemsSource = userList;

            if (!_isEditMode)
            {
                AssignedUserComboBox.SelectedItem = emptyUser;
            }
        }

        private void LoadRequestData(Entities context)
        {
            // Загружаем полные данные о заявке
            var request = context.Requests
                .Include("Apartments.Buildings")
                .Include("Users")   // Создатель (Users - житель)
                .Include("Users1")  // Ответственный (Users1 - сотрудник)
                .Include("RequestStatuses")
                .FirstOrDefault(r => r.RequestId == _request.RequestId);

            if (request == null)
            {
                ShowError("Заявка не найдена!");
                return;
            }

            // Сохраняем ID квартиры и жителя
            _selectedApartmentId = request.ApartmentId;
            _selectedResidentId = request.CreatedByUserId;

            // Для сотрудников: при редактировании показываем ComboBox с адресами
            if (_mainWindow.IsEmployee() && _isEditMode)
            {
                // Выбираем адрес в ComboBox
                var addressToSelect = _allAddresses
                    .FirstOrDefault(a => a.ApartmentId == request.ApartmentId);

                if (addressToSelect != null)
                {
                    AddressComboBox.SelectedItem = addressToSelect;
                }

                // Фильтруем жителей по квартире заявки
                if (request.ApartmentId.HasValue)
                {
                    FilterResidentsByApartment(request.ApartmentId.Value, context);
                }
            }
            else
            {
                // Для жителей: показываем адрес как текст
                if (request.Apartments != null)
                {
                    var addressText = request.Apartments.Buildings?.Address + ", кв. " + request.Apartments.ApartmentNumber;
                    AddressTextBlock.Text = addressText;
                }
            }

            // Находим и выбираем создателя заявки (Users - житель)
            var resident = context.Users.Find(request.CreatedByUserId);
            if (resident != null)
            {
                // Ищем в текущем ItemsSource
                var residentToSelect = ResidentComboBox.Items
                    .Cast<Users>()
                    .FirstOrDefault(u => u.UserId == resident.UserId);

                if (residentToSelect != null)
                {
                    ResidentComboBox.SelectedItem = residentToSelect;
                }
                PhoneTextBox.Text = resident.Phone;
            }

            DescriptionTextBox.Text = request.ProblemDescription ?? "";

            // Заполняем информацию только для чтения
            CreatedDateTextBlock.Text = request.CreatedDate?.ToString("dd.MM.yyyy HH:mm") ?? "Не указана";
            CreatedByTextBlock.Text = request.Users?.FullName ?? "Не указан"; // Users - создатель (житель)
            CurrentAssignedTextBlock.Text = request.Users1?.FullName ?? "Не назначен"; // Users1 - ответственный (сотрудник)

            // Исправлено: правильно отображаем существующий статус из БД
            UpdateStatusText(request.StatusId ?? 1);

            // Заполняем выпадающий список для сотрудников
            if (_mainWindow.IsEmployee())
            {
                if (request.AssignedUserId.HasValue && request.AssignedUserId > 0)
                {
                    var assignedUser = context.Users.Find(request.AssignedUserId.Value);
                    if (assignedUser != null)
                    {
                        AssignedUserComboBox.SelectedItem = AssignedUserComboBox.Items
                            .Cast<Users>()
                            .FirstOrDefault(u => u.UserId == assignedUser.UserId);
                        _selectedAssignedUserId = assignedUser.UserId;
                    }
                }
                else
                {
                    AssignedUserComboBox.SelectedItem = AssignedUserComboBox.Items
                        .Cast<Users>()
                        .FirstOrDefault(u => u.UserId == 0);
                    _selectedAssignedUserId = null;
                }
            }
        }

        private void UpdateStatusText(int? statusId)
        {
            string statusText = "Не указан";
            Brush statusColor = Brushes.Gray;

            switch (statusId)
            {
                case 1:
                    statusText = "Открыта";
                    statusColor = Brushes.Orange;
                    break;
                case 2:
                    statusText = "В работе";
                    statusColor = Brushes.Blue;
                    break;
                case 3:
                    statusText = "Закрыта";
                    statusColor = Brushes.Green;
                    break;
            }

            StatusTextBlock.Text = statusText;
            StatusTextBlock.Foreground = statusColor;
        }

        private void AddressComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (AddressComboBox.SelectedItem is AddressViewModel selectedAddress)
            {
                _selectedApartmentId = selectedAddress.ApartmentId;

                // Для сотрудников: при смене адреса фильтруем список жителей
                if (_mainWindow.IsEmployee())
                {
                    FilterResidentsByApartment(selectedAddress.ApartmentId);
                }

                // Если есть владелец квартиры, выбираем его автоматически
                if (selectedAddress.OwnerUserId.HasValue)
                {
                    var owner = ResidentComboBox.Items
                        .Cast<Users>()
                        .FirstOrDefault(u => u.UserId == selectedAddress.OwnerUserId.Value);

                    if (owner != null)
                    {
                        ResidentComboBox.SelectedItem = owner;
                        PhoneTextBox.Text = owner.Phone;
                    }
                }
            }
        }

        private void ResidentComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ResidentComboBox.SelectedItem is Users selectedResident)
            {
                _selectedResidentId = selectedResident.UserId;
                PhoneTextBox.Text = selectedResident.Phone;
            }
            else
            {
                _selectedResidentId = null;
                PhoneTextBox.Text = "";
            }
        }

        private void AssignedUserComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (AssignedUserComboBox.SelectedItem is Users selectedUser)
            {
                _selectedAssignedUserId = selectedUser.UserId > 0 ? selectedUser.UserId : (int?)null;

                // Автоматическое обновление статуса при назначении/снятии исполнителя
                // Только для НОВЫХ заявок, не для редактирования существующих с уже установленным статусом
                if (!_isEditMode || (_isEditMode && _request.StatusId == 1))
                {
                    if (_selectedAssignedUserId.HasValue)
                    {
                        // Если назначен исполнитель - статус "В работе"
                        UpdateStatusText(2);
                    }
                    else
                    {
                        // Если исполнитель снят - статус "Открыта"
                        UpdateStatusText(1);
                    }
                }
            }
        }

        private bool ValidateForm()
        {
            ClearError();

            if (_selectedApartmentId == null)
            {
                ShowError("Пожалуйста, выберите адрес.");
                return false;
            }

            if (_selectedResidentId == null)
            {
                ShowError("Пожалуйста, выберите заявителя.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(PhoneTextBox.Text))
            {
                ShowError("Пожалуйста, укажите контактный телефон.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(DescriptionTextBox.Text))
            {
                ShowError("Пожалуйста, опишите проблему.");
                DescriptionTextBox.Focus();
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
                    Requests request;

                    if (_isEditMode)
                    {
                        // Редактирование существующей заявки
                        request = context.Requests
                            .Include("RequestStatuses")
                            .FirstOrDefault(r => r.RequestId == _request.RequestId);

                        if (request == null)
                        {
                            ShowError("Заявка не найдена!");
                            return;
                        }
                    }
                    else
                    {
                        // Создание новой заявки
                        request = new Requests
                        {
                            CreatedDate = DateTime.Now,
                            CreatedByUserId = _selectedResidentId,
                            StatusId = 1 // Все новые заявки создаются со статусом "Открыта"
                        };
                        context.Requests.Add(request);
                    }

                    // Основные поля
                    request.ApartmentId = _selectedApartmentId;
                    request.ProblemDescription = DescriptionTextBox.Text.Trim();

                    // Для жителей: при редактировании нельзя менять адрес и заявителя
                    if (_mainWindow.IsResident() && _isEditMode)
                    {
                        // Жители могут менять только описание проблемы
                        // Адрес и заявитель остаются прежними
                    }
                    else if (_mainWindow.IsEmployee())
                    {
                        // Для сотрудников: при редактировании можно менять адрес и заявителя
                        request.CreatedByUserId = _selectedResidentId; // Обновляем создателя

                        // Сохраняем ответственного
                        request.AssignedUserId = _selectedAssignedUserId;

                        // Логика статуса при редактировании сотрудником:
                        if (_isEditMode)
                        {
                            // При редактировании сохраняем существующий статус, 
                            // кроме случаев когда заявка была "Открыта" и назначается исполнитель
                            if (request.StatusId == 1 && _selectedAssignedUserId.HasValue)
                            {
                                request.StatusId = 2; // Переводим в "В работе"
                            }
                            // Если статус был "Закрыта", он не должен меняться автоматически
                        }
                        else
                        {
                            // Для новой заявки: если есть исполнитель - "В работе", иначе "Открыта"
                            request.StatusId = _selectedAssignedUserId.HasValue ? 2 : 1;
                        }
                    }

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

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (_request == null) return;

            // Проверка прав на удаление
            if (_mainWindow.IsResident() && _mainWindow.CurrentUser != null)
            {
                // Житель может удалить только свою заявку
                using (var context = new Entities())
                {
                    var requestToCheck = context.Requests.Find(_request.RequestId);
                    if (requestToCheck == null || requestToCheck.CreatedByUserId != _mainWindow.CurrentUser.UserId)
                    {
                        MessageBox.Show("Вы можете удалить только свои заявки.",
                            "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }
            }

            var result = MessageBox.Show(
                "Вы уверены, что хотите удалить эту заявку?\nЭто действие нельзя отменить.",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (var context = new Entities())
                    {
                        var requestToDelete = context.Requests.Find(_request.RequestId);
                        if (requestToDelete != null)
                        {
                            context.Requests.Remove(requestToDelete);
                            context.SaveChanges();

                            MessageBox.Show("Заявка успешно удалена.", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);

                            DialogResult = true;
                            Close();
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении заявки: {ex.Message}",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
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