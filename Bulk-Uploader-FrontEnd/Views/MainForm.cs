using Microsoft.Web.WebView2.Core;
using Newtonsoft.Json;
using Log = Serilog.Log;

namespace Bulk_Uploader_Electron
{
    public partial class MainForm : Form
    {
        private const string UiUrl = "http://localhost:8083/";
        private bool _webViewInitialized;

        public MainForm()
        {
            InitializeComponent();
            Shown += MainForm_Shown;
        }

        private async void MainForm_Shown(object? sender, EventArgs e)
        {
            if (_webViewInitialized)
            {
                return;
            }

            try
            {
                await webView21.EnsureCoreWebView2Async(null).ConfigureAwait(true);
                _webViewInitialized = true;

                webView21.CoreWebView2.WebMessageReceived += WebMessageReceived;
                webView21.CoreWebView2.NavigationCompleted += WebViewNavigationCompleted;
                webView21.CoreWebView2.ProcessFailed += (_, args) =>
                {
                    Log.Error("WebView2 process failed: {Reason} — {ExitCode}", args.ProcessFailedKind, args.ExitCode);
                };

                webView21.CoreWebView2.Navigate(UiUrl);
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "WebView2 failed to initialize");
                MessageBox.Show(
                    $"The embedded browser failed to start.\r\n\r\n{ex.Message}\r\n\r\nInstall the WebView2 Runtime if it is missing.",
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void WebViewNavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (e.IsSuccess)
            {
                Log.Information("WebView navigated to {Url}", webView21.Source);
                return;
            }

            Log.Error("WebView navigation failed for {Url}: {ErrorStatus} ({HttpStatus})", UiUrl, e.WebErrorStatus, e.HttpStatusCode);
            MessageBox.Show(
                $"Could not load the application UI at {UiUrl}\r\n\r\nError: {e.WebErrorStatus}\r\nHTTP: {e.HttpStatusCode}\r\n\r\nEnsure port 8083 is free and run from the full publish folder.",
                Text,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private void WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                string message = e.TryGetWebMessageAsString();
                Console.WriteLine(message);

                switch (message)
                {
                    case "getFolderPath":
                        try
                        {
                            System.Threading.SynchronizationContext.Current?.Post((_) =>
                            {
                                using (FolderBrowserDialog openDialog = new FolderBrowserDialog())
                                {
                                    if (openDialog.ShowDialog() == DialogResult.OK)
                                    {
                                        string selectedPath = openDialog.SelectedPath;
                                        webView21.CoreWebView2?.PostWebMessageAsJson(
                                            JsonConvert.SerializeObject(new { type = message, data = selectedPath }));
                                    }
                                }
                            }, null);
                        }
                        catch (Exception exception)
                        {
                            Log.Error(exception, "getFolderPath failed");
                        }

                        break;
                    case "getFilePath":
                        try
                        {
                            System.Threading.SynchronizationContext.Current?.Post((_) =>
                            {
                                using (OpenFileDialog openDialog = new OpenFileDialog() { FileName = "test.txt" })
                                {
                                    if (openDialog.ShowDialog() == DialogResult.OK)
                                    {
                                        string selectedPath = openDialog.FileName;
                                        webView21.CoreWebView2?.PostWebMessageAsJson(
                                            JsonConvert.SerializeObject(new { type = message, data = selectedPath }));
                                    }
                                }
                            }, null);
                        }
                        catch (Exception exception)
                        {
                            Log.Error(exception, "getFilePath failed");
                        }

                        break;
                }
            }
            catch (Exception exception)
            {
                Log.Error(exception, "WebMessageReceived failed");
            }
        }
    }
}