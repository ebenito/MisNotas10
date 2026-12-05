# Plan de decisión y ejecución de migración (MAUI vs Uno)

> Proyecto: **MisNotas10**  
> Fecha de creación: **2026-12-05**  
> Objetivo: dejar un plan reutilizable para ejecutar la migración con bajo riesgo.

## 1) Resumen ejecutivo

Se propone un **plan híbrido en 2–3 semanas** para decidir con datos entre **.NET MAUI** y **Uno Platform**, sin perder trabajo si cambiamos de opción.

La clave es construir primero un **núcleo compartido** (dominio + datos + contratos) y después hacer uno o dos **spikes comparables de UI/plataforma**.

---

## 2) Cuándo usar este plan

Usar este plan si:

- Queremos Windows + Android.
- Debemos conservar compatibilidad de datos, trial/pago y backup.
- Dudamos entre MAUI y Uno por coste/riesgo real.

No usar este plan si:

- Ya se decidió definitivamente una tecnología de UI.
- Solo queremos Windows (en ese caso puede bastar WinUI 3).

---

## 3) Principios de trabajo

1. **Primero lo crítico de negocio**: datos, licencias, backup.
2. **Evitar lock-in temprano de UI**: extraer núcleo antes de portar vistas.
3. **Comparar con métricas, no percepciones**.
4. **No romper base instalada**: preservar identidad/publicación Windows Store.

---

## 4) Fases del plan

## Fase 1 (Semana 1): Núcleo compartido (independiente de UI)

### Objetivo
Crear una base reusable por MAUI o Uno.

### Alcance
- Crear proyectos:
  - `MisNotas.Core`
  - `MisNotas.Infrastructure`
- Mover:
  - Modelo `Nota`
  - Repositorio de notas (SQLite)
  - Caso de uso de trial (límite de notas)
  - Contratos: licencia, backup, navegación (si aplica), diálogo, localización
- Eliminar dependencias directas de WinRT/UWP en el núcleo.

### Entregables
- Solución compila con núcleo aislado.
- CRUD + búsqueda + orden funcionando en tests de dominio/repositorio.
- Documento corto de decisiones técnicas tomadas.

### Criterio de salida
- Ninguna referencia `Windows.*` dentro de `Core`.
- Reglas de negocio (trial) ejecutables desde tests.

---

## Fase 2 (Semana 2): Spike MAUI (vertical slice real)

### Objetivo
Validar viabilidad MAUI sobre flujo principal.

### Alcance mínimo
- Targets: Windows + Android.
- Pantallas:
  - Lista de notas
  - Crear/editar nota
- Funciones:
  - Persistencia SQLite
  - Búsqueda y orden
  - Localización básica (incluye verificación RTL)
  - Licencia Windows (abstracción + implementación)

### Entregables
- App MAUI ejecutable en Windows y Android con flujo principal operativo.
- Lista de gaps detectados (UI, APIs, rendimiento, publicación).

### Criterio de salida
- Flujo lista/edición estable en ambas plataformas.
- Migración de datos local validada en Windows.

---

## Fase 3 (Semana 3, opcional): Spike Uno equivalente

### Objetivo
Comparar con MAUI en igualdad de condiciones.

### Alcance
Mismo vertical slice que MAUI:
- Lista/edición
- SQLite
- i18n básico
- Licencia Windows (abstracción + implementación)

### Entregables
- App Uno ejecutable (Windows + Android) para comparación.
- Informe de diferencias técnicas y de coste.

### Criterio de salida
- Paridad funcional mínima con el spike MAUI.

---

## 5) Matriz de comparación (scorecard)

Puntuar cada opción de 1 a 5 (5 = mejor):

| Criterio | Peso | MAUI | Uno | Notas |
|---|---:|---:|---:|---|
| Reutilización de código actual | 20% |  |  |  |
| Coste de migración de UI | 20% |  |  |  |
| Riesgo técnico (APIs/plataforma) | 20% |  |  |  |
| Continuidad Store Windows (licencia/datos) | 15% |  |  |  |
| Experiencia Android | 10% |  |  |  |
| Mantenibilidad a 2 años | 10% |  |  |  |
| Curva de aprendizaje del equipo | 5% |  |  |  |
| **Total ponderado** | **100%** |  |  |  |

---

## 6) Gate Go/No-Go (decisión final)

Seleccionar opción ganadora si cumple **todos**:

- Score total ponderado ≥ alternativa por margen razonable (recomendado: +10%).
- No bloquea continuidad de datos/licencia en Windows.
- Flujo principal estable en Windows y Android.
- Riesgos abiertos con mitigación clara y coste asumible.

Si ninguna cumple: ejecutar mini-fase correctiva de 1 semana y reevaluar.

---

## 7) Riesgos clave y mitigaciones

1. **Licencia Windows no equivalente a UWP actual**  
   Mitigación: validar temprano StoreContext + identidad de paquete y cuentas de prueba.

2. **Backup OneDrive legado no compatible**  
   Mitigación: diseñar adaptador de importación legacy (SQLite + TXT histórico) antes de release.

3. **Sobrecoste de UI en MAUI o Uno**  
   Mitigación: medir por vertical slice, no por estimación teórica.

4. **Regresiones i18n/RTL**  
   Mitigación: checklist de localización por idioma crítico y layouts largos.

---

## 8) Plan de ejecución tras elegir stack

1. Congelar stack elegido y cerrar arquitectura.
2. Completar servicios críticos:
   - Licencia
   - Backup/restore
   - Importación datos legacy
3. Portar resto de pantallas por prioridad de uso.
4. Endurecer calidad:
   - tests de dominio
   - tests de integración de datos
   - smoke tests de UI
5. Publicación gradual:
   - primero Windows (si aplica continuidad Store)
   - después Android.

---

## 9) Checklist de arranque rápido (para cuando retomemos)

- [ ] Confirmar objetivo comercial (trial/pago) en Android.
- [ ] Confirmar requisitos mínimos de SO (Windows y Android).
- [ ] Crear rama de modernización.
- [ ] Crear `Core` + `Infrastructure`.
- [ ] Definir plantilla de scorecard y responsables de evaluación.
- [ ] Planificar demo al final de semana 2 (MAUI) y semana 3 (Uno opcional).
- [ ] Fijar fecha de decisión Go/No-Go.

---

## 10) Decisión recomendada hoy (pre-ejecución)

- Si la prioridad es **MAUI sí o sí**: ejecutar Fase 1 + Fase 2 y decidir sin Fase 3 salvo dudas fuertes.
- Si la prioridad es **mínimo riesgo de migración desde UWP/XAML**: ejecutar también Fase 3 y decidir con scorecard completa.

---

## Apéndice A — Definición de éxito

Se considera migración encaminada cuando:

- Existe una app moderna con flujo principal en Windows + Android.
- Se preservan datos de usuario y reglas de trial/pago en Windows.
- El equipo puede evolucionar la app sin dependencias UWP obsoletas.
