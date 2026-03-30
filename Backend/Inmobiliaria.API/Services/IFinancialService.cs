using System.Threading.Tasks;
using Inmobiliaria.API.DTOs.Simulacion;

namespace Inmobiliaria.API.Services
{
    public interface IFinancialService
    {
        Task<SimulacionResultDto> CalcularSimulacion(SimulacionInputDto input);
        Task<object> GuardarSimulacion(SimulacionInputDto input, int usuarioId, string? username);
        Task<object> ActualizarSimulacion(int id, SimulacionInputDto input, int usuarioId);
        Task<List<object>> ObtenerHistorial(int usuarioId);
        Task<bool> EliminarSimulacion(int id, int usuarioId);
    }
}
//TRAS
