using System.Collections.Generic;
using JobScraper.Models;

namespace JobScraper.Repositories
{
    /// <summary>
    /// Define el contrato de almacenamiento de ofertas.
    ///
    /// Por qué interfaz y no clase directamente:
    /// Si mañana queremos guardar en base de datos (SqlJobRepository) o en un
    /// archivo JSON (JsonJobRepository), Program.cs NO cambia — solo se
    /// intercambia la implementación. Esto es el principio de inversión de
    /// dependencias (D de SOLID) en su forma más simple.
    /// </summary>
    public interface IJobRepository
    {
        /// <summary>Agrega una oferta al almacenamiento.</summary>
        void Add(JobOffer offer);

        /// <summary>Retorna todas las ofertas guardadas hasta el momento.</summary>
        IReadOnlyList<JobOffer> GetAll();

        /// <summary>Total de ofertas almacenadas.</summary>
        int Count { get; }

        /// <summary>Elimina todas las ofertas (útil para pruebas).</summary>
        void Clear();
    }
}
