using creatStudio.models;
using creatStudio.service;
using Microsoft.Data.Sqlite;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace creatStudio.screen
{
    public partial class AdminBookingsWindow : Window
    {
        public AdminBookingsWindow()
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
            LoadBookings();
        }

        private void LoadBookings()
        {
            List<Booking> list = new();

            using var conn = DatabaseService.GetConnection();
            conn.Open();

            var cmd = new SqliteCommand(
                "SELECT * FROM Bookings ORDER BY Date DESC",
                conn);

            var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                list.Add(new Booking
                {
                    Id = reader.GetInt32(0),
                    StudioId = reader.GetInt32(1),
                    StudioName = reader.GetString(2),
                    ClientName = reader.GetString(3),
                    ClientLogin = reader.GetString(4),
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

        private void DeleteClick(object sender, RoutedEventArgs e)
        {
            int id = (int)((Button)sender).Tag;

            if (MessageBox.Show("Удалить бронь?", "Подтверждение",
                MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                return;

            using var conn = DatabaseService.GetConnection();
            conn.Open();

            var cmd = new SqliteCommand(
                "DELETE FROM Bookings WHERE Id=@id",
                conn);

            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();

            LoadBookings();
        }
    }
}
