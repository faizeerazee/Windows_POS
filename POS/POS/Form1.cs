using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using POS.Models;
using POS.DataAccess;

namespace POS
{
    public partial class Form1 : Form
    {
        private List<Table> tables;
        private List<MenuItem> menuItems;
        private List<OrderItem> currentOrder;
        private Table selectedTable;
        private ThermalPrinter thermalPrinter;
        private RestaurantDataAccess dataAccess;
        private string databasePath;
        private OrderItem selectedOrderItem;
        private string selectedCategory; // To track selected category

        public Form1()
        {
            InitializeComponent();
            // Set the database path to the application directory
            databasePath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.ExecutablePath), "RestaurantDB.sqlite");
            dataAccess = new RestaurantDataAccess(databasePath);

            // Initialize the database
            dataAccess.InitializeDatabase();

            InitializeData();
            // Initialize thermal printer (you would replace "POS-80" with your actual printer name)
            thermalPrinter = new ThermalPrinter("POS-80");

            // Initially disable the quantity buttons
            buttonIncreaseQty.Enabled = false;
            buttonDecreaseQty.Enabled = false;
        }

        private void InitializeData()
        {
            // Load data from database
            tables = dataAccess.GetAllTables();
            menuItems = dataAccess.GetAllMenuItems();

            currentOrder = new List<OrderItem>();

            // Display tables
            DisplayTables();

            // Display categories
            DisplayCategories();
        }

        private void DisplayTables()
        {
            flowLayoutPanelTables.Controls.Clear();
            foreach (var table in tables)
            {
                Button tableButton = new Button
                {
                    Text = table.Name + "\n" + (table.IsOccupied ? "Occupied" : "Available"),
                    Size = new Size(100, 60),
                    Tag = table,
                    BackColor = table.IsOccupied ? Color.LightCoral : Color.LightGreen
                };
                tableButton.Click += TableButton_Click;
                flowLayoutPanelTables.Controls.Add(tableButton);
            }
        }

        private void DisplayCategories()
        {
            // Get categories from database
            var categories = dataAccess.GetCategories();

            // Add "All" category
            categories.Insert(0, "All");

            // Create category buttons
            flowLayoutPanelCategories.Controls.Clear();
            foreach (var category in categories)
            {
                Button categoryButton = new Button
                {
                    Text = category,
                    Size = new Size(100, 30),
                    Tag = category,
                    BackColor = Color.LightBlue
                };
                categoryButton.Click += CategoryButton_Click;
                flowLayoutPanelCategories.Controls.Add(categoryButton);
            }

            // Select "All" by default
            selectedCategory = "All";

            // Highlight the "All" button
            if (flowLayoutPanelCategories.Controls.Count > 0)
            {
                ((Button)flowLayoutPanelCategories.Controls[0]).BackColor = Color.Yellow;
            }
        }

        private void CategoryButton_Click(object sender, EventArgs e)
        {
            Button button = sender as Button;
            selectedCategory = button.Tag as string;

            // Highlight selected category
            foreach (Button btn in flowLayoutPanelCategories.Controls)
            {
                btn.BackColor = (btn.Tag as string) == selectedCategory ? Color.Yellow : Color.LightBlue;
            }

            // Display menu items for selected category
            DisplayMenuItems();
        }

        private void DisplayMenuItems()
        {
            flowLayoutPanelMenu.Controls.Clear();

            // Filter menu items by category
            IEnumerable<MenuItem> filteredItems;
            if (selectedCategory == "All")
            {
                filteredItems = menuItems;
            }
            else
            {
                filteredItems = menuItems.Where(m => m.Category == selectedCategory);
            }

            foreach (var item in filteredItems)
            {
                Button menuItemButton = new Button
                {
                    Text = $"{item.Name}\n${item.Price}",
                    Size = new Size(120, 60),
                    Tag = item
                };
                menuItemButton.Click += MenuItemButton_Click;
                flowLayoutPanelMenu.Controls.Add(menuItemButton);
            }
        }

        private void TableButton_Click(object sender, EventArgs e)
        {
            Button button = sender as Button;
            selectedTable = button.Tag as Table;

            // Highlight selected table
            foreach (Button btn in flowLayoutPanelTables.Controls)
            {
                btn.BackColor = (btn.Tag as Table).IsOccupied ? Color.LightCoral : Color.LightGreen;
            }
            button.BackColor = Color.Yellow;

            // Load existing order for this table if any
            LoadOrderForTable(selectedTable);
        }

        private void MenuItemButton_Click(object sender, EventArgs e)
        {
            if (selectedTable == null)
            {
                MessageBox.Show("Please select a table first.");
                return;
            }

            Button button = sender as Button;
            MenuItem menuItem = button.Tag as MenuItem;

            // Add to current order
            var existingItem = currentOrder.FirstOrDefault(i => i.MenuItemId == menuItem.Id);
            if (existingItem != null)
            {
                existingItem.Quantity++;
            }
            else
            {
                currentOrder.Add(new OrderItem
                {
                    MenuItemId = menuItem.Id,
                    Quantity = 1,
                    Price = menuItem.Price,
                    MenuItem = menuItem
                });
            }

            // Update order display
            DisplayOrder();
        }

        private void LoadOrderForTable(Table table)
        {
            // In a real application, this would load from database
            // For now, we'll just clear the current order
            currentOrder.Clear();
            DisplayOrder();
        }

        private void DisplayOrder()
        {
            listViewOrder.Items.Clear();
            decimal total = 0;

            foreach (var orderItem in currentOrder)
            {
                var subtotal = orderItem.Price * orderItem.Quantity;
                total += subtotal;

                var listItem = new ListViewItem(orderItem.MenuItem.Name);
                listItem.SubItems.Add(orderItem.Quantity.ToString());
                listItem.SubItems.Add(orderItem.Price.ToString("C"));
                listItem.SubItems.Add(subtotal.ToString("C"));
                listViewOrder.Items.Add(listItem);
            }

            labelTotal.Text = $"Total: {total.ToString("C")}";

            // Enable quantity buttons only if there are items in the order
            buttonIncreaseQty.Enabled = currentOrder.Count > 0;
            buttonDecreaseQty.Enabled = currentOrder.Count > 0;

            // Clear selection
            selectedOrderItem = null;
        }

        // Event handler for when an item is selected in the order list
        private void listViewOrder_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listViewOrder.SelectedItems.Count > 0)
            {
                // Find the corresponding order item
                string itemName = listViewOrder.SelectedItems[0].Text;
                selectedOrderItem = currentOrder.FirstOrDefault(i => i.MenuItem.Name == itemName);

                // Enable buttons when an item is selected
                buttonIncreaseQty.Enabled = selectedOrderItem != null;
                buttonDecreaseQty.Enabled = selectedOrderItem != null;
            }
            else
            {
                selectedOrderItem = null;
                // Enable buttons only if there are items in the order
                buttonIncreaseQty.Enabled = currentOrder.Count > 0;
                buttonDecreaseQty.Enabled = currentOrder.Count > 0;
            }
        }

        // Button click handlers for quantity adjustment
        private void buttonIncreaseQty_Click(object sender, EventArgs e)
        {
            if (selectedOrderItem != null)
            {
                IncreaseQuantity(selectedOrderItem);
            }
            else
            {
                MessageBox.Show("Please select an item from the order list first.");
            }
        }

        private void buttonDecreaseQty_Click(object sender, EventArgs e)
        {
            if (selectedOrderItem != null)
            {
                DecreaseQuantity(selectedOrderItem);
            }
            else
            {
                MessageBox.Show("Please select an item from the order list first.");
            }
        }

        // New method to increase quantity of an item
        private void IncreaseQuantity(OrderItem item)
        {
            item.Quantity++;
            DisplayOrder();
        }

        // New method to decrease quantity of an item
        private void DecreaseQuantity(OrderItem item)
        {
            if (item.Quantity > 1)
            {
                item.Quantity--;
            }
            else
            {
                currentOrder.Remove(item);
            }
            DisplayOrder();
        }

        private void buttonPrintBill_Click(object sender, EventArgs e)
        {
            if (selectedTable == null || currentOrder.Count == 0)
            {
                MessageBox.Show("Please select a table and add items to the order.");
                return;
            }

            // Calculate total
            decimal total = 0;
            foreach (var item in currentOrder)
            {
                total += item.Price * item.Quantity;
            }

            // Save order to database
            int orderId = dataAccess.CreateOrder(selectedTable.Id, total, currentOrder);

            // Mark table as occupied
            selectedTable.IsOccupied = true;
            dataAccess.UpdateTableOccupancy(selectedTable.Id, true);

            // Refresh tables display
            tables = dataAccess.GetAllTables();
            DisplayTables();

            // Print bill
            PrintBill(orderId);

            // Clear current order
            currentOrder.Clear();
            DisplayOrder();

            MessageBox.Show("Bill printed successfully!");
        }

        private void PrintBill(int orderId)
        {
            try
            {
                // Generate formatted bill content
                string header = "======= ASAD HOTEL =======";
                string tableInfo = selectedTable.Name;
                DateTime dateTime = DateTime.Now;

                // Prepare items for printing
                List<string> itemsList = new List<string>();
                decimal total = 0;

                foreach (var orderItem in currentOrder)
                {
                    var subtotal = orderItem.Price * orderItem.Quantity;
                    total += subtotal;
                    itemsList.Add($"{orderItem.MenuItem.Name}");
                    itemsList.Add($"  {orderItem.Quantity} x ${orderItem.Price} = ${subtotal}");
                }

                // Print using thermal printer
                thermalPrinter.PrintFormattedBill(header, tableInfo, dateTime, itemsList.ToArray(), total);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error printing bill: {ex.Message}");
            }
        }

        private void buttonClearOrder_Click(object sender, EventArgs e)
        {
            currentOrder.Clear();
            DisplayOrder();
        }

        // New method to open dashboard
        private void openDashboardToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var dashboardForm = new DashboardForm();
            dashboardForm.Show();
        }
    }
}