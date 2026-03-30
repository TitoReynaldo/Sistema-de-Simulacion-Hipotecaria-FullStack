<script setup>
import { computed, ref } from 'vue'
import { useSimulacionStore } from '../stores/simulacionStore'
import AlertasRegulatorias from '../components/AlertasRegulatorias.vue'
import ResultadosSimulacion from '../components/ResultadosSimulacion.vue'
import CronogramaPagos from '../components/CronogramaPagos.vue'
import { formatCurrency } from '../utils/formatters'

const simulacionStore = useSimulacionStore()

// Asegurar valores por defecto
if (!simulacionStore.input.precioVivienda) simulacionStore.input.precioVivienda = 250000
if (!simulacionStore.input.cuotaInicialPorcentaje) simulacionStore.input.cuotaInicialPorcentaje = 20
if (!simulacionStore.input.tasaInteres) simulacionStore.input.tasaInteres = 10.8
if (!simulacionStore.input.tipoTasa) simulacionStore.input.tipoTasa = 'Efectiva'
if (!simulacionStore.input.plazoMeses) simulacionStore.input.plazoMeses = 240
if (!simulacionStore.input.tipoPrepago) simulacionStore.input.tipoPrepago = 'ReducirCuota'
if (!simulacionStore.input.pagosAnticipados) simulacionStore.input.pagosAnticipados = {}
if (!simulacionStore.input.mesesPorCuota) simulacionStore.input.mesesPorCuota = 1
if (simulacionStore.input.incrementoTasaFutura === undefined)
  simulacionStore.input.incrementoTasaFutura = 0
if (simulacionStore.input.cuotaInicioAjuste === undefined)
  simulacionStore.input.cuotaInicioAjuste = 0

const formatMonedaNormal = (val) => formatCurrency(val, simulacionStore.input.moneda)

const plazoAnios = computed({
  get: () => Number((simulacionStore.input.plazoMeses / 12).toFixed(2)),
  set: (newVal) => {
    if (newVal >= 0) {
      simulacionStore.input.plazoMeses = Math.round(newVal * 12)
    }
  },
})

const totalCuotasCalculadas = computed(() => {
  const mesesTotales = simulacionStore.input.plazoMeses || 0
  const mesesPorCuota = simulacionStore.input.mesesPorCuota || 1
  return Math.ceil(mesesTotales / mesesPorCuota)
})

const alertaGraciaRiesgo = computed(() => {
  const periodos = simulacionStore.input.periodosGracia
  if (!periodos || periodos <= 0) return null

  const mesesPorCuota = simulacionStore.input.mesesPorCuota || 1
  const mesesReales = periodos * mesesPorCuota

  const bonoBBP = simulacionStore.input.aplicaBonoBuenPagador
  const bonoVerde = simulacionStore.input.aplicaBonoVerde
  const bonoTechoPropio = simulacionStore.input.aplicaTechoPropio

  const limiteMeses = bonoBBP || bonoVerde || bonoTechoPropio ? 12 : 6

  if (mesesReales > limiteMeses) {
    return `⚠️ Equivale a ${mesesReales} meses. Excede el límite bancario (${limiteMeses} meses).`
  }
  return null
})

const nuevoPrepagoCuota = ref(null)
const nuevoPrepagoMonto = ref(null)

const agregarPrepago = () => {
  if (nuevoPrepagoCuota.value && nuevoPrepagoMonto.value > 0) {
    simulacionStore.input.pagosAnticipados[nuevoPrepagoCuota.value] = nuevoPrepagoMonto.value
    nuevoPrepagoCuota.value = null
    nuevoPrepagoMonto.value = null
  }
}

const eliminarPrepago = (cuota) => {
  delete simulacionStore.input.pagosAnticipados[cuota]
}

const calcularSimulacion = async () => {
  await simulacionStore.calcular()
}

const limpiarFormulario = () => {
  simulacionStore.resetearResultados()
}
</script>

