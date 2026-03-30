export const formatMonedaNormal = (value, currencyCode = 'PEN') => {
  if (value === undefined || value === null) {
    return currencyCode === 'USD' ? '$ 0.00' : 'S/ 0.00'
  }
  return `${currencyCode === 'USD' ? '$' : 'S/'} ${Number(value).toFixed(2)}`
}

export const formatMonedaInteres = (value, currencyCode = 'PEN') => {
  if (value === undefined || value === null) {
    return currencyCode === 'USD' ? '$ 0.00' : 'S/ 0.00'
  }
  return `${currencyCode === 'USD' ? '$' : 'S/'} ${Number(value).toFixed(2)}`
}

export const formatTasa = (value) => {
  if (value === undefined || value === null) return '0.000000000000000%'
  return `${Number(value * 100).toFixed(15)}%`
}

export const formatCurrency = (value, currencyCode = 'PEN') => {
  if (value === undefined || value === null) {
    return currencyCode === 'USD' ? '$ 0.00' : 'S/ 0.00'
  }
  return new Intl.NumberFormat('es-PE', {
    style: 'currency',
    currency: currencyCode,
  }).format(value)
}

export const formatRate = (value) => {
  if (value === undefined || value === null) return '0.000000000000000%'
  return new Intl.NumberFormat('es-PE', {
    style: 'percent',
    minimumFractionDigits: 15,
    maximumFractionDigits: 15,
  }).format(value)
}

export const formatDate = (dateString) => {
  if (!dateString) return 'Fecha no disponible'
  return new Date(dateString).toLocaleDateString('es-PE', {
    year: 'numeric',
    month: 'long',
    day: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  })
}
