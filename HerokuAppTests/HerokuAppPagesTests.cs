using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace HerokuAppTests;

/// <summary>
/// UI-тести сторінок сайту https://the-internet.herokuapp.com/ (варіант 1).
/// Один тест на кожну сторінку варіанта, у кожному тесті кілька перевірок.
/// </summary>
public class HerokuAppPagesTests : TestBase
{
    /// <summary>
    /// Add/Remove Elements: після трьох натискань «Add Element» з'являються три кнопки «Delete»,
    /// натискання на «Delete» видаляє по одній кнопці, після видалення всіх список порожній.
    /// </summary>
    [Fact]
    public void T01_AddRemoveElements_AddThreeAndDelete_CountChanges()
    {
        Open("add_remove_elements/");
        var addButton = WaitVisible(By.XPath("//button[text()='Add Element']"));
        var deleteButtons = By.CssSelector("#elements button.added-manually");

        Assert.Empty(Driver.FindElements(deleteButtons));

        for (var i = 0; i < 3; i++)
        {
            addButton.Click();
        }
        Wait.Until(d => d.FindElements(deleteButtons).Count == 3);
        Assert.All(Driver.FindElements(deleteButtons), b => Assert.Equal("Delete", b.Text));
        SaveScreenshot("01_add_remove_elements");

        Driver.FindElements(deleteButtons)[0].Click();
        Wait.Until(d => d.FindElements(deleteButtons).Count == 2);

        while (Driver.FindElements(deleteButtons).Count > 0)
        {
            Driver.FindElements(deleteButtons)[0].Click();
        }
        WaitGone(deleteButtons);
        Assert.Empty(Driver.FindElements(deleteButtons));
    }

    /// <summary>
    /// Checkboxes: початковий стан (перший не відмічений, другий відмічений),
    /// після кліків стан обох чекбоксів змінюється на протилежний.
    /// </summary>
    [Fact]
    public void T02_Checkboxes_ClickBoth_StatesAreInverted()
    {
        Open("checkboxes");
        WaitVisible(By.Id("checkboxes"));
        var boxes = Driver.FindElements(By.CssSelector("#checkboxes input[type='checkbox']"));

        Assert.Equal(2, boxes.Count);
        Assert.False(boxes[0].Selected);
        Assert.True(boxes[1].Selected);

        boxes[0].Click();
        boxes[1].Click();

        Assert.True(boxes[0].Selected);
        Assert.False(boxes[1].Selected);
        SaveScreenshot("02_checkboxes");
    }

    /// <summary>
    /// Dropdown: за замовчуванням вибрано неактивний пункт «Please select an option»,
    /// список містить Option 1 та Option 2, вибір за текстом і за значенням змінює вибраний пункт.
    /// </summary>
    [Fact]
    public void T03_Dropdown_SelectOptions_SelectedOptionChanges()
    {
        Open("dropdown");
        var select = new SelectElement(WaitVisible(By.Id("dropdown")));

        Assert.Equal("Please select an option", select.SelectedOption.Text);
        Assert.False(select.SelectedOption.Enabled);
        Assert.Equal(new[] { "Please select an option", "Option 1", "Option 2" },
            select.Options.Select(o => o.Text).ToArray());

        select.SelectByText("Option 1");
        Assert.Equal("Option 1", select.SelectedOption.Text);
        Assert.Equal("1", select.SelectedOption.GetAttribute("value"));

        select.SelectByValue("2");
        Assert.Equal("Option 2", select.SelectedOption.Text);
        SaveScreenshot("03_dropdown");
    }

    /// <summary>
    /// Inputs: поле типу number приймає цифри, клавіші «стрілка вгору/вниз» змінюють значення на 1,
    /// а літери поле не приймає.
    /// </summary>
    [Fact]
    public void T04_Inputs_TypeNumberAndArrows_ValueChanges()
    {
        Open("inputs");
        var input = WaitVisible(By.CssSelector("input[type='number']"));

        Assert.Equal("number", input.GetAttribute("type"));
        Assert.Equal("", input.GetAttribute("value"));

        input.SendKeys("42");
        Assert.Equal("42", input.GetAttribute("value"));

        input.SendKeys(Keys.ArrowUp);
        Assert.Equal("43", input.GetAttribute("value"));
        input.SendKeys(Keys.ArrowDown + Keys.ArrowDown);
        Assert.Equal("41", input.GetAttribute("value"));
        SaveScreenshot("04_inputs");

        input.Clear();
        input.SendKeys("abc");
        Assert.Equal("", input.GetAttribute("value"));
    }

