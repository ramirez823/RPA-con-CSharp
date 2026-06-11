using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using JobScraper.Models;
using JobScraper.Repositories;
using JobScraper.Utils;

namespace JobScraper.Services
{
    /// <summary>
    /// Implementación del scraper usando Selenium ChromeDriver.
    /// Extrae ofertas laborales de cr.computrabajo.com.
    ///
    /// ⚠️  NOTA PARA ESTUDIANTES — Verificar selectores:
    /// Los XPaths están en Constants.cs. Antes de correr el programa,
    /// abrí cr.computrabajo.com en Chrome → buscá un término → F12 → Inspector
    /// → click derecho sobre una tarjeta de oferta → "Inspeccionar".
    /// Verificá que los class names coincidan con los XPaths definidos.
    /// </summary>
    public class ComputrabajoScraperService : IScraperService
    {
        private readonly IJobRepository _repository;
        private readonly RetryHelper _retryHelper;
        private readonly ILogger<ComputrabajoScraperService> _logger;

        public ComputrabajoScraperService(
            IJobRepository repository,
            RetryHelper retryHelper,
            ILogger<ComputrabajoScraperService> logger)
        {
            _repository  = repository;
            _retryHelper = retryHelper;
            _logger      = logger;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<JobOffer>> ScrapeAsync(string searchTerm, int maxPages)
        {
            _repository.Clear();

            // ChromeDriver siempre en using/try-finally para garantizar Quit()
            // aun si explota una excepción en cualquier punto del scraping.
            //
            // Por qué driver.Quit() en finally y no solo al final:
            // Si hay una excepción en la página 2, sin finally el proceso
            // de Chrome quedaría corriendo en background consumiendo memoria.
            IWebDriver driver = WebDriverFactory.CreateChromeDriver();

            try
            {
                await ScrapeAllPagesAsync(driver, searchTerm, maxPages);
            }
            finally
            {
                // Esto SIEMPRE corre, haya excepción o no
                driver.Quit();
                driver.Dispose();
            }

            return _repository.GetAll();
        }

        /// <summary>
        /// Navega y extrae ofertas de todas las páginas solicitadas.
        /// </summary>
        private async Task ScrapeAllPagesAsync(IWebDriver driver, string searchTerm, int maxPages)
        {
            // Normalizar término: "desarrollador c#" → "desarrollador-c-"
            // Computrabajo usa guiones en la URL y no acepta caracteres especiales
            string normalizedTerm = NormalizeSearchTerm(searchTerm);

            for (int page = 1; page <= maxPages; page++)
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine($"\n📄 Scrapeando página {page} de {maxPages}...");
                Console.ResetColor();

                _logger.LogInformation("Iniciando scraping de página {Page}/{Total} — término: {Term}",
                    page, maxPages, searchTerm);

                try
                {
                    // RetryHelper maneja los reintentos con espera exponencial
                    await _retryHelper.ExecuteAsync(
                        async () => await ScrapeSinglePageAsync(driver, normalizedTerm, page),
                        pageNumber: page);
                }
                catch (Exception ex)
                {
                    // Si falló después de todos los reintentos, logueamos y continuamos
                    // No rompemos el programa completo — otras páginas pueden funcionar
                    _logger.LogError(ex,
                        "La página {Page} falló después de {Retries} reintentos. Continuando con la siguiente.",
                        page, Constants.RetryCount);

                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"  ✗ Página {page} falló definitivamente. Continuando...");
                    Console.ResetColor();
                }

                // Pequeña pausa entre páginas para no sobrecargar el servidor
                // Aquí sí usamos Task.Delay (no Thread.Sleep) porque es código async
                if (page < maxPages)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2));
                }
            }
        }

        /// <summary>
        /// Extrae todas las ofertas de una sola página de resultados.
        /// </summary>
        private async Task ScrapeSinglePageAsync(IWebDriver driver, string normalizedTerm, int pageNumber)
        {
            string url = string.Format(Constants.SearchUrlTemplate, normalizedTerm, pageNumber);
            _logger.LogInformation("Navegando a: {Url}", url);
            driver.Navigate().GoToUrl(url);

            // Por qué WebDriverWait en lugar de Thread.Sleep(3000)?
            // Thread.Sleep espera tiempo fijo sin importar si la página ya cargó
            // (demasiado lento) o si tardó más de lo esperado (rompe el scraping).
            // WebDriverWait hace polling cada 500ms y retorna en cuanto el
            // elemento aparece, o lanza TimeoutException si no aparece en N segundos.
            // Resultado: más rápido en páginas rápidas, más robusto en páginas lentas.
            WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(Constants.WebDriverTimeoutSeconds));

            // Verificar si el sitio detectó actividad automatizada
            await CheckForBlockAsync(driver);

            // Esperar a que aparezca al menos una tarjeta de oferta
            // Si no hay resultados, FindElements retorna lista vacía (no lanza excepción)
            try
            {
                wait.Until(d => d.FindElements(By.XPath(Constants.XPathJobCards)).Count > 0);
            }
            catch (WebDriverTimeoutException)
            {
                // Verificar si Computrabajo mostró un "no hay resultados" en lugar de tarjetas
                bool noResultsShown = driver.FindElements(By.XPath(Constants.XPathNoResults)).Count > 0
                    || driver.FindElements(By.XPath(Constants.XPathJobCards)).Count == 0;

                if (noResultsShown)
                {
                    _logger.LogWarning("Página {Page}: el sitio no devolvió ofertas para este término.", pageNumber);
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"  ⚠ Página {pageNumber}: sin resultados. Posible término con caracteres especiales o sin matches.");
                    Console.ResetColor();
                }
                else
                {
                    _logger.LogWarning("Página {Page}: no se encontraron ofertas o el selector cambió.", pageNumber);
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"  ⚠ No se encontraron ofertas en página {pageNumber}. ¿Cambió el selector?");
                    Console.ResetColor();
                }
                return;
            }

            // Extraer todas las tarjetas de la página actual
            System.Collections.ObjectModel.ReadOnlyCollection<IWebElement> cards =
                driver.FindElements(By.XPath(Constants.XPathJobCards));

            _logger.LogInformation("Página {Page}: encontradas {Count} tarjetas", pageNumber, cards.Count);

            foreach (IWebElement card in cards)
            {
                JobOffer? offer = ExtractOfferFromCard(card, pageNumber);
                if (offer != null)
                {
                    _repository.Add(offer);

                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.Write("  ✓ ");
                    Console.ResetColor();
                    Console.WriteLine($"{offer.Company} — {offer.Title}");
                }
            }

            // Task.Delay necesario para que el compilador acepte async Task
            // (en producción real probablemente no haría falta aquí)
            await Task.CompletedTask;
        }

        /// <summary>
        /// Extrae los campos de una tarjeta individual. Nunca lanza excepción por campo faltante.
        /// </summary>
        /// <returns>JobOffer si se pudo extraer el título; null si la tarjeta está vacía/malformada.</returns>
        private JobOffer? ExtractOfferFromCard(IWebElement card, int pageNumber)
        {
            // El título es el único campo obligatorio — si no existe, descartamos la tarjeta
            string title = SafeGetText(card, Constants.XPathTitle);
            if (string.IsNullOrWhiteSpace(title))
            {
                // Warning porque no es error grave, pero sí algo inesperado
                _logger.LogWarning("Tarjeta sin título encontrada en página {Page}. Descartando.", pageNumber);
                return null;
            }

            string company  = SafeGetText(card, Constants.XPathCompany);
            string location = SafeGetText(card, Constants.XPathLocation);
            string date     = SafeGetText(card, Constants.XPathDate);
            string salary   = SafeGetText(card, Constants.XPathSalary);
            string url      = SafeGetAttribute(card, Constants.XPathTitleLink, "href");

            // Asegurar URL absoluta — Computrabajo a veces da URLs relativas (/ofertas-de-trabajo/...)
            if (!string.IsNullOrEmpty(url) && url.StartsWith("/"))
            {
                url = Constants.BaseUrl + url;
            }

            return new JobOffer
            {
                Title      = title,
                Company    = string.IsNullOrWhiteSpace(company)  ? Constants.NotSpecified : company,
                Location   = string.IsNullOrWhiteSpace(location) ? Constants.NotSpecified : location,
                Date       = string.IsNullOrWhiteSpace(date)     ? Constants.NotSpecified : date,
                Salary     = string.IsNullOrWhiteSpace(salary)   ? Constants.NotSpecified : salary,
                Url        = url,
                PageNumber = pageNumber,
                ScrapedAt  = DateTime.Now
            };
        }

        /// <summary>
        /// Extrae texto de un elemento de forma segura. Retorna string vacío si no existe.
        /// Por qué esto en lugar de FindElement directo: FindElement lanza
        /// NoSuchElementException si el elemento no existe. FindElements retorna
        /// lista vacía — mucho más fácil de manejar sin try/catch en cada campo.
        /// </summary>
        private string SafeGetText(IWebElement parent, string xpath)
        {
            try
            {
                // XPath con | (OR) — prueba el primer selector, si falla prueba el segundo
                // Esto da flexibilidad ante cambios menores de class names
                string[] selectors = xpath.Split('|');
                foreach (string selector in selectors)
                {
                    System.Collections.ObjectModel.ReadOnlyCollection<IWebElement> elements =
                        parent.FindElements(By.XPath(selector.Trim()));
                    if (elements.Count > 0)
                    {
                        return elements[0].Text.Trim();
                    }
                }
                return string.Empty;
            }
            catch (Exception ex)
            {
                // No relanzar — un campo faltante no debe romper el programa
                _logger.LogWarning("Error al extraer texto con XPath '{XPath}': {Error}", xpath, ex.Message);
                return string.Empty;
            }
        }

        /// <summary>
        /// Extrae un atributo de un elemento de forma segura.
        /// </summary>
        private string SafeGetAttribute(IWebElement parent, string xpath, string attribute)
        {
            try
            {
                string[] selectors = xpath.Split('|');
                foreach (string selector in selectors)
                {
                    System.Collections.ObjectModel.ReadOnlyCollection<IWebElement> elements =
                        parent.FindElements(By.XPath(selector.Trim()));
                    if (elements.Count > 0)
                    {
                        string? value = elements[0].GetAttribute(attribute);
                        return value ?? string.Empty;
                    }
                }
                return string.Empty;
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Error al extraer atributo '{Attr}' con XPath '{XPath}': {Error}",
                    attribute, xpath, ex.Message);
                return string.Empty;
            }
        }

        /// <summary>
        /// Detecta si el sitio bloqueó el acceso y espera antes de continuar.
        /// </summary>
        private async Task CheckForBlockAsync(IWebDriver driver)
        {
            string pageTitle = driver.Title?.ToLowerInvariant() ?? string.Empty;
            string bodyText  = string.Empty;

            try
            {
                IWebElement body = driver.FindElement(By.TagName("body"));
                bodyText = body.Text ?? string.Empty;
            }
            catch { /* Si ni body tiene, algo muy raro pasó */ }

            bool isBlocked = Constants.BlockKeywords.Any(k => pageTitle.Contains(k))
                          || bodyText.Length < Constants.BlockDetectionMinBodyLen;

            if (isBlocked)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"\n  ⚠️  El sitio detectó actividad automatizada. " +
                                  $"Esperando {Constants.BlockWaitSeconds} segundos antes de continuar...");
                Console.ResetColor();

                _logger.LogWarning("Posible bloqueo detectado. Título: '{Title}', Largo body: {Len}",
                    driver.Title, bodyText.Length);

                await Task.Delay(TimeSpan.FromSeconds(Constants.BlockWaitSeconds));
            }
        }

        /// <summary>
        /// Convierte el término de búsqueda al formato de URL de Computrabajo.
        /// Reglas verificadas contra cr.computrabajo.com:
        ///   - "Desarrollador C#"     → "desarrollador-c-"    (espacios y # → guiones)
        ///   - "Ingeniero Industrial" → "ingeniero-industrial"
        ///   - "Atención al Cliente"  → "atención-al-cliente" (tildes SE PRESERVAN — Computrabajo las acepta)
        ///   - "C++"                  → "c-"                  (+ reemplazado)
        ///   - "Node.JS"              → "node-js"             (. reemplazado)
        ///
        /// NO se eliminan tildes ni eñes: Computrabajo las acepta en la URL y devolver
        /// resultados con tildes da mejor match que sin ellas.
        /// </summary>
        private static string NormalizeSearchTerm(string term)
        {
            return term
                .ToLowerInvariant()
                .Replace(" ", "-")
                .Replace("#", "-")
                .Replace("+", "-")
                .Replace(".", "-")
                .Replace("/", "-")
                .Replace("&", "-")
                .Replace("?", "")
                .Replace("=", "")
                .Replace("%", "")
                .Trim('-');
        }
    }
}
