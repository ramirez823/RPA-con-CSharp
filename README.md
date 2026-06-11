# JobScraper — Web Scraper de Ofertas Laborales

Proyecto educativo en C# (.NET 8) que extrae ofertas de trabajo de
**Computrabajo Costa Rica** y genera un reporte Excel con tabla y gráfico.

> **Entorno de desarrollo:** Visual Studio Code + extensión de C#
> (no requiere Visual Studio 2022).

---

## Requisitos

| Herramienta | Detalle |
|---|---|
| **.NET SDK 8.0+** | Bajar de https://dotnet.microsoft.com/download |
| **Visual Studio Code** | Bajar de https://code.visualstudio.com/ |
| **Extensión C# (de Microsoft)** | Se instala desde el panel Extensions de VSCode |
| **Google Chrome** | Cualquier versión reciente (para scrapear) |
| **ChromeDriver** | Misma versión que tu Chrome (ver sección 1) |

---

## 1. Instalar las herramientas base

### 1.1 .NET SDK
1. Ir a https://dotnet.microsoft.com/download → **.NET 8.0 SDK** → bajar el instalador para Windows.
2. Ejecutar el instalador, siguiente → siguiente → finalizar.
3. Verificar en una **terminal nueva** (PowerShell o CMD):
   ```bash
   dotnet --version
   ```
   Debe mostrar `8.x.x` o superior. Si dice "no se reconoce el comando", reiniciar la PC.

### 1.2 VSCode + extensión C#
1. Instalar VSCode desde https://code.visualstudio.com/ (siguiente → siguiente → finalizar).
2. Abrir VSCode → click en el ícono de **Extensions** (panel izquierdo, cuadrado con cuatro cuadraditos) — o presionar `Ctrl+Shift+X`.
3. Buscar **"C#"** → instalar la extensión oficial **"C#" de Microsoft** (es la primera, tiene millones de instalaciones).
   - Esa sola extensión ya trae: IntelliSense, debugging, syntax highlighting, todo lo necesario.
   - **No hace falta instalar C# Dev Kit** (es opcional y de pago para algunas features avanzadas).

### 1.3 Google Chrome
Si ya lo tenés, perfecto. Si no, bajar de https://www.google.com/chrome/.

---

## 2. Verificar versión de Chrome y descargar ChromeDriver

El driver debe coincidir **EXACTAMENTE** con la versión de tu Chrome. Si no coincide, Selenium tira error al arrancar.

**Paso 1 — Ver tu versión de Chrome:**
- Abrí Chrome → menú `⋮` (tres puntos, arriba a la derecha) → **Ayuda** → **Acerca de Google Chrome**
- Anotá los primeros 3 números. Ejemplo: **`124.0.6367`**

**Paso 2 — Bajar el ChromeDriver matching:**
- Ir a https://googlechromelabs.github.io/chrome-for-testing/
- En la tabla buscar tu versión exacta (ej: `124.0.6367.115`)
- En la fila de tu versión, en la columna **"chromedriver"**, click en el link de **win64**
- Se descarga un ZIP

**Paso 3 — Extraer el `chromedriver.exe`:**
- Descomprimir el ZIP
- Adentro hay un archivo `chromedriver.exe`
- Moverlo a una carpeta que esté en el PATH. Las opciones más simples:
  - **`C:\Windows\System32\`** (ya está en el PATH, copy-paste ahí)
  - O crear una carpeta `C:\Tools\` y agregarla al PATH:
    1. Tecla Windows → escribir "variables de entorno" → Enter
    2. "Variables de entorno..." → en "Path" del usuario → "Editar..." → "Nuevo" → `C:\Tools`
    3. Mover el `chromedriver.exe` ahí

**Verificar que funciona** (terminal nueva):
```bash
chromedriver --version
```
Debe mostrar tu versión. Si dice "no se reconoce", revisá el paso 3 (PATH).

> **Nota:** El paquete NuGet `Selenium.WebDriver.ChromeDriver` también incluye un
> driver pre-empaquetado. Si tu Chrome es 124.x y el NuGet es 124.x, no hace falta
> descargar nada manualmente. Si hay mismatch de versiones, seguí los pasos de arriba.

---

## 3. Abrir el proyecto en VSCode

### 3.1 Clonar o copiar el código
Si tenés git:
```bash
git clone <url-del-repo>
cd JobScraper
```

Si no, descargar el ZIP del repo → extraer → abrir la carpeta extraída.

### 3.2 Abrir en VSCode
Dos opciones equivalentes:
- Doble click en `JobScraper.csproj` (VSCode lo abre automáticamente)
- O desde VSCode: **File → Open Folder...** → seleccionar la carpeta del proyecto

VSCode va a detectar el proyecto C# y activar la extensión. En la barra de estado
abajo a la derecha vas a ver algo como "C# Extension: Ready".

---

## 4. Compilar y correr desde la terminal integrada

> **Importante:** siempre desde la **terminal integrada de VSCode**
> (Terminal → New Terminal, o `Ctrl+ñ`). NO uses PowerShell/CMD de Windows por
> separado, porque VSCode necesita ver esos comandos para activar la extensión.

### 4.1 Restaurar paquetes NuGet (primera vez, o después de un `git pull`)
```bash
dotnet restore
```
Este comando baja todas las dependencias (Selenium, EPPlus, etc.) a una carpeta local.
**Es la parte clave que hace que VSCode reconozca los `using` y te muestre IntelliSense.**

### 4.2 Compilar (verificar que todo está OK)
```bash
dotnet build
```
Debe terminar con:
```
Build succeeded.
    0 Warning(s)
    0 Error(s)
