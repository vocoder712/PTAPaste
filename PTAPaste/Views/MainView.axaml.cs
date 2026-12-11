using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using PTAPaste.ViewModels;
using Ursa.Controls;
using AvaloniaEdit;
using AvaloniaEdit.Highlighting;

namespace PTAPaste.Views;

public partial class MainView : UserControl
{
    private TextEditor? _editor;
    private ComboBox? _langCombo;
    private ComboBox? _fontSizeCombo;
    private CheckBox? _wrapToggle;
    private ToggleSwitch? _themeToggle;
    private TextBlock? _statusText;
    private MainViewModel ViewModel { get; set; }

    public MainView()
    {
        InitializeComponent();
        ViewModel = (MainViewModel?)DataContext ?? new MainViewModel();
        InitEditorUi();
    }

    private async void ButtonStartDebugChrome_OnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            Debug.WriteLine("Starting debug chrome");
            Process.Start("chrome.exe", "--remote-debugging-port=1234");
        }
        catch (FileNotFoundException ex)
        {
            Debug.WriteLine(ex);
            await OverlayDialog.ShowModal(new TextBlock()
            {
                Text = "没有有找到 Chrome 浏览器，请确保已安装 Chrome 浏览器并将其添加到系统的 PATH 环境变量中。",
                TextWrapping = TextWrapping.Wrap
            }, this, "main");
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
        }
    }

    private async void ButtonConnectChrome_OnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            bool ok = await ViewModel.ConnectToChromeAsync();
            if (!ok)
            {
                await OverlayDialog.ShowModal(new TextBlock()
                {
                    Text = "连接 Chrome 失败，请确认已用 --remote-debugging-port=1234 启动。",
                    TextWrapping = TextWrapping.Wrap
                }, this, "main");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
    }

    private async void ButtonInput_OnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            string text = _editor?.Text ?? string.Empty;
            await ViewModel.InputTextAsync(text);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
    }

    private void InitEditorUi()
    {
        _editor = this.FindControl<TextEditor>("Editor");
        _langCombo = this.FindControl<ComboBox>("LangCombo");
        _fontSizeCombo = this.FindControl<ComboBox>("FontSizeCombo");
        _wrapToggle = this.FindControl<CheckBox>("WrapToggle");
        _themeToggle = this.FindControl<ToggleSwitch>("ThemeToggle");
        _statusText = this.FindControl<TextBlock>("StatusText");

        if (_editor is null) return;

        // 基本选项
        _editor.ShowLineNumbers = true;
        _editor.WordWrap = true;
        _editor.Options.ConvertTabsToSpaces = true;
        _editor.Options.IndentationSize = 4;
        _editor.Options.EnableHyperlinks = true;
        _editor.Options.EnableEmailHyperlinks = true;

        // 默认语法高亮
        SetHighlighting("C#");

        // 字体大小
        if (_fontSizeCombo is not null)
        {
            _fontSizeCombo.SelectionChanged += (_, _) =>
            {
                if (_fontSizeCombo.SelectedItem is ComboBoxItem ci &&
                    double.TryParse(ci.Content?.ToString(), out var fs))
                {
                    _editor.FontSize = fs;
                }
            };
        }

        // 自动换行
        if (_wrapToggle is not null)
        {
            _wrapToggle.IsCheckedChanged += (_, _) =>
                _editor.WordWrap = _wrapToggle.IsChecked ?? true;
        }

        // 语言切换
        if (_langCombo is not null)
        {
            _langCombo.SelectionChanged += (_, _) =>
            {
                if (_langCombo.SelectedItem is ComboBoxItem ci)
                    SetHighlighting(ci.Content?.ToString() ?? "C#");
            };
        }

        // 主题切换
        if (_themeToggle is not null)
        {
            _themeToggle.IsCheckedChanged += ThemeToggle_OnIsCheckedChanged;
        }

        // 状态栏（行/列/长度）
        _editor.TextChanged += (_, _) => UpdateStatus();
        _editor.TextArea.Caret.PositionChanged += (_, _) => UpdateStatus();

        // 初始状态
        UpdateStatus();
        ApplyTheme(isDark: false);
    }

    private void SetHighlighting(string name)
    {
        try
        {
            // AvaloniaEdit 内置常用定义：C#, JavaScript, JSON, HTML, XML 等
            _editor!.SyntaxHighlighting =
                HighlightingManager.Instance.GetDefinition(name) ??
                HighlightingManager.Instance.GetDefinition("C#");
        }
        catch
        {
            _editor!.SyntaxHighlighting = null;
        }
    }

    private void ThemeToggle_OnIsCheckedChanged(object? sender, RoutedEventArgs e)
    {
        ApplyTheme(_themeToggle?.IsChecked ?? false);
    }

    private void ApplyTheme(bool isDark)
    {
        if (_editor is null) return;

        if (isDark)
        {
            _editor.Background = Brush.Parse("#1E1E1E");
            _editor.Foreground = Brushes.Gainsboro;
            _editor.LineNumbersForeground = Brushes.Silver;
        }
        else
        {
            _editor.Background = Brushes.White;
            _editor.Foreground = Brush.Parse("#2A3240");
            _editor.LineNumbersForeground = Brush.Parse("#7A8899");
        }
    }

    private void UpdateStatus()
    {
        if (_editor is null || _statusText is null) return;

        var caret = _editor.TextArea.Caret;
        var line = caret.Line;
        var col = caret.Column;
        var len = _editor.Document?.TextLength ?? 0;

        _statusText.Text = $"Ln {line}, Col {col}    长度 {len}";
    }

    private async void ButtonInputFromFile_OnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            // 打开文件对话框
            IStorageProvider? storageProvider = TopLevel.GetTopLevel(this)?.StorageProvider;
            if (storageProvider == null) return;
            IReadOnlyList<IStorageFile> files = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions()
            {
                AllowMultiple = false,
                Title = "选择要输入的文件",
                FileTypeFilter =
                [
                    new FilePickerFileType("所有文件")
                    {
                        Patterns = ["*"]
                    }
                ]
            });
            if (files.Count == 0) return;
            await using Stream stream = await files[0].OpenReadAsync();
            using StreamReader reader = new(stream);
            string text = await reader.ReadToEndAsync();
            await ViewModel.InputTextAsync(text);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
        
    }
}