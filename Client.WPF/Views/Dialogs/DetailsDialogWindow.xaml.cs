using System;
using System.Collections.Generic;
using System.Windows;

namespace Client.WPF.Views.Dialogs
{
    public partial class DetailsDialogWindow : Window
    {
        public class DetailRow
        {
            public string Property { get; set; }
            public string Value { get; set; }
        }

        public DetailsDialogWindow(string title, string content)
        {
            InitializeComponent();
            Title = title;
            
            var items = new List<DetailRow>();
            var lines = content?.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>();
            foreach (var line in lines)
            {
                var idx = line.IndexOf(':');
                if (idx >= 0)
                {
                    items.Add(new DetailRow 
                    { 
                        Property = line.Substring(0, idx).Trim(), 
                        Value = line.Substring(idx + 1).Trim() 
                    });
                }
                else
                {
                    items.Add(new DetailRow { Property = "-", Value = line.Trim() });
                }
            }
            DetailsDataGrid.ItemsSource = items;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Header_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                DragMove();
            }
        }
    }
}
