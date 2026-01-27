using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace HouseManagement.Pages
{
    public partial class DebtsPage : Page
    {
        private MainWindow _mainWindow;
        private decimal _waterDebt = 0;
        private decimal _electricityDebt = 0;
        private string _apartmentAddress = "";
        private int _apartmentNumber = 0;

        public DebtsPage(MainWindow mainWindow)
        {
            InitializeComponent();
            _mainWindow = mainWindow;

            if (!_mainWindow.IsResident())
            {
                // Если пользователь не житель, показываем сообщение
                ShowResidentOnlyMessage();
            }
            else
            {
                LoadDebts();
            }
        }

        private void ShowResidentOnlyMessage()
        {
            var stackPanel = new StackPanel();
            stackPanel.Margin = new Thickness(20);

            var messageText = new TextBlock
            {
                Text = "Эта страница доступна только для жителей.\n\n" +
                      "Сотрудники и администраторы могут просматривать долги через соответствующие разделы администрирования.",
                Style = (Style)FindResource("HeaderTextStyle"),
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            stackPanel.Children.Add(messageText);

            var mainGrid = (Grid)Content;
            mainGrid.Children.Clear();
            mainGrid.Children.Add(stackPanel);
        }

        private void LoadDebts()
        {
            try
            {
                using (var context = new Entities())
                {
                    if (_mainWindow.CurrentUser == null) return;

                    // Находим квартиру жителя
                    var apartment = context.Apartments
                        .Include("Buildings")
                        .Include("Debts")
                        .FirstOrDefault(a => a.OwnerUserId == _mainWindow.CurrentUser.UserId);

                    if (apartment != null)
                    {
                        // Сохраняем информацию о квартире
                        _apartmentAddress = apartment.Buildings?.Address ?? "Адрес не указан";
                        _apartmentNumber = apartment.ApartmentNumber;

                        // Отображаем информацию о квартире
                        ApartmentInfoTextBlock.Text = $"{_apartmentAddress}, квартира {_apartmentNumber}";

                        // Находим долги для квартиры
                        var debt = apartment.Debts?.FirstOrDefault();
                        if (debt != null)
                        {
                            _waterDebt = debt.WaterDebt ?? 0;
                            _electricityDebt = debt.ElectricityDebt ?? 0;
                        }
                        else
                        {
                            // Если запись о долгах не найдена, создаем новую
                            debt = new Debts
                            {
                                ApartmentId = apartment.ApartmentId,
                                WaterDebt = 0,
                                ElectricityDebt = 0
                            };
                            context.Debts.Add(debt);
                            context.SaveChanges();
                        }

                        // Обновляем отображение
                        UpdateDebtDisplay();
                    }
                    else
                    {
                        // Если у жителя нет квартиры
                        ApartmentInfoTextBlock.Text = "У вас не назначена квартира";
                        WaterDebtTextBlock.Text = "0 руб.";
                        ElectricityDebtTextBlock.Text = "0 руб.";
                        TotalDebtTextBlock.Text = "0 руб.";
                    }
                }
            }
            catch (Exception ex)
            {
                _mainWindow.ShowError($"Ошибка при загрузке данных о долгах: {ex.Message}");
            }
        }

        private void UpdateDebtDisplay()
        {
            // Форматируем суммы
            WaterDebtTextBlock.Text = $"{_waterDebt:N2} руб.";
            ElectricityDebtTextBlock.Text = $"{_electricityDebt:N2} руб.";

            decimal totalDebt = _waterDebt + _electricityDebt;
            TotalDebtTextBlock.Text = $"{totalDebt:N2} руб.";

            // Изменяем цвет текста в зависимости от суммы долга
            if (totalDebt > 10000)
            {
                TotalDebtTextBlock.Foreground = System.Windows.Media.Brushes.DarkRed;
            }
            else if (totalDebt > 5000)
            {
                TotalDebtTextBlock.Foreground = System.Windows.Media.Brushes.Red;
            }
            else if (totalDebt == 0)
            {
                TotalDebtTextBlock.Foreground = System.Windows.Media.Brushes.Green;
                TotalDebtTextBlock.Text = "0 руб.";
            }
        }
    }
}