using System.Windows;
using creatStudio.screen;

namespace creatStudio
{
    public partial class MainWindow : Window
    {
        public MainWindow()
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
            MainContainer.Children.Add(new LoginScreen());
        }
    }
}