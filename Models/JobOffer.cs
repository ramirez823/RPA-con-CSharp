using System;

namespace JobScraper.Models
{
    /// <summary>
    /// Representa una oferta laboral extraída de Computrabajo.
    /// Todos los campos son strings para simplificar la serialización a CSV/Excel.
    /// </summary>
    public class JobOffer
    {
        /// <summary>Título del puesto, ej: "Desarrollador C# Senior"</summary>
        public string Title    { get; set; } = string.Empty;

        /// <summary>Nombre de la empresa. Puede ser "No especificado" si el HTML no lo incluye.</summary>
        public string Company  { get; set; } = "No especificado";

        /// <summary>Ciudad o región, ej: "San José". Puede ser "No especificado".</summary>
        public string Location { get; set; } = "No especificado";

        /// <summary>Fecha de publicación tal como aparece en el sitio, ej: "Hace 2 días".</summary>
        public string Date     { get; set; } = "No especificado";

        /// <summary>Salario publicado, ej: "1 000 000,00 ₡ (Mensual)". Si la oferta no
        /// muestra salario, queda como "No especificado".</summary>
        public string Salary   { get; set; } = "No especificado";

        /// <summary>URL completa de la oferta en Computrabajo.</summary>
        public string Url      { get; set; } = string.Empty;

        /// <summary>Número de página del que se extrajo esta oferta (para debugging).</summary>
        public int    PageNumber { get; set; }

        /// <summary>Timestamp de cuando fue scrapeada esta oferta.</summary>
        public DateTime ScrapedAt { get; set; } = DateTime.Now;
    }
}
