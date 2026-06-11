using System;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;

namespace JobScraper.Utils
{
    /// <summary>
    /// Factoría responsable de crear y configurar el ChromeDriver.
    /// Centralizar la creación aquí significa que si necesitamos cambiar
    /// opciones del browser (agregar proxy, cambiar user-agent, etc.)
    /// solo cambiamos este archivo.
    /// </summary>
    public static class WebDriverFactory
    {
        /// <summary>
        /// Crea un ChromeDriver visible (no headless) con logs suprimidos en consola.
        /// </summary>
        /// <returns>IWebDriver listo para usar. El caller es responsable de llamar Quit().</returns>
        public static IWebDriver CreateChromeDriver()
        {
            ChromeOptions options = new ChromeOptions();

            // Suprime el mensaje "DevTools listening on ws://..." en consola
            options.AddArgument("--log-level=3");
            options.AddArgument("--silent");

            // Hace que el browser se vea más como un humano (algunos sitios
            // detectan la propiedad "navigator.webdriver" y bloquean)
            options.AddExcludedArgument("enable-automation");
            options.AddAdditionalOption("useAutomationExtension", false);

            // User-Agent normal — algunos sitios bloquean el UA por defecto de Selenium
            options.AddArgument("user-agent=Mozilla/5.0 (Windows NT 10.0; Win64; x64) " +
                                "AppleWebKit/537.36 (KHTML, like Gecko) " +
                                "Chrome/124.0.0.0 Safari/537.36");

            // ChromeDriverService suprime el log "Starting ChromeDriver..." en consola
            ChromeDriverService service = ChromeDriverService.CreateDefaultService();
            service.SuppressInitialDiagnosticInformation = true;
            service.HideCommandPromptWindow = true;

            IWebDriver driver = new ChromeDriver(service, options);

            // Timeout implícito de 0 — usamos WebDriverWait explícito, más predecible
            // (ver ComputrabajoScraperService para el porqué de WebDriverWait vs Thread.Sleep)
            driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(0);

            return driver;
        }
    }
}
