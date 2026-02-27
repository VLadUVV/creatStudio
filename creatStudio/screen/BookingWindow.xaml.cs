using creatStudio.models;
using creatStudio.service;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace creatStudio.screen
{
    public partial class BookingWindow : Window
    {
        private Studio _studio;
        private string _currentUserLogin;

        public BookingWindow(Studio studio, string currentUserLogin)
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
            _studio = studio;
            _currentUserLogin = currentUserLogin;
        }

        private void DateChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadBusyTimes();
        }

        private void LoadBusyTimes()
        {
            if (DatePick.SelectedDate == null) return;

            string date = DatePick.SelectedDate.Value.ToString("dd.MM.yyyy");

            using var conn = DatabaseService.GetConnection();
            conn.Open();

            var cmd = new SqliteCommand(
                "SELECT Time, Hours FROM Bookings WHERE StudioId=@id AND Date=@date",
                conn);

            cmd.Parameters.AddWithValue("@id", _studio.Id);
            cmd.Parameters.AddWithValue("@date", date);

            var reader = cmd.ExecuteReader();
            List<string> busySlots = new();

            while (reader.Read())
            {
                string time = reader.GetString(0);
                int hours = reader.GetInt32(1);
                busySlots.Add($"{time} ({hours}ч)");
            }

            BusyText.Text = busySlots.Count == 0
                ? "Свободно весь день"
                : "Занято: " + string.Join(", ", busySlots);
        }

        private bool IsTimeBusy(string date, string selectedTime, int selectedHours)
        {
            using var conn = DatabaseService.GetConnection();
            conn.Open();

            var cmd = new SqliteCommand(
                "SELECT Time, Hours FROM Bookings WHERE StudioId=@sid AND Date=@date",
                conn);
            cmd.Parameters.AddWithValue("@sid", _studio.Id);
            cmd.Parameters.AddWithValue("@date", date);

            var reader = cmd.ExecuteReader();

            int selHour = int.Parse(selectedTime.Split(':')[0]);
            int selEnd = selHour + selectedHours;

            while (reader.Read())
            {
                string bookedTime = reader.GetString(0);
                int bookedHours = reader.GetInt32(1);
                int start = int.Parse(bookedTime.Split(':')[0]);
                int end = start + bookedHours;

                // Проверяем пересечение интервалов
                if (selHour < end && selEnd > start)
                    return true;
            }

            return false;
        }

        private void ConfirmClick(object sender, RoutedEventArgs e)
        {
            if (DatePick.SelectedDate == null ||
                TimeBox.SelectedItem == null ||
                HoursBox.SelectedItem == null ||
                string.IsNullOrWhiteSpace(NameBox.Text))
            {
                MessageBox.Show("Заполни дату, время, часы и имя");
                return;
            }

            string date = DatePick.SelectedDate.Value.ToString("dd.MM.yyyy");
            string time = (TimeBox.SelectedItem as ComboBoxItem).Content.ToString();
            int hours = int.Parse((HoursBox.SelectedItem as ComboBoxItem).Content.ToString());
            double total = hours * _studio.PricePerHour;

            if (IsTimeBusy(date, time, hours))
            {
                MessageBox.Show("Выбранное время пересекается с уже занятой бронью!");
                return;
            }

            using var conn = DatabaseService.GetConnection();
            conn.Open();

            var cmd = new SqliteCommand(
                @"INSERT INTO Bookings
                (StudioId, StudioName, ClientName, ClientLogin, ClientPhone, Wishes, Date, Time, Hours, TotalPrice)
                VALUES (@sid,@sname,@name,@login,@phone,@wish,@date,@time,@hours,@total)",
                conn);

            // !!! Важно: соответствие полей и параметров
            cmd.Parameters.AddWithValue("@sid", _studio.Id);
            cmd.Parameters.AddWithValue("@sname", _studio.Name);
            cmd.Parameters.AddWithValue("@name", NameBox.Text);       // Имя для отображения
            cmd.Parameters.AddWithValue("@login", _currentUserLogin); // Логин для фильтра
            cmd.Parameters.AddWithValue("@phone", PhoneBox.Text ?? ""); // Телефон
            cmd.Parameters.AddWithValue("@wish", WishesBox.Text ?? ""); // Пожелания
            cmd.Parameters.AddWithValue("@date", date);                // Дата
            cmd.Parameters.AddWithValue("@time", time);                // Время
            cmd.Parameters.AddWithValue("@hours", hours);             // Часы
            cmd.Parameters.AddWithValue("@total", total);             // Цена

            cmd.ExecuteNonQuery();

            MessageBox.Show($"Забронировано. Цена: {total} ₽");
            DialogResult = true;
        }
    }
}
