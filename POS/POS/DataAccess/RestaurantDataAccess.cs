using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using POS.Models;

namespace POS.DataAccess
{
    public class RestaurantDataAccess
    {
        private string connectionString;

        public RestaurantDataAccess(string dbPath)
        {
            connectionString = $"Data Source={dbPath};Version=3;";
        }

        public List<Table> GetAllTables()
        {
            var tables = new List<Table>();
            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.Open();
                var command = new SQLiteCommand("SELECT Id, Name, IsOccupied FROM Tables ORDER BY Id", connection);
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        tables.Add(new Table
                        {
                            Id = reader["Id"] != DBNull.Value ? Convert.ToInt32(reader["Id"]) : 0,
                            Name = reader["Name"] != DBNull.Value ? reader["Name"].ToString() : string.Empty,
                            IsOccupied = reader["IsOccupied"] != DBNull.Value && Convert.ToInt32(reader["IsOccupied"]) == 1
                        });
                    }
                }
            }
            return tables;
        }

        public List<MenuItem> GetAllMenuItems()
        {
            var menuItems = new List<MenuItem>();
            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.Open();
                var command = new SQLiteCommand("SELECT Id, Name, Price, Category FROM MenuItems ORDER BY Category, Name", connection);
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        menuItems.Add(new MenuItem
                        {
                            Id = reader["Id"] != DBNull.Value ? Convert.ToInt32(reader["Id"]) : 0,
                            Name = reader["Name"] != DBNull.Value ? reader["Name"].ToString() : string.Empty,
                            Price = reader["Price"] != DBNull.Value ? Convert.ToDecimal(reader["Price"]) : 0m,
                            Category = reader["Category"] != DBNull.Value ? reader["Category"].ToString() : string.Empty
                        });
                    }
                }
            }
            return menuItems;
        }

        // New method to get distinct categories from the database
        public List<string> GetCategories()
        {
            var categories = new List<string>();
            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.Open();
                var command = new SQLiteCommand("SELECT DISTINCT Category FROM MenuItems ORDER BY Category", connection);
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        categories.Add(reader["Category"] != DBNull.Value ? reader["Category"].ToString() : string.Empty);

                    }
                }
            }
            return categories;
        }

        public void UpdateTableOccupancy(int tableId, bool isOccupied)
        {
            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.Open();
                var command = new SQLiteCommand("UPDATE Tables SET IsOccupied = @IsOccupied WHERE Id = @Id", connection);
                command.Parameters.AddWithValue("@IsOccupied", isOccupied);
                command.Parameters.AddWithValue("@Id", tableId);
                command.ExecuteNonQuery();
            }
        }

        public int CreateOrder(int tableId, decimal totalAmount, List<OrderItem> orderItems)
        {
            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // Create the order
                        var command = new SQLiteCommand("INSERT INTO Orders (TableId, OrderDate, TotalAmount) VALUES (@TableId, @OrderDate, @TotalAmount); SELECT last_insert_rowid();", connection, transaction);
                        command.Parameters.AddWithValue("@TableId", tableId);
                        command.Parameters.AddWithValue("@OrderDate", DateTime.Now);
                        command.Parameters.AddWithValue("@TotalAmount", totalAmount);
                        var orderId = Convert.ToInt32(command.ExecuteScalar());

                        // Create order items
                        foreach (var item in orderItems)
                        {
                            var itemCommand = new SQLiteCommand("INSERT INTO OrderItems (OrderId, MenuItemId, Quantity, Price) VALUES (@OrderId, @MenuItemId, @Quantity, @Price)", connection, transaction);
                            itemCommand.Parameters.AddWithValue("@OrderId", orderId);
                            itemCommand.Parameters.AddWithValue("@MenuItemId", item.MenuItemId);
                            itemCommand.Parameters.AddWithValue("@Quantity", item.Quantity);
                            itemCommand.Parameters.AddWithValue("@Price", item.Price);
                            itemCommand.ExecuteNonQuery();
                        }

                        transaction.Commit();
                        return orderId;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public List<OrderItem> GetOrderItems(int orderId)
        {
            var orderItems = new List<OrderItem>();
            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.Open();
                var command = new SQLiteCommand(@"
                    SELECT oi.Id, oi.OrderId, oi.MenuItemId, oi.Quantity, oi.Price, mi.Name AS MenuItemName
                    FROM OrderItems oi
                    INNER JOIN MenuItems mi ON oi.MenuItemId = mi.Id
                    WHERE oi.OrderId = @OrderId
                    ORDER BY oi.Id", connection);
                command.Parameters.AddWithValue("@OrderId", orderId);
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        orderItems.Add(new OrderItem
                        {
                            Id = reader.GetInt32("Id"),
                            OrderId = reader.GetInt32("OrderId"),
                            MenuItemId = reader.GetInt32("MenuItemId"),
                            Quantity = reader.GetInt32("Quantity"),
                            Price = reader.GetDecimal("Price"),
                            MenuItem = new MenuItem
                            {
                                Id = reader.GetInt32("MenuItemId"),
                                Name = reader.GetString("MenuItemName")
                            }
                        });
                    }
                }
            }
            return orderItems;
        }

        public void InitializeDatabase()
        {
            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.Open();

                // Create Tables table
                var createTablesTable = new SQLiteCommand(@"
                    CREATE TABLE IF NOT EXISTS Tables (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT NOT NULL,
                        IsOccupied BOOLEAN NOT NULL DEFAULT 0
                    )", connection);
                createTablesTable.ExecuteNonQuery();

                // Create MenuItems table with Category column
                var createMenuItemsTable = new SQLiteCommand(@"
                    CREATE TABLE IF NOT EXISTS MenuItems (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT NOT NULL,
                        Price DECIMAL NOT NULL,
                        Category TEXT NOT NULL DEFAULT 'Main Course'
                    )", connection);
                createMenuItemsTable.ExecuteNonQuery();

                // Create Orders table
                var createOrdersTable = new SQLiteCommand(@"
                    CREATE TABLE IF NOT EXISTS Orders (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        TableId INTEGER NOT NULL,
                        OrderDate DATETIME NOT NULL,
                        TotalAmount DECIMAL NOT NULL
                    )", connection);
                createOrdersTable.ExecuteNonQuery();

                // Create OrderItems table
                var createOrderItemsTable = new SQLiteCommand(@"
                    CREATE TABLE IF NOT EXISTS OrderItems (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        OrderId INTEGER NOT NULL,
                        MenuItemId INTEGER NOT NULL,
                        Quantity INTEGER NOT NULL,
                        Price DECIMAL NOT NULL
                    )", connection);
                createOrderItemsTable.ExecuteNonQuery();

                // Seed tables if empty
                var tableCount = new SQLiteCommand("SELECT COUNT(*) FROM Tables", connection).ExecuteScalar();
                if (Convert.ToInt32(tableCount) == 0)
                {
                    for (int i = 1; i <= 10; i++)
                    {
                        var insertTable = new SQLiteCommand("INSERT INTO Tables (Name, IsOccupied) VALUES (@Name, @IsOccupied)", connection);
                        insertTable.Parameters.AddWithValue("@Name", $"Table {i}");
                        insertTable.Parameters.AddWithValue("@IsOccupied", false);
                        insertTable.ExecuteNonQuery();
                    }
                }

                // Seed menu items if empty
                var menuItemCount = new SQLiteCommand("SELECT COUNT(*) FROM MenuItems", connection).ExecuteScalar();
                if (Convert.ToInt32(menuItemCount) == 0)
                {
                    var menuItems = new[]
                    {
                        new { Name = "Spring Rolls", Price = 4.99m, Category = "Starter" },
                        new { Name = "Garlic Bread", Price = 3.99m, Category = "Starter" },
                        new { Name = "Chicken Wings", Price = 6.99m, Category = "Starter" },
                        new { Name = "Grilled Salmon", Price = 12.99m, Category = "Main Course" },
                        new { Name = "Beef Steak", Price = 15.99m, Category = "Main Course" },
                        new { Name = "Chicken Parmesan", Price = 11.99m, Category = "Main Course" },
                        new { Name = "Vegetable Curry", Price = 9.99m, Category = "Main Course" },
                        new { Name = "Spaghetti Bolognese", Price = 8.99m, Category = "Rice/Noodles" },
                        new { Name = "Fried Rice", Price = 7.99m, Category = "Rice/Noodles" },
                        new { Name = "Chicken Noodles", Price = 8.49m, Category = "Rice/Noodles" },
                        new { Name = "Chocolate Cake", Price = 5.99m, Category = "Dessert" },
                        new { Name = "Ice Cream", Price = 3.99m, Category = "Dessert" },
                        new { Name = "Fruit Salad", Price = 4.49m, Category = "Dessert" },
                        new { Name = "Soft Drink", Price = 1.99m, Category = "Beverage" },
                        new { Name = "Coffee", Price = 2.49m, Category = "Beverage" },
                        new { Name = "Tea", Price = 1.99m, Category = "Beverage" }
                    };

                    foreach (var item in menuItems)
                    {
                        var insertMenuItem = new SQLiteCommand("INSERT INTO MenuItems (Name, Price, Category) VALUES (@Name, @Price, @Category)", connection);
                        insertMenuItem.Parameters.AddWithValue("@Name", item.Name);
                        insertMenuItem.Parameters.AddWithValue("@Price", item.Price);
                        insertMenuItem.Parameters.AddWithValue("@Category", item.Category);
                        insertMenuItem.ExecuteNonQuery();
                    }
                }
            }
        }
    }
}