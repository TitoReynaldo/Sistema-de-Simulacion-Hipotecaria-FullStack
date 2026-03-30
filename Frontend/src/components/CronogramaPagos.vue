<script setup>
import { formatCurrency, formatRate } from '../utils/formatters'

const props = defineProps({
  cronograma: {
    type: Array,
    required: true
  },
  moneda: {
    type: String,
    default: 'PEN'
  }
})

const formatMonedaNormal = (val) => formatCurrency(val, props.moneda)
const formatMonedaInteres = (val) => formatCurrency(val, props.moneda)
const formatTasa = (val) => formatRate(val)

</script>

<template>
  <div class="table-responsive">
    <table class="financial-table">
      <thead>
        <tr>
          <th>N° Cuota</th>
          <th>Tasa Período</th>
          <th>Saldo Inicial</th>
          <th>Amortización</th>
          <th>Interés</th>
          <th>Seg. Desgravamen</th>
          <th>Seg. Riesgo</th>
          <th>Gastos</th>
          <th>Cuota Total</th>
          <th>Saldo Final</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="fila in cronograma" :key="fila.nroCuota">
          <td>{{ fila.nroCuota }}</td>
          <td>{{ formatTasa(fila.tasaPeriodo) }}</td>
          <td>{{ formatMonedaNormal(fila.saldoInicial) }}</td>
          <td>{{ formatMonedaNormal(fila.amortizacion) }}</td>
          <td>{{ formatMonedaInteres(fila.interes) }}</td>
          <td>{{ formatMonedaNormal(fila.segDesgravamen) }}</td>
          <td>{{ formatMonedaNormal(fila.seguroRiesgo || fila.segInmueble) }}</td>
          <td>
            {{ formatMonedaNormal((fila.portes || 0) + (fila.gastosAdministracion || 0)) }}
          </td>
          <td class="col-cuota">{{ formatMonedaNormal(fila.cuotaTotal) }}</td>
          <td>{{ formatMonedaNormal(fila.saldoFinal) }}</td>
        </tr>
      </tbody>
    </table>
  </div>
</template>

<style scoped>
.table-responsive {
  overflow-x: auto;
  max-height: 600px;
}

.financial-table {
  width: 100%;
  border-collapse: collapse;
  font-family: monospace;
  font-size: 0.9rem;
}

.financial-table th {
  background: var(--table-head);
  color: var(--table-head-text);
  padding: 1rem 0.75rem;
  text-align: right;
  position: sticky;
  top: 0;
  z-index: 10;
  font-weight: 600;
}

.financial-table td {
  padding: 0.8rem 0.75rem;
  text-align: right;
  border-bottom: 1px solid var(--border-color);
  color: var(--text-color);
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.financial-table tbody tr:hover {
  background-color: var(--table-hover);
}

.col-cuota {
  font-weight: bold;
  color: var(--cuota-color);
  background-color: var(--cuota-bg);
}
</style>
