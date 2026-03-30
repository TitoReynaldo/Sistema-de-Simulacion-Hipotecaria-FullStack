<script setup>
import { computed } from 'vue'
import { Doughnut } from 'vue-chartjs'
import { Chart as ChartJS, ArcElement, Tooltip, Legend } from 'chart.js'
import { formatCurrency } from '../utils/formatters'

ChartJS.register(ArcElement, Tooltip, Legend)

const props = defineProps({
  resultado: {
    type: Object,
    required: true
  },
  moneda: {
    type: String,
    default: 'PEN'
  }
})

const formatMonedaNormal = (val) => formatCurrency(val, props.moneda)
const formatMonedaInteres = (val) => formatCurrency(val, props.moneda)

const formatTasa = (val) => {
  if (val === undefined || val === null) return '0.00%'
  return `${(val * 100).toFixed(2)}%`
}

const chartData = computed(() => {
  const res = props.resultado
  return {
    labels: ['Capital (Amortización)', 'Intereses', 'Seguros y Gastos'],
    datasets: [
      {
        backgroundColor: ['#10b981', '#f59e0b', '#3b82f6'],
        data: [
          res.totalAmortizacion || 0,
          res.totalIntereses || 0,
          (res.totalSeguros || 0) + (res.totalPortes || 0) + (res.totalGastosAdmin || 0),
        ],
        borderWidth: 0,
      },
    ],
  }
})

const chartOptions = {
  responsive: true,
  maintainAspectRatio: false,
  plugins: {
    legend: {
      display: false,
    },
  },
}
</script>

<template>
  <div class="results-grid">
    <div class="kpis-and-summary">
      <div class="kpi-container">
        <div class="kpi-box">
          <span class="kpi-label">TCEA</span>
          <span class="kpi-value highlight">{{ formatTasa(resultado.tcea) }}</span>
        </div>
        <div class="kpi-box kpi-box-van">
          <span class="kpi-label kpi-label-van">COSTO FINANCIERO ACTUALIZADO (VAN)</span>
          <span class="kpi-value kpi-value-van">{{
            formatMonedaNormal(Math.abs(resultado.van || 0))
          }}</span>
        </div>
        <div class="kpi-box">
          <span class="kpi-label">TIR Mensual</span>
          <span class="kpi-value">{{ formatTasa(resultado.tir) }}</span>
        </div>
      </div>

      <div class="summary-box mt-3">
        <p>
          <strong>Total Intereses:</strong><br />{{
            formatMonedaInteres(resultado.totalIntereses)
          }}
        </p>
        <p>
          <strong>Total Seguros:</strong><br />{{
            formatMonedaNormal(resultado.totalSeguros)
          }}
        </p>
        <p>
          <strong>Total a Pagar:</strong><br />{{
            formatMonedaNormal(
              (resultado.totalAmortizacion || 0) +
                (resultado.totalIntereses || 0) +
                (resultado.totalSeguros || 0),
            )
          }}
        </p>
      </div>
    </div>

    <div class="chart-container">
      <div class="chart-wrapper">
        <Doughnut :data="chartData" :options="chartOptions" />
      </div>
      <div class="custom-legend">
        <div v-for="(label, index) in chartData.labels" :key="index" class="legend-item">
          <span
            class="legend-color"
            :style="{ backgroundColor: chartData.datasets[0].backgroundColor[index] }"
          ></span>
          <span class="legend-label">{{ label }}</span>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.results-grid {
  display: grid;
  grid-template-columns: 1.8fr 1fr;
  gap: 2rem;
  align-items: center;
}

@media (max-width: 992px) {
  .results-grid {
    grid-template-columns: 1fr;
  }
}

.kpi-container {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 1.25rem;
  width: 100%;
}

.kpi-box {
  background: var(--kpi-bg);
  padding: 1.5rem 1rem;
  border-radius: 8px;
  text-align: center;
  border: 1px solid var(--border-color);
  transition: background 0.3s, border-color 0.3s;
  overflow: hidden;
  flex: 1;
  min-width: 0;
}

.kpi-label {
  display: block;
  font-size: 0.8rem;
  color: var(--text-muted);
  text-transform: uppercase;
  letter-spacing: 0.05em;
  white-space: nowrap;
}

.kpi-label-van {
  font-size: clamp(0.7rem, 2vw, 0.85rem);
  line-height: 1.2;
  white-space: normal;
  text-align: center;
  margin-bottom: 0.2rem;
}

.kpi-value {
  display: block;
  font-size: clamp(0.85rem, 1.2vw, 1.1rem);
  font-weight: 700;
  color: var(--text-title);
  margin-top: 0.5rem;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.kpi-box-van {
  min-width: 180px;
}

.kpi-value-van {
  white-space: normal;
  word-break: break-all;
  overflow-wrap: anywhere;
  font-size: clamp(0.7rem, 1vw, 1rem);
}

.kpi-value.highlight {
  color: var(--primary);
}

.mt-3 {
  margin-top: 1.5rem;
}

.summary-box {
  background: var(--summary-bg);
  border: 1px solid var(--border-color);
  padding: 1.5rem;
  border-radius: 8px;
  display: flex;
  justify-content: space-around;
  font-size: 1.05rem;
  color: var(--text-title);
  transition: background 0.3s, border-color 0.3s;
}

.summary-box p {
  margin: 0;
  text-align: center;
}
.summary-box strong {
  color: var(--text-title);
  font-size: 0.95rem;
  font-weight: 800;
  text-transform: uppercase;
}

.chart-wrapper {
  height: 300px;
  display: flex;
  justify-content: center;
}

.custom-legend {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 1rem;
  margin-top: 1.5rem;
}

.legend-item {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.legend-color {
  width: 12px;
  height: 12px;
  border-radius: 50%;
  display: inline-block;
}

.legend-label {
  color: var(--text-color);
  font-size: 0.9rem;
  font-weight: 600;
}
</style>
