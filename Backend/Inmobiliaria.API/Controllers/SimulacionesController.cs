using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Inmobiliaria.API.DTOs.Simulacion;
using Inmobiliaria.API.Services;

namespace Inmobiliaria.API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class SimulacionesController : ControllerBase
    {
        private readonly IFinancialService _financialService;
        private readonly ILogger<SimulacionesController> _logger;

        public SimulacionesController(IFinancialService financialService, ILogger<SimulacionesController> logger)
        {
            _financialService = financialService;
            _logger = logger;
        }

        [HttpPost("calcular")]
        public async Task<IActionResult> CalcularYGuardarSimulacion([FromBody] SimulacionInputDto input)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int usuarioId)) return Unauthorized();

                var username = User.FindFirst(ClaimTypes.Name)?.Value;
                var result = await _financialService.GuardarSimulacion(input, usuarioId, username);
                
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al calcular y guardar la simulación.");
                return StatusCode(500, new { message = "Se produjo un error al procesar la simulación. Inténtelo de nuevo más tarde." });
            }
        }

        [HttpGet("historial")]
        public async Task<IActionResult> ObtenerHistorial()
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int usuarioId)) return Unauthorized();

                var historial = await _financialService.ObtenerHistorial(usuarioId);
                return Ok(historial);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el historial.");
                return StatusCode(500, new { message = "No se pudo recuperar el historial. Inténtelo de nuevo más tarde." });
            }
        }

        [HttpPut("actualizar/{id}")]
        public async Task<IActionResult> ActualizarSimulacion(int id, [FromBody] SimulacionInputDto input)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int usuarioId)) return Unauthorized();

                var result = await _financialService.ActualizarSimulacion(id, input, usuarioId);
                return Ok(result);
            }
            catch (Exception ex) 
            { 
                _logger.LogError(ex, "Error al actualizar la simulación {SimulacionId}", id);
                return StatusCode(500, new { message = "No se pudo actualizar la simulación. Inténtelo de nuevo más tarde." }); 
            }
        }

        [HttpDelete("eliminar/{id}")]
        public async Task<IActionResult> EliminarSimulacion(int id)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int usuarioId)) return Unauthorized();

                var success = await _financialService.EliminarSimulacion(id, usuarioId);
                if (!success) return NotFound();

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar la simulación {SimulacionId}", id);
                return StatusCode(500, new { message = "No se pudo eliminar la simulación. Inténtelo de nuevo más tarde." });
            }
        }
    }
}