<template>
  <div class="simulador-container">
    <section class="panel input-panel">
      <div class="panel-header-flex">
        <h2 class="panel-title-inline">
          Configuración del Crédito (Modelo BCP)
        </h2>
        <input
          v-model="simulacionStore.input.direccionPropiedad"
          type="text"
          placeholder="Añadir Nombre de la Propiedad..."
          class="propiedad-input"
        />
      </div>

      <form @submit.prevent="calcularSimulacion" class="simulador-form">
        <div class="fieldsets-grid">
          <fieldset class="form-fieldset" :disabled="simulacionStore.modoLectura">
            <legend>Datos del Préstamo</legend>
            <div class="form-row">
              <div class="form-group">
                <label>Precio de Venta {{ simulacionStore.input.moneda === 'USD' ? '($)' : '(S/)' }}</label>
                <input v-model.number="simulacionStore.input.precioVivienda" type="number" step="0.01" required min="1" />
              </div>
              <div class="form-group">
                <label>Valor de Tasación {{ simulacionStore.input.moneda === 'USD' ? '($)' : '(S/)' }}</label>
                <input v-model.number="simulacionStore.input.valorTasacion" type="number" step="0.01" required min="1" />
              </div>
            </div>

            <div class="form-row">
              <div class="form-group">
                <label>Cuota Inicial (%)</label>
                <input v-model.number="simulacionStore.input.cuotaInitialPorcentaje" type="number" step="0.01" required min="0" max="100" />
              </div>
              <div class="form-group">
                <label>Tipo de Tasa</label>
                <select v-model="simulacionStore.input.tipoTasa" class="form-control">
                  <option value="Efectiva">Efectiva</option>
                  <option value="Nominal">Nominal</option>
                </select>
              </div>
            </div>

            <div class="form-row">
              <div class="form-group">
                <label>Tasa de Interés (%)</label>
                <input v-model.number="simulacionStore.input.tasaInteres" type="number" step="0.000000000000001" required />
              </div>
              <div class="form-group">
                <label>Frecuencia de Pago</label>
                <select v-model.number="simulacionStore.input.mesesPorCuota" class="form-control">
                  <option :value="1">Mensual</option>
                  <option :value="2">Bimestral</option>
                  <option :value="3">Trimestral</option>
                  <option :value="4">Cuatrimestral</option>
                  <option :value="6">Semestral</option>
                  <option :value="12">Anual</option>
                </select>
                <span class="helper-text-small">Total cuotas: <strong>{{ totalCuotasCalculadas }}</strong></span>
              </div>
            </div>

            <div class="form-row">
              <div class="form-group">
                <label>Días x Periodo Base</label>
                <input v-model.number="simulacionStore.input.diasPorPeriodo" type="number" required min="1" />
              </div>
              <div class="form-group">
                <label>Días x Año</label>
                <select v-model.number="simulacionStore.input.diasPorAnio" class="form-control">
                  <option :value="360">360</option>
                  <option :value="365">365</option>
                </select>
              </div>
            </div>

            <div class="form-row">
              <div class="form-group">
                <label>Plazo (Meses)</label>
                <input v-model.number="simulacionStore.input.plazoMeses" type="number" min="12" max="360" required />
              </div>
              <div class="form-group">
                <label>Plazo (Años)</label>
                <input v-model.number="plazoAnios" type="number" min="1" max="30" step="0.01" required />
              </div>
            </div>

            <div class="form-row">
              <div class="form-group">
                <label>Periodo de Gracia</label>
                <select v-model="simulacionStore.input.tipoGracia" class="form-control">
                  <option value="Sin Gracia">Sin Gracia</option>
                  <option value="Parcial">Gracia Parcial (Paga Interés)</option>
                  <option value="Total">Gracia Total (Capitaliza)</option>
                </select>
              </div>
              <div class="form-group" v-if="simulacionStore.input.tipoGracia !== 'Sin Gracia'">
                <label>Periodos de Gracia</label>
                <input v-model.number="simulacionStore.input.periodosGracia" type="number" min="1" max="360" required />
                <small v-if="alertaGraciaRiesgo" class="warning-text">{{ alertaGraciaRiesgo }}</small>
              </div>
            </div>
          </fieldset>

          <fieldset class="form-fieldset" :disabled="simulacionStore.modoLectura">
            <legend>Costes/Gastos Iniciales</legend>
            <div class="form-row">
              <div class="form-group">
                <label>Portes {{ simulacionStore.input.moneda === 'USD' ? '($)' : '(S/)' }}</label>
                <input v-model.number="simulacionStore.input.portes" type="number" step="0.01" min="0" />
              </div>
              <div class="form-group">
                <label>Gastos Administración {{ simulacionStore.input.moneda === 'USD' ? '($)' : '(S/)' }}</label>
                <input v-model.number="simulacionStore.input.gastosAdministracion" type="number" step="0.01" min="0" />
              </div>
            </div>
            <div class="form-row">
              <div class="form-group">
                <label>Seg. Desgravamen Mensual (%)</label>
                <input v-model.number="simulacionStore.input.seguroDesgravamenMensual" type="number" step="0.000000000000001" min="0" />
              </div>
              <div class="form-group">
                <label>Seg. Riesgo Mensual (%)</label>
                <input v-model.number="simulacionStore.input.seguroRiesgoMensual" type="number" step="0.000000000000001" min="0" />
              </div>
            </div>
          </fieldset>

          <fieldset class="form-fieldset" :disabled="simulacionStore.modoLectura">
            <legend>Datos del Cliente y Propiedad</legend>
            <div class="form-row">
              <div class="form-group">
                <label>Ingreso Neto Mensual {{ simulacionStore.input.moneda === 'USD' ? '($)' : '(S/)' }}</label>
                <input v-model.number="simulacionStore.input.ingresoNeto" type="number" step="0.01" required min="0" />
              </div>
              <div class="form-group">
                <label>Situación Laboral</label>
                <select v-model="simulacionStore.input.situacionLaboral" class="form-control">
                  <option value="Dependiente">Dependiente</option>
                  <option value="Independiente">Independiente</option>
                </select>
              </div>
            </div>
            <div class="form-row">
              <div class="form-group">
                <label>Tipo de Inmueble</label>
                <select v-model="simulacionStore.input.tipoInmueble" class="form-control">
                  <option value="Departamento">Departamento</option>
                  <option value="Casa">Casa</option>
                  <option value="Terreno">Terreno</option>
                </select>
              </div>
              <div class="form-group">
                <label>Área Total m²</label>
                <input v-model.number="simulacionStore.input.areaTotal" type="number" step="0.01" required min="1" />
              </div>
            </div>
          </fieldset>

          <fieldset class="form-fieldset" :disabled="simulacionStore.modoLectura">
            <legend>Costo de Oportunidad y Acciones</legend>
            <div class="form-row">
              <div class="form-group">
                <label>Incremento de Tasa (%)</label>
                <input v-model.number="simulacionStore.input.incrementoTasaFutura" type="number" step="0.000000000000001" />
              </div>
              <div class="form-group">
                <label>Aplicar desde Cuota N°</label>
                <input v-model.number="simulacionStore.input.cuotaInicioAjuste" type="number" min="0" />
              </div>
            </div>

            <div class="form-group">
              <label>Tipo de Prepago</label>
              <select v-model="simulacionStore.input.tipoPrepago" class="form-control">
                <option value="ReducirCuota">Reducir Cuota (Mismo Plazo)</option>
                <option value="ReducirPlazo">Reducir Plazo (Misma Cuota)</option>
              </select>
            </div>

            <div class="form-row">
              <div class="form-group">
                <label>N° Cuota</label>
                <input v-model.number="nuevoPrepagoCuota" type="number" min="1" />
              </div>
              <div class="form-group">
                <label>Monto {{ simulacionStore.input.moneda === 'USD' ? '($)' : '(S/)' }}</label>
                <input v-model.number="nuevoPrepagoMonto" type="number" step="0.01" min="0" />
              </div>
            </div>
            <button type="button" @click="agregarPrepago" class="btn-prepago">
              Añadir Prepago
            </button>

            <div class="prepagos-list" v-if="Object.keys(simulacionStore.input.pagosAnticipados).length > 0">
              <div v-for="(monto, cuota) in simulacionStore.input.pagosAnticipados" :key="cuota" class="prepago-item">
                <span>Cuota {{ cuota }}: {{ formatMonedaNormal(monto) }}</span>
                <button type="button" @click="eliminarPrepago(cuota)" class="btn-delete-prepago">Eliminar</button>
              </div>
            </div>

            <div class="form-group">
              <label>Tasa de Descuento (%)</label>
              <input v-model.number="simulacionStore.input.tasaDescuento" type="number" step="0.000000000000001" min="0" />
            </div>

            <div class="subsidies">
              <label class="checkbox-label">
                <input v-model="simulacionStore.input.aplicaBonoBuenPagador" type="checkbox" />
                Bono Buen Pagador (BBP)
              </label>
              <label class="checkbox-label">
                <input v-model="simulacionStore.input.aplicaBonoVerde" type="checkbox" />
                Bono Mivivienda Sostenible
              </label>
            </div>

            <div class="form-group currency-pill-container">
              <label>Moneda de la Operación</label>
              <div class="currency-pill-group">
                <button type="button" class="pill-btn" :class="{ active: simulacionStore.input.moneda === 'PEN' }" @click="simulacionStore.input.moneda = 'PEN'">Soles (S/)</button>
                <button type="button" class="pill-btn" :class="{ active: simulacionStore.input.moneda === 'USD' }" @click="simulacionStore.input.moneda = 'USD'">Dólares ($)</button>
              </div>
            </div>
          </fieldset>
        </div>

        <div class="action-container-center">
          <button type="submit" class="btn-submit" :disabled="simulacionStore.loading || simulacionStore.modoLectura">
            {{ simulacionStore.loading ? 'Procesando...' : simulacionStore.modoEdicion ? 'Actualizar Simulación' : 'Generar Simulación' }}
          </button>
          <button v-if="simulacionStore.modoLectura" type="button" @click="simulacionStore.habilitarEdicion()" class="btn-unlock">
            🔓 Desbloquear para Edición
          </button>
          <button type="button" @click="limpiarFormulario" class="btn-reset">
            Crear Nueva Simulación (Reset)
          </button>
        </div>

        <div v-if="simulacionStore.errorMsg" class="error-alert">
          {{ simulacionStore.errorMsg }}
        </div>
      </form>
    </section>

    <section class="panel results-panel" v-if="simulacionStore.resultado">
      <h2 class="panel-title">Resultados de la Operación</h2>
      <div v-if="simulacionStore.resultado.advertenciaRiesgo" class="alert-warning-box">
        ⚠️ {{ simulacionStore.resultado.advertenciaRiesgo }}
      </div>
      <ResultadosSimulacion :resultado="simulacionStore.resultado" :moneda="simulacionStore.input.moneda" />
    </section>

    <section class="panel empty-panel" v-else>
      <p>Configure los parámetros y ejecute la simulación para visualizar los resultados analíticos.</p>
    </section>

    <section class="panel table-panel" v-if="simulacionStore.resultado">
      <h2 class="panel-title">Cronograma de Pagos (Método Francés)</h2>
      <AlertasRegulatorias :alertas="simulacionStore.advertenciasRegulatorias" />
      <CronogramaPagos :cronograma="simulacionStore.resultado.cronograma" :moneda="simulacionStore.input.moneda" />
    </section>
  </div>
