using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using HouseManagement.Windows;

namespace HouseManagement.Pages
{
    public partial class StaffPage : Page
    {
        private MainWindow _mainWindow;
        private List<StaffViewModel> _allStaff;
        private List<StaffViewModel> _filteredStaff;

        public class StaffViewModel
        {
            public int UserId { get; set; }
            public string FullName { get; set; }
            public string Login { get; set; }
            public string Phone { get; set; }
            public string RoleName { get; set; }
            public int ActiveRequestsCount { get; set; }
        }

        public StaffPage(MainWindow mainWindow)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
            InitializePage();
            LoadStaff();
        }

        private void InitializePage()
        {
            // Проверяем роль пользователя
            bool isAdminOrManager = _mainWindow.CurrentUser != null &&
                                   (_mainWindow.CurrentUser.RoleId == 1 || _mainWindow.CurrentUser.RoleId == 2);

            // Скрываем кнопку добавления для всех, кроме администраторов и руководителей
            AddStaffButton.Visibility = isAdminOrManager ? Visibility.Visible : Visibility.Collapsed;

            // Если пользователь не имеет прав, скрываем колонку действий
            if (!isAdminOrManager)
            {
                StaffDataGrid.Columns.RemoveAt(StaffDataGrid.Columns.Count - 1);
                StaffDataGrid.MouseDoubleClick -= StaffDataGrid_MouseDoubleClick;
            }
        }

        private void LoadStaff()
        {
            try
            {
                using (var context = new Entities())
                {
                    // Загружаем только сотрудников (роль 3) и руководителей (роль 2)
                    // Администраторы (роль 1) не отображаются в этом списке
                    _allStaff = context.Users
                        .Include("Roles")
                        .Include("Requests") // Для подсчета заявок, где пользователь ответственный
                        .Where(u => u.RoleId == 2 || u.RoleId == 3) // Руководители и сотрудники
                        .Select(u => new StaffViewModel
                        {
                            UserId = u.UserId,
                            FullName = u.FullName ?? "Не указано",
                            Login = u.Login ?? "Не указан",
                            Phone = u.Phone ?? "Не указан",
                            RoleName = u.Roles.RoleName ?? "Не указана",
                            ActiveRequestsCount = u.Requests1.Count(r => r.StatusId != 3) // Заявки не в статусе "Закрыта"
                        })
                        .OrderBy(s => s.RoleName == "Руководитель" ? 0 : 1) // Сначала руководители
                        .ThenBy(s => s.FullName)
                        .ToList();

                    ApplyFilters();
                }
            }
            catch (Exception ex)
            {
                _mainWindow.ShowError($"Ошибка при загрузке сотрудников: {ex.Message}");
            }
        }

        private void ApplyFilters()
        {
            if (_allStaff == null) return;

            _filteredStaff = _allStaff.ToList();

            // Фильтр по поиску
            if (!string.IsNullOrWhiteSpace(SearchTextBox.Text))
            {
                string searchText = SearchTextBox.Text.ToLower();
                _filteredStaff = _filteredStaff
                    .Where(s => (s.FullName?.ToLower() ?? "").Contains(searchText) ||
                               (s.Login?.ToLower() ?? "").Contains(searchText) ||
                               (s.Phone?.ToLower() ?? "").Contains(searchText) ||
                               (s.RoleName?.ToLower() ?? "").Contains(searchText))
                    .ToList();
            }

            // Обновляем отображение
            StaffDataGrid.ItemsSource = _filteredStaff;
        }

        private void AddStaffButton_Click(object sender, RoutedEventArgs e)
        {
            // Проверяем права доступа
            if (!CanEditStaff())
            {
                _mainWindow.ShowError("У вас нет прав для добавления сотрудников.");
                return;
            }

            // Открываем окно добавления/редактирования сотрудника
            var addEditWindow = new AddEditStaffWindow(_mainWindow, null);
            addEditWindow.Owner = Window.GetWindow(this);
            addEditWindow.Closed += (s, args) =>
            {
                if (addEditWindow.DialogResult == true)
                {
                    LoadStaff();
                }
            };
            addEditWindow.ShowDialog();
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            // Проверяем права доступа
            if (!CanEditStaff())
            {
                _mainWindow.ShowError("У вас нет прав для редактирования сотрудников.");
                return;
            }

            if (sender is Button button && button.Tag != null)
            {
                int userId = (int)button.Tag;
                OpenStaffForEditing(userId);
            }
        }

