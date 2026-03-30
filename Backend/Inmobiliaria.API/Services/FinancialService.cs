using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Inmobiliaria.API.DTOs.Simulacion;
using Inmobiliaria.API.Models;
using Microsoft.EntityFrameworkCore;

using System.Text.Json;

namespace Inmobiliaria.API.Services
{
    public class FinancialService : IFinancialService
    {
        private readonly InmobiliariaContext _context;
        private const int MaxIter = 1000;
        private const double Epsilon = 1e-14;

        public FinancialService(InmobiliariaContext context)
        {
            _context = context;
        }

        public async Task<object> GuardarSimulacion(SimulacionInputDto input, int usuarioId, string? username)
        {
            var cliente = await _context.Clientes.FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);
            if (cliente == null)
            {
                cliente = new Cliente { 
                    UsuarioId = usuarioId, 
                    Dni = usuarioId.ToString().PadLeft(8, '0'), 
                    Nombres = username ?? "Cliente Demo", 
                    Apellidos = "Demo", 
                    SueldoMensual = input.IngresoNeto ?? 5000m, 
                    IngresoNeto = input.IngresoNeto ?? 5000m, 
                    FechaNacimiento = new DateOnly(1990, 1, 1) 
                };
                _context.Clientes.Add(cliente);
            }
            else
            {
                cliente.IngresoNeto = input.IngresoNeto ?? cliente.IngresoNeto;
                cliente.SituacionLaboral = input.SituacionLaboral ?? cliente.SituacionLaboral;
                _context.Clientes.Update(cliente);
            }
            await _context.SaveChangesAsync();

            var resultado = await CalcularSimulacion(input);
            resultado.Moneda = input.Moneda;

            using var transaction = await _context.Database.BeginTransactionAsync();

            var nuevaPropiedad = new Propiedade { 
                Direccion = input.DireccionPropiedad, 
                PrecioVenta = input.PrecioVivienda,
                TasacionActivo = input.PrecioVivienda, 
                UbicacionGeografica = input.UbicacionGeografica, 
                TipoInmueble = input.TipoInmueble, 
                AreaTotal = input.AreaTotal,
                EsBonoVerde = input.AplicaBonoVerde,
                FlagBfh = input.AplicaBonoBuenPagador,
                FlagBonoVerde = input.AplicaBonoVerde,
                MonedaBase = input.Moneda
            };
            _context.Propiedades.Add(nuevaPropiedad);
            await _context.SaveChangesAsync();

            var nuevaConfig = new Configfinanciera {
                Moneda = input.Moneda,
                CuotaInicial = input.CuotaInicial > 0 ? input.CuotaInicial : (input.PrecioVivienda * (input.CuotaInicialPorcentaje / 100m)),
                PlazoMeses = input.PlazoMeses > 0 ? input.PlazoMeses : input.PlazoAnios * 12,
                TipoTasa = input.TipoTasa,
                TasaInteres = input.TasaInteres,
                DiasPorPeriodo = (input.DiasPorPeriodo > 0 ? input.DiasPorPeriodo : 30) * (input.MesesPorCuota > 0 ? input.MesesPorCuota : 1),
                DiasPorAnio = input.DiasPorAnio,
                TipoGracia = input.TipoGracia,
                MesesGracia = input.PeriodosGracia,
                CostesNotariales = input.CostesNotariales,
                CostesRegistrales = input.CostesRegistrales,
                Tasacion = input.Tasacion,
                Portes = input.Portes,
                GastosAdministracion = input.GastosAdministracion,
                PorcentajeDesgravamen = input.SeguroDesgravamenMensual,
                PorcentajeSeguroInmueble = input.SeguroRiesgoMensual,
                TasaDescuento = input.TasaDescuento,
                PrepagosJson = input.PagosAnticipados != null ? JsonSerializer.Serialize(input.PagosAnticipados) : null
            };
            _context.Configfinancieras.Add(nuevaConfig);
            await _context.SaveChangesAsync();

