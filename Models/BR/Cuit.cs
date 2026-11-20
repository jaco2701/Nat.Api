using Applet.Nat.Api.DC;
using Applet.Nat.Api.Ifaces;
using Applet.Nat.Api.Static;
using Microsoft.Playwright;
using Nat.API.Models.BR;
using Nat.API.Properties;
using Newtonsoft.Json;
using System.Text;
namespace Applet.Nat.Api.Br.Models
{
    public class Cuit
    {
        #region CONSTRUCT
        public Cuit() { }
        public Cuit(long vivlngCuit, NatContext vioContext, IConfiguration? vioConfiguration = null)
        {
            mioContext = vioContext;
            if (vioConfiguration != null)
                mioConfiguration = vioConfiguration;
            CuitModel lioCuitModel = mioContext.Cuits.Find(vivlngCuit);
            if (lioCuitModel == null)
                throw new Exception($"CUIT {vivlngCuit} {Resources.lioE_ObjectNoM}");
            ioDcModel = lioCuitModel;
        }
        public Cuit(CuitModel vioCuitModel, NatContext vioContext, IConfiguration vioConfiguration)
        {
            mioConfiguration = vioConfiguration;
            mioContext = vioContext;
            ioDcModel = vioCuitModel;
        }
        #endregion
        #region PUBLIC PROPS
        public CuitModel ioDcModel { get; set; }
        public CuitCnfg? ioCnfg
        {
            get
            {
                return JsonConvert.DeserializeObject<CuitCnfg>(Encoding.UTF8.GetString(Convert.FromBase64String(Format.UnCompress(ioDcModel.ivstrCnfg ?? string.Empty, Encoding.UTF8))));
            }
        }
        public eTask ieTask { get; set; }
        #endregion
        #region PRIVATE PROPS
        private IConfiguration mioConfiguration;
        private NatContext mioContext;
        #endregion
        #region PUBLICS METHODS
        public void SetDC(NatContext vioContext)
        {
            mioContext = vioContext;
        }

