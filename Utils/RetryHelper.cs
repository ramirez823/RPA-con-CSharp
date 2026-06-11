using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;
using OpenQA.Selenium;

namespace JobScraper.Utils
{
    /// <summary>
    /// Encapsula la política de reintentos usando la librería Polly.
    ///
    /// Por qué Polly y no un loop manual (while intentos &lt; 3)?
    /// Un loop manual mezcla la lógica de negocio con la lógica de reintentos.
    /// Polly separa ambas: el método de scraping solo dice "qué hacer",
    /// RetryHelper dice "cuántas veces y con qué espera intentarlo".
    /// Además Polly maneja casos edge (cancelación, excepciones anidadas)
    /// que un loop casero suele ignorar.
    /// </summary>
    public class RetryHelper
    {
        private readonly AsyncRetryPolicy _policy;
        private readonly ILogger<RetryHelper> _logger;

        public RetryHelper(ILogger<RetryHelper> logger)
        {
            _logger = logger;

            // Política: reintentar hasta RetryCount veces ante estas excepciones
            _policy = Policy
                .Handle<WebDriverException>()
                .Or<WebDriverTimeoutException>()
                .Or<TimeoutException>()
                .WaitAndRetryAsync(
                    retryCount: Constants.RetryCount,
                    // Espera exponencial: intento 1 → 2s, intento 2 → 4s, intento 3 → 8s
                    sleepDurationProvider: attempt =>
                        TimeSpan.FromSeconds(Constants.RetryBaseDelaySeconds * Math.Pow(2, attempt - 1)),
                    onRetry: (exception, timespan, attempt, context) =>
                    {
                        // Extraer el número de página del contexto si está disponible
                        string pageInfo = context.ContainsKey("page")
                            ? $"página {context["page"]}"
                            : "operación";

                        // Warning — no es un error fatal todavía, podría recuperarse
                        _logger.LogWarning(
                            "Reintentando {PageInfo}... (intento {Attempt} de {Max}) — {Error}",
                            pageInfo, attempt, Constants.RetryCount, exception.Message);

                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine($"  ↺ Reintentando {pageInfo}... (intento {attempt} de {Constants.RetryCount})");
                        Console.ResetColor();
                    });
        }

        /// <summary>
        /// Ejecuta la acción con reintentos automáticos.
        /// </summary>
        /// <param name="action">Acción asíncrona a ejecutar</param>
        /// <param name="pageNumber">Número de página (para el mensaje de reintento)</param>
        public async Task ExecuteAsync(Func<Task> action, int pageNumber = 0)
        {
            // Context permite pasar datos al callback onRetry
            Context context = new Context { ["page"] = pageNumber };
            await _policy.ExecuteAsync(_ => action(), context);
        }

        /// <summary>
        /// Versión genérica que retorna un valor.
        /// </summary>
        public async Task<T> ExecuteAsync<T>(Func<Task<T>> action, int pageNumber = 0)
        {
            Context context = new Context { ["page"] = pageNumber };
            return await _policy.ExecuteAsync(_ => action(), context);
        }
    }
}
