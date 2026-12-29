using System.Collections.ObjectModel;
using System.Windows;

namespace JobTracker.Desktop;

public partial class ColumnOrderWindow : Window
{
    private readonly ObservableCollection<string> _headers;

    public ColumnOrderWindow(IEnumerable<string> headers)
    {
        InitializeComponent();
        WindowFit.FitToWorkArea(this);
        _headers = new ObservableCollection<string>(headers);
        HeaderList.ItemsSource = _headers;
    }

    public List<string> GetOrderedHeaders()
    {
        return _headers.ToList();
    }

    private void MoveUp_Click(object sender, RoutedEventArgs e)
    {
        MoveSelected(-1);
    }

    private void MoveDown_Click(object sender, RoutedEventArgs e)
    {
        MoveSelected(1);
    }

    private void MoveSelected(int direction)
    {
        var index = HeaderList.SelectedIndex;
        var newIndex = index + direction;
        if (index < 0 || newIndex < 0 || newIndex >= _headers.Count)
        {
            return;
        }

        var item = _headers[index];
        _headers.RemoveAt(index);
        _headers.Insert(newIndex, item);
        HeaderList.SelectedIndex = newIndex;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
