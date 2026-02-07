using QueryGetter.Models;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace QueryGetter
{
    public partial class ConnectionManagerDialog : Window
    {
        public ObservableCollection<ConnectionItem> Connections { get; private set; }

        public ConnectionManagerDialog(ObservableCollection<ConnectionItem> existingConnections)
        {
            InitializeComponent();
            
            // Create a deep copy to avoid modifying the original collection
            Connections = new ObservableCollection<ConnectionItem>(
                existingConnections.Select(c => new ConnectionItem
                {
                    Name = c.Name,
                    ConnectionString = c.ConnectionString
                })
            );
            
            ConnectionsDataGrid.ItemsSource = Connections;
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            // Validate that all connections have names
            foreach (var conn in Connections)
            {
                if (string.IsNullOrWhiteSpace(conn.Name))
                {
                    MessageBox.Show("Please provide a name for all connections.", "Validation Error", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}

