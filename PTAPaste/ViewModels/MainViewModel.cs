using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Media;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Interactions;
using Ursa.Controls;

namespace PTAPaste.ViewModels;

public class MainViewModel : ViewModelBase
{
    private ChromeOptions? Options {get; set;}
    private ChromeDriver? Driver {get; set;}
    public async Task<bool> ConnectToChromeAsync()
    {
        try
        {
            await Task.Run(() =>
            {
                Options = null;
                Driver?.Dispose();
                Driver = null;
                Options = new();
                Options.DebuggerAddress = "127.0.0.1:1234";
                Driver = new(Options);
                Debug.WriteLine($"{Driver.Title}");
            });
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            return false;
        }
    }

    public async Task InputTextAsync(string text)
    {
        try
        {
            if (Driver == null)
            {
                await OverlayDialog.ShowModal(new TextBlock()
                {
                    Text = "未连接到 Chrome 浏览器，请先连接。",
                    TextWrapping = TextWrapping.Wrap
                }, this, "main");
                return;
            }

            await Task.Run(() =>
            {
                IWebElement editableElement = Driver.FindElement(By.CssSelector("div[contenteditable='true']"));
                IList<string> lines = PreprocessCode(text);
                editableElement.Clear();
                editableElement.Click();
                Actions actions = new(Driver);
                foreach (string line in lines)
                {
                    if (!string.IsNullOrEmpty(line))
                    {
                        actions.SendKeys(line);
                    }
                    actions.Pause(TimeSpan.FromMilliseconds(10)); // 等待1秒以确保输入框处理完毕
                    actions.SendKeys("\n");
                    actions.Pause(TimeSpan.FromMilliseconds(10)); // 等待1秒以确保输入框处理完毕
                }
                actions.Perform();
            });
        }
        catch (NoSuchElementException ex)
        {
            await OverlayDialog.ShowModal(new TextBlock()
            {
                Text = "没有找到输入框，请确认已打开PTA答题界面。",
                TextWrapping = TextWrapping.Wrap
            }, this, "main");
        }
        catch (NoSuchWindowException ex)
        {
            await OverlayDialog.ShowModal(new TextBlock()
            {
                Text = "找不到 Chrome 窗口，请确认 Chrome 浏览器未被关闭。",
                TextWrapping = TextWrapping.Wrap
            }, this, "main");
        }
        catch (WebDriverException ex)
        {
            await OverlayDialog.ShowModal(new TextBlock()
            {
                Text = "与 Chrome 浏览器的连接已断开，请重新连接。",
                TextWrapping = TextWrapping.Wrap
            }, this, "main");
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
    }
    
    /// <summary>
    /// 预处理代码文本
    /// </summary>
    /// <param name="text"></param>
    /// <returns></returns>
    private static List<string> PreprocessCode(string text)
    {
        var list = new List<string>();
        using var reader = new System.IO.StringReader(text);
        while (reader.ReadLine() is { } line)
        {
            string s;
            s = line.TrimStart(' ', '\t');             // 去首空格/Tab
            list.Add(s);
        }
        return list;
    }
    private void CleanupDriver()
    {
        try
        {
            Driver?.Quit();        // 结束 WebDriver 会话
            Driver?.Dispose();     // 释放 chromedriver 进程
        }
        catch { /* 忽略清理异常 */ }
        finally
        {
            Driver = null;
            Options = null;
        }
    }

    public void Dispose()
    {
        CleanupDriver();
        GC.SuppressFinalize(this);
    }
}