    /// <summary>
    /// Status Codes: для кожного посилання (200, 301, 404, 500) відкривається сторінка
    /// /status_codes/{код} з текстом «This page returned a {код} status code.»,
    /// посилання «here» повертає на сторінку зі списком кодів.
    /// </summary>
    [Fact]
    public void T05_StatusCodes_FollowEachLink_PageShowsCode()
    {
        foreach (var code in new[] { "200", "301", "404", "500" })
        {
            Open("status_codes");
            WaitVisible(By.LinkText(code)).Click();

            Wait.Until(d => d.Url.EndsWith($"/status_codes/{code}"));
            var text = WaitVisible(By.CssSelector("div.example p")).Text;
            Assert.Contains($"This page returned a {code} status code.", text);
            if (code == "404")
            {
                SaveScreenshot("05_status_codes_404");
            }

            Driver.FindElement(By.LinkText("here")).Click();
            Wait.Until(d => d.Url.EndsWith("/status_codes"));
            Assert.Equal("Status Codes", WaitVisible(By.TagName("h3")).Text);
        }
    }

    /// <summary>
    /// Dynamic Controls: кнопка «Remove» асинхронно видаляє чекбокс (повідомлення «It's gone!»),
    /// «Add» повертає його («It's back!»); поле вводу спочатку вимкнене, після «Enable» стає активним
    /// («It's enabled!») і приймає текст.
    /// </summary>
    [Fact]
    public void T06_DynamicControls_RemoveAddAndEnable_StateChanges()
    {
        Open("dynamic_controls");
        var checkbox = By.CssSelector("#checkbox-example input[type='checkbox']");
        var checkboxButton = WaitVisible(By.CssSelector("#checkbox-example button"));

        Assert.NotEmpty(Driver.FindElements(checkbox));
        Assert.Equal("Remove", checkboxButton.Text);

        checkboxButton.Click();
        WaitGone(checkbox);
        WaitText(By.Id("message"), "It's gone!");
        Assert.Equal("Add", checkboxButton.Text);

        checkboxButton.Click();
        WaitVisible(checkbox);
        WaitText(By.Id("message"), "It's back!");

        var input = Driver.FindElement(By.CssSelector("#input-example input[type='text']"));
        var inputButton = Driver.FindElement(By.CssSelector("#input-example button"));
        Assert.False(input.Enabled);

        inputButton.Click();
        Wait.Until(_ => input.Enabled);
        WaitText(By.CssSelector("#input-example #message"), "It's enabled!");
        Assert.Equal("Disable", inputButton.Text);

        input.SendKeys("Selenium");
        Assert.Equal("Selenium", input.GetAttribute("value"));
        SaveScreenshot("06_dynamic_controls");
    }

