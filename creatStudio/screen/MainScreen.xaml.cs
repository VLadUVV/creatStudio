using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using creatStudio.models;
using creatStudio.service;
using Microsoft.Data.Sqlite;

namespace creatStudio.screen
{
    public partial class MainScreen : UserControl
    {
        private bool _mapReady = false;
        private string _username, _role;
        private List<Studio> _allStudios = new List<Studio>();
        public Visibility AdminPanelVisibility => _role == "Admin" ? Visibility.Visible : Visibility.Collapsed;

        public MainScreen(string username, string role)
        {
            InitializeComponent();
            this.DataContext = this;
            _username = username; _role = role;
            WelcomeText.Text = $"Привет, {_username}!";

            if (_role == "Admin")
            {
                BtnAddStudio.Visibility = Visibility.Visible;
                BtnAdminBookings.Visibility = Visibility.Visible;
            }
            else { ClientPanel.Visibility = Visibility.Visible; BtnMyBookings.Visibility = Visibility.Visible; }

            InitializeMapAsync();
            LoadStudios();
        }

        private async void InitializeMapAsync()
        {
            try
            {
                await YandexMap.EnsureCoreWebView2Async();
                _mapReady = true;

                // Если студия уже выбрана — обновим карту
                if (StudioList.SelectedItem is Studio s)
                    UpdateMap(s);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка инициализации карты: " + ex.Message);
            }
        }


