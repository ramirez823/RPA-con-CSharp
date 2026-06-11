using System.Collections.Generic;
using System.Threading.Tasks;
using JobScraper.Models;

namespace JobScraper.Services
{
    /// <summary>
    /// Contrato del servicio de scraping.
    /// La interfaz no sabe nada de Selenium, XPaths ni Computrabajo —
    /// eso lo encapsula la implementación concreta.
    /// </summary>
    public interface IScraperService
    {
        /// <summary>
        /// Scrapea ofertas laborales para el término dado.
        /// </summary>
        /// <param name="searchTerm">Término a buscar, ej: "desarrollador c#"</param>
        /// <param name="maxPages">Cantidad de páginas a recorrer (1–5)</param>
        /// <returns>Colección de ofertas encontradas</returns>
        Task<IEnumerable<JobOffer>> ScrapeAsync(string searchTerm, int maxPages);
    }
}