            var simulacionDb = new Simulacione
            {
                ClienteId = cliente.ClienteId,
                PropiedadId = nuevaPropiedad.PropiedadId,
                ConfigId = nuevaConfig.ConfigId,
                MontoPrestamo = (decimal)(input.PrecioVivienda - (input.CuotaInicial > 0 ? input.CuotaInicial : (input.PrecioVivienda * (input.CuotaInicialPorcentaje / 100m)))),
                TasaEfectivaAnual = resultado.TEA,
                Van = resultado.VAN,
                Tir = resultado.TIR,
                Tcea = resultado.TCEA,
                FechaSimulacion = DateTime.Now
            };

            _context.Simulaciones.Add(simulacionDb);
            await _context.SaveChangesAsync();

            var detallesDb = new List<Detallecronograma>();
            foreach (var d in resultado.Cronograma)
            {
                detallesDb.Add(new Detallecronograma { 
                    SimulacionId = simulacionDb.SimulacionId, 
                    NroCuota = d.NroCuota, 
                    TasaEfectivaPeriodo = d.TasaPeriodo, 
                    SaldoInicial = d.SaldoInicial, 
                    Interes = d.Interes, 
                    Amortizacion = d.Amortizacion, 
                    Cuota = d.Cuota, 
                    SeguroDesgravamen = d.SegDesgravamen, 
                    SeguroInmueble = d.SeguroRiesgo, 
                    CuotaTotal = d.CuotaTotal, 
                    SaldoFinal = d.SaldoFinal 
                });
            }

            _context.Detallecronogramas.AddRange(detallesDb);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return new { resultado = resultado, AdvertenciasRegulatorias = new List<string>() };
        }

        public async Task<object> ActualizarSimulacion(int id, SimulacionInputDto input, int usuarioId)
        {
            var cliente = await _context.Clientes.FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);
            if (cliente == null) throw new Exception("Cliente no encontrado.");

            cliente.IngresoNeto = input.IngresoNeto ?? cliente.IngresoNeto;
            cliente.SituacionLaboral = input.SituacionLaboral ?? cliente.SituacionLaboral;
            _context.Clientes.Update(cliente);

            var simulacionDb = await _context.Simulaciones
                .Include(s => s.Propiedad)
                .Include(s => s.Config)
                .Include(s => s.Detallecronogramas)
                .FirstOrDefaultAsync(s => s.SimulacionId == id && s.ClienteId == cliente.ClienteId);

            if (simulacionDb == null) throw new Exception("Simulación no encontrada.");

            var resultado = await CalcularSimulacion(input);
            resultado.Moneda = input.Moneda;

            using var transaction = await _context.Database.BeginTransactionAsync();

            if (simulacionDb.Propiedad != null)
            {
                simulacionDb.Propiedad.Direccion = input.DireccionPropiedad;
                simulacionDb.Propiedad.PrecioVenta = input.PrecioVivienda;
                simulacionDb.Propiedad.TasacionActivo = input.PrecioVivienda;
                simulacionDb.Propiedad.EsBonoVerde = input.AplicaBonoVerde;
                simulacionDb.Propiedad.FlagBfh = input.AplicaBonoBuenPagador;
                simulacionDb.Propiedad.FlagBonoVerde = input.AplicaBonoVerde;
                simulacionDb.Propiedad.MonedaBase = input.Moneda;
            }

            if (simulacionDb.Config != null)
            {
                simulacionDb.Config.Moneda = input.Moneda;
                simulacionDb.Config.CuotaInicial = input.CuotaInicial > 0 ? input.CuotaInicial : (input.PrecioVivienda * (input.CuotaInicialPorcentaje / 100m));
                simulacionDb.Config.PlazoMeses = input.PlazoMeses > 0 ? input.PlazoMeses : input.PlazoAnios * 12;
                simulacionDb.Config.TipoTasa = input.TipoTasa;
                simulacionDb.Config.TasaInteres = input.TasaInteres;
                simulacionDb.Config.DiasPorPeriodo = (input.DiasPorPeriodo > 0 ? input.DiasPorPeriodo : 30) * (input.MesesPorCuota > 0 ? input.MesesPorCuota : 1);
                simulacionDb.Config.DiasPorAnio = input.DiasPorAnio;
                simulacionDb.Config.TipoGracia = input.TipoGracia;
                simulacionDb.Config.MesesGracia = input.PeriodosGracia;
                simulacionDb.Config.CostesNotariales = input.CostesNotariales;
                simulacionDb.Config.CostesRegistrales = input.CostesRegistrales;
                simulacionDb.Config.Tasacion = input.Tasacion;
                simulacionDb.Config.Portes = input.Portes;
                simulacionDb.Config.GastosAdministracion = input.GastosAdministracion;
                simulacionDb.Config.PorcentajeDesgravamen = input.SeguroDesgravamenMensual;
                simulacionDb.Config.PorcentajeSeguroInmueble = input.SeguroRiesgoMensual;
                simulacionDb.Config.TasaDescuento = input.TasaDescuento;
                simulacionDb.Config.PrepagosJson = input.PagosAnticipados != null ? JsonSerializer.Serialize(input.PagosAnticipados) : null;
            }