        private void LoadStudios()
        {
            _allStudios.Clear();
            using (var conn = DatabaseService.GetConnection())
            {
                conn.Open();
                var cmd = new SqliteCommand("SELECT * FROM Studios", conn);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read()) _allStudios.Add(new Studio
                    {
                        Id = r.GetInt32(0),
                        Name = r.GetString(1),
                        Type = r.GetString(2),
                        Description = r.IsDBNull(3) ? "" : r.GetString(3),
                        PricePerHour = r.GetDouble(4),
                        PhotoPath = r.IsDBNull(5) ? "" : r.GetString(5),
                        Latitude = r.IsDBNull(6) ? 59.9386 : r.GetDouble(6),
                        Longitude = r.IsDBNull(7) ? 30.3141 : r.GetDouble(7)
                    });
                }
            }
            ApplyFilters();
        }

        private void StudioList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (StudioList.SelectedItem is Studio s) UpdateMap(s);
        }

        private void UpdateMap(Studio s)
        {
            if (!_mapReady || YandexMap.CoreWebView2 == null) return;

            string lon = s.Longitude.ToString(CultureInfo.InvariantCulture);
            string lat = s.Latitude.ToString(CultureInfo.InvariantCulture);

            string html = $@"
    <html>
    <body style='margin:0'>
        <iframe width='100%' height='100%' frameborder='0'
        src='https://yandex.ru/map-widget/v1/?ll={lon},{lat}&z=16&pt={lon},{lat},pm2rdm'>
        </iframe>
    </body>
    </html>";

            YandexMap.NavigateToString(html);
        }



        private void ApplyFilters()
        {
            if (StudioList == null) return;
            string search = SearchBox.Text.ToLower();
            string selectedType = (TypeFilter.SelectedItem as ComboBoxItem)?.Content.ToString();

            var filtered = _allStudios.Where(s =>
                (string.IsNullOrEmpty(search) || s.Name.ToLower().Contains(search)) &&
                (selectedType == "Все типы" || s.Type == selectedType)
            ).ToList();

            StudioList.ItemsSource = filtered;

            // Если при загрузке или фильтрации есть студии, выбираем первую
            if (filtered.Count > 0 && StudioList.SelectedIndex == -1)
            {
                StudioList.SelectedIndex = 0;
            }
        }

        private void AddStudioClick(object sender, RoutedEventArgs e)
        {
            StudioWindow win = new StudioWindow();
            win.Owner = Window.GetWindow(this);
            if (win.ShowDialog() == true) LoadStudios();
        }
        private void DeleteStudioClick(object sender, RoutedEventArgs e)
        {
            // Получаем студию из контекста кнопки
            if ((sender as Button)?.DataContext is not Studio studio)
                return;

            // Проверяем роль (хотя кнопка видна только админу, лишняя проверка не помешает)
            if (_role != "Admin")
            {
                MessageBox.Show("Только администратор может удалять студии.");
                return;
            }

            // Подтверждение удаления
            var confirm = MessageBox.Show($"Вы уверены, что хотите удалить студию \"{studio.Name}\"?",
                                          "Подтверждение удаления",
                                          MessageBoxButton.YesNo,
                                          MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes)
                return;

            // Проверяем, есть ли у студии бронирования
            bool hasBookings;
            using (var conn = DatabaseService.GetConnection())
            {
                conn.Open();
                var checkCmd = new SqliteCommand("SELECT COUNT(*) FROM Bookings WHERE StudioId = @id", conn);
                checkCmd.Parameters.AddWithValue("@id", studio.Id);
                hasBookings = Convert.ToInt32(checkCmd.ExecuteScalar()) > 0;
            }

            if (hasBookings)
            {
                // Спрашиваем, удалять ли вместе с бронированиями
                var bookingConfirm = MessageBox.Show(
                    "У этой студии есть бронирования. Удалить студию и все её бронирования?",
                    "Есть бронирования",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (bookingConfirm != MessageBoxResult.Yes)
                    return; // пользователь передумал

                // Удаляем бронирования
                using (var conn = DatabaseService.GetConnection())
                {
                    conn.Open();
                    var deleteBookingsCmd = new SqliteCommand("DELETE FROM Bookings WHERE StudioId = @id", conn);
                    deleteBookingsCmd.Parameters.AddWithValue("@id", studio.Id);
                    deleteBookingsCmd.ExecuteNonQuery();
                }
            }

            // Удаляем саму студию
            using (var conn = DatabaseService.GetConnection())
            {
                conn.Open();
                var deleteStudioCmd = new SqliteCommand("DELETE FROM Studios WHERE Id = @id", conn);
                deleteStudioCmd.Parameters.AddWithValue("@id", studio.Id);
                deleteStudioCmd.ExecuteNonQuery();
            }

            // Обновляем список студий
            LoadStudios();

            // Сбрасываем выделение, чтобы карта не показывала удалённую студию
            StudioList.SelectedItem = null;

            MessageBox.Show("Студия успешно удалена.", "Удаление", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void EditStudioClick(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is Studio s)
            {
                StudioWindow win = new StudioWindow(s);
                win.Owner = Window.GetWindow(this);
                if (win.ShowDialog() == true) LoadStudios();
            }
        }

        private void FilterChanged(object sender, EventArgs e) => ApplyFilters();
        private void LogoutClick(object sender, RoutedEventArgs e) => Window.GetWindow(this).Content = new LoginScreen();
        private void BookClick(object sender, RoutedEventArgs e)
        {
            if (StudioList.SelectedItem is not Studio studio)
            {
                MessageBox.Show("Выберите студию");
                return;
            }

            StudioDetailsWindow details = new StudioDetailsWindow(studio, _username);
            details.Owner = Window.GetWindow(this);
            details.ShowDialog();
        }
        private void OpenDetailsClick(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is Studio studio)
            {
                StudioDetailsWindow win = new StudioDetailsWindow(studio, _username);
                win.Owner = Window.GetWindow(this);
                win.ShowDialog();
            }
        }
        private void MyBookingsClick(object sender, RoutedEventArgs e)
        {
            UserBookingsWindow win = new UserBookingsWindow(_username);
            win.Owner = Window.GetWindow(this);
            win.ShowDialog();
        }

        private void AdminBookingsClick(object sender, RoutedEventArgs e)
        {
            AdminBookingsWindow win = new AdminBookingsWindow();
            win.Owner = Window.GetWindow(this);
            win.ShowDialog();
        }


    }
}