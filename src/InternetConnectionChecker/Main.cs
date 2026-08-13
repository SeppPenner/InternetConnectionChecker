// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Main.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The main form.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace InternetConnectionChecker;

/// <summary>
/// The main form.
/// </summary>
public partial class Main : Form
{
    /// <summary>
    /// The background ping worker.
    /// </summary>
    private BackgroundWorker backgroundPing = new();

    /// <summary>
    /// The green color.
    /// </summary>
    private Bitmap green = new(1, 1);

    /// <summary>
    /// The red color.
    /// </summary>
    private Bitmap red = new(1, 1);

    /// <summary>
    /// The connection checker.
    /// </summary>
    private readonly IConnectionChecker connectionChecker = new ConnectionChecker();

    /// <summary>
    /// Initializes a new instance of the <see cref="Main"/> class.
    /// </summary>
    public Main()
    {
        this.InitializeComponent();
        this.Initialize();
    }

    /// <summary>
    /// Stops the background ping when the form is closing, so that the loop does not run into the
    /// disposed <see cref="PictureBox"/>.
    /// </summary>
    /// <param name="e">The event args.</param>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        this.backgroundPing.CancelAsync();
        base.OnFormClosing(e);
    }

    /// <summary>
    /// Initializes the data.
    /// </summary>
    private void Initialize()
    {
        this.InitializeCaptionAndImages();
        this.InitializeBackgroundPing();
    }

    /// <summary>
    /// Initializes the caption and images.
    /// </summary>
    private void InitializeCaptionAndImages()
    {
        try
        {
            this.Text = Application.ProductName + @" " + Application.ProductVersion;
            var location = Assembly.GetExecutingAssembly().Location;
            location = Directory.GetParent(location)?.FullName;
            this.red = (Bitmap)Image.FromFile(Path.Combine(location ?? string.Empty, "Red.ico"), true);
            this.green = (Bitmap)Image.FromFile(Path.Combine(location ?? string.Empty, "Green.ico"), true);
        }
        catch (Exception ex)
        {
            var text = $"{ex.Message}{Environment.NewLine}{Environment.NewLine}{ex.StackTrace}";
            MessageBox.Show(text, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Initializes the background ping.
    /// </summary>
    private void InitializeBackgroundPing()
    {
        this.backgroundPing = new BackgroundWorker { WorkerSupportsCancellation = true };
        this.backgroundPing.DoWork += this.CheckInternetConnection!;
        this.backgroundPing.RunWorkerAsync();
    }

    /// <summary>
    /// Checks the internet connection.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void CheckInternetConnection(object sender, DoWorkEventArgs e)
    {
        try
        {
            while (!this.backgroundPing.CancellationPending)
            {
                var isConnected = this.connectionChecker.IsConnected();
                this.UiThreadInvoke(
                    () => { this.pictureBoxConnected.Image = isConnected ? this.green : this.red; });
                Thread.Sleep(1000);
            }

            e.Cancel = true;
        }
        finally
        {
            // Released here and not when the form closes, because this is the only thread that ever
            // touches the checker.
            this.connectionChecker.Dispose();
        }
    }
}