```
Si hay errores, revisar la sección Troubleshooting al final.

### 4.3 Correr el programa
**Modo interactivo** (te pregunta término y páginas por consola):
```bash
dotnet run
```

**Modo no-interactivo** (le pasa los datos por argumentos, sin prompts):
```bash
dotnet run -- "contador" 3
```
- `args[0]` = término de búsqueda (entre comillas si tiene espacios)
- `args[1]` = cantidad de páginas (1-5)

El programa mostrará el tiempo estimado y empezará a scrapear. Al finalizar
genera un Excel `reporte_ofertas_YYYYMMDD_HHMMSS.xlsx` en la misma carpeta.

---

## 5. Flujo de trabajo típico en VSCode

1. Abrir VSCode en la carpeta del proyecto
2. Abrir terminal integrada (`Ctrl+ñ`)
3. La primera vez (o tras cambios en dependencias):
   ```bash
   dotnet restore
   ```
4. Cada vez que quieras probar cambios:
   ```bash
   dotnet build       # compila y detecta errores
   dotnet run         # ejecuta
   ```
5. Si VSCode no te muestra IntelliSense en algún archivo, corré `dotnet build`
   otra vez — la extensión C# lo necesita para indexar los assemblies.

---

## 6. Estructura del proyecto

```
JobScraper/
├── JobScraper.csproj          # Configuración del proyecto y NuGet packages
├── Program.cs                 # Punto de entrada. Instancia y coordina todo.
├── Constants.cs               # Todos los "magic strings": URLs, XPaths, colores Excel
│
├── Models/
│   └── JobOffer.cs            # Clase de datos. Representa una oferta laboral.
│
├── Repositories/
│   ├── IJobRepository.cs      # Interfaz: contrato de almacenamiento
│   └── InMemoryJobRepository.cs # Implementación: guarda en List<JobOffer>
│
├── Services/
│   ├── IScraperService.cs         # Interfaz: contrato del scraper
│   ├── ComputrabajoScraperService.cs # Implementación con Selenium
│   ├── IReportService.cs          # Interfaz: contrato del generador de reportes
│   └── ExcelReportService.cs      # Implementación con EPPlus
│
└── Utils/
    ├── WebDriverFactory.cs    # Crea y configura el ChromeDriver
    └── RetryHelper.cs         # Política de reintentos con Polly
```

---

## 7. Patrón de diseño: Repository + Service

```
Program.cs
    │
    ├── instancia ──→ InMemoryJobRepository  (implementa IJobRepository)
    │                      │
    ├── instancia ──→ ComputrabajoScraperService  (implementa IScraperService)
    │                      │ usa
    │                      ├──→ IJobRepository   (almacena las ofertas)
    │                      └──→ RetryHelper      (reintentos con Polly)
    │
    └── instancia ──→ ExcelReportService  (implementa IReportService)
                           │ lee
                           └──→ List<JobOffer>  (los datos scrapeados)
```

**Flujo de datos:**
```
  Usuario → Program → ScraperService → ChromeDriver → Computrabajo
                                    ↓
                              JobOffer extraída
                                    ↓
                           IJobRepository.Add()
                                    ↓
                           IReportService.GenerateReport()
                                    ↓
                            reporte_ofertas_FECHA.xlsx
```

**Por qué interfaces:**
`ComputrabajoScraperService` depende de `IJobRepository`, no de
`InMemoryJobRepository`. Si en el futuro queremos guardar en base de datos,
creamos `SqlJobRepository : IJobRepository` y cambiamos **una sola línea**
en `Program.cs`. El scraper no se entera del cambio.

---

## 8. Troubleshooting

### ❌ `dotnet` no se reconoce como comando
**Causa:** .NET SDK no se instaló bien, o la terminal no se refrescó.
**Solución:**
1. Cerrar TODAS las terminales y VSCode
2. Abrir una terminal nueva y probar `dotnet --version`
3. Si sigue sin funcionar, reinstalar el SDK de https://dotnet.microsoft.com/download

### ❌ `chromedriver` no se reconoce / `SessionNotCreatedException: Chrome version must be between X and Y`
**Causa:** La versión del ChromeDriver no coincide con tu Chrome instalado, o no está en el PATH.
**Solución:**
1. Verificá tu versión de Chrome: menú `⋮` → Ayuda → Acerca de
2. Descargá el ChromeDriver matching desde https://googlechromelabs.github.io/chrome-for-testing/
3. Poné el `chromedriver.exe` en una carpeta del PATH (ver sección 2, paso 3)
4. Reiniciá VSCode y la terminal

### ❌ VSCode no muestra IntelliSense / los `using` aparecen en rojo
**Causa:** La extensión C# no terminó de indexar el proyecto.
**Solución:**
1. Abrí la terminal integrada (`Ctrl+ñ`)
2. Corré:
   ```bash
   dotnet restore
   dotnet build
   ```
3. Esperá a que el build termine. La extensión detectará los assemblies.
4. Si sigue sin funcionar: click derecho en la carpeta del proyecto en VSCode →
   "Restart OmniSharp" (o reiniciar VSCode).

### ❌ El sitio no carga / `WebDriverTimeoutException`
**Causa:** Computrabajo tardó más de 10 segundos en responder, o los selectores
XPath cambiaron.
**Solución:**
1. Verificá que `cr.computrabajo.com` carga en tu browser normalmente
2. Abrí Chrome → F12 → Inspector → verificá que los XPaths en `Constants.cs`
   coincidan con el HTML actual del sitio
3. Aumentá `WebDriverTimeoutSeconds` en `Constants.cs` si tu internet es lento

### ❌ `IOException: The process cannot access the file... because it is being used`
**Causa:** El archivo Excel ya existe y está abierto en Excel.
**Solución:** Cerrá el archivo en Excel antes de correr el programa.
El nombre incluye timestamp (`reporte_ofertas_20240601_143022.xlsx`) para
evitar este problema entre ejecuciones.

### ❌ `dotnet build` tira error de compilación
**Causa:** Algún error de sintaxis o import en el código.
**Solución:**
1. Leé el error — VSCode marca la línea exacta con un squiggly rojo
2. Si dice "type or namespace not found", corré `dotnet restore` y volvé a buildear
3. Si dice "feature XYZ is not available in C# X", revisá que tenés .NET 8 SDK
   (`dotnet --version`)

---

## 9. Verificar los selectores XPath (paso obligatorio)

Los XPaths en `Constants.cs` pueden quedar desactualizados si Computrabajo
rediseña su HTML. Para verificarlos:

1. Abrí `cr.computrabajo.com` en Chrome
2. Buscá cualquier término (ej: "contador")
3. Presioná `F12` → tab "Elements"
4. Click derecho sobre el título de una oferta → "Inspect"
5. Compará la **estructura** del article con la documentada en `Constants.cs`:
   ```
   <h2>           → <a class="js-o-link"> TÍTULO
   <p>            → EMPRESA (puede tener estrellas + link interno)
   <p>            → UBICACIÓN (con <span class="mr10"> adentro)
   <div>          → SALARIO (opcional, con icono i_salary)
   <p>            → FECHA ("Hace 2 días", "Ayer", etc.)
   ```
6. Si la estructura cambió, actualizá las constantes correspondientes.
   **Importante:** actualmente la navegación es por **posición** (`p[1]`, `p[2]`)
   no por nombre de clase, porque Computrabajo usa clases hasheadas que cambian
   con cada deploy.

---

## 10. NuGet packages utilizados

| Package | Versión | Para qué |
|---|---|---|
| `Selenium.WebDriver` | 4.20 | API principal de Selenium |
| `Selenium.WebDriver.ChromeDriver` | 124.x | Driver de Chrome incluido |
| `CsvHelper` | 33.x | (disponible para exportar CSV adicional) |
| `EPPlus` | 7.3 | Generar archivo Excel |
| `Microsoft.Extensions.Logging.Console` | 8.0 | Logging estructurado |
| `Polly` | 8.4 | Retry logic con espera exponencial |