            simulacionDb.MontoPrestamo = (decimal)(input.PrecioVivienda - (input.CuotaInicial > 0 ? input.CuotaInicial : (input.PrecioVivienda * (input.CuotaInicialPorcentaje / 100m))));
            simulacionDb.TasaEfectivaAnual = resultado.TEA;
            simulacionDb.Van = resultado.VAN;
            simulacionDb.Tir = resultado.TIR;
            simulacionDb.Tcea = resultado.TCEA;
            simulacionDb.FechaSimulacion = DateTime.Now;

            _context.Detallecronogramas.RemoveRange(simulacionDb.Detallecronogramas);
            await _context.SaveChangesAsync();

            var detallesDb = new List<Detallecronograma>();
            foreach (var d in resultado.Cronograma)
            {
                detallesDb.Add(new Detallecronograma { 
                    SimulacionId = simulacionDb.SimulacionId, 
                    NroCuota = d.NroCuota, 
                    TasaEfectivaPeriodo = d.TasaPeriodo, 
                    SaldoInicial = d.SaldoInicial, 
                    Interes = d.Interes, 
                    Amortizacion = d.Amortizacion, 
                    Cuota = d.Cuota, 
                    SeguroDesgravamen = d.SegDesgravamen, 
                    SeguroInmueble = d.SeguroRiesgo, 
                    CuotaTotal = d.CuotaTotal, 
                    SaldoFinal = d.SaldoFinal 
                });
            }