        private void OpenStaffForEditing(int userId)
        {
            // Проверяем права доступа
            if (!CanEditStaff())
            {
                _mainWindow.ShowError("У вас нет прав для редактирования сотрудников.");
                return;
            }

            try
            {
                using (var context = new Entities())
                {
                    var staff = context.Users
                        .Include("Roles")
                        .FirstOrDefault(u => u.UserId == userId && (u.RoleId == 2 || u.RoleId == 3));

                    if (staff != null)
                    {
                        var addEditWindow = new AddEditStaffWindow(_mainWindow, staff);
                        addEditWindow.Owner = Window.GetWindow(this);
                        addEditWindow.Closed += (s, args) =>
                        {
                            if (addEditWindow.DialogResult == true)
                            {
                                LoadStaff();
                            }
                        };
                        addEditWindow.ShowDialog();
                    }
                }
            }
            catch (Exception ex)
            {
                _mainWindow.ShowError($"Ошибка при открытии сотрудника: {ex.Message}");
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            // Проверяем права доступа
            if (!CanEditStaff())
            {
                _mainWindow.ShowError("У вас нет прав для удаления сотрудников.");
                return;
            }

            if (sender is Button button && button.Tag != null)
            {
                int userId = (int)button.Tag;
                DeleteStaff(userId);
            }
        }

        private void DeleteStaff(int userId)
        {
            // Проверяем права доступа
            if (!CanEditStaff())
            {
                _mainWindow.ShowError("У вас нет прав для удаления сотрудников.");
                return;
            }

            try
            {
                using (var context = new Entities())
                {
                    var staff = context.Users
                        .Include("Requests") // Заявки, где сотрудник создатель
                        .Include("Requests1") // Заявки, где сотрудник ответственный
                        .FirstOrDefault(u => u.UserId == userId && (u.RoleId == 2 || u.RoleId == 3));

                    if (staff == null)
                    {
                        _mainWindow.ShowError("Сотрудник не найден!");
                        return;
                    }

                    // Проверяем, есть ли активные заявки у сотрудника
                    int activeRequests = staff.Requests1.Count(r => r.StatusId != 3);
                    int createdRequests = staff.Requests.Count;

                    string warningMessage = "Вы уверены, что хотите удалить этого сотрудника?";

                    if (activeRequests > 0 || createdRequests > 0)
                    {
                        warningMessage = $"У сотрудника:\n" +
                                        $"- Создано заявок: {createdRequests}\n" +
                                        $"- Активных заявок (в работе): {activeRequests}\n\n" +
                                        $"При удалении сотрудника:\n" +
                                        $"- Созданные им заявки останутся в системе\n" +
                                        $"- Заявки, где он ответственный, будут без исполнителя\n\n" +
                                        $"Вы уверены, что хотите удалить этого сотрудника?";
                    }

                    var result = MessageBox.Show(warningMessage,
                        "Подтверждение удаления",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (result != MessageBoxResult.Yes)
                        return;

                    // Обнуляем ссылки на сотрудника в заявках, где он ответственный
                    var assignedRequests = context.Requests.Where(r => r.AssignedUserId == userId);
                    foreach (var request in assignedRequests)
                    {
                        request.AssignedUserId = null;
                    }

                    // Удаляем сотрудника
                    context.Users.Remove(staff);
                    context.SaveChanges();

                    _mainWindow.ShowMessage("Сотрудник успешно удален!", "Успех");
                    LoadStaff();
                }
            }
            catch (Exception ex)
            {
                _mainWindow.ShowError($"Ошибка при удалении сотрудника: {ex.Message}");
            }
        }

        private void StaffDataGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // Проверяем права доступа
            if (!CanEditStaff())
            {
                return;
            }

            if (StaffDataGrid.SelectedItem is StaffViewModel selectedStaff)
            {
                OpenStaffForEditing(selectedStaff.UserId);
            }
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadStaff();
        }

        // Метод для проверки прав на редактирование сотрудников
        private bool CanEditStaff()
        {
            return _mainWindow.CurrentUser != null &&
                  (_mainWindow.CurrentUser.RoleId == 1 || _mainWindow.CurrentUser.RoleId == 2); // Только Администратор или Руководитель
        }
    }
}