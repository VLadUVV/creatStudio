using System.Windows;
using creatStudio.service;

namespace creatStudio
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            SQLitePCL.Batteries.Init();

            base.OnStartup(e);
            DatabaseService.Initialize();

        }
    }
}