            _context.Detallecronogramas.AddRange(detallesDb);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return new { resultado = resultado, AdvertenciasRegulatorias = new List<string>() };
        }

        public async Task<List<object>> ObtenerHistorial(int usuarioId)
        {
            var cliente = await _context.Clientes.FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);
            if (cliente == null) return new List<object>();

            var simulacionesDb = await _context.Simulaciones
                .AsNoTracking()
                .Include(s => s.Propiedad)
                .Include(s => s.Config)
                .Include(s => s.Cliente)
                .Include(s => s.Detallecronogramas)
                .Where(s => s.ClienteId == cliente.ClienteId)
                .OrderByDescending(s => s.FechaSimulacion)
                .ToListAsync();

            return simulacionesDb.Select(s => new
            {
                s.SimulacionId,
                DireccionPropiedad = s.Propiedad != null ? s.Propiedad.Direccion : "Sin Nombre",
                PrecioVivienda = s.Propiedad != null ? s.Propiedad.PrecioVenta : 0m,
                ValorTasacion = s.Propiedad != null ? s.Propiedad.TasacionActivo : 0m,
                s.FechaSimulacion,
                s.MontoPrestamo,
                s.Tcea,
                s.Van,
                s.Tir,
                PlazoMeses = s.Config != null ? s.Config.PlazoMeses : 0,
                Moneda = s.Config != null ? s.Config.Moneda : "PEN",
                CuotaInicial = s.Config != null ? s.Config.CuotaInicial : 0m,
                CuotaInicialPorcentaje = (s.Propiedad != null && s.Propiedad.PrecioVenta > 0 && s.Config != null) ? Math.Round((s.Config.CuotaInicial / s.Propiedad.PrecioVenta) * 100, 2) : 0m,
                IngresoNeto = s.Cliente != null ? s.Cliente.IngresoNeto : 0m,
                SituacionLaboral = s.Cliente != null ? s.Cliente.SituacionLaboral : "Dependiente",
                TipoInmueble = s.Propiedad != null ? s.Propiedad.TipoInmueble : "Departamento",
                AreaTotal = s.Propiedad != null ? s.Propiedad.AreaTotal : 0m,
                TasaInteres = s.Config != null ? s.Config.TasaInteres : 0m,
                TipoTasa = s.Config != null ? s.Config.TipoTasa : "Efectiva",
                DiasPorPeriodo = s.Config != null ? (s.Config.DiasPorPeriodo ?? 30) / ((s.Config.DiasPorPeriodo ?? 30) >= 30 ? ((s.Config.DiasPorPeriodo ?? 30) / 30) : 1) : 30,
                DiasPorAnio = s.Config != null ? s.Config.DiasPorAnio : 360,
                MesesPorCuota = s.Config != null ? ((s.Config.DiasPorPeriodo ?? 30) >= 30 ? ((s.Config.DiasPorPeriodo ?? 30) / 30) : 1) : 1,
                TipoGracia = s.Config != null ? s.Config.TipoGracia : "Sin Gracia",
                PeriodosGracia = s.Config != null ? s.Config.MesesGracia : 0,
                CostesNotariales = s.Config != null ? s.Config.CostesNotariales : 0m,
                CostesRegistrales = s.Config != null ? s.Config.CostesRegistrales : 0m,
                Tasacion = s.Config != null ? s.Config.Tasacion : 0m,
                GastosAdministracion = s.Config != null ? s.Config.GastosAdministracion : 0m,
                Portes = s.Config != null ? s.Config.Portes : 0m, 
                SeguroDesgravamenMensual = s.Config != null ? s.Config.PorcentajeDesgravamen : 0m,
                SeguroRiesgoMensual = s.Config != null ? s.Config.PorcentajeSeguroInmueble : 0m,
                TasaDescuento = s.Config != null ? s.Config.TasaDescuento : 12.5m,
                AplicaBonoBuenPagador = s.Propiedad != null && s.Propiedad.FlagBfh.HasValue ? s.Propiedad.FlagBfh.Value : false,
                AplicaBonoVerde = s.Propiedad != null && s.Propiedad.EsBonoVerde.HasValue ? s.Propiedad.EsBonoVerde.Value : false,
                PagosAnticipados = s.Config != null && !string.IsNullOrEmpty(s.Config.PrepagosJson) ? JsonSerializer.Deserialize<Dictionary<int, decimal>>(s.Config.PrepagosJson, (JsonSerializerOptions?)null) : new Dictionary<int, decimal>(),
                Detalles = s.Detallecronogramas.OrderBy(d => d.NroCuota).Select(d => new { d.NroCuota, TasaPeriodo = d.TasaEfectivaPeriodo, SaldoInicial = d.SaldoInicial, Interes = d.Interes, Amortizacion = d.Amortizacion, Cuota = d.Cuota, SegDesgravamen = d.SeguroDesgravamen, SeguroRiesgo = d.SeguroInmueble, CuotaTotal = d.CuotaTotal, SaldoFinal = d.SaldoFinal }).ToList()
            }).ToList<object>();
        }

        public async Task<bool> EliminarSimulacion(int id, int usuarioId)
        {
            var cliente = await _context.Clientes.FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);
            if (cliente == null) return false;

            var simulacion = await _context.Simulaciones.FindAsync(id);
            if (simulacion == null || simulacion.ClienteId != cliente.ClienteId) return false;

            var detalles = _context.Detallecronogramas.Where(d => d.SimulacionId == id);
            _context.Detallecronogramas.RemoveRange(detalles);
            
            var config = await _context.Configfinancieras.FindAsync(simulacion.ConfigId);
            if (config != null) _context.Configfinancieras.Remove(config);
            
            var prop = await _context.Propiedades.FindAsync(simulacion.PropiedadId);
            if (prop != null) _context.Propiedades.Remove(prop);
            
            _context.Simulaciones.Remove(simulacion);

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<SimulacionResultDto> CalcularSimulacion(SimulacionInputDto input)
        {
            var resultado = new SimulacionResultDto();

            double montoPrestamo = (double)(input.PrecioVivienda - input.CuotaInicial);

            if (input.AplicaBonoBuenPagador)
            {
                var bono = await _context.Maestrobonos
                    .FirstOrDefaultAsync(b => b.TipoBono == "Bono Buen Pagador" && input.PrecioVivienda >= b.ValorViviendaMin && input.PrecioVivienda <= b.ValorViviendaMax);
                
                if (bono != null)
                {
                    montoPrestamo -= (double)bono.ValorBono;
                }
            }

            if (input.AplicaBonoVerde)
            {
                var bonoVerde = await _context.Maestrobonos
                    .FirstOrDefaultAsync(b => b.TipoBono == "Bono Verde" && input.PrecioVivienda >= b.ValorViviendaMin && input.PrecioVivienda <= b.ValorViviendaMax);
                
                if (bonoVerde != null)
                {
                    montoPrestamo -= (double)bonoVerde.ValorBono;
                }
            }

            double gastosIniciales = (double)(input.CostesNotariales + input.CostesRegistrales + input.Tasacion);

            int diasPorPeriodo = input.DiasPorPeriodo <= 0 ? 30 : input.DiasPorPeriodo;
            int diasPorAnio = input.DiasPorAnio <= 0 ? 360 : input.DiasPorAnio;
            double periodosPorAnio = (double)diasPorAnio / diasPorPeriodo;

            double tea = (double)(input.TipoTasa == "Nominal"
                ? ConvertirTasaNominalAEfectiva(input.TasaInteres / 100, periodosPorAnio)
                : input.TasaInteres / 100);

            resultado.TEA = (decimal)Math.Round(tea, 15);

            double tep = Math.Pow(1 + tea, (double)(diasPorPeriodo * input.MesesPorCuota) / diasPorAnio) - 1;

            double tasaDesgravamen = (double)(input.SeguroDesgravamenMensual / 100m);
            double montoSeguroRiesgo = (double)(input.ValorTasacion * (input.SeguroRiesgoMensual / 100m));
            double dPortes = (double)input.Portes;
            double dGastosAdmin = (double)input.GastosAdministracion;

            int mesesTotales = input.PlazoMeses > 0 ? input.PlazoMeses : input.PlazoAnios * 12;
            int totalCuotas = (int)Math.Ceiling((double)mesesTotales / input.MesesPorCuota);

            if (input.TipoGracia != "Sin Gracia" && input.PeriodosGracia >= totalCuotas)
            {
                throw new InvalidOperationException($"El periodo de gracia ({input.PeriodosGracia} periodos) no puede ser mayor o igual al plazo total del crédito ({totalCuotas} cuotas).");
            }

            int mesesGraciaReales = input.PeriodosGracia * input.MesesPorCuota;
            int limiteMeses = (input.AplicaBonoBuenPagador || input.AplicaBonoVerde || input.AplicaTechoPropio) ? 12 : 6;
            
            if (mesesGraciaReales > limiteMeses)
            {
                resultado.AdvertenciaRiesgo = $"ALERTA DE RIESGO COMERCIAL: El periodo de gracia solicitado ({mesesGraciaReales} meses) excede el límite máximo estándar permitido por políticas bancarias ({limiteMeses} meses). La simulación es matemáticamente válida, pero requiere aprobación de comité de riesgos.";
            }

            resultado.Cronograma = GenerarCronogramaFrances(
                montoPrestamo, tep,
                totalCuotas,
                input.TipoGracia, input.PeriodosGracia,
                tasaDesgravamen, montoSeguroRiesgo, dPortes, dGastosAdmin,
                input.PagosAnticipados, input.TipoPrepago,
                input.IncrementoTasaFutura, input.CuotaInicioAjuste, input.MesesPorCuota
            );

            if (resultado.Cronograma.Any()) {
                var cuotaRepresentativa = resultado.Cronograma.FirstOrDefault(c => c.Amortizacion > 0) ?? resultado.Cronograma.Last();
                resultado.CuotaMensualReferencial = Math.Round(cuotaRepresentativa.CuotaTotal - cuotaRepresentativa.SegDesgravamen - cuotaRepresentativa.SeguroRiesgo - cuotaRepresentativa.Portes - cuotaRepresentativa.GastosAdministracion, 15);
            }

            resultado.TotalAmortizacion = (decimal)Math.Round((double)resultado.Cronograma.Sum(x => x.Amortizacion), 15);
            resultado.TotalIntereses = (decimal)Math.Round((double)resultado.Cronograma.Sum(x => x.Interes), 15);
            resultado.TotalSeguros = (decimal)Math.Round((double)resultado.Cronograma.Sum(x => x.SegDesgravamen + x.SeguroRiesgo), 15);
            resultado.TotalPortes = (decimal)Math.Round((double)resultado.Cronograma.Sum(x => x.Portes), 15);
            resultado.TotalGastosAdmin = (decimal)Math.Round((double)resultado.Cronograma.Sum(x => x.GastosAdministracion), 15);

            var flujosDeCaja = new List<decimal>();
            flujosDeCaja.Add((decimal)-montoPrestamo);

            foreach (var cuota in resultado.Cronograma)
            {
                flujosDeCaja.Add(cuota.CuotaTotal);
            }

            decimal tirPeriodo = CalcularTIR(flujosDeCaja);

            int diasPorPeriodoReal = (input.DiasPorPeriodo > 0 ? input.DiasPorPeriodo : 30) * (input.MesesPorCuota > 0 ? input.MesesPorCuota : 1);
            int dAnio = input.DiasPorAnio > 0 ? input.DiasPorAnio : 360;
            double factorCapitalizacion = (double)dAnio / (double)diasPorPeriodoReal;

            decimal tcea = (decimal)Math.Pow(1.0 + (double)tirPeriodo, factorCapitalizacion) - 1.0m;

            resultado.TIR = Math.Round(tirPeriodo, 15);
            resultado.TCEA = Math.Round(tcea, 15);

            var flujosCajaDouble = new List<double> { -montoPrestamo };
            flujosCajaDouble.AddRange(resultado.Cronograma.Select(p => (double)p.CuotaTotal));

            double cokAnual = (double)(input.TasaDescuento / 100m);
            double cokPeriodoReal = Math.Pow(1 + cokAnual, (double)diasPorPeriodoReal / dAnio) - 1;

            resultado.VAN = (decimal)Math.Round(CalcularVANativo(cokPeriodoReal, flujosCajaDouble), 15);

            return resultado;
        }

        private decimal CalcularTIR(List<decimal> flujos)
        {
            if (flujos == null || flujos.Count < 2) return 0m;
            
            double x0 = 0.01;
            double x1 = 0.10;
            double tol = 1e-9;
            int maxIter = 1000;
            int iter = 0;

            double f0 = Npv(x0, flujos);
            double f1 = Npv(x1, flujos);

            while (iter < maxIter && Math.Abs(f1 - f0) >= 1e-14)
            {
                double x2 = x1 - f1 * (x1 - x0) / (f1 - f0);
                
                if (Math.Abs(x2 - x1) < tol) return (decimal)x2;

                x0 = x1;
                x1 = x2;
                f0 = f1;
                f1 = Npv(x1, flujos);
                iter++;
            }
            return 0m;
        }

        private double Npv(double rate, List<decimal> flujos)
        {
            double npv = 0;
            for (int i = 0; i < flujos.Count; i++)
            {
                npv += (double)flujos[i] / Math.Pow(1.0 + rate, i);
            }
            return npv;
        }

        private decimal ConvertirTasaNominalAEfectiva(decimal tna, double periodosPorAnio)
        {
            return (decimal)Math.Round(Math.Pow(1 + (double)tna / periodosPorAnio, periodosPorAnio) - 1, 15);
        }

        public double CalcularVANativo(double tasaDescuento, List<double> flujos)
        {
            double van = 0;
            for (int t = 0; t < flujos.Count; t++)
            {
                van += flujos[t] / Math.Pow(1 + tasaDescuento, t);
            }
            return van;
        }

        public double CalcularTIRnativo(List<double> flujos)
        {
            double tir = CalcularTIR_NewtonRaphson(flujos);
            if (double.IsNaN(tir))
            {
                tir = CalcularTIR_Biseccion(flujos);
            }
            return tir;
        }

        private double CalcularTIR_NewtonRaphson(List<double> flujos)
        {
            double tir = 0.01;
            for (int i = 0; i < MaxIter; i++)
            {
                double van = 0;
                double derivada = 0;
                for (int t = 0; t < flujos.Count; t++)
                { 
                    double factor = Math.Pow(1 + tir, t);
                    van += flujos[t] / factor;
                    if (t > 0)
                    {
                        derivada -= t * flujos[t] / Math.Pow(1 + tir, t + 1);
                    }
                }
                if (Math.Abs(van) < Epsilon) return tir;
                if (derivada == 0) return double.NaN;
                
                double nuevaTir = tir - van / derivada;
                if (nuevaTir <= -1.0) nuevaTir = -0.99;
                if (nuevaTir > 2.0) nuevaTir = 2.0;
                
                tir = nuevaTir;
            }
            return double.NaN;
        }

        private double CalcularTIR_Biseccion(List<double> flujos)
        {
            double low = -0.99, high = 1.0;
            double vanLow = CalcularVANativo(low, flujos);
            double vanHigh = CalcularVANativo(high, flujos);
            
            if (Math.Sign(vanLow) == Math.Sign(vanHigh)) return 0.0;

            for (int i = 0; i < MaxIter; i++)
            {
                double mid = (low + high) / 2;
                double vanMid = CalcularVANativo(mid, flujos);
                
                if (Math.Abs(vanMid) < Epsilon) return mid;
                
                if (Math.Sign(vanMid) == Math.Sign(vanLow))
                {
                    low = mid;
                    vanLow = vanMid;
                }
                else
                {
                    high = mid;
                    vanHigh = vanMid;
                }
            }
            return double.NaN;
        }

        public decimal CalcularTCEA(double tirPeriodo, double periodosPorAnio)//TRAS
        {
            return (decimal)Math.Round(Math.Pow(1 + tirPeriodo, periodosPorAnio) - 1, 15);
        }

        private List<DetalleCronogramaDto> GenerarCronogramaFrances(
            double saldoCapital, double tasaMensual, int totalCuotas, string tipoGracia,
            int periodosGracia, double tasaDesgravamen, double montoSeguroRiesgo,
            double portes, double gastosAdmin, Dictionary<int, decimal>? pagosAnticipados, string tipoPrepago,
            decimal incrementoTasaFutura, int cuotaInicioAjuste, int mesesPorCuota)
        {
            var cronograma = new List<DetalleCronogramaDto>();
            double saldoInicialPeriodo = saldoCapital;

            for (int i = 1; i <= periodosGracia; i++)
            {
                double interes = saldoInicialPeriodo * tasaMensual;
                double segDesgravamen = saldoInicialPeriodo * tasaDesgravamen;
                double cuotaTotal;
                double saldoInicialActual = saldoInicialPeriodo;

                if (tipoGracia == "Total")
                {
                    saldoInicialPeriodo += interes;
                    cuotaTotal = segDesgravamen + montoSeguroRiesgo + portes + gastosAdmin;
                }
                else
                {
                    cuotaTotal = interes + segDesgravamen + montoSeguroRiesgo + portes + gastosAdmin;
                }

                cronograma.Add(new DetalleCronogramaDto
                {
                    NroCuota = i,
                    SaldoInicial = (decimal)Math.Round(saldoInicialActual, 15),
                    Interes = (decimal)Math.Round(interes, 15),
                    Amortizacion = 0,
                    SegDesgravamen = (decimal)Math.Round(segDesgravamen, 15),
                    SeguroRiesgo = (decimal)Math.Round(montoSeguroRiesgo, 15),
                    Portes = (decimal)Math.Round(portes, 15),
                    GastosAdministracion = (decimal)Math.Round(gastosAdmin, 15),
                    CuotaTotal = (decimal)Math.Round(cuotaTotal, 15),
                    SaldoFinal = (decimal)Math.Round(saldoInicialPeriodo, 15),
                    TasaPeriodo = (decimal)Math.Round(tasaMensual, 15)
                });
            }

            int cuotasRestantes = totalCuotas - periodosGracia;
            if (cuotasRestantes > 0)
            {
                double cuotaFijaR = saldoInicialPeriodo * (Math.Pow(1 + tasaMensual, cuotasRestantes) * tasaMensual)
                                     / (Math.Pow(1 + tasaMensual, cuotasRestantes) - 1);

                int iterCuota = 1;
                while (iterCuota <= cuotasRestantes && saldoInicialPeriodo > 0)
                {
                    int nroCuota = iterCuota + periodosGracia;

                    if (cuotaInicioAjuste > 0 && nroCuota == cuotaInicioAjuste && incrementoTasaFutura > 0)
                    {
                        double incrementoPeriodo = (double)incrementoTasaFutura / 100.0 / 12.0 * mesesPorCuota;
                        tasaMensual += incrementoPeriodo;
                        int periodosRestantesAjuste = cuotasRestantes - iterCuota + 1;
                        if (periodosRestantesAjuste > 0)
                        {
                            cuotaFijaR = saldoInicialPeriodo * (Math.Pow(1 + tasaMensual, periodosRestantesAjuste) * tasaMensual)
                                         / (Math.Pow(1 + tasaMensual, periodosRestantesAjuste) - 1);
                        }
                    }

                    double interes = saldoInicialPeriodo * tasaMensual;
                    double amortizacion = cuotaFijaR - interes;
                    double segDesgravamen = saldoInicialPeriodo * tasaDesgravamen;

                    if (iterCuota == cuotasRestantes)
                    {
                        amortizacion = saldoInicialPeriodo;
                    }

                    double cuotaTotal = cuotaFijaR + segDesgravamen + montoSeguroRiesgo + portes + gastosAdmin;

                    double pagoExtra = 0;
                    if (pagosAnticipados != null && pagosAnticipados.ContainsKey(nroCuota))
                    {
                        pagoExtra = (double)pagosAnticipados[nroCuota];
                    }

                    amortizacion += pagoExtra;
                    cuotaTotal += pagoExtra;

                    double saldoFinal = saldoInicialPeriodo - amortizacion;

                    if (saldoFinal <= 0)
                    {
                        amortizacion = saldoInicialPeriodo;
                        saldoFinal = 0;
                        cuotaTotal = amortizacion + interes + segDesgravamen + montoSeguroRiesgo + portes + gastosAdmin;
                    }

                    cronograma.Add(new DetalleCronogramaDto
                    {
                        NroCuota = nroCuota,
                        SaldoInicial = (decimal)Math.Round(saldoInicialPeriodo, 15),
                        Interes = (decimal)Math.Round(interes, 15),
                        Amortizacion = (decimal)Math.Round(amortizacion, 15),
                        SegDesgravamen = (decimal)Math.Round(segDesgravamen, 15),
                        SeguroRiesgo = (decimal)Math.Round(montoSeguroRiesgo, 15),
                        Portes = (decimal)Math.Round(portes, 15),
                        GastosAdministracion = (decimal)Math.Round(gastosAdmin, 15),
                        CuotaTotal = (decimal)Math.Round(cuotaTotal, 15),
                        SaldoFinal = (decimal)Math.Round(saldoFinal, 15),
                        TasaPeriodo = (decimal)Math.Round(tasaMensual, 15)
                    });

                    saldoInicialPeriodo = saldoFinal;

                    if (saldoFinal > 0 && pagoExtra > 0 && tipoPrepago == "ReducirCuota")
                    {
                        int periodosRestantes = cuotasRestantes - iterCuota;
                        if (periodosRestantes > 0)
                        {
                            cuotaFijaR = saldoFinal * (Math.Pow(1 + tasaMensual, periodosRestantes) * tasaMensual)
                                         / (Math.Pow(1 + tasaMensual, periodosRestantes) - 1);
                        }
                    }

                    iterCuota++;
                }

                var ultimaCuota = cronograma.Last();
                if (ultimaCuota.SaldoFinal != 0.00m)
                {
                    if (Math.Abs(ultimaCuota.SaldoFinal) > 0.01m)
                    {
                        throw new InvalidOperationException($"Inconsistencia Matemática en Cronograma. El descuadre de {ultimaCuota.SaldoFinal:F15} supera el umbral de centavos.");
                    }
                    decimal ajuste = ultimaCuota.SaldoFinal;
                    ultimaCuota.Amortizacion += ajuste;
                    ultimaCuota.CuotaTotal += ajuste;
                    ultimaCuota.SaldoFinal = 0.00m;
                }
            }
            return cronograma;
        }
    }
}