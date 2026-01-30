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
            public string Phone { get; set; }
            public string RoleName { get; set; }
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
            bool isAdminOrManager = _mainWindow.CurrentUser != null &&
                                   (_mainWindow.CurrentUser.RoleId == 1 || _mainWindow.CurrentUser.RoleId == 2);

            AddStaffButton.Visibility = isAdminOrManager ? Visibility.Visible : Visibility.Collapsed;

            if (!isAdminOrManager)
                StaffDataGrid.Columns.RemoveAt(StaffDataGrid.Columns.Count - 1);
        }

        private void LoadStaff()
        {
            try
            {
                using (var context = new Entities())
                {
                    _allStaff = context.Users
                        .Include("Roles")
                        .Where(u => u.RoleId == 2 || u.RoleId == 3) 
                        .Select(u => new StaffViewModel
                        {
                            UserId = u.UserId,
                            FullName = u.FullName ?? "Не указано",
                            Phone = u.Phone ?? "Не указан",
                            RoleName = u.Roles.RoleName ?? "Не указана"
                        })
                        .OrderBy(s => s.RoleName == "Руководитель" ? 0 : 1)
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

            if (!string.IsNullOrWhiteSpace(SearchTextBox.Text))
            {
                string searchText = SearchTextBox.Text.ToLower();
                _filteredStaff = _filteredStaff
                    .Where(s => (s.FullName?.ToLower() ?? "").Contains(searchText) ||
                               (s.Phone?.ToLower() ?? "").Contains(searchText) ||
                               (s.RoleName?.ToLower() ?? "").Contains(searchText))
                    .ToList();
            }

            StaffDataGrid.ItemsSource = _filteredStaff;
        }

        private void AddStaffButton_Click(object sender, RoutedEventArgs e)
        {
            if (!CanEditStaff())
            {
                _mainWindow.ShowError("У вас нет прав для добавления сотрудников.");
                return;
            }

            var addEditWindow = new AddEditStaffWindow(_mainWindow, null);
            addEditWindow.Owner = Window.GetWindow(this);
            addEditWindow.Closed += (s, args) =>
            {
                if (addEditWindow.DialogResult == true)
                    LoadStaff();
            };
            addEditWindow.ShowDialog();
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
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
                                LoadStaff();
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
                        .Include("Requests") 
                        .Include("Requests1")
                        .FirstOrDefault(u => u.UserId == userId && (u.RoleId == 2 || u.RoleId == 3));

                    if (staff == null)
                    {
                        _mainWindow.ShowError("Сотрудник не найден!");
                        return;
                    }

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

                    var assignedRequests = context.Requests.Where(r => r.AssignedUserId == userId);
                    foreach (var request in assignedRequests)
                    {
                        request.AssignedUserId = null;
                    }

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

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilters();

        private bool CanEditStaff()
        {
            return _mainWindow.CurrentUser != null &&
                  (_mainWindow.CurrentUser.RoleId == 1 || _mainWindow.CurrentUser.RoleId == 2);
        }
    }
}