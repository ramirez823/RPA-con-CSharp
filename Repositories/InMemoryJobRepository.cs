using System.Collections.Generic;
using JobScraper.Models;

namespace JobScraper.Repositories
{
    /// <summary>
    /// Implementación en memoria de IJobRepository.
    /// Usa List&lt;JobOffer&gt; internamente — simple, sin dependencias externas.
    /// Para este proyecto educativo es suficiente; los datos se pierden al cerrar el programa.
    /// </summary>
    public class InMemoryJobRepository : IJobRepository
    {
        // Lista interna — private para que nadie la manipule por fuera del contrato
        private readonly List<JobOffer> _offers = new List<JobOffer>();

        /// <inheritdoc/>
        public void Add(JobOffer offer)
        {
            _offers.Add(offer);
        }

        /// <inheritdoc/>
        // IReadOnlyList previene que código externo llame .Add() directamente
        // en la lista interna, forzando que pasen por Add() donde podríamos
        // agregar validaciones en el futuro.
        public IReadOnlyList<JobOffer> GetAll() => _offers.AsReadOnly();

        /// <inheritdoc/>
        public int Count => _offers.Count;

        /// <inheritdoc/>
        public void Clear() => _offers.Clear();
    }
}
