using creatStudio.models;
using creatStudio.service;
using Microsoft.Data.Sqlite;
using Microsoft.Win32;
using System;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;
using System.IO;

namespace creatStudio.screen
{
    public partial class StudioWindow : Window
    {
        private Studio _studio;
        private const string ApiKey = "53d8ba30-7fc4-4121-a704-a1d1f0639e12";

        public StudioWindow(Studio s = null)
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
            _studio = s;
            if (_studio != null)
            {
                NameBox.Text = _studio.Name;
                DescBox.Text = _studio.Description;
                PriceBox.Text = _studio.PricePerHour.ToString();
                PhotoPathBox.Text = _studio.PhotoPath;
                foreach (ComboBoxItem item in TypeBox.Items)
                {
                    if (item.Content.ToString() == _studio.Type) { TypeBox.SelectedItem = item; break; }
                }
            }
        }

        private void SelectPhotoClick(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "Изображения|*.jpg;*.jpeg;*.png;*.webp";
            dlg.Multiselect = true; // РАЗРЕШАЕМ ВЫБОР НЕСКОЛЬКИХ ФАЙЛОВ

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    string destDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images");
                    if (!Directory.Exists(destDir)) Directory.CreateDirectory(destDir);

                    List<string> savedPaths = new List<string>();

                    // Проходимся по всем выбранным файлам
                    foreach (string file in dlg.FileNames)
                    {
                        string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file);
                        string destPath = Path.Combine(destDir, fileName);
                        File.Copy(file, destPath, true);
                        savedPaths.Add(destPath);
                    }

                    // Сохраняем пути через точку с запятой
                    PhotoPathBox.Text = string.Join(";", savedPaths);
                }
                catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
            }
        }

        private async void SaveClick(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text) || string.IsNullOrWhiteSpace(PriceBox.Text)) return;
            string address = AddressBox.Text;
            double lat = _studio?.Latitude ?? 59.9386;
            double lon = _studio?.Longitude ?? 30.3141;

            if (!string.IsNullOrWhiteSpace(address))
            {
                this.IsEnabled = false;
                var result = await GetCoordsFromAddress(address);
                this.IsEnabled = true;
                if (result != null) { lat = result.Value.lat; lon = result.Value.lon; }
            }
            SaveToDb(lat, lon);
            DialogResult = true;
        }

        private async Task<(double lat, double lon)?> GetCoordsFromAddress(string address)
        {
            try
            {
                using (HttpClient client = new HttpClient())
                {
                    // Nominatim ОБЯЗАТЕЛЬНО требует User-Agent. Укажи название своего проекта.
                    client.DefaultRequestHeaders.Add("User-Agent", "CreativeStudioApp/1.0");

                    string cleanAddress = address.Trim();
                    // Формируем запрос: добавляем город, если его нет
                    string fullQuery = cleanAddress.ToLower().Contains("санкт-петербург") || cleanAddress.ToLower().Contains("спб")
                        ? cleanAddress
                        : "Санкт-Петербург, " + cleanAddress;

                    // URL для OpenStreetMap Nominatim (формат JSON)
                    string url = $"https://nominatim.openstreetmap.org/search?q={Uri.EscapeDataString(fullQuery)}&format=json&limit=1";

                    var response = await client.GetAsync(url);
                    if (!response.IsSuccessStatusCode) return null;

                    var jsonString = await response.Content.ReadAsStringAsync();

                    // Парсим JSON вручную или через библиотеку. Для простоты используем поиск строк:
                    if (jsonString.Contains("\"lat\":\"") && jsonString.Contains("\"lon\":\""))
                    {
                        // Извлекаем широту
                        int latStart = jsonString.IndexOf("\"lat\":\"") + 7;
                        int latEnd = jsonString.IndexOf("\"", latStart);
                        string latStr = jsonString.Substring(latStart, latEnd - latStart);

                        // Извлекаем долготу
                        int lonStart = jsonString.IndexOf("\"lon\":\"") + 7;
                        int lonEnd = jsonString.IndexOf("\"", lonStart);
                        string lonStr = jsonString.Substring(lonStart, lonEnd - lonStart);

                        double lat = double.Parse(latStr, CultureInfo.InvariantCulture);
                        double lon = double.Parse(lonStr, CultureInfo.InvariantCulture);

                        return (lat, lon);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("OSM Error: " + ex.Message);
            }
            return null;
        }

        private void SaveToDb(double lat, double lon)
        {
            using (var conn = DatabaseService.GetConnection())
            {
                conn.Open();
                string sql = _studio == null
                    ? "INSERT INTO Studios (Name, Type, Description, PricePerHour, PhotoPath, Latitude, Longitude) VALUES (@n, @t, @d, @p, @photo, @lat, @lon)"
                    : "UPDATE Studios SET Name=@n, Type=@t, Description=@d, PricePerHour=@p, PhotoPath=@photo, Latitude=@lat, Longitude=@lon WHERE Id=@id";
                var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@n", NameBox.Text);
                cmd.Parameters.AddWithValue("@t", (TypeBox.SelectedItem as ComboBoxItem)?.Content.ToString());
                cmd.Parameters.AddWithValue("@d", DescBox.Text ?? "");
                cmd.Parameters.AddWithValue("@p", double.Parse(PriceBox.Text, CultureInfo.InvariantCulture));
                cmd.Parameters.AddWithValue("@photo", PhotoPathBox.Text ?? "");
                cmd.Parameters.AddWithValue("@lat", lat);
                cmd.Parameters.AddWithValue("@lon", lon);
                if (_studio != null) cmd.Parameters.AddWithValue("@id", _studio.Id);
                cmd.ExecuteNonQuery();
            }
        }
    }
}