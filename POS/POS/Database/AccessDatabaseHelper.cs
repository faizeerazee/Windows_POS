using System;
using System.Data;
using System.Data.SQLite;
using System.IO;

namespace POS.Database
{
    public class AccessDatabaseHelper
    {
        private string connectionString;
        private string dbPath;

        public AccessDatabaseHelper(string dbPath)
        {
            this.dbPath = dbPath;
            connectionString = $"Data Source={dbPath};Version=3;";

            if (!File.Exists(dbPath))
            {
                SQLiteConnection.CreateFile(dbPath);
            }
        }

        public DataTable ExecuteQuery(string query, SQLiteParameter[] parameters = null)
        {
            using (SQLiteConnection connection = new SQLiteConnection(connectionString))
            {
                using (SQLiteCommand command = new SQLiteCommand(query, connection))
                {
                    if (parameters != null)
                    {
                        command.Parameters.AddRange(parameters);
                    }

                    connection.Open();
                    DataTable dataTable = new DataTable();
                    using (SQLiteDataAdapter adapter = new SQLiteDataAdapter(command))
                    {
                        adapter.Fill(dataTable);
                    }
                    return dataTable;
                }
            }
        }

        public int ExecuteNonQuery(string query, SQLiteParameter[] parameters = null)
        {
            using (SQLiteConnection connection = new SQLiteConnection(connectionString))
            {
                using (SQLiteCommand command = new SQLiteCommand(query, connection))
                {
                    if (parameters != null)
                    {
                        command.Parameters.AddRange(parameters);
                    }

                    connection.Open();
                    return command.ExecuteNonQuery();
                }
            }
        }

        public object ExecuteScalar(string query, SQLiteParameter[] parameters = null)
        {
            using (SQLiteConnection connection = new SQLiteConnection(connectionString))
            {
                using (SQLiteCommand command = new SQLiteCommand(query, connection))
                {
                    if (parameters != null)
                    {
                        command.Parameters.AddRange(parameters);
                    }

                    connection.Open();
                    return command.ExecuteScalar();
                }
            }
        }

        public void InitializeDatabase()
        {
            try
            {
                ExecuteNonQuery(@"CREATE TABLE IF NOT EXISTS Tables (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    IsOccupied INTEGER
                );");

                ExecuteNonQuery(@"CREATE TABLE IF NOT EXISTS MenuItems (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Price REAL NOT NULL
                );");

                ExecuteNonQuery(@"CREATE TABLE IF NOT EXISTS Orders (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    TableId INTEGER NOT NULL,
                    OrderDate TEXT NOT NULL,
                    TotalAmount REAL NOT NULL
                );");

                ExecuteNonQuery(@"CREATE TABLE IF NOT EXISTS OrderItems (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    OrderId INTEGER NOT NULL,
                    MenuItemId INTEGER NOT NULL,
                    Quantity INTEGER NOT NULL,
                    Price REAL NOT NULL
                );");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Database initialization warning: {ex.Message}");
            }

            SeedData();
        }

        private void SeedData()
        {
            try
            {
                var tableCount = ExecuteScalar("SELECT COUNT(*) FROM Tables");
                if (tableCount == null || Convert.ToInt32(tableCount) == 0)
                {
                    for (int i = 1; i <= 10; i++)
                    {
                        ExecuteNonQuery("INSERT INTO Tables (Name, IsOccupied) VALUES (@Name, @IsOccupied)",
                            new SQLiteParameter[]
                            {
                                new SQLiteParameter("@Name", $"Table {i}"),
                                new SQLiteParameter("@IsOccupied", 0)
                            });
                    }
                }

                var menuItemCount = ExecuteScalar("SELECT COUNT(*) FROM MenuItems");
                if (menuItemCount == null || Convert.ToInt32(menuItemCount) == 0)
                {
                    var menuItems = new[]
                    {
                        new { Name = "Burger", Price = 5.99m },
                        new { Name = "Pizza", Price = 8.99m },
                        new { Name = "Pasta", Price = 7.49m },
                        new { Name = "Salad", Price = 4.99m },
                        new { Name = "Sandwich", Price = 6.49m },
                        new { Name = "Fries", Price = 2.99m },
                        new { Name = "Soft Drink", Price = 1.99m },
                        new { Name = "Coffee", Price = 2.49m }
                    };

                    foreach (var item in menuItems)
                    {
                        ExecuteNonQuery("INSERT INTO MenuItems (Name, Price) VALUES (@Name, @Price)",
                            new SQLiteParameter[]
                            {
                                new SQLiteParameter("@Name", item.Name),
                                new SQLiteParameter("@Price", item.Price)
                            });
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Seeding data warning: {ex.Message}");
            }
        }
    }
}
