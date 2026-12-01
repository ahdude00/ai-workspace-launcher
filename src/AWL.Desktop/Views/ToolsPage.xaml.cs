using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using AWL.Core.Configuration;
using AWL.Desktop.Resources;
using AWL.Desktop.Tools;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace AWL.Desktop.Views;

public partial class ToolsPage : UserControl
{
    public ToolsPage()
    {
        InitializeComponent();
        Catalog.ItemsSource = WebTool.LoadCatalog();
    }

    private void OpenBrowser(object sender, RoutedEventArgs e)
    {
        var tool = (WebTool)((Button)sender).DataContext;
        try
        {
            using var browser = Process.Start(new ProcessStartInfo(tool.Url.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            ShowError();
        }
    }

    private async void OpenEmbedded(object sender, RoutedEventArgs e)
    {
        var tool = (WebTool)((Button)sender).DataContext;
        if (Tabs.Items.OfType<TabItem>().FirstOrDefault(item => Equals(item.Tag, tool)) is { } existing)
        {
            Tabs.SelectedItem = existing;
            return;
        }

        var view = new WebView2();
        var tab = new TabItem { Header = tool.Name, Tag = tool, Content = view };
        Tabs.Items.Add(tab);
        Tabs.SelectedItem = tab;
        try
        {
            var environment = await CoreWebView2Environment.CreateAsync(null,
                Path.Combine(AwlPaths.FromEnvironment().CacheDirectory, "web-tools"));
            await view.EnsureCoreWebView2Async(environment);
            var core = view.CoreWebView2;
            core.Settings.AreHostObjectsAllowed = false;
            core.Settings.IsWebMessageEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsGeneralAutofillEnabled = false;
            core.Settings.IsPasswordAutosaveEnabled = false;
            core.NavigationStarting += (_, args) => args.Cancel = !tool.AllowsNavigation(args.Uri);
            core.FrameNavigationStarting += (_, args) =>
                args.Cancel = !tool.AllowsNavigation(args.Uri) &&
                    !args.Uri.StartsWith("blob:" + tool.Url.GetLeftPart(UriPartial.Authority) + "/", StringComparison.Ordinal);
            core.NewWindowRequested += (_, args) => args.Handled = true;
            core.LaunchingExternalUriScheme += (_, args) => args.Cancel = true;
            core.PermissionRequested += (_, args) => args.State = CoreWebView2PermissionState.Deny;
            core.NavigationCompleted += (_, args) =>
            {
                if (!args.IsSuccess && args.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled)
                {
                    CloseTab(tab, view);
                    ShowError();
                }
            };
            core.Navigate(tool.Url.AbsoluteUri);
        }
        catch (Exception ex) when (ex is WebView2RuntimeNotFoundException or COMException or
            InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            CloseTab(tab, view);
            ShowError();
        }
    }

    private void CloseTab(TabItem tab, WebView2 view)
    {
        Tabs.SelectedIndex = 0;
        Tabs.Items.Remove(tab);
        view.Dispose();
    }

    private void ShowError() =>
        MessageBox.Show(Window.GetWindow(this), Strings.WebToolOpenFailed, Strings.ToolCatalog,
            MessageBoxButton.OK, MessageBoxImage.Warning);
}
