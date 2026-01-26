using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace HouseManagement.Pages
{
    public partial class AuthPage : Page
    {
        private MainWindow _mainWindow;

        public AuthPage(MainWindow mainWindow)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
            LoginTextBox.Focus();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            AttemptLogin();
        }

        private void AttemptLogin()
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrEmpty(login))
            {
                _mainWindow.ShowError("Введите логин", "Ошибка ввода");
                LoginTextBox.Focus();
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                _mainWindow.ShowError("Введите пароль", "Ошибка ввода");
                PasswordBox.Focus();
                return;
            }

            try
            {
                LoginButton.IsEnabled = false;

                using (var context = new Entities())
                {
                    var user = context.Users
                        .Include("Roles")
                        .FirstOrDefault(u => u.Login == login && u.Password == password);

                    if (user != null)
                    {
                        _mainWindow.LoginUser(user);
                    }
                    else
                    {
                        _mainWindow.ShowError("Неверный логин или пароль.", "Ошибка авторизации");
                        PasswordBox.Password = "";
                        LoginTextBox.Focus();
                        LoginTextBox.SelectAll();
                    }
                }
            }
            catch (Exception ex)
            {
                _mainWindow.ShowError($"Ошибка подключения к базе данных: {ex.Message}",
                                    "Ошибка соединения");
            }
            finally
            {
                LoginButton.IsEnabled = true;
            }
        }

        private void LoginTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                PasswordBox.Focus();
            }
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AttemptLogin();
            }
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            // Можно добавить валидацию пароля
        }
    }
}