    /// <summary>
    /// File Upload: тимчасовий файл, створений тестом, завантажується через поле input[type=file];
    /// після натискання «Upload» з'являється заголовок «File Uploaded!» та ім'я файлу.
    /// </summary>
    [Fact]
    public void T07_FileUpload_UploadTempFile_FileNameIsShown()
    {
        var fileName = $"lab3_upload_{Guid.NewGuid():N}.txt";
        var filePath = Path.Combine(Path.GetTempPath(), fileName);
        File.WriteAllText(filePath, "Selenium WebDriver file upload test");

        try
        {
            Open("upload");
            WaitVisible(By.Id("file-upload")).SendKeys(filePath);
            Driver.FindElement(By.Id("file-submit")).Click();

            WaitText(By.TagName("h3"), "File Uploaded!");
            Assert.Equal(fileName, WaitVisible(By.Id("uploaded-files")).Text.Trim());
            Assert.EndsWith("/upload", Driver.Url);
            SaveScreenshot("07_file_upload");
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    /// <summary>
    /// JavaScript Alerts: перевірка тексту та обробки alert (OK), confirm (OK і Cancel)
    /// і prompt (введення тексту) та відповідних повідомлень у полі «Result».
    /// </summary>
    [Fact]
    public void T08_JavaScriptAlerts_HandleAlertConfirmPrompt_ResultUpdated()
    {
        Open("javascript_alerts");
        var result = By.Id("result");

        WaitVisible(By.XPath("//button[text()='Click for JS Alert']")).Click();
        var alert = Wait.Until(d => d.SwitchTo().Alert());
        Assert.Equal("I am a JS Alert", alert.Text);
        alert.Accept();
        WaitText(result, "You successfully clicked an alert");

        Driver.FindElement(By.XPath("//button[text()='Click for JS Confirm']")).Click();
        var confirm = Wait.Until(d => d.SwitchTo().Alert());
        Assert.Equal("I am a JS Confirm", confirm.Text);
        confirm.Accept();
        WaitText(result, "You clicked: Ok");

        Driver.FindElement(By.XPath("//button[text()='Click for JS Confirm']")).Click();
        Wait.Until(d => d.SwitchTo().Alert()).Dismiss();
        WaitText(result, "You clicked: Cancel");

        Driver.FindElement(By.XPath("//button[text()='Click for JS Prompt']")).Click();
        var prompt = Wait.Until(d => d.SwitchTo().Alert());
        Assert.Equal("I am a JS prompt", prompt.Text);
        prompt.SendKeys("KP-42");
        prompt.Accept();
        WaitText(result, "You entered: KP-42");
        SaveScreenshot("08_javascript_alerts");
    }

    /// <summary>
    /// Multiple Windows: посилання «Click Here» відкриває нове вікно із заголовком «New Window»;
    /// тест перемикається на нього, перевіряє вміст, закриває його та повертається до початкового вікна.
    /// </summary>
    [Fact]
    public void T09_MultipleWindows_OpenNewWindow_SwitchAndReturn()
    {
        Open("windows");
        var originalHandle = Driver.CurrentWindowHandle;
        Assert.Single(Driver.WindowHandles);

        WaitVisible(By.LinkText("Click Here")).Click();
        Wait.Until(d => d.WindowHandles.Count == 2);

        var newHandle = Driver.WindowHandles.Single(h => h != originalHandle);
        Driver.SwitchTo().Window(newHandle);
        Wait.Until(d => d.Title == "New Window");
        Assert.Equal("New Window", WaitVisible(By.TagName("h3")).Text);
        Assert.EndsWith("/windows/new", Driver.Url);
        SaveScreenshot("09_multiple_windows");

        Driver.Close();
        Driver.SwitchTo().Window(originalHandle);
        Assert.Single(Driver.WindowHandles);
        Assert.Equal("The Internet", Driver.Title);
        Assert.Equal("Opening a new window", Driver.FindElement(By.TagName("h3")).Text);
    }

    /// <summary>
    /// Notification Messages: після кожного натискання «Click here» сторінка показує повідомлення.
    /// Повідомлення обирається сервером випадково, тому перевіряється, що воно належить до
    /// множини допустимих.
    /// </summary>
    [Fact]
    public void T10_NotificationMessages_ClickSeveralTimes_MessageIsAllowed()
    {
        var allowed = new[]
        {
            "Action successful",
            "Action unsuccesful, please try again",
        };

        Open("notification_message_rendered");
        for (var i = 0; i < 5; i++)
        {
            var link = WaitVisible(By.LinkText("Click here"));
            link.Click();
            // Чекаємо перезавантаження сторінки: старий елемент посилання стає «застарілим».
            Wait.Until(_ => IsStale(link));
            var flash = WaitVisible(By.Id("flash"));
            // Текст містить символ закриття «×», тому беремо лише перший рядок.
            var message = flash.Text.Split('\n')[0].Replace("×", "").Trim();
            Assert.Contains(message, allowed);
            Assert.EndsWith("/notification_message_rendered", Driver.Url);
        }
        SaveScreenshot("10_notification_messages");
    }
}