</template>

<style scoped>
.simulador-container {
  display: flex;
  flex-direction: column;
  gap: 2rem;
  max-width: 1400px;
  margin: 0 auto;
  width: 100%;
}

.panel {
  background: var(--panel-bg);
  border-radius: 12px;
  padding: 2rem;
  box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.1);
  border: 1px solid var(--border-color);
}

.panel-header-flex {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1.5rem;
  flex-wrap: wrap;
  gap: 1rem;
}

.panel-title-inline {
  margin-bottom: 0;
  border-bottom: none;
  padding-bottom: 0;
  font-size: 1.5rem;
  color: var(--text-title);
}

.propiedad-input {
  padding: 0.5rem 1rem;
  border: 1px solid var(--border-color);
  border-radius: 6px;
  background: var(--input-bg);
  color: var(--text-color);
  font-size: 0.9rem;
  min-width: 250px;
  flex-grow: 1;
  max-width: 400px;
}

.simulador-form {
  max-width: 1050px;
  margin: 0 auto;
}

.fieldsets-grid {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 1.5rem;
  align-items: stretch;
}

@media (max-width: 992px) {
  .fieldsets-grid {
    grid-template-columns: 1fr;
  }
}

.form-fieldset {
  background-color: var(--surface-color);
  border: 1px solid var(--border-color);
  border-radius: 8px;
  padding: 1.2rem;
  margin: 0;
  height: 100%;
  box-sizing: border-box;
}

