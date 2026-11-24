using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;

namespace HerokuAppTests;

/// <summary>
/// Базовий клас для UI-тестів: створює новий екземпляр Chrome перед кожним тестом
/// (xUnit створює новий об'єкт тестового класу для кожного тесту) і закриває його після.
/// </summary>
public abstract class TestBase : IDisposable
{
    protected const string BaseUrl = "https://the-internet.herokuapp.com";

    protected readonly IWebDriver Driver;
    protected readonly WebDriverWait Wait;

    protected TestBase()
    {
        var options = new ChromeOptions();
        // Режим без вікна можна вимкнути змінною середовища HEADLESS=0, щоб бачити браузер.
        if (Environment.GetEnvironmentVariable("HEADLESS") != "0")
        {
            options.AddArgument("--headless=new");
        }
        options.AddArgument("--window-size=1280,900");
        options.AddArgument("--disable-search-engine-choice-screen");

        // Selenium Manager сам завантажує chromedriver під встановлену версію Chrome.
        Driver = new ChromeDriver(options);
        Driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(60);

        Wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(15));
        Wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
    }

    /// <summary>Відкриває сторінку сайту за відносним шляхом.</summary>
    protected void Open(string path) => Driver.Navigate().GoToUrl($"{BaseUrl}/{path.TrimStart('/')}");

    /// <summary>Чекає, доки елемент з'явиться в DOM і стане видимим, та повертає його.</summary>
    protected IWebElement WaitVisible(By by) => Wait.Until(d =>
    {
        var element = d.FindElement(by);
        return element.Displayed ? element : null;
    })!;

    /// <summary>Чекає, доки на сторінці не залишиться жодного елемента за локатором.</summary>
    protected void WaitGone(By by) => Wait.Until(d => d.FindElements(by).Count == 0);

    /// <summary>Чекає, доки текст елемента не стане рівним очікуваному.</summary>
    protected void WaitText(By by, string expected) => Wait.Until(d => d.FindElement(by).Text.Trim() == expected);

    /// <summary>Повертає true, якщо елемент більше не прив'язаний до DOM (сторінку перезавантажено).</summary>
    protected static bool IsStale(IWebElement element)
    {
        try
        {
            _ = element.Enabled;
            return false;
        }
        catch (StaleElementReferenceException)
        {
            return true;
        }
    }

    /// <summary>Зберігає скріншот поточного стану сторінки в теку Screenshots у корені проєкту.</summary>
    protected void SaveScreenshot(string name)
    {
        var dir = Path.Combine(FindSolutionDir(), "Screenshots");
        Directory.CreateDirectory(dir);
        ((ITakesScreenshot)Driver).GetScreenshot().SaveAsFile(Path.Combine(dir, $"{name}.png"));
    }

    private static string FindSolutionDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !dir.GetFiles("*.slnx").Any() && !dir.GetFiles("*.sln").Any())
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? AppContext.BaseDirectory;
    }

    public void Dispose()
    {
        Driver.Quit();
        Driver.Dispose();
        GC.SuppressFinalize(this);
    }
}
