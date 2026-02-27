using creatStudio.models;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using System;

namespace creatStudio.screen
{
    public partial class StudioDetailsWindow : Window
    {
        private Studio _studio;
        private List<string> _photos;
        private int _currentPhotoIndex = 0;
        private string _currentUserLogin;

        public StudioDetailsWindow(Studio studio, string currentUserLogin)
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

            TitleText.Text = studio.Name;
            TypeText.Text = studio.Type;
            DescText.Text = studio.Description;
            PriceText.Text = $"{studio.PricePerHour} ₽/час";

            // Разбиваем строку путей на список фото
            if (!string.IsNullOrEmpty(studio.PhotoPath))
                _photos = studio.PhotoPath.Split(';').Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
            else
                _photos = new List<string>();

            UpdatePhoto();
        }

        private void UpdatePhoto()
        {
            if (_photos.Count == 0) return;

            try
            {
                MainImage.Source = new BitmapImage(new Uri(_photos[_currentPhotoIndex]));
                PhotoCounter.Text = $"{_currentPhotoIndex + 1}/{_photos.Count}";
            }
            catch { }
        }

        private void NextPhoto_Click(object sender, RoutedEventArgs e)
        {
            if (_photos.Count == 0) return;
            _currentPhotoIndex++;
            if (_currentPhotoIndex >= _photos.Count) _currentPhotoIndex = 0;
            UpdatePhoto();
        }

        private void PrevPhoto_Click(object sender, RoutedEventArgs e)
        {
            if (_photos.Count == 0) return;
            _currentPhotoIndex--;
            if (_currentPhotoIndex < 0) _currentPhotoIndex = _photos.Count - 1;
            UpdatePhoto();
        }

        private void Book_Click(object sender, RoutedEventArgs e)
        {
            // Открываем окно бронирования
            BookingWindow bookingWin = new BookingWindow(_studio, _currentUserLogin);
            bookingWin.Owner = this;
            if (bookingWin.ShowDialog() == true)
            {
                this.Close(); // Закрываем детали после успешной брони
            }
        }
    }
}