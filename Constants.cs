namespace JobScraper
{
    /// <summary>
    /// Centraliza todos los "magic strings" y valores fijos del proyecto.
    /// Regla: si un literal aparece más de una vez, va aquí.
    /// Ventaja: cambiar la URL base o un color de Excel requiere editar UN solo lugar.
    /// </summary>
    public static class Constants
    {
        // ─── URLs ────────────────────────────────────────────────────────────
        public const string BaseUrl        = "https://cr.computrabajo.com";
        public const string SearchUrlTemplate = "https://cr.computrabajo.com/trabajo-de-{0}?p={1}";
        // {0} = término de búsqueda con guiones (ej: "desarrollador-c-")
        // {1} = número de página

        // ─── Selenium / Timeouts ─────────────────────────────────────────────
        public const int WebDriverTimeoutSeconds  = 10;
        public const int BlockDetectionMinBodyLen = 500;   // Si el body tiene menos chars → posible bloqueo
        public const int BlockWaitSeconds         = 15;    // Espera al detectar bloqueo

        // ─── XPaths de Computrabajo ───────────────────────────────────────────
        // ⚠️  IMPORTANTE PARA ESTUDIANTES:
        // Estos selectores fueron verificados contra el HTML real de Computrabajo CR.
        // El sitio rediseñó sus clases (ya no usa 'title_offer', 'company_name', etc.),
        // por lo que ahora se navega por POSICIÓN dentro de la tarjeta, no por clase.
        //
        // Cómo verificar: Abrí cr.computrabajo.com en Chrome → F12 → Inspector
        // → click derecho sobre el elemento → "Copy > Copy XPath".
        //
        // Estructura actual verificada de un <article class="box_offer">:
        //   <h2>           → <a class="js-o-link"> TÍTULO
        //   <p>            → EMPRESA (puede tener estrellas + link interno)
        //   <p>            → UBICACIÓN (con <span class="mr10"> adentro)
        //   <div>          → SALARIO (opcional, con icono i_salary)
        //   <p>            → FECHA ("Hace 2 días", "Ayer", etc.)
        //
        // Por qué XPath y no CSS selector: XPath permite navegar por posición
        // y hacia ARRIBA en el árbol, lo que CSS no puede.

        /// <summary>Contenedor de cada tarjeta de oferta en la lista de resultados.</summary>
        public const string XPathJobCards  = "//article[contains(@class,'box_offer')]";

        /// <summary>Título del puesto. Único selector estable: el <a> con clase js-o-link
        /// está SIEMPRE adentro del primer <h2> del article.</summary>
        public const string XPathTitle     = ".//h2//a[contains(@class,'js-o-link')]";

        /// <summary>Enlace de la oferta (atributo href del título). Mismo nodo que XPathTitle.</summary>
        public const string XPathTitleLink = ".//h2//a[contains(@class,'js-o-link')]";

        /// <summary>Nombre de la empresa. Computrabajo pone la empresa en el PRIMER <p> del article,
        /// y la ubicación en el SEGUNDO. La empresa puede ser texto plano o un <a> con
        /// atributo offer-grid-article-company-url (cuando la empresa tiene página propia).</summary>
        public const string XPathCompany   = ".//p[1]";

        /// <summary>Ubicación. Está en el SEGUNDO <p>, dentro de un <span class="mr10">.
        /// Importante: NO usar //p[contains(@class,'fs16')] porque matchea también la empresa
        /// (que también es fs16) y devuelve el campo equivocado.</summary>
        public const string XPathLocation  = ".//p[2]//span[@class='mr10']";

        /// <summary>Salario (opcional). Está en un <div> con clase fs13 mt15 que contiene
        /// el icono i_salary. Si la oferta no muestra salario, este nodo no existe.</summary>
        public const string XPathSalary    = ".//div[contains(@class,'fs13') and contains(@class,'mt15')]//span[contains(@class,'i_salary')]/..";

        /// <summary>Fecha de publicación. Último <p> con clase fs13 fc_aux.
        /// Texto típico: "Hace 2 días", "Ayer", "Hace 13 horas".</summary>
        public const string XPathDate      = ".//p[contains(@class,'fs13') and contains(@class,'fc_aux')]";

        /// <summary>Input del buscador principal (cargo o categoría).</summary>
        public const string XPathSearchBox    = "//input[@id='prof-cat-search-input']";

        /// <summary>Botón de buscar.</summary>
        public const string XPathSearchButton = "//button[@id='search-button']";

        /// <summary>Indicador de "no hay resultados". Computrabajo muestra un mensaje
        /// cuando la búsqueda no devuelve ofertas; el contenedor tiene clase 'alert'.</summary>
        public const string XPathNoResults = "//div[contains(@class,'alert') and contains(@class,'b_primary_inv')]";

        // ─── Colores Excel (formato ARGB sin #) ──────────────────────────────
        public const string ExcelColorHeaderDark   = "FF1F3864";  // Azul oscuro — fila título
        public const string ExcelColorHeaderMedium = "FF2E75B6";  // Azul medio — encabezados columna
        public const string ExcelColorRowEven      = "FFD9E1F2";  // Azul claro — filas pares
        public const string ExcelColorRowOdd       = "FFFFFFFF";  // Blanco     — filas impares
        public const string ExcelColorTotal        = "FFF2F2F2";  // Gris claro — fila totales
        public const string ExcelColorLink         = "FF0563C1";  // Azul link

        // ─── Excel — Dimensiones ─────────────────────────────────────────────
        public const int ExcelUrlColumnWidth     = 15;
        public const int ExcelChartWidthPixels   = 600;
        public const int ExcelChartHeightPixels  = 400;
        public const int ExcelTitleFontSize      = 18;

        // ─── Nombres de hojas Excel ───────────────────────────────────────────
        public const string ExcelSheetData    = "Ofertas";
        public const string ExcelSheetSummary = "Resumen";

        // ─── Retry ───────────────────────────────────────────────────────────
        public const int RetryCount         = 3;
        public const int RetryBaseDelaySeconds = 2;  // Exponential: 2s, 4s, 8s

        // ─── Misc ─────────────────────────────────────────────────────────────
        public const string NotSpecified    = "No especificado";
        public static readonly string[] BlockKeywords = { "blocked", "captcha", "access denied", "acceso denegado" };
    }
}
