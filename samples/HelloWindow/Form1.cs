namespace HelloWindow;

public partial class Form1 : Form
{
    public Form1()
    {
        InitializeComponent();

        Text = "Hello Window";
        var label = new Label
        {
            Text = "Hello World",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 24, FontStyle.Bold)
        };
        Controls.Add(label);
    }
}
