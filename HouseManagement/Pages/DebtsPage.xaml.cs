using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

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
                        PaymentDetailsTextBlock.Text = "Для получения реквизитов обратитесь в управляющую компанию.";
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

            // Генерируем реквизиты для оплаты
            PaymentDetailsTextBlock.Text = $"ООО \"Управляющая компания\"\n" +
                                          $"ИНН: 1234567890\n" +
                                          $"КПП: 0987654321\n" +
                                          $"Банк: АО \"Пример Банк\"\n" +
                                          $"БИК: 044525225\n" +
                                          $"р/с: 40702810123456789012\n" +
                                          $"к/с: 30101810400000000225\n" +
                                          $"Назначение платежа: Оплата коммунальных услуг, кв. {_apartmentNumber}, {_apartmentAddress}";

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
                TotalDebtTextBlock.Text = "0 руб. (задолженности нет)";
            }
        }

        private void PrintButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Создаем диалоговое окно печати
                var printDialog = new PrintDialog();
                if (printDialog.ShowDialog() == true)
                {
                    // Создаем документ для печати с шириной из диалога
                    var document = CreatePrintDocument(printDialog.PrintableAreaWidth);

                    // Печатаем документ
                    printDialog.PrintDocument(((IDocumentPaginatorSource)document).DocumentPaginator, "Квитанция об оплате");

                    _mainWindow.ShowMessage("Документ отправлен на печать.", "Печать");
                }
            }
            catch (Exception ex)
            {
                _mainWindow.ShowError($"Ошибка при печати: {ex.Message}");
            }
        }

        private FlowDocument CreatePrintDocument(double pageWidth)
        {
            var document = new FlowDocument
            {
                PagePadding = new Thickness(50),
                ColumnGap = 0,
                ColumnWidth = pageWidth
            };

            // Заголовок
            var title = new Paragraph(new Run("КВИТАНЦИЯ НА ОПЛАТУ КОММУНАЛЬНЫХ УСЛУГ"))
            {
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 20)
            };
            document.Blocks.Add(title);

            // Информация о жильце
            var userInfo = new Paragraph();
            userInfo.Inlines.Add(new Run($"Дата: {DateTime.Now:dd.MM.yyyy}\n"));
            userInfo.Inlines.Add(new Run($"Адрес: {_apartmentAddress}\n"));
            userInfo.Inlines.Add(new Run($"Квартира: {_apartmentNumber}\n"));
            userInfo.Inlines.Add(new Run($"Жилец: {_mainWindow.CurrentUser?.FullName ?? "Не указан"}\n"));
            document.Blocks.Add(userInfo);

            // Таблица с долгами
            var table = new Table
            {
                CellSpacing = 0,
                Margin = new Thickness(0, 20, 0, 20)
            };

            // Добавляем колонки
            table.Columns.Add(new TableColumn { Width = new GridLength(300) });
            table.Columns.Add(new TableColumn { Width = new GridLength(100) });

            // Заголовок таблицы
            var headerRow = new TableRow { Background = System.Windows.Media.Brushes.LightGray };
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run("Услуга")) { FontWeight = FontWeights.Bold }));
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run("Сумма, руб.")) { FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Right }));
            table.RowGroups.Add(new TableRowGroup());
            table.RowGroups[0].Rows.Add(headerRow);

            // Строки с данными
            var waterRow = new TableRow();
            waterRow.Cells.Add(new TableCell(new Paragraph(new Run("Водоснабжение"))));
            waterRow.Cells.Add(new TableCell(new Paragraph(new Run(_waterDebt.ToString("N2"))) { TextAlignment = TextAlignment.Right }));
            table.RowGroups[0].Rows.Add(waterRow);

            var electricityRow = new TableRow();
            electricityRow.Cells.Add(new TableCell(new Paragraph(new Run("Электроснабжение"))));
            electricityRow.Cells.Add(new TableCell(new Paragraph(new Run(_electricityDebt.ToString("N2"))) { TextAlignment = TextAlignment.Right }));
            table.RowGroups[0].Rows.Add(electricityRow);

            // Итоговая строка
            var totalRow = new TableRow { Background = System.Windows.Media.Brushes.LightGray };
            totalRow.Cells.Add(new TableCell(new Paragraph(new Run("ИТОГО:")) { FontWeight = FontWeights.Bold }));
            totalRow.Cells.Add(new TableCell(new Paragraph(new Run((_waterDebt + _electricityDebt).ToString("N2")))
            { FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Right }));
            table.RowGroups[0].Rows.Add(totalRow);

            document.Blocks.Add(table);

            // Реквизиты для оплаты
            var detailsTitle = new Paragraph(new Run("Реквизиты для оплаты:"))
            {
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 10)
            };
            document.Blocks.Add(detailsTitle);

            var details = new Paragraph(new Run(PaymentDetailsTextBlock.Text));
            document.Blocks.Add(details);

            // Подпись
            var signature = new Paragraph(new Run("\n\n_______________________\nПодпись"))
            {
                Margin = new Thickness(0, 30, 0, 0)
            };
            document.Blocks.Add(signature);

            return document;
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadDebts();
        }
    }
}