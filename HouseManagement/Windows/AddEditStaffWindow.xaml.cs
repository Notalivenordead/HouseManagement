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
                    var roles = context.Roles
                        .Where(r => r.RoleId == 2 || r.RoleId == 3) 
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

                            if (staff.Roles != null)
                            {
                                RoleComboBox.SelectedItem = roles.FirstOrDefault(r => r.RoleId == staff.RoleId);
                            }
                        }
                    }
                    else
                    {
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

            using (var context = new Entities())
            {
                string login = LoginTextBox.Text.Trim();
                var existingUser = context.Users
                    .FirstOrDefault(u => u.Login == login);

                if (_isEditMode)
                {
                    if (existingUser != null && existingUser.UserId != _staff.UserId)
                    {
                        ShowError("Пользователь с таким логином уже существует.");
                        LoginTextBox.Focus();
                        return false;
                    }
                }
                else
                {
                    if (existingUser != null)
                    {
                        ShowError("Пользователь с таким логином уже существует.");
                        LoginTextBox.Focus();
                        return false;
                    }
                }
            }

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
                        staff = context.Users.Find(_staff.UserId);
                        if (staff == null)
                        {
                            ShowError("Сотрудник не найден!");
                            return;
                        }
                    }
                    else
                    {
                        staff = new Users
                        {
                            RoleId = selectedRole.RoleId
                        };
                        context.Users.Add(staff);
                    }

                    staff.FullName = FullNameTextBox.Text.Trim();
                    staff.Login = LoginTextBox.Text.Trim();
                    staff.Phone = PhoneTextBox.Text.Trim();
                    staff.RoleId = selectedRole.RoleId;

                    if (!string.IsNullOrWhiteSpace(PasswordBox.Password))
                        staff.Password = PasswordBox.Password;
                    else if (!_isEditMode)
                        staff.Password = "default123"; 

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