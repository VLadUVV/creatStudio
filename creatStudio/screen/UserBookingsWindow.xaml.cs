using creatStudio.models;
using creatStudio.service;
using Microsoft.Data.Sqlite;
using System.Collections.Generic;
using System.Windows;

namespace creatStudio.screen
{
    public partial class UserBookingsWindow : Window
    {
        private string _currentUserLogin;

        public UserBookingsWindow(string currentUserLogin)
        {
            try
            {
                this.Icon = new System.Windows.Media.Imaging.BitmapImage(
                    new Uri("pack://application:,,,/photo/icon_cs.png")
                );
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Ошибка иконки: " + ex.Message);
                MessageBox.Show("Не удалось загрузить иконку. Проверьте путь!\n" + ex.Message);
            }
            InitializeComponent();
            _currentUserLogin = currentUserLogin;
            LoadBookings();
        }

        private void LoadBookings()
        {
            List<Booking> list = new();

            using var conn = DatabaseService.GetConnection();
            conn.Open();

            // фильтруем по логину, а не по имени
            var cmd = new SqliteCommand(
                "SELECT * FROM Bookings WHERE ClientLogin=@login ORDER BY Date DESC",
                conn);

            cmd.Parameters.AddWithValue("@login", _currentUserLogin);

            var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                list.Add(new Booking
                {
                    Id = reader.GetInt32(0),
                    StudioId = reader.GetInt32(1),
                    StudioName = reader.GetString(2),
                    ClientName = reader.GetString(3),
                    ClientPhone = reader.GetString(5),
                    Wishes = reader.GetString(6),
                    Date = reader.GetString(7),
                    Time = reader.GetString(8),
                    Hours = reader.GetInt32(9),
                    TotalPrice = reader.GetDouble(10)
                });
            }

            BookingsList.ItemsSource = list;
        }
    }
}
