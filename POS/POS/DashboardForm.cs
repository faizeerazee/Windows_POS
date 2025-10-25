using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using POS.DataAccess;
using POS.Models;

namespace POS
{
    public partial class DashboardForm : Form
    {
        private RestaurantDataAccess dataAccess;
        private string databasePath;

        public DashboardForm()
        {
            InitializeComponent();

            // Use SQLite file
            databasePath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.ExecutablePath), "RestaurantDB.sqlite");
            dataAccess = new RestaurantDataAccess(databasePath);

            // Initialize DB if not exists
            dataAccess.InitializeDatabase();

            LoadDashboardData();
        }

        private void LoadDashboardData()
        {
            LoadSalesSummary();
            LoadTopSellingItems();
            LoadSalesTrends();
        }

        // ------------------------------
        // Sales Summary
        // ------------------------------
        private void LoadSalesSummary()
        {
            try
            {
                var todaySales = GetSalesForPeriod(DateTime.Today, DateTime.Today.AddDays(1));
                lblTodaySales.Text = todaySales.ToString("C");

                var startOfWeek = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek);
                var endOfWeek = startOfWeek.AddDays(7);
                var weekSales = GetSalesForPeriod(startOfWeek, endOfWeek);
                lblWeekSales.Text = weekSales.ToString("C");

                var startOfMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                var endOfMonth = startOfMonth.AddMonths(1);
                var monthSales = GetSalesForPeriod(startOfMonth, endOfMonth);
                lblMonthSales.Text = monthSales.ToString("C");

                var totalSales = GetTotalSales();
                lblTotalSales.Text = totalSales.ToString("C");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading sales summary: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private decimal GetSalesForPeriod(DateTime startDate, DateTime endDate)
        {
            // Use the data access method directly instead of ExecuteQuery
            using (var connection = new System.Data.SQLite.SQLiteConnection($"Data Source={databasePath};Version=3;"))
            {
                connection.Open();
                var command = new System.Data.SQLite.SQLiteCommand("SELECT SUM(TotalAmount) AS TotalSales FROM Orders WHERE OrderDate >= @StartDate AND OrderDate < @EndDate", connection);
                command.Parameters.AddWithValue("@StartDate", startDate);
                command.Parameters.AddWithValue("@EndDate", endDate);

                var result = command.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                {
                    return Convert.ToDecimal(result);
                }
                return 0;
            }
        }

        private decimal GetTotalSales()
        {
            // Use the data access method directly instead of ExecuteQuery
            using (var connection = new System.Data.SQLite.SQLiteConnection($"Data Source={databasePath};Version=3;"))
            {
                connection.Open();
                var command = new System.Data.SQLite.SQLiteCommand("SELECT SUM(TotalAmount) AS TotalSales FROM Orders", connection);

                var result = command.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                {
                    return Convert.ToDecimal(result);
                }
                return 0;
            }
        }

        // ------------------------------
        // Top Selling Items
        // ------------------------------
        private void LoadTopSellingItems()
        {
            try
            {
                using (var connection = new System.Data.SQLite.SQLiteConnection($"Data Source={databasePath};Version=3;"))
                {
                    connection.Open();
                    var command = new System.Data.SQLite.SQLiteCommand(@"
                        SELECT m.Name, SUM(oi.Quantity) AS TotalQuantity
                        FROM OrderItems oi
                        INNER JOIN MenuItems m ON oi.MenuItemId = m.Id
                        INNER JOIN Orders o ON oi.OrderId = o.Id
                        WHERE o.OrderDate >= @StartDate
                        GROUP BY m.Name
                        ORDER BY TotalQuantity DESC
                        LIMIT 10", connection);
                    command.Parameters.AddWithValue("@StartDate", DateTime.Today.AddDays(-30));

                    using (var reader = command.ExecuteReader())
                    {
                        flowLayoutPanelTopItems.Controls.Clear();

                        var headerLabel = new Label
                        {
                            Text = "Top 10 Selling Items (Last 30 Days)",
                            Font = new Font("Microsoft Sans Serif", 10, FontStyle.Bold),
                            Dock = DockStyle.Top,
                            Height = 25
                        };
                        flowLayoutPanelTopItems.Controls.Add(headerLabel);

                        while (reader.Read())
                        {
                            var itemPanel = new Panel
                            {
                                Height = 30,
                                Dock = DockStyle.Top
                            };

                            var nameLabel = new Label
                            {
                                Text = reader["Name"].ToString(),
                                Font = new Font("Microsoft Sans Serif", 9, FontStyle.Regular),
                                Location = new Point(10, 5),
                                Size = new Size(200, 20)
                            };

                            var quantityLabel = new Label
                            {
                                Text = $"Quantity: {reader["TotalQuantity"]}",
                                Font = new Font("Microsoft Sans Serif", 9, FontStyle.Regular),
                                Location = new Point(220, 5),
                                Size = new Size(100, 20)
                            };

                            itemPanel.Controls.Add(nameLabel);
                            itemPanel.Controls.Add(quantityLabel);
                            flowLayoutPanelTopItems.Controls.Add(itemPanel);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading top selling items: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ------------------------------
        // Sales Trend (Last 7 Days)
        // ------------------------------
        private void LoadSalesTrends()
        {
            try
            {
                using (var connection = new System.Data.SQLite.SQLiteConnection($"Data Source={databasePath};Version=3;"))
                {
                    connection.Open();
                    var command = new System.Data.SQLite.SQLiteCommand(@"
                        SELECT DATE(OrderDate) AS SaleDate, SUM(TotalAmount) AS DailyTotal
                        FROM Orders
                        WHERE OrderDate >= @StartDate
                        GROUP BY DATE(OrderDate)
                        ORDER BY SaleDate", connection);
                    command.Parameters.AddWithValue("@StartDate", DateTime.Today.AddDays(-7));

                    using (var reader = command.ExecuteReader())
                    {
                        flowLayoutPanelSalesTrends.Controls.Clear();

                        var headerLabel = new Label
                        {
                            Text = "Daily Sales Trend (Last 7 Days)",
                            Font = new Font("Microsoft Sans Serif", 10, FontStyle.Bold),
                            Dock = DockStyle.Top,
                            Height = 25
                        };
                        flowLayoutPanelSalesTrends.Controls.Add(headerLabel);

                        while (reader.Read())
                        {
                            var itemPanel = new Panel
                            {
                                Height = 30,
                                Dock = DockStyle.Top
                            };

                            var dateLabel = new Label
                            {
                                Text = reader["SaleDate"].ToString(),
                                Font = new Font("Microsoft Sans Serif", 9, FontStyle.Regular),
                                Location = new Point(10, 5),
                                Size = new Size(100, 20)
                            };

                            var salesLabel = new Label
                            {
                                Text = Convert.ToDecimal(reader["DailyTotal"]).ToString("C"),
                                Font = new Font("Microsoft Sans Serif", 9, FontStyle.Regular),
                                Location = new Point(120, 5),
                                Size = new Size(100, 20)
                            };

                            itemPanel.Controls.Add(dateLabel);
                            itemPanel.Controls.Add(salesLabel);
                            flowLayoutPanelSalesTrends.Controls.Add(itemPanel);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading sales trends: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            LoadDashboardData();
        }

        private void btnDailyReport_Click(object sender, EventArgs e)
        {
            var reportForm = new SalesReportForm(ReportType.Daily);
            reportForm.Show();
        }

        private void btnMonthlyReport_Click(object sender, EventArgs e)
        {
            var reportForm = new SalesReportForm(ReportType.Monthly);
            reportForm.Show();
        }
    }

    public enum ReportType
    {
        Daily,
        Monthly
    }
}