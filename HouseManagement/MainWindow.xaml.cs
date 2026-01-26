using HouseManagement.Pages;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace HouseManagement
{
    public partial class MainWindow : Window
    {
        public Users CurrentUser { get; private set; }

        // Определяем роли по ID
        private const int ADMIN_ROLE_ID = 1;
        private const int MANAGER_ROLE_ID = 2;
        private const int EMPLOYEE_ROLE_ID = 3;
        private const int RESIDENT_ROLE_ID = 4;

        public MainWindow()
        {
            InitializeComponent();
            ShowAuthPage();
        }

        public void ShowAuthPage()
        {
            MainFrame.Navigate(new AuthPage(this));
            HideUserInfo();
            CurrentUser = null;
            UpdateBackButton();
            UpdateNavButtons();
        }

        public void LoginUser(Users user)
        {
            CurrentUser = user;
            UpdateUserInfo();
            UpdateBackButton();
            UpdateNavButtons();

            // После входа переходим на начальную страницу в зависимости от роли
            NavigateToInitialPage();

            ShowMessage($"Добро пожаловать, {user.FullName}!",
                      "Авторизация успешна",
                      MessageBoxImage.Information);
        }

        private void NavigateToInitialPage()
        {
            if (CurrentUser != null)
            {
                // В зависимости от роли переходим на разные страницы
                if (CurrentUser.RoleId == RESIDENT_ROLE_ID)
                {
                    MainFrame.Navigate(new RequestsPage(this)); // Для жителей - сразу заявки
                }
                else
                {
                    MainFrame.Navigate(new RequestsPage(this)); // Для остальных тоже заявки
                }
            }
        }

        private void UpdateUserInfo()
        {
            if (CurrentUser != null)
            {
                UserInfoPanel.Visibility = Visibility.Visible;
                UsernameTextBlock.Text = CurrentUser.FullName;
                RoleTextBlock.Text = CurrentUser.Roles?.RoleName ?? "Пользователь";
            }
            else
            {
                HideUserInfo();
            }
        }

        private void HideUserInfo()
        {
            UserInfoPanel.Visibility = Visibility.Collapsed;
            UsernameTextBlock.Text = string.Empty;
            RoleTextBlock.Text = string.Empty;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (MainFrame.CanGoBack)
            {
                MainFrame.GoBack();
                UpdateBackButton();
                UpdateNavButtons();
            }
        }

        private void MainFrame_Navigated(object sender, NavigationEventArgs e)
        {
            UpdateBackButton();
            UpdateNavButtons();
        }

        private void UpdateBackButton()
        {
            BackButton.Visibility = MainFrame.CanGoBack &&
                                  !(MainFrame.Content is AuthPage)
                                  ? Visibility.Visible
                                  : Visibility.Collapsed;
        }

        private void UpdateNavButtons()
        {
            if (CurrentUser != null)
            {
                int roleId = CurrentUser.RoleId ?? 0;

                // Скрываем все кнопки сначала
                RequestsNavButton.Visibility = Visibility.Collapsed;
                BuildingsNavButton.Visibility = Visibility.Collapsed;
                StaffNavButton.Visibility = Visibility.Collapsed;
                HistoryNavButton.Visibility = Visibility.Collapsed;
                DebtsNavButton.Visibility = Visibility.Collapsed;

                // Показываем кнопки в зависимости от роли
                switch (roleId)
                {
                    case ADMIN_ROLE_ID:       // Администратор
                    case MANAGER_ROLE_ID:     // Руководитель
                    case EMPLOYEE_ROLE_ID:    // Сотрудник
                        RequestsNavButton.Visibility = Visibility.Visible;
                        BuildingsNavButton.Visibility = Visibility.Visible;
                        StaffNavButton.Visibility = Visibility.Visible;
                        HistoryNavButton.Visibility = Visibility.Visible;
                        break;

                    case RESIDENT_ROLE_ID:    // Житель
                        RequestsNavButton.Visibility = Visibility.Visible;
                        BuildingsNavButton.Visibility = Visibility.Visible;
                        HistoryNavButton.Visibility = Visibility.Visible;
                        DebtsNavButton.Visibility = Visibility.Visible;
                        break;
                }
            }
            else
            {
                // Если пользователь не авторизован, скрываем все кнопки
                RequestsNavButton.Visibility = Visibility.Collapsed;
                BuildingsNavButton.Visibility = Visibility.Collapsed;
                StaffNavButton.Visibility = Visibility.Collapsed;
                HistoryNavButton.Visibility = Visibility.Collapsed;
                DebtsNavButton.Visibility = Visibility.Collapsed;
            }
        }

        private void RequestsNavButton_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new RequestsPage(this));
        }

        private void BuildingsNavButton_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new BuildingsPage(this));
        }

        private void StaffNavButton_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new StaffPage(this));
        }

        private void HistoryNavButton_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new HistoryPage(this));
        }

        private void DebtsNavButton_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new DebtsPage(this));
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Вы уверены, что хотите выйти из системы?",
                                        "Выход",
                                        MessageBoxButton.YesNo,
                                        MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                CurrentUser = null;
                HideUserInfo();
                ShowAuthPage();

                ShowMessage("Вы успешно вышли из системы.",
                          "Выход",
                          MessageBoxImage.Information);
            }
        }

        public void ShowMessage(string message, string title = "Информация", MessageBoxImage icon = MessageBoxImage.Information)
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, icon);
        }

        public void ShowError(string message, string title = "Ошибка")
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
        }

        public void ShowWarning(string message, string title = "Предупреждение")
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        // Метод для проверки прав доступа (можно использовать на других страницах)
        public bool HasAccess(int requiredRoleId)
        {
            if (CurrentUser == null) return false;

            // Администратор имеет доступ ко всему
            if (CurrentUser.RoleId == ADMIN_ROLE_ID) return true;

            // Проверяем доступ для конкретной роли
            return CurrentUser.RoleId == requiredRoleId;
        }

        // Метод для проверки, является ли пользователь сотрудником (включая администратора и руководителя)
        public bool IsEmployee()
        {
            if (CurrentUser == null) return false;

            int roleId = CurrentUser.RoleId ?? 0;
            return roleId == ADMIN_ROLE_ID ||
                   roleId == MANAGER_ROLE_ID ||
                   roleId == EMPLOYEE_ROLE_ID;
        }

        // Метод для проверки, является ли пользователь жителем
        public bool IsResident()
        {
            if (CurrentUser == null) return false;

            int roleId = CurrentUser.RoleId ?? 0;
            return roleId == RESIDENT_ROLE_ID;
        }
    }
}