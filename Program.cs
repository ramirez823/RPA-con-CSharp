using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using JobScraper.Models;
using JobScraper.Repositories;
using JobScraper.Services;
using JobScraper.Utils;

namespace JobScraper
{
    /// <summary>
    /// Punto de entrada del programa.
    ///
    /// Instanciación manual (sin DI container):
    /// Usamos "new" explícito para que el flujo sea transparente.
    /// Con Microsoft.Extensions.DependencyInjection el orden de registro
    /// es implícito — útil en producción, confuso para aprender.
    ///
    /// Modos de uso:
    ///   1. Interactivo:    dotnet run
    ///      → pregunta término y páginas por consola
    ///   2. No-interactive: dotnet run -- "contador" 3
    ///      → primer arg = término, segundo arg = páginas (1-5)
    ///      → ideal para automatización / scripts / tareas programadas
    ///
    /// Orden de instanciación (importa el orden, cada objeto depende del anterior):
    ///   1. LoggerFactory   — base de todo el logging
    ///   2. Repository      — almacenamiento (no depende de nada)
    ///   3. RetryHelper     — necesita un logger
    ///   4. ScraperService  — necesita repository + retryHelper + logger
    ///   5. ReportService   — necesita logger
    /// </summary>
    class Program
    {
        // Tiempo aproximado por página (segundos): cargar + scrapear + pausa entre páginas
        private const int ApproxSecondsPerPage = 12;

        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            PrintBanner();

            // ── 1. LoggerFactory ─────────────────────────────────────────────
            // Crea loggers con formato: timestamp + nivel + categoría + mensaje
            // El nivel mínimo Information filtra mensajes Debug/Trace
            using ILoggerFactory loggerFactory = LoggerFactory.Create(builder =>
            {
                builder
                    .SetMinimumLevel(LogLevel.Information)
                    .AddConsole(opts =>
                    {
                        opts.FormatterName = "simple";
                    })
                    .AddSimpleConsole(opts =>
                    {
                        opts.TimestampFormat = "[HH:mm:ss] ";
                        opts.SingleLine      = true;
                    });
            });

            ILogger<Program> programLogger = loggerFactory.CreateLogger<Program>();
            programLogger.LogInformation("JobScraper iniciado.");

            // ── 2. Repository ────────────────────────────────────────────────
            IJobRepository repository = new InMemoryJobRepository();

            // ── 3. RetryHelper ───────────────────────────────────────────────
            RetryHelper retryHelper = new RetryHelper(loggerFactory.CreateLogger<RetryHelper>());

            // ── 4. ScraperService ────────────────────────────────────────────
            IScraperService scraperService = new ComputrabajoScraperService(
                repository,
                retryHelper,
                loggerFactory.CreateLogger<ComputrabajoScraperService>());

            // ── 5. ReportService ─────────────────────────────────────────────
            IReportService reportService = new ExcelReportService(
                loggerFactory.CreateLogger<ExcelReportService>());

            // ── Input del usuario (interactivo o por args) ────────────────────
            string searchTerm;
            int maxPages;

            if (args.Length >= 2
                && !string.IsNullOrWhiteSpace(args[0])
                && int.TryParse(args[1], out int parsedPages)
                && parsedPages >= 1 && parsedPages <= 5)
            {
                // Modo no-interactivo: args[0] = término, args[1] = páginas
                searchTerm = args[0].Trim();
                maxPages   = parsedPages;
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine($"  [modo no-interactivo] término=\"{searchTerm}\" páginas={maxPages}");
                Console.ResetColor();
            }
            else
            {
                searchTerm = ReadSearchTerm();
                maxPages   = ReadPageCount();
            }

            // Mostrar tiempo estimado antes de arrancar (transparencia con el usuario)
            int totalSeconds = maxPages * ApproxSecondsPerPage;
            TimeSpan estimated = TimeSpan.FromSeconds(totalSeconds);
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine($"  Buscando: \"{searchTerm}\" en {maxPages} página(s)");
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"  ⏱  Tiempo estimado: ~{estimated.Minutes}m {estimated.Seconds:D2}s " +
                              $"(~{ApproxSecondsPerPage}s por página + pausas anti-bloqueo)");
            Console.ResetColor();
            Console.WriteLine();

            // ── Scraping ─────────────────────────────────────────────────────
            IEnumerable<JobOffer> offers;
            try
            {
                offers = await scraperService.ScrapeAsync(searchTerm, maxPages);
            }
            catch (Exception ex)
            {
                // Error: algo grave pasó que no se recuperó con reintentos
                programLogger.LogError(ex, "Error fatal durante el scraping.");
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n  ✗ Error fatal: {ex.Message}");
                Console.ResetColor();
                ExitCleanly();
                return;
            }

            List<JobOffer> offerList = offers.ToList();

            if (offerList.Count == 0)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("\n  ⚠ No se encontraron ofertas. Posibles causas:");
                Console.WriteLine("      • El término no tiene coincidencias en Computrabajo CR");
                Console.WriteLine("      • Caracteres especiales que la URL no acepta (probá sin tildes/ñ)");
                Console.WriteLine("      • El sitio cambió su HTML (revisá los XPaths en Constants.cs)");
                Console.ResetColor();
                ExitCleanly();
                return;
            }

            // ── Resumen en consola ───────────────────────────────────────────
            PrintSummary(offerList);

            // ── Generar Excel ────────────────────────────────────────────────
            string excelPath = Path.Combine(
                Directory.GetCurrentDirectory(),
                $"reporte_ofertas_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");

            try
            {
                reportService.GenerateReport(offerList, excelPath);

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"\n  ✓ Reporte Excel guardado en:");
                Console.WriteLine($"    {excelPath}");
                Console.ResetColor();
            }
            catch (Exception ex)
            {
                programLogger.LogError(ex, "Error al generar el reporte Excel.");
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n  ✗ No se pudo generar el Excel: {ex.Message}");
                Console.WriteLine("    ¿El archivo ya está abierto en Excel?");
                Console.ResetColor();
            }

            ExitCleanly();
        }

        // ─────────────────────────────────────────────────────────────────────
        // Helpers de UI
        // ─────────────────────────────────────────────────────────────────────

        private static void PrintBanner()
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("╔══════════════════════════════════════════════╗");
            Console.WriteLine("║          JobScraper — Computrabajo CR        ║");
            Console.WriteLine("║     Proyecto educativo de Web Scraping       ║");
            Console.WriteLine("╚══════════════════════════════════════════════╝");
            Console.ResetColor();
            Console.WriteLine();
        }

        private static string ReadSearchTerm()
        {
            string? input = null;
            while (string.IsNullOrWhiteSpace(input))
            {
                Console.Write("  Término de búsqueda (ej: desarrollador C#, contador): ");
                input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input))
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("  El término no puede estar vacío.");
                    Console.ResetColor();
                    continue;
                }

                // Validación suave: términos muy cortos suelen dar miles de resultados
                // irrelevantes. Términos con caracteres de URL no se bloquean aquí
                // porque NormalizeSearchTerm los limpia.
                if (input.Trim().Length < 2)
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine("  ⚠ El término es muy corto (mínimo 2 caracteres). Probá algo más específico.");
                    Console.ResetColor();
                    input = null;
                }
            }
            return input.Trim();
        }

        private static int ReadPageCount()
        {
            int pages = 0;
            while (pages < 1 || pages > 5)
            {
                Console.Write("  Páginas a scrapear (1-5, cada una trae ~10-20 ofertas): ");
                string? input = Console.ReadLine();
                if (!int.TryParse(input, out pages) || pages < 1 || pages > 5)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("  Ingresá un número entero entre 1 y 5.");
                    Console.ResetColor();
                    pages = 0;
                }
            }
            return pages;
        }

        private static void PrintSummary(List<JobOffer> offers)
        {
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("═══════════════════════════════════════════════");
            Console.WriteLine("                    RESUMEN                   ");
            Console.WriteLine("═══════════════════════════════════════════════");
            Console.ResetColor();

            // Métricas principales
            Console.WriteLine($"  Total de ofertas encontradas: {offers.Count}");

            int withSalary = offers.Count(o => o.Salary != Constants.NotSpecified);
            if (withSalary > 0)
            {
                double pctSalary = (double)withSalary / offers.Count * 100;
                Console.WriteLine($"  Ofertas con salario publicado: {withSalary} ({pctSalary:F1}%)");
            }

            Console.WriteLine();
            Console.WriteLine("  Desglose por ubicación:");

            var byLocation = offers
                .GroupBy(o => o.Location)
                .OrderByDescending(g => g.Count());

            foreach (var group in byLocation)
            {
                double pct = (double)group.Count() / offers.Count * 100;
                Console.WriteLine($"    • {group.Key,-25} {group.Count(),3} ofertas  ({pct:F1}%)");
            }

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("═══════════════════════════════════════════════");
            Console.ResetColor();
        }

        /// <summary>
        /// Cierra la consola limpiamente. Si la salida es interactiva (terminal real)
        /// espera Enter para que el usuario pueda leer el reporte. Si es redirigida
        /// (pipe a archivo, ejecución desde VSCode con launch sin consola, etc.)
        /// sale de inmediato para no quedar colgado.
        /// </summary>
        private static void ExitCleanly()
        {
            // Console.IsOutputRedirected y IsInputRedirected sirven para detectar
            // si estamos en un terminal real o siendo ejecutados desde otro proceso
            bool isInteractive = !Console.IsOutputRedirected && !Console.IsInputRedirected
                                 && Environment.UserInteractive;

            if (isInteractive)
            {
                Console.WriteLine("\n  Presioná Enter para salir...");
                try { Console.ReadLine(); } catch { /* si no hay stdin, ignorar */ }
            }
        }
    }
}