        public async Task Task()
        {
            switch (ieTask)
            {
                case eTask.Delete:
                    mioContext.Cuits.Remove(ioDcModel);
                    mioContext.SaveChanges();
                    break;
                case eTask.Save:
                    CuitModel lioDbCuitModel = mioContext.Cuits.Find(ioDcModel.ivlngCuit);
                    if (lioDbCuitModel != null)
                    {
                        lioDbCuitModel.ivstrCuitRS = ioDcModel.ivstrCuitRS;
                        lioDbCuitModel.ivstrCnfg = ioDcModel.ivstrCnfg;
                        mioContext.Cuits.Update(lioDbCuitModel);
                    }
                    else
                        mioContext.Cuits.Add(ioDcModel);
                    mioContext.SaveChanges();
                    break;
                case eTask.GetDocRec:
                    string cuit = "23218611699";
                    string claveFiscal = "Martin2025";
                    string fechaDesde = "01/10/2026";
                    string fechaHasta = "28/11/2026";


                    string LoginUrl = "https://auth.afip.gob.ar/contribuyente_/login.xhtml";

                    var playwright = await Playwright.CreateAsync();
                    var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
                    {
                        Channel = "msedge",
                        Headless = false,
                        SlowMo = 500 // Retraso de 500ms entre acciones para simular comportamiento humano
                    });

                    var context = await browser.NewContextAsync();
                    var page = await context.NewPageAsync();

                    try
                    {
                        // ─── 1. LOGIN ───────────────────────────────────────────────
                        await page.GotoAsync(LoginUrl);

                        // Paso 1: Ingresar CUIT
                        await page.FillAsync("#F1\\:username", cuit);
                        await page.ClickAsync("#F1\\:btnSiguiente");

                        // Ingreso de Clave Fiscal
                        await page.FillAsync("#F1\\:password", claveFiscal);
                        await page.ClickAsync("#F1\\:btnIngresar");
                        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

                        //// Paso 3 (opcional): Segundo factor / OTP
                        //var otpInput = page.Locator("#otp, input[name='otp'], input[name='token']");
                        //if (await otpInput.CountAsync() > 0)
                        //{
                        //    if (otp == null)
                        //    {
                        //        // Esperar que el usuario ingrese el código manualmente
                        //        Console.WriteLine("⚠️  Se requiere código OTP. Ingresalo en el navegador...");
                        //        await otpInput.First.WaitForAsync(new LocatorWaitForOptions
                        //        {
                        //            State = WaitForSelectorState.Visible,
                        //            Timeout = 60000
                        //        });
                        //        // Dar tiempo al usuario para tipear
                        //        await Task.Delay(10000);
                        //    }
                        //    else
                        //    {
                        //        await otpInput.First.FillAsync(otp);
                        //        await page.ClickAsync("button[type='submit']");
                        //    }
                        //}

                        // Esperar redirección al portal
                        await page.WaitForURLAsync("**/portal**", new PageWaitForURLOptions { Timeout = 30000 });
                        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

                        // ─── 2. NAVEGAR A MIS COMPROBANTES ──────────────────────────
                        // Opción A: Usar el buscador del portal
                        var buscador = page.Locator("input[placeholder*='busca'], input[name*='search'], #buscador");
                        if (await buscador.CountAsync() > 0)
                        {
                            await buscador.First.FillAsync("Mis Comprobantes");
                            await buscador.First.PressAsync("Enter");
                            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

                            // Clic en el resultado
                            await page.ClickAsync("text=Mis Comprobantes");
                            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
                        }
                        // ─── 3. SELECCIONAR "EMITIDOS" ──────────────────────────────
                        await page.ClickAsync("text=Emitidos");
                        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

                        // ─── 4. APLICAR FILTROS (opcional) ──────────────────────────
                        if (!string.IsNullOrEmpty(fechaDesde))
                        {
                            var desde = page.Locator("input[name*='fechaDesde'], input[placeholder*='Desde'], #desde");
                            if (await desde.CountAsync() > 0)
                                await desde.First.FillAsync(fechaDesde);
                        }

                        if (!string.IsNullOrEmpty(fechaHasta))
                        {
                            var hasta = page.Locator("input[name*='fechaHasta'], input[placeholder*='Hasta'], #hasta");
                            if (await hasta.CountAsync() > 0)
                                await hasta.First.FillAsync(fechaHasta);
                        }

                        // Aplicar filtros
                        var btnFiltrar = page.Locator("button:has-text('Filtrar'), button:has-text('Buscar'), button:has-text('Consultar')");
                        if (await btnFiltrar.CountAsync() > 0)
                        {
                            await btnFiltrar.First.ClickAsync();
                            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
                        }

                        // ─── 5. EXTRAER DATOS ───────────────────────────────────────
                        // Opción A: Descargar CSV/Excel
                        var btnDescargar = page.Locator("a:has-text('CSV'), a:has-text('Excel'), button:has-text('Descargar'), a[download]");
                        if (await btnDescargar.CountAsync() > 0)
                        {
                            //using var downloadTask = page.WaitForDownloadAsync(btnDescargar.First.ClickAsync());
                            //var download = await downloadTask;
                            //string archivo = Path.Combine(Path.GetTempPath(), download.SuggestedFilename);
                            //await download.SaveAsAsync(archivo);
                            //Console.WriteLine($"✅ Descargado: {archivo}");
                        }

                        // Opción B: Extraer de la tabla HTML
                        //  return await ExtraerDeTabla(page);

                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"\n[ERROR] El proceso falló: {ex.Message}");
                    }
                    finally
                    {
                        await context.CloseAsync();
                        await browser.CloseAsync();
                    }
                    break;
            }
        }

        //private async Task<List<Comprobante>> ExtraerDeTabla(Page page)
        //{
        //    var comprobantes = new List<Comprobante>();
        //    var filas = page.Locator("table tbody tr");
        //    int totalFilas = await filas.CountAsync();

        //    for (int i = 0; i < totalFilas; i++)
        //    {
        //        var fila = filas.Nth(i);
        //        var celdas = fila.Locator("td");
        //        int totalCeldas = await celdas.CountAsync();

        //        if (totalCeldas >= 5)
        //        {
        //            comprobantes.Add(new Comprobante
        //            {
        //                Fecha = await celdas.Nth(0).InnerTextAsync(),
        //                Tipo = await celdas.Nth(1).InnerTextAsync(),
        //                PuntoVenta = await celdas.Nth(2).InnerTextAsync(),
        //                Numero = await celdas.Nth(3).InnerTextAsync(),
        //                Total = await celdas.Nth(4).InnerTextAsync()
        //            });
        //        }
        //    }

        //    return comprobantes;
        //}

        //private List<Comprobante> ParseCSV(string archivo)
        //{
        //    var result = new List<Comprobante>();
        //    var lineas = File.ReadAllLines(archivo);
        //    foreach (var linea in lineas.Skip(1)) // Saltar header
        //    {
        //        var cols = linea.Split(',');
        //        if (cols.Length >= 5)
        //        {
        //            result.Add(new Comprobante
        //            {
        //                Fecha = cols[0].Trim(),
        //                Tipo = cols[1].Trim(),
        //                PuntoVenta = cols[2].Trim(),
        //                Numero = cols[3].Trim(),
        //                Total = cols[4].Trim()
        //            });
        //        }
        //    }
        //    return result;
        //}


        //public class Comprobante
        //{
        //    public string Fecha { get; set; } = "";
        //    public string Tipo { get; set; } = "";
        //    public string PuntoVenta { get; set; } = "";
        //    public string Numero { get; set; } = "";
        //    public string Total { get; set; } = "";

        //    public override string ToString() =>
        //        $"{Fecha} | {Tipo} | PV {PuntoVenta} | N° {Numero} | ${Total}";
        //}


        public Encoding GetEncoding()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            if (ioCnfg?.coParameters.FirstOrDefault(x => x.ivstrId == "Encoding") == null)
                return Encoding.UTF8;
            if (int.TryParse(ioCnfg?.coParameters.FirstOrDefault(x => x.ivstrId == "Encoding")?.ivstrValue, out int livnum))
                return Encoding.GetEncoding(livnum);
            return Encoding.GetEncoding(ioCnfg?.coParameters.FirstOrDefault(x => x.ivstrId == "Encoding")?.ivstrValue);
        }
        public IDocsIO getIDocsIO()
        {
            IDocsIO liIDocsIO = null;
            eLoadMethod lioeLoadMethod;
            FileIO lioFileIO;
            lioeLoadMethod = (eLoadMethod)short.Parse(ioCnfg?.coParameters.FirstOrDefault(x => x.ivstrId == "LoadMethod")?.ivstrValue);
            switch (lioeLoadMethod)
            {
                case eLoadMethod.File:
                    lioFileIO = new FileIO(mioConfiguration);
                    lioFileIO.ivlngCuit = ioDcModel.ivlngCuit;
                    lioFileIO.ivstrPathIn = ioCnfg?.coParameters.FirstOrDefault(x => x.ivstrId == "InFolder")?.ivstrValue ?? string.Empty;
                    lioFileIO.ivstrPathOut = ioCnfg?.coParameters.FirstOrDefault(x => x.ivstrId == "OutFolder")?.ivstrValue ?? string.Empty;
                    lioFileIO.coFileExtensions = new string[] { ".txt" };
                    lioFileIO.ioMapper = ioCnfg.coServiceMappers.FirstOrDefault(x => x.ivstrWs == "rta");
                    liIDocsIO = lioFileIO;
                    break;
                case eLoadMethod.OracleCanonical:
                    OracleCanonical lioOracleCanonical = new OracleCanonical(mioConfiguration);
                    lioOracleCanonical.ivlngCuit = ioDcModel.ivlngCuit;
                    lioOracleCanonical.ivstrPathIn = ioCnfg?.coParameters.FirstOrDefault(x => x.ivstrId == "InFolder")?.ivstrValue ?? string.Empty;
                    lioOracleCanonical.ivstrPathOut = ioCnfg?.coParameters.FirstOrDefault(x => x.ivstrId == "OutFolder")?.ivstrValue ?? string.Empty;
                    lioOracleCanonical.ivstrUser = ioCnfg?.coParameters?.FirstOrDefault(x => x.ivstrId == "User")?.ivstrValue ?? string.Empty;
                    lioOracleCanonical.ivstrPass = ioCnfg?.coParameters?.FirstOrDefault(x => x.ivstrId == "Pass")?.ivstrValue ?? string.Empty;
                    lioOracleCanonical.ivstrEntityID = ioCnfg?.coParameters?.FirstOrDefault(x => x.ivstrId == "EntityID")?.ivstrValue ?? string.Empty;
                    lioOracleCanonical.ivnroDays = short.Parse(ioCnfg?.coParameters?.FirstOrDefault(x => x.ivstrId == "Days")?.ivstrValue ?? "0");
                    lioOracleCanonical.ivnroRows = short.Parse(ioCnfg?.coParameters?.FirstOrDefault(x => x.ivstrId == "Rows")?.ivstrValue ?? "0");
                    liIDocsIO = lioOracleCanonical;
                    break;
                case eLoadMethod.Api:
                case eLoadMethod.Manual:
                    ApiIO lioApiIO = new ApiIO(mioConfiguration, mioContext);
                    lioApiIO.ivlngCuit = ioDcModel.ivlngCuit;
                    lioApiIO.ioMapper = ioCnfg.coServiceMappers.FirstOrDefault(x => x.ivstrWs == "rta");
                    liIDocsIO = lioApiIO;
                    break;
                default:
                    break;
            }
            return liIDocsIO;
        }
        #endregion
        #region PRIVATE METHODS
        #endregion
    }
    public class CuitToLoadInfo
    {
        public Cuit? ioCuit { get; set; }
        public short ivnroLoadMethod { get; set; }
    }
}