.form-fieldset legend {
  font-weight: bold;
  font-size: 1.1rem;
  color: var(--text-title);
  padding: 0 0.5rem;
}

.form-row {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(160px, 1fr));
  gap: 12px;
  margin-bottom: 12px;
}

.form-group {
  margin-bottom: 0;
  display: flex;
  flex-direction: column;
  justify-content: flex-end;
  position: relative;
}

label {
  font-size: 0.75rem;
  margin-bottom: 4px;
  font-weight: 600;
  color: var(--text-color);
}

input[type='number'],
select,
.form-control {
  height: 32px;
  padding: 0.25rem 0.5rem;
  font-size: 0.85rem;
  border-radius: 4px;
  width: 100%;
  border: 1px solid var(--border-color);
  background: var(--input-bg);
  color: var(--text-color);
}

.helper-text-small {
  font-size: 0.75rem;
  color: var(--text-muted);
}

.warning-text {
  font-size: 0.75rem;
  color: #d97706;
  font-weight: 600;
}

.btn-prepago {
  margin-bottom: 1rem;
  padding: 0.5rem;
  border-radius: 4px;
  border: 1px solid var(--border-color);
  cursor: pointer;
  background: transparent;
  color: var(--text-color);
  width: 100%;
}

.prepago-item {
  display: flex;
  justify-content: space-between;
  margin-bottom: 0.5rem;
  font-size: 0.9rem;
  border-bottom: 1px solid var(--border-color);
  padding-bottom: 0.3rem;
}

