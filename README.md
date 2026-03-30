# InmoInvest Pro - Sistema de Simulación Hipotecaria FullStack

**InmoInvest Pro** es una plataforma integral diseñada para la gestión y simulación de créditos hipotecarios, orientada tanto a asesores financieros como a clientes finales. Permite realizar cálculos complejos (Método Francés), proyecciones financieras (VAN, TIR, TCEA), y la generación de reportes profesionales en formato PDF.

## Tecnologías Utilizadas

### Backend (.NET 10)
- **Framework:** ASP.NET Core Web API (NET 10.0).
- **ORM:** Entity Framework Core con MySQL (Pomelo).
- **Seguridad:** Autenticación y Autorización basada en **JWT (JSON Web Tokens)**.
- **Arquitectura:** Patrón de repositorio/servicio para desacoplar la lógica de negocio del controlador.
- **Base de Datos:** MySQL con indexación optimizada para grandes volúmenes de datos.

### Frontend (Vue.js 3)
- **Framework:** Vue.js 3 (Composition API).
- **Bundler:** Vite 7.
- **Store:** Pinia para la gestión del estado global.
- **Componentización:** UI modularizada para una mayor mantenibilidad.
- **Visualización:** Chart.js para gráficos analíticos de la distribución de la cuota.
- **Reportes:** jsPDF y jspdf-autotable para la generación de cronogramas en PDF.

---

## Instalación y Configuración

### 1. Requisitos Previos
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js (v20+)](https://nodejs.org/)
- [MySQL Server](https://www.mysql.com/)

### 2. Configuración de la Base de Datos
Ejecute el script ubicado en `/DB/InmobiliariaDB.sql` en su servidor MySQL. Este script creará la base de datos `InmobiliariaDB`, las tablas necesarias e insertará los datos maestros de bonos y un usuario administrador por defecto.

### 3. Backend Setup
1. Navegue a `Backend/Inmobiliaria.API/`.
2. Actualice la cadena de conexión en `appsettings.json` con sus credenciales de MySQL.
3. Ejecute:
   ```bash
   dotnet build
   dotnet run
   ```

### 4. Frontend Setup
1. Navegue a `Frontend/`.
2. Instale las dependencias:
   ```bash
   npm install
   ```
3. Inicie el servidor de desarrollo:
   ```bash
   npm run dev
   ```

---

## Estructura del Proyecto

```text
├── Backend/              # Código fuente de la API en .NET
│   ├── Controllers/      # Controladores (JWT, Simulaciones)
│   ├── Services/         # Lógica de negocio (FinancialService)
│   └── Models/           # Modelos de EF Core y Contexto
├── Frontend/             # Aplicación Vue.js
│   ├── src/components/   # Componentes modulares (KPIs, Cronograma)
│   ├── src/stores/       # Gestión de estado con Pinia
│   └── src/views/        # Vistas principales (Simulador, Historial)
└── DB/                   # Script de base de datos SQL
```

---

## Características Principales
- **Simulador Avanzado:** Cálculo preciso del cronograma de pagos bajo el método francés.
- **Indicadores Financieros:** Cálculo automático de VAN, TIR y TCEA.
- **Gestión de Bonos:** Soporte para Bono Buen Pagador (BBP) y Bono Verde.
- **Historial de Auditoría:** Registro persistente de simulaciones por usuario.
- **Exportación Profesional:** Generación de informes PDF con membrete institucional.
- **Seguridad:** Protección contra Inyección SQL y ataques IDOR mediante validación de tokens JWT.

---

## Autor
Tito Reynaldo Arana Salazar - 2026
