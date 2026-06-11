using System.Collections.Generic;
using JobScraper.Models;

namespace JobScraper.Services
{
    /// <summary>
    /// Contrato del servicio de generación de reportes.
    /// Desacoplado del formato de salida: hoy es Excel, mañana podría ser PDF.
    /// </summary>
    public interface IReportService
    {
        /// <summary>
        /// Genera un reporte con las ofertas dadas y lo guarda en la ruta especificada.
        /// </summary>
        /// <param name="offers">Colección de ofertas a incluir en el reporte</param>
        /// <param name="outputPath">Ruta completa del archivo de salida, ej: "C:\reporte.xlsx"</param>
        void GenerateReport(IEnumerable<JobOffer> offers, string outputPath);
    }
}