.btn-delete-prepago {
  color: red;
  background: none;
  border: none;
  cursor: pointer;
}

.subsidies {
  background: var(--kpi-bg);
  padding: 1rem;
  border-radius: 6px;
  border: 1px dashed var(--border-color);
  margin-bottom: 1.25rem;
}

.checkbox-label {
  font-size: 0.8rem;
  display: flex;
  align-items: center;
  gap: 6px;
  font-weight: normal;
  cursor: pointer;
}

.currency-pill-container {
  margin-bottom: 1rem;
}

.currency-pill-group {
  display: flex;
  background: var(--input-bg);
  border: 1px solid var(--border-color);
  border-radius: 6px;
  overflow: hidden;
}

.pill-btn {
  padding: 0.75rem;
  border: none;
  background: transparent;
  color: var(--text-muted);
  cursor: pointer;
  flex: 1;
}

.pill-btn.active {
  background: var(--primary);
  color: white;
}

.action-container-center {
  margin-top: 2.5rem;
  max-width: 500px;
  margin-left: auto;
  margin-right: auto;
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
}

.btn-submit {
  background: var(--primary);
  color: #ffffff;
  border: none;
  padding: 1.1rem;
  font-weight: 700;
  font-size: 1.1rem;
  border-radius: 6px;
  cursor: pointer;
}

.btn-unlock {
  background-color: #ea580c;
  border: none;
  color: #ffffff;
  padding: 0.8rem;
  border-radius: 6px;
  font-weight: 700;
  cursor: pointer;
}

.btn-reset {
  background: transparent;
  border: 1px solid var(--border-color);
  color: var(--text-muted);
  padding: 0.5rem;
  border-radius: 6px;
  cursor: pointer;
}

.error-alert {
  margin-top: 1rem;
  color: #b91c1c;
  background: #fef2f2;
  padding: 0.75rem;
  border-radius: 6px;
  text-align: center;
}

.alert-warning-box {
  background-color: #fffbeb;
  color: #b45309;
  border: 1px solid #f59e0b;
  padding: 1rem;
  border-radius: 8px;
  margin-bottom: 1.5rem;
  font-weight: bold;
  text-align: center;
}

.empty-panel {
  display: flex;
  align-items: center;
  justify-content: center;
  color: var(--text-muted);
  min-height: 150px;
}

.panel-title {
  font-size: 1.5rem;
  color: var(--text-title);
  margin-top: 0;
  margin-bottom: 2rem;
  border-bottom: 2px solid var(--border-color);
  padding-bottom: 0.75rem;
}
</style>
