using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Microsoft.Extensions.Logging;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using OfficeOpenXml.Drawing.Chart;
using JobScraper.Models;

namespace JobScraper.Services
{
    /// <summary>
    /// Genera un reporte Excel con dos hojas usando EPPlus.
    /// EPPlus trabaja con ExcelPackage → ExcelWorkbook → ExcelWorksheet → ExcelRange.
    /// Cada celda se accede como worksheet.Cells[fila, columna] (base 1, no base 0).
    /// </summary>
    public class ExcelReportService : IReportService
    {
        private readonly ILogger<ExcelReportService> _logger;

        public ExcelReportService(ILogger<ExcelReportService> logger)
        {
            _logger = logger;
            // Requerido por EPPlus para uso no comercial — sin esto lanza LicenseException
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }

        /// <inheritdoc/>
        public void GenerateReport(IEnumerable<JobOffer> offers, string outputPath)
        {
            List<JobOffer> offerList = offers.ToList();
            _logger.LogInformation("Generando reporte Excel con {Count} ofertas en: {Path}",
                offerList.Count, outputPath);

            // ExcelPackage implementa IDisposable — using garantiza que libere los recursos
            using ExcelPackage package = new ExcelPackage();

            CreateOffersSheet(package, offerList);
            CreateSummarySheet(package, offerList);

            package.SaveAs(new System.IO.FileInfo(outputPath));
            _logger.LogInformation("Reporte guardado exitosamente.");
        }

        // ─────────────────────────────────────────────────────────────────────
        // Hoja 1: Ofertas
        // ─────────────────────────────────────────────────────────────────────

        // Constantes locales — definen el orden de columnas y sus anchos
        private const int ColNumber   = 1;
        private const int ColTitle    = 2;
        private const int ColCompany  = 3;
        private const int ColLocation = 4;
        private const int ColDate     = 5;
        private const int ColSalary   = 6;
        private const int ColUrl      = 7;
        private const int TotalCols   = 7;

        /// <summary>Crea la hoja principal con la tabla de ofertas.</summary>
        private void CreateOffersSheet(ExcelPackage package, List<JobOffer> offers)
        {
            ExcelWorksheet ws = package.Workbook.Worksheets.Add(Constants.ExcelSheetData);

            // ── Fila 1: Título del reporte ──────────────────────────────────
            ws.Cells[1, 1, 1, TotalCols].Merge = true;
            ws.Cells[1, 1].Value = "Ofertas Laborales — Computrabajo CR";
            ApplyTitleStyle(ws.Cells[1, 1, 1, TotalCols], Constants.ExcelColorHeaderDark);

            // ── Fila 2: vacía (espacio visual) ──────────────────────────────
            // (no hacemos nada, queda vacía por defecto)

            // ── Fila 3: Encabezados de columna ──────────────────────────────
            string[] headers = { "N°", "Título", "Empresa", "Ubicación", "Fecha", "Salario", "URL" };
            for (int col = 1; col <= headers.Length; col++)
            {
                ws.Cells[3, col].Value = headers[col - 1];
                ApplyHeaderStyle(ws.Cells[3, col], Constants.ExcelColorHeaderMedium);
            }

            // ── Filas 4+: Datos ──────────────────────────────────────────────
            for (int i = 0; i < offers.Count; i++)
            {
                int row = i + 4;  // Los datos empiezan en fila 4
                JobOffer offer = offers[i];

                bool isEvenRow = (i % 2 == 0);
                string bgColor = isEvenRow ? Constants.ExcelColorRowEven : Constants.ExcelColorRowOdd;

                ws.Cells[row, ColNumber  ].Value = i + 1;
                ws.Cells[row, ColTitle   ].Value = offer.Title;
                ws.Cells[row, ColCompany ].Value = offer.Company;
                ws.Cells[row, ColLocation].Value = offer.Location;
                ws.Cells[row, ColDate    ].Value = offer.Date;
                ws.Cells[row, ColSalary  ].Value = offer.Salary;

                // Columna URL: texto "Ver oferta" con hyperlink real
                if (!string.IsNullOrEmpty(offer.Url))
                {
                    ExcelRange urlCell = ws.Cells[row, ColUrl];
                    urlCell.Value = "Ver oferta";
                    urlCell.Hyperlink = new Uri(offer.Url);
                    urlCell.Style.Font.Color.SetColor(ColorTranslator.FromHtml("#" + Constants.ExcelColorLink.Substring(2)));
                    urlCell.Style.Font.UnderLine = true;
                }
                else
                {
                    ws.Cells[row, ColUrl].Value = Constants.NotSpecified;
                }

                // Aplicar color de fila alternado a todas las celdas de la fila
                ApplyRowStyle(ws.Cells[row, 1, row, TotalCols], bgColor);
            }

            // ── Fila de totales ──────────────────────────────────────────────
            int totalRow = offers.Count + 4;
            // Merge de A:F (N°..Salario), la URL queda fuera
            ws.Cells[totalRow, ColNumber, totalRow, ColSalary].Merge = true;
            ws.Cells[totalRow, ColNumber].Value = $"Total de ofertas: {offers.Count}";
            ws.Cells[totalRow, ColNumber].Style.Font.Bold = true;
            ws.Cells[totalRow, ColNumber, totalRow, TotalCols].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells[totalRow, ColNumber, totalRow, TotalCols].Style.Fill.BackgroundColor
                .SetColor(ColorTranslator.FromHtml("#" + Constants.ExcelColorTotal.Substring(2)));
            ApplyBorderToRange(ws.Cells[totalRow, ColNumber, totalRow, TotalCols]);

            // ── Autofit columnas (N°..Salario) — la URL queda con ancho fijo ──
            for (int col = 1; col <= ColSalary; col++)
            {
                ws.Column(col).AutoFit();
            }
            ws.Column(ColUrl).Width = Constants.ExcelUrlColumnWidth;

            // Borde fino en toda la tabla (encabezados + datos + totales)
            ApplyBorderToRange(ws.Cells[3, ColNumber, totalRow, TotalCols]);
        }

        // ─────────────────────────────────────────────────────────────────────
        // Hoja 2: Resumen
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>Crea la hoja de resumen con tabla de ubicaciones y gráfico de barras.</summary>
        private void CreateSummarySheet(ExcelPackage package, List<JobOffer> offers)
        {
            ExcelWorksheet ws = package.Workbook.Worksheets.Add(Constants.ExcelSheetSummary);

            // ── Título ───────────────────────────────────────────────────────
            ws.Cells[1, 1, 1, 3].Merge = true;
            ws.Cells[1, 1].Value = "Resumen por Ubicación";
            ApplyTitleStyle(ws.Cells[1, 1, 1, 3], Constants.ExcelColorHeaderDark);

            // ── Encabezados de la tabla resumen ──────────────────────────────
            ws.Cells[3, 1].Value = "Ubicación";
            ws.Cells[3, 2].Value = "Cantidad";
            ws.Cells[3, 3].Value = "Porcentaje";
            for (int col = 1; col <= 3; col++)
            {
                ApplyHeaderStyle(ws.Cells[3, col], Constants.ExcelColorHeaderMedium);
            }

            // ── Datos agrupados por ubicación ────────────────────────────────
            var grouped = offers
                .GroupBy(o => o.Location)
                .OrderByDescending(g => g.Count())
                .ToList();

            int dataStartRow = 4;
            for (int i = 0; i < grouped.Count; i++)
            {
                int row = dataStartRow + i;
                bool isEvenRow = (i % 2 == 0);
                string bgColor = isEvenRow ? Constants.ExcelColorRowEven : Constants.ExcelColorRowOdd;

                ws.Cells[row, 1].Value = grouped[i].Key;
                ws.Cells[row, 2].Value = grouped[i].Count();

                // Porcentaje: EPPlus acepta double, luego formateamos con ##.0%
                double percentage = offers.Count > 0
                    ? (double)grouped[i].Count() / offers.Count
                    : 0;
                ws.Cells[row, 3].Value = percentage;
                ws.Cells[row, 3].Style.Numberformat.Format = "##.0%";

                ApplyRowStyle(ws.Cells[row, 1, row, 3], bgColor);
            }

            int lastDataRow = dataStartRow + grouped.Count - 1;
            ApplyBorderToRange(ws.Cells[3, 1, lastDataRow, 3]);
            for (int col = 1; col <= 3; col++) ws.Column(col).AutoFit();

            // ── Gráfico de barras ────────────────────────────────────────────
            // EPPlus crea gráficos vinculados a rangos de celdas.
            // El gráfico se posiciona debajo de la tabla.
            if (grouped.Count > 0)
            {
                ExcelBarChart chart = (ExcelBarChart)ws.Drawings.AddChart(
                    "ChartDistribucion", eChartType.BarClustered);

                chart.Title.Text = "Distribución de Ofertas por Ubicación";

                // Serie: Eje X = ubicaciones (col 1), Eje Y = cantidades (col 2)
                ExcelChartSerie serie = chart.Series.Add(
                    ws.Cells[dataStartRow, 2, lastDataRow, 2],   // valores Y
                    ws.Cells[dataStartRow, 1, lastDataRow, 1]);  // etiquetas X

                serie.Header = "Ofertas";

                // Color de barras — EPPlus usa Color de System.Drawing
                ((ExcelBarChartSerie)serie).Fill.Color =
                    ColorTranslator.FromHtml("#2E75B6");

                // Posición: debajo de la tabla + 2 filas de margen
                chart.SetPosition(lastDataRow + 2, 0, 0, 0);
                chart.SetSize(Constants.ExcelChartWidthPixels, Constants.ExcelChartHeightPixels);
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // Helpers de estilo
        // ─────────────────────────────────────────────────────────────────────

        private static void ApplyTitleStyle(ExcelRange range, string bgColorArgb)
        {
            range.Style.Font.Size     = Constants.ExcelTitleFontSize;
            range.Style.Font.Bold     = true;
            range.Style.Font.Color.SetColor(Color.White);
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(ColorTranslator.FromHtml("#" + bgColorArgb.Substring(2)));
            range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            range.Style.VerticalAlignment   = ExcelVerticalAlignment.Center;
            range.Style.WrapText            = false;
        }

        private static void ApplyHeaderStyle(ExcelRange range, string bgColorArgb)
        {
            range.Style.Font.Bold     = true;
            range.Style.Font.Color.SetColor(Color.White);
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(ColorTranslator.FromHtml("#" + bgColorArgb.Substring(2)));
            range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            ApplyBorderToRange(range);
        }

        private static void ApplyRowStyle(ExcelRange range, string bgColorArgb)
        {
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(ColorTranslator.FromHtml("#" + bgColorArgb.Substring(2)));
            ApplyBorderToRange(range);
        }

        private static void ApplyBorderToRange(ExcelRange range)
        {
            range.Style.Border.Top.Style    = ExcelBorderStyle.Thin;
            range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            range.Style.Border.Left.Style   = ExcelBorderStyle.Thin;
            range.Style.Border.Right.Style  = ExcelBorderStyle.Thin;
        }
    }
}
