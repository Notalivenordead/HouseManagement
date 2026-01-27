using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace HouseManagement.Windows
{
    public partial class AddEditStaffWindow : Window
    {
        private MainWindow _mainWindow;
        private Users _staff;
        private bool _isEditMode;

        public AddEditStaffWindow(MainWindow mainWindow, Users staff)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
            _staff = staff;
            _isEditMode = staff != null;

            InitializeWindow();
            LoadData();
        }

        private void InitializeWindow()
        {
            WindowTitleTextBlock.Text = _isEditMode ? "Редактирование сотрудника" : "Добавление нового сотрудника";

            // Настраиваем поля пароля в зависимости от режима
            if (_isEditMode)
            {
                PasswordLabel.Content = "Новый пароль (оставьте пустым, чтобы не менять):";
                ConfirmPasswordGrid.Visibility = Visibility.Collapsed;
            }
        }

        private void LoadData()
        {
            try
            {
                using (var context = new Entities())
                {
                    // Загружаем роли для выпадающего списка (только руководитель и сотрудник)
                    var roles = context.Roles
                        .Where(r => r.RoleId == 2 || r.RoleId == 3) // Руководитель (2) и Сотрудник (3)
                        .OrderBy(r => r.RoleName)
                        .ToList();

                    RoleComboBox.ItemsSource = roles;

                    if (_isEditMode)
                    {
                        var staff = context.Users
                            .Include("Roles")
                            .FirstOrDefault(u => u.UserId == _staff.UserId);

                        if (staff != null)
                        {
                            FullNameTextBox.Text = staff.FullName ?? "";
                            LoginTextBox.Text = staff.Login ?? "";
                            PhoneTextBox.Text = staff.Phone ?? "";

                            // Выбираем роль в ComboBox
                            if (staff.Roles != null)
                            {
                                RoleComboBox.SelectedItem = roles.FirstOrDefault(r => r.RoleId == staff.RoleId);
                            }
                        }
                    }
                    else
                    {
                        // По умолчанию выбираем роль "Сотрудник"
                        RoleComboBox.SelectedItem = roles.FirstOrDefault(r => r.RoleId == 3);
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

            if (string.IsNullOrWhiteSpace(FullNameTextBox.Text))
            {
                ShowError("Пожалуйста, введите ФИО.");
                FullNameTextBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(LoginTextBox.Text))
            {
                ShowError("Пожалуйста, введите логин.");
                LoginTextBox.Focus();
                return false;
            }

            if (FullNameTextBox.Text.Length > 100)
            {
                ShowError("ФИО не должно превышать 100 символов.");
                FullNameTextBox.Focus();
                return false;
            }

            if (LoginTextBox.Text.Length > 50)
            {
                ShowError("Логин не должен превышать 50 символов.");
                LoginTextBox.Focus();
                return false;
            }

            if (PhoneTextBox.Text.Length > 20)
            {
                ShowError("Телефон не должен превышать 20 символов.");
                PhoneTextBox.Focus();
                return false;
            }

            // Проверка логина на уникальность
            using (var context = new Entities())
            {
                string login = LoginTextBox.Text.Trim();
                var existingUser = context.Users
                    .FirstOrDefault(u => u.Login == login);

                if (_isEditMode)
                {
                    // В режиме редактирования: проверяем, существует ли другой пользователь с таким логином
                    if (existingUser != null && existingUser.UserId != _staff.UserId)
                    {
                        ShowError("Пользователь с таким логином уже существует.");
                        LoginTextBox.Focus();
                        return false;
                    }
                }
                else
                {
                    // В режиме добавления: просто проверяем, существует ли пользователь с таким логином
                    if (existingUser != null)
                    {
                        ShowError("Пользователь с таким логином уже существует.");
                        LoginTextBox.Focus();
                        return false;
                    }
                }
            }

            // Проверка пароля
            if (!_isEditMode)
            {
                if (PasswordBox.Password.Length < 6)
                {
                    ShowError("Пароль должен содержать не менее 6 символов.");
                    PasswordBox.Focus();
                    return false;
                }

                if (PasswordBox.Password != ConfirmPasswordBox.Password)
                {
                    ShowError("Пароли не совпадают.");
                    ConfirmPasswordBox.Focus();
                    return false;
                }
            }
            else if (!string.IsNullOrWhiteSpace(PasswordBox.Password))
            {
                if (PasswordBox.Password.Length < 6)
                {
                    ShowError("Пароль должен содержать не менее 6 символов.");
                    PasswordBox.Focus();
                    return false;
                }
            }

            if (RoleComboBox.SelectedItem == null)
            {
                ShowError("Пожалуйста, выберите роль.");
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
                    Users staff;
                    var selectedRole = (Roles)RoleComboBox.SelectedItem;

                    if (_isEditMode)
                    {
                        // Редактирование существующего сотрудника
                        staff = context.Users.Find(_staff.UserId);
                        if (staff == null)
                        {
                            ShowError("Сотрудник не найден!");
                            return;
                        }
                    }
                    else
                    {
                        // Создание нового сотрудника
                        staff = new Users
                        {
                            RoleId = selectedRole.RoleId
                        };
                        context.Users.Add(staff);
                    }

                    // Обновляем данные
                    staff.FullName = FullNameTextBox.Text.Trim();
                    staff.Login = LoginTextBox.Text.Trim();
                    staff.Phone = PhoneTextBox.Text.Trim();
                    staff.RoleId = selectedRole.RoleId;

                    // Обновляем пароль, если он указан
                    if (!string.IsNullOrWhiteSpace(PasswordBox.Password))
                    {
                        // В реальном приложении здесь должно быть хеширование пароля
                        staff.Password = PasswordBox.Password;
                    }
                    else if (!_isEditMode)
                    {
                        // При создании обязательно должен быть пароль
                        staff.Password = "default123"; // Временный пароль, пользователь должен будет сменить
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