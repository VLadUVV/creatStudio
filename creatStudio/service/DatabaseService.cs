using Microsoft.Data.Sqlite;
using System.IO;
using System;

namespace creatStudio.service
{
    public static class DatabaseService
    {
        private static string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "studio.db");
        private static string connectionString = $"Data Source={dbPath}";

        public static void Initialize()
        {
            SQLitePCL.Batteries.Init();
            using (var db = new SqliteConnection(connectionString))
            {
                db.Open();

                string tableCommand = @"
                CREATE TABLE IF NOT EXISTS Users (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Username TEXT UNIQUE,
                    PasswordHash TEXT,
                    Role TEXT
                );

                CREATE TABLE IF NOT EXISTS Studios (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT,
                    Type TEXT,
                    Description TEXT,
                    PricePerHour REAL,
                    PhotoPath TEXT,
                    Latitude REAL,
                    Longitude REAL
                );

                CREATE TABLE IF NOT EXISTS Bookings (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    StudioId INTEGER,
                    StudioName TEXT,
                    ClientName TEXT,
                    ClientLogin TEXT, 
                    ClientPhone TEXT,
                    Wishes TEXT,
                    Date TEXT,
                    Time TEXT,
                    Hours INTEGER,
                    TotalPrice REAL
                );";

                new SqliteCommand(tableCommand, db).ExecuteNonQuery();
            }
        }

        public static SqliteConnection GetConnection()
            => new SqliteConnection(connectionString);
    }
}
