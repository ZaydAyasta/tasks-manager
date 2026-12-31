# F0 — validación, diseño y preparación de la ampliación de Nakama

**Estado:** en curso. Primer paquete de planificación. Base de producto `v1.0.0`, commit `7faa0ea`. Complementa la [especificación y plan de integración](plan-integracion-nakama.md) y el [paquete de flujos y wireframes para Figma](f0-flujos-wireframes.md).

## 1. Decisiones de alcance ya tomadas

| Decisión | Estado | Resultado |
| --- | --- | --- |
| D00. Objetivo del próximo piloto | Acordado con el usuario | Primera versión integral de todos los módulos principales, incluidos almacén y compras. F1–F6 son entregas internas que conducen a un único piloto integrado. |
| D00b. Nivel de diseño de F0 | Acordado con el usuario | Flujos y wireframes de baja fidelidad acompañados de especificación escrita de diagramas. El usuario podrá trasladarlos a Figma. |
| D00c. Base de código | Verificado | Release `v1.0.0` publicado y CI con 168 pruebas de backend y 68 de frontend. Mantener referencia fija para comparar regresiones. |
| D00d. Propiedad funcional | Pendiente | Identificar responsable de producto y un responsable validador por área empresarial. El borrador v0.5 y los prototipos son material de partida. |

Primeras observaciones de usabilidad del usuario: las agrupaciones «Cliente» e «Interno» causaron dificultad para encontrar correos, revisiones y compras, especialmente entre personas con menor familiaridad tecnológica. La ficha de entregable depende de reglas que cambian según proceso y documento, así que su jerarquía se presenta como opciones abiertas y requiere casos empresariales concretos. La propuesta visual actual está en [wireframes F0](f0-flujos-wireframes.md), con imágenes generadas para facilitar revisión y posterior traslado a Figma. La interpretación acordada es lista de proyectos → portada propuesta → Tablero de tareas, que conserva el tablero Kanban actual.

El primer piloto integral incluye la funcionalidad esencial de cada módulo. Las prioridades alta/media de v0.5 se conservan. Para evitar que una integración aún no contratada impida probar los procesos internos, se propone validar por separado la sincronización automática de correo, los canales externos, SAP y demás dependencias de terceros. La aceptación o exclusión de cada RF de prioridad media se debe registrar antes de fijar el alcance definitivo del piloto.

## 2. Lista maestra de F0

| ID | Actividad | Estado y evidencia | Dependencia / resultado esperado |
| --- | --- | --- | --- |
| F0-01 | Fijar línea base de la versión actual | [x] `v1.0.0`, release y CI comprobados | Base para regresión y restauración. |
| F0-02 | Inventariar fuentes y jerarquía de confianza | [x] v0.5 en PDF/Word/Markdown, cuestionario y Excel demo contrastados | El código generado de HELP-PROYECT es referencia secundaria. |
| F0-03 | Normalizar RF y RNF | [x] 81 requisitos originales con ID, prioridad, cobertura y criterios de aceptación. 5 RF y 7 RNF candidatos | [Especificación trazable](plan-integracion-nakama.md#3-requisitos-funcionales-normalizados-y-trazabilidad). |
| F0-04 | Definir objetivo del piloto y límites | [x] Objetivo integral acordado. [ ] Cerrar qué RF de prioridad media entran en la primera versión | D00, acuerdos con responsables de área. |
| F0-05 | Nombrar decisores y programar validaciones | [ ] | Gerencia, TI y dueño de cada proceso. |
| F0-06 | Acordar términos y límites de dominio | [~] Glosario inicial y modelo conceptual preparados | Aprobar diferencia entre proyecto, fase, etapa de tablero, tarea, entregable, revisión y envío. |
| F0-07 | Acordar matriz de roles, ámbito y delegación | [~] Decisiones del usuario incorporadas en sección 4; matriz detallada pendiente | D02, D06 y D10. Pruebas de acceso por proyecto, área, función y caso excepcional. |
| F0-08 | Decidir ciclo de vida, excepciones y retención | [~] Cierre y retiro aceptados; retención y excepciones aún por validar | D03, D05 y D10. Reglas de cierre, retirada, cancelación, archivo y corrección. |
| F0-09 | Recolectar muestras oficiales autorizadas | [ ] Excel demo de 12 entregables disponible; inventario Excel confirmado, copia real pendiente | Solicitar libros reales anonimizados, listas de equipos, modelo de compra, ejemplos de correo y transmittal. |
| F0-10 | Especificar flujos principales y alternativos | [~] Primer feedback de usabilidad incorporado; reemplazadas agrupaciones Cliente/Interno por tareas reconocibles | Validar con personas de familiaridad tecnológica diversa usando el guion de la sección 7 de wireframes. |
| F0-11 | Diseñar IA, wireframes y estados de pantalla | [~] Cinco pantallas conceptuales y un recorrido lista → portada → tablero, con visual actual de Nakama; validar portada y módulos nuevos antes de Figma | Revisar comprensión de navegación, jerarquía, permisos, estados y móvil antes de trasladar a Figma. |
| F0-12 | Auditar escenarios de error de Nakama 1.0.0 y futuros módulos | [~] Auditoría inicial, correcciones y pruebas de regresión registradas en sección 5 | Resolver pendientes por fase y ensayos operativos. |
| F0-13 | Definir estrategia de datos, migraciones y recuperación | [~] Guía operativa existente y estrategia en borrador | Aprobar retención, almacenamiento de 50 MB, backup de DB+archivos, rollback y migración si hay datos antiguos. |
| F0-14 | Planificar arquitectura de permisos, archivos, avisos y auditoría | [~] Límites de módulos propuestos | Revisión de invariantes, contratos, concurrencia y políticas tras validar D02–D10. |
| F0-15 | Acordar métricas de usabilidad y capacidad | [~] RNF y objetivos propuestos | TI confirma dispositivos, concurrencia, volumen de archivos y disponibilidad, sin asumir capacidad de Railway. |
| F0-16 | Descomponer F1 en historias y casos de aceptación | [ ] Después de decidir roles y proyecto | Backlog por RF, dependencias, orden de implementación y pruebas. |
| F0-17 | Priorizar F2–F6 y asignar responsables de UAT | [~] Plan por fases existente | Acordar fecha/ámbito del piloto y escenarios de cada área. |
| F0-18 | Validar entorno de despliegue y titularidad | [ ] | D01, políticas de TI, entorno de piloto, backups, DNS/HTTPS, permisos de hosting y acceso a datos. |
| F0-19 | Aprobar F1 y fijar hito del primer piloto | [ ] | Cumplir los criterios de entrada de sección 9. |

Estados `[x]` completado, `[~]` preparado o en revisión, `[ ]` pendiente. F0 está iniciado y quedan acuerdos de negocio por resolver. La documentación de planificación permanece local por el carácter público del repositorio de código.

## 3. Alcance del primer piloto integral

| Área funcional | Recorrido que debe funcionar de extremo a extremo |
| --- | --- |
| Organización y proyectos | Crear usuarios, asignar jefe y áreas, crear proyecto, controlar accesos, fechas y cierre. |
| Trabajo interno | Crear/asignar tareas, revisión, observaciones, dependencias, avance y excepciones de fecha. |
| Cliente / correspondencia | Registrar correo y adjuntos, asignarlo, controlar plazo, observaciones y respuesta. |
| Entregables y envíos | Importar maestro, consultar documentos, emitir revisiones, transmittal, acuse, respuesta, levantamiento de observaciones y avance. |
| Almacén | Registrar equipo, consultar calendario, reservar, entregar, devolver y gestionar fallas o calibración según regla aprobada. |
| Compras | Solicitud, aprobación según regla, cotización, OC, seguimiento, recepción y alta de equipo cuando corresponda. |
| Transversales | Avisos y recordatorios por alcance, búsqueda autorizada, informes/exportaciones esenciales, auditoría y operación/backups. |

Para cerrar cada módulo debe existir al menos un recorrido feliz y uno negativo realista por rol. El paquete integrado deberá probar además dependencias entre módulos. Por ejemplo, una observación de cliente crea o vincula una tarea, una compra recibida puede originar un equipo de almacén y un miembro retirado pierde acceso a todos los recursos del proyecto.

## 4. Registro de decisiones y agenda de talleres

### Ronda 1. Decisiones que condicionan F1

| ID | Preguntas concretas | Decisión del usuario / aspectos aún por validar | Validador propuesto |
| --- | --- | --- | --- |
| D02a | Directorio y pertenencia a áreas. | **Aceptado.** Identidad individual, área asignada a cada usuario y etiquetas de colores con nombre visible. Gerencia y TI pueden pertenecer a varias áreas. Queda confirmar quién mantiene el catálogo y personal sin cuenta. | Gerencia + TI |
| D02b | Creación, administración y visibilidad de proyectos. | **Aceptado.** Permiso por proyecto por defecto, acceso global de Gerencia explícito y permisos de gestión TI; coordinar el alcance administrativo aumentado con D10b. | Gerencia + jefes |
| D02c | Jefatura y transferencias. | **Aceptado.** Responsable principal activo, delegación y transferencia auditada. Si un admin intenta retirar o transferir al jefe principal, debe seleccionar un reemplazo activo específico antes de confirmar; sin reemplazo, no se aplica la operación. | Gerencia + jefes |
| D03a | Identidad y código de proyecto. | **Aceptado.** ID interno inmutable, código empresarial único, cambios auditados y alias opcional para códigos anteriores. Confirmar reglas de unicidad y clientes contratante/final. | Jefes + Control Documentario |
| D03b | Fases empresariales y cierre. | **Aceptado.** Fase empresarial y estado operativo separados. Comprobar obligaciones abiertas al cerrar; excepciones solo con aprobación y auditoría. Definir fases y autoridad de excepción con negocio. | Jefes + Planificación |
| D06a | Creación, asignación, revisión y evidencia de tareas. | **Aceptado.** Opción «Requiere revisión o evidencia» marcada por defecto, se puede desmarcar si no aplica. Al marcar, especificar tipo de revisión y/o evidencia exigida; al desmarcar se admite cierre directo según permiso. Definir autoridad de configuración y aprobación. | Jefes + Ingeniería |
| D06b | Vencimientos y reducción de fecha de entrega. | **Aceptado.** Mostrar tareas afectadas, fechas originales/nuevas, motivo obligatorio y autoridad explícita para excepción o replanificación auditada. | Jefes + Planificación |
| D10a | Retiro, cierre y archivo. | **Aceptado:** retirar a una persona implica perder acceso a la información, incluyendo alertas y archivos. Propuesta de UI: «Proyectos archivados/borrados» para jefes con historial; «Proyectos terminados» en consulta para colaboradores que conservan membresía (validar con ellos). Pendiente retención, recuperación y diferencia entre archivo y borrado. | Gerencia + TI |
| D10b | Facultades de TI y Gerencia. | **Aceptado en dirección:** ambos disponen de privilegios administrativos autorizados y switch «Vista usuario / Vista admin», facilitando diagnóstico y revisión. La vista solo cambia presentación; permisos y auditoría se comprueban en API. Definir facultades concretas de TI, lectura de contenido, exportaciones y pruebas con identidad de ejemplo. | TI + Gerencia |

### Ronda 2. Control documentario y cliente

| ID | Pregunta y evidencia requerida | Validador |
| --- | --- | --- |
| D04a | Obtener las plantillas oficiales de lista de entregables y master histórico. Validar códigos internos/cliente, columnas obligatorias, subestaciones, responsables y WBS. | Control Documentario + Ingeniería |
| D04b | **Pendiente de validación empresarial.** Confirmar estados, secuencias, E/EPA, DPC, ACC, A, AB, R y pesos. La discrepancia A al 95 % en v0.5 vs 100 % en README y la variante R al 30 % podrían proceder de código generado por IA sin revisión (hipótesis del usuario). La v0.5 sigue siendo referencia provisional; solicitar cálculos oficiales. | Control Documentario + Ingeniería |
| D04c | Definir qué se incluye en el denominador de avance, no aplica, sin estado, etapas vacías, pesos por proyecto, redondeo y cambios históricos. Solicitar tres cálculos de ejemplo aprobados. | Planificación + Control Documentario |
| D05a | Quién registra y asigna correos, plazo de respuesta, observaciones de texto/archivo, reglas de reasignación y respuesta/acuse. | Jefes + Control Documentario |
| D05b | Qué se incluye en un envío, correlativo por proyecto o empresa, corrección de envío, destinatario y archivo emitido. Definir si envíos físicos requieren evidencia adicional. | Control Documentario + Logística |
| D10c | **Aceptado:** validación formal de correos, entregables y observaciones configurable por tipo de registro y proyecto, preferentemente a cargo de Control Documentario. Si se exige, estado «Por validar» hasta confirmación con actor/fecha; definir rectificación y sustituto autorizado. | Jefes + Control Documentario + TI |

### Ronda 3. Logística y compras

| ID | Pregunta y evidencia requerida | Validador |
| --- | --- | --- |
| D07a | **Fuente confirmada: Excel de inventario.** El usuario aún debe conseguir una copia autorizada o anonimizada. Pendiente alcance (serializados, herramientas, consumibles), columnas, claves, calidad y existencias. | Logística |
| D07b | Intervalos de reserva, aprobación directa o por almacén, devolución atrasada, bloqueo por falla/calibración, anulaciones y equipo sustituto. | Logística + Operaciones |
| D08a | Proyecto/área obligatorios, cotizaciones mínimas, aprobación por monto/moneda, responsabilidad de cada transición, proveedor y referencia OC. | Logística + Contabilidad + Gerencia |
| D08b | Recepciones parciales, cancelación, devoluciones, alta de equipo y autoridad frente al ERP vigente. Preparar ejemplos reales sin información sensible. | Logística + Contabilidad |

### Ronda 4. Operación e interacción transversal

| ID | Pregunta | Validador |
| --- | --- | --- |
| D01a | Propietario del producto, repositorio, hosting y cuentas empresariales, restricciones de clientes, presupuesto, requisitos de backup y recuperación. | Gerencia + TI |
| D01b | Proveedor de correo, buzón autorizado, mensajes a clientes, posible SAP/ERP. Qué integraciones deben funcionar en el primer piloto integral. | TI + Gerencia |
| D09a | Umbrales de vencimiento, calendario laboral, zona horaria, avisos críticos, silencio/preferencias y canales fuera de la app. | TI + usuarios |
| D09b | Reportes esenciales, quién exporta, qué significa avance, filtros frecuentes, dispositivo y tamaño de archivo habitual, volumen de proyectos y usuarios concurrentes. | Gerencia + TI + áreas |

Las decisiones marcadas como aceptadas recogen las anotaciones del usuario durante F0 y quedan disponibles para ratificación con las áreas responsables. Cada sesión debe conducir a una decisión explícita. Registrar ID, fecha, alternativas, resultado, responsable que lo aprobó, requisitos afectados y evidencia. Si el responsable desconoce una regla, dejar la pregunta abierta con un plazo y una persona asignada. Las decisiones de F1 se resuelven primero. Las de F2–F6 pueden avanzar en paralelo y quedan como dependencias de cada fase.

## 5. Auditoría inicial de posibles errores y riesgos

Revisión de Nakama `v1.0.0` y análisis de riesgos de expansión. La columna Evidencia distingue comportamiento observado en código (**C**), reproducción local con datos sintéticos (**R**), hipótesis derivada del comportamiento (**H**) y riesgo propio de un módulo aún por crear (**N**). Se ejecutaron dos pruebas exploratorias contra PostgreSQL dedicado `nakama_test`. Las pruebas documentan el comportamiento original de v1.0.0. El estado de las correcciones en el árbol de trabajo se registra debajo; las decisiones de negocio restantes se implementarán en sus fases correspondientes. Las prioridades son propuestas para ordenar el trabajo.

| ID | Posible problema | Evidencia | Impacto estimado | Validación / medida propuesta |
| --- | --- | --- | --- | --- |
| TEC-01 | Completar un proyecto con tareas abiertas puede dejarlas bloqueadas. | C/R: `ChangeProjectStatus` permite completar sin consultar tareas y `TasksEndpoints.Flow` devuelve 409 en proyecto cerrado. La prueba exploratoria confirmó 204 al cerrar y 409 al iniciar una tarea que continuó Pendiente. Completed es terminal. | Alto | Crear proyecto con tarea pendiente, completar proyecto y probar iniciar/cerrar tarea. Definir precondiciones de cierre y excepciones auditadas, incluyendo luego entregables, reservas y compras. |
| TEC-02 | Notificaciones antiguas pueden conservar datos visibles tras retirar a un miembro. | C/R: `NotificationEndpoints.List/Count` filtran por destinatario. En la prueba, después de retirar membresía el detalle de tarea devolvió 403, pero el feed siguió mostrando su título en una alerta enviada antes de la retirada. | Alto | Asignar tarea, generar alerta, quitar asignaciones y miembro. Verificar feed, contador, enlaces y cuáles metadatos deben conservarse tras revocación. Aplicar política de visibilidad aprobada. |
| TEC-03 | Si falla PostgreSQL después de borrar un archivo, el registro puede apuntar a un objeto ausente. | C/H: `TaskAttachmentsEndpoints.Delete` elimina el objeto antes de `SaveChangesAsync`. El upload compensa si falla DB, pero hay ventanas de fallo parcial. | Alto | Inyectar fallos de almacenamiento/DB y cancelación. Diseñar estados de archivo pendiente/listo/borrado, operaciones reintentables y reconciliación de objetos. Resolver antes de F2/F3. |
| TEC-04 | Cambiar el proyecto o abrir un enlace a una pestaña puede perder contexto o mostrar datos previos. | H: `ProjectBoardView` carga con `onMounted`, su pestaña es un `ref`, y la ruta de proyecto solo contiene `projectId`. Vue Router puede reutilizar la vista al cambiar parámetros. | Medio-alto | Navegar entre proyectos sin recarga, abrir enlace directo de notificación, refrescar pestaña y probar volver/adelante. Diseñar rutas anidadas y carga por parámetro. |
| TEC-05 | Una vista de proyecto grande puede volverse lenta por solicitudes y datos acumulados. | C/H: `ProjectBoardView.load` trae proyectos, etapas, tareas, miembros y usuarios, luego solicita miembros por cada etapa. `TasksEndpoints.List` materializa la lista de tareas sin paginación. | Medio-alto | Medir con volumen realista. Cargar por pestaña, paginar, filtrar en servidor y obtener miembros de etapa por lote. Priorizar las consultas nuevas de documentos y equipos. |
| TEC-06 | El historial renderiza el nombre actual del usuario y puede cambiar visualmente al editar el perfil. | C: `ActivityEndpoints.GetFeed` une `ActivityLog.ActorUserId` con `Users.FullName`. | Medio | Determinar si auditoría requiere snapshot de identidad. Probar renombrar/desactivar y recuperar registros históricos. |
| TEC-07 | El borrado físico de proyectos puede chocar con auditoría y adjuntos. | C: `ActivityLogConfiguration` tiene relaciones con `DeleteBehavior.Restrict` a proyecto, tarea y usuario. La v0.5 propone borrado en cascada. | Alto | Aprobar archivo/retención, probar eliminación de proyecto con historial y conservar trazabilidad con acceso controlado. |
| TEC-08 | Permisos globales de Admin pueden ocultar errores al introducir roles por área y proyecto. | C: `ProjectAccess` concede acceso total a un Admin activo. Las rutas de administración de proyectos/tareas utilizan políticas Admin. | Alto | Matriz de pruebas cruzadas para actor, rol, área, proyecto y fase. Revisar navegación, endpoints y archivos. Definir migración de administradores actuales. |
| TEC-09 | Fecha de proyecto y hora de vencimiento de tarea pueden confundirse en zonas horarias. | C/H: `Project.EndDate` es `DateOnly` y `WorkTask.DueDate` es `DateTimeOffset?`. | Alto | Definir zona horaria y fecha/hora límite del día, probar fin de mes, medianoche, replanificación y zona distinta. |
| TEC-10 | Requisito de 50 MB y formatos técnicos requiere validar toda la ruta de transferencia. | C: límite de adjuntos por defecto 10 MB y allowlist actual sin DWG ni SCD. | Alto | Probar archivo sintético de 50 MB, carga interrumpida, extensión incorrecta, descarga privada y restore. Acordar política antivirus y storage antes de archivos externos. |
| TEC-11 | Documentación arquitectónica desactualizada puede inducir decisiones equivocadas. | C: ADR 012 aún describe rate limiting en memoria, mientras `LoginRateLimiter` usa PostgreSQL desde v1.0.0. | Medio | Revisar ADR vigentes y agregar decisiones de ampliación. Corregir referencias operativas antes de F1. |
| TEC-12 | El retiro con responsable asignado puede quedar bloqueado y demorar la revocación. | C: `RemoveProjectMember` devuelve 409 si quedan tareas o etapas asignadas, y bloquea eliminación del Owner. | Alto | Probar baja con asignaciones activas, transferencia de jefe y sesiones vigentes. Acordar retiro efectivo y flujo de reasignación. |
| TEC-13 | El estado cerrado tiene restricciones diferentes en UI y API según operación. | C/R: `ProjectBoardView` deshabilita Editar para proyectos cerrados. La prueba confirmó que una edición por API en proyecto Completed devuelve 204 y que agregar un miembro devuelve 201. | Alto | Definir operaciones autorizadas tras cierre (corrección excepcional, acceso, archivo). Probar la API directamente para asegurar que los permisos y restricciones no dependen de un botón. |
| FUT-01 | Un rol nuevo concede acceso excesivo a compras/documentos o auditoría. | N | Alto | Privilegios por acción y alcance, pruebas negativas e invariantes de separación de funciones. |
| FUT-02 | Doble emisión por doble clic/reintento o número TR duplicado. | N | Alto | Restricciones de unicidad, transacción, clave idempotente y ensayo concurrente. |
| FUT-03 | Revisión equivocada o archivo reemplazado después de emisión. | N | Alto | Snapshot de emisión, archivos versionados, correcciones auditadas y prueba de enmienda. |
| FUT-04 | Importación altera fechas, crea duplicados o sobrescribe cambios de otro usuario. | N y riesgos declarados en v0.5 | Alto | Simulación, revisión humana, validación por fila, idempotencia, semántica de actualizaciones y conflictos. |
| FUT-05 | Reserva solapada, equipo averiado/calibración vencida o doble devolución. | N | Alto | Invariantes transaccionales en PostgreSQL, pruebas de intervalos límites y cambios concurrentes de condición. |
| FUT-06 | Compra por moneda incorrecta, aprobación saltada o recepción parcial mal registrada. | N | Alto | Máquina de estados, políticas por monto/moneda, modelo de recepciones y datos monetarios decimales. |
| FUT-07 | Aviso duplicado/obsoleto por replanificación o dos réplicas. | N | Alto | Deduplicación por entidad/umbral/destinatario/fecha, revalidar pendiente y permisos antes de entrega. |
| FUT-08 | Reporte/exportación contiene entidades ajenas o permisos revocados mientras se genera. | N | Alto | Filtrar en servidor al solicitar y entregar, auditar exportaciones y validar permisos en descarga. |
| FUT-09 | Confusión entre avance interno y ponderado o registros excluidos. | N | Alto | Política de cálculo versionada, casos aprobados, mostrar definición y desglose verificable. |
| FUT-10 | Acumular vistas, caches y permisos inconsistentes al añadir módulos. | N | Medio-alto | IA por rol y proyecto, rutas profundas, estado de filtros en URL, carga diferida y componentes comunes. |
| FUT-11 | Correos con código ambiguo, adjuntos peligrosos o reintento de sincronización. | N | Alto | Bandeja de clasificación manual, deduplicación por identificador externo, cuarentena y validación de alcance. |
| FUT-12 | Despliegues/migraciones y backups incompatibles con datos y archivos previos. | N | Alto | Migraciones aditivas, ensayo con copia aislada, respaldo coordinado, restore verificable y procedimiento de rollback. |

### Primeras reproducciones realizadas

Ambas pruebas exploratorias pasaron al comprobar los comportamientos observados en código. Se usaron proyectos, tareas y personas sintéticas, exclusivamente en la base local dedicada de integración. Los resultados son evidencia de comportamiento de la versión 1.0.0 y requieren un criterio empresarial antes de considerarlos defectos de aceptación.

| Caso | Pasos | Resultado verificado | Decisión / futura prueba de aceptación |
| --- | --- | --- | --- |
| TEC-01 y TEC-13 | Crear proyecto y tarea pendiente, completar proyecto, intentar iniciar tarea, editar nombre del proyecto cerrado y añadir miembro. | Cierre HTTP 204. Inicio de tarea HTTP 409 y estado Pending. Edición del proyecto cerrado HTTP 204. Alta de miembro HTTP 201. | Determinar si cerrar debe exigir terminar/cancelar primero las obligaciones y qué modificaciones son válidas después. Alinear API y UI con una sola política. |
| TEC-02 | Crear tarea asignada, confirmar alerta, quitar asignación, retirar miembro, consultar tarea y feed de alertas. | Consulta de tarea HTTP 403. El feed continuó devolviendo la alerta de asignación anterior con el título de la tarea. | Acordar política de alertas históricas. Propuesta de aceptación: el usuario pierde acceso al recurso y al detalle que deba permanecer confidencial después de la retirada. |

El archivo temporal de las pruebas exploratorias de v1.0.0 se retiró. Esta evidencia histórica se conserva para comparar con las regresiones permanentes añadidas durante la corrección.

### Estado de correcciones y pendientes (F0)

| ID | Estado | Cambio aplicado / evidencia y trabajo restante |
| --- | --- | --- |
| TEC-01 | Corregido para tareas de v1.0.0 | Completar o cancelar con una tarea abierta devuelve 409 y conserva el proyecto. Crear tareas y cerrar serializan sobre la fila del proyecto en PostgreSQL, incluso entre réplicas. Pruebas de cierre y concurrencia. F1–F5 ampliarán obligaciones y excepciones auditadas. Revisar datos existentes de proyectos cerrados con tareas abiertas antes de migrarlos. |
| TEC-02 | Corregido para los canales actuales | Feed, contador, lectura individual y marcar todas consultan el acceso vigente por membresía o rol Admin activo. Mi trabajo también revalida acceso aunque conserve asignaciones históricas. Las entregas push pendientes revalidan el permiso antes de enviar. Se conserva el evento histórico en DB; alertas ya entregadas al dispositivo no son retractables. Prueba de pérdida de acceso que conserva alertas de otro proyecto. |
| TEC-03 | Corregido en el flujo de adjuntos; validación operativa pendiente | Migración aditiva `AddAttachmentCleanup`. El borrado lógico y la cola se guardan juntos con auditoría. Un worker reclama trabajos con condición atómica en PostgreSQL y reintenta el borrado de bytes. La carga registra una intención de limpieza antes de escribir, protegida por transacción hasta confirmar metadatos y retirar la intención. El bloqueo de la fila del proyecto se adquiere al confirmar los metadatos, tras transferir los bytes, para reducir contención. Los intentos fallidos son elegibles tras una hora. Pruebas de reintento después de fallo de storage y fallo de escritura real inducido en PostgreSQL (el registro y bytes existentes se conservan y la carga huérfana se recupera). Pendiente ensayo de caída de proceso, commit ambiguo, S3 real, restore y reconciliación de objetos heredados, además de monitorizar cola. En despliegue de varias réplicas usar almacenamiento compartido/privado. |
| TEC-04 | Corregido para pestañas actuales | `AppLayout` ya remonta la vista al cambiar la ruta del proyecto. La pestaña se deriva ahora de `?tab=members/settings/activity`, con fallback al tablero ante valor inválido o sin permiso, navegación atrás/adelante y enlaces compartibles. Pruebas con Vue Router de enlace directo, navegación atrás y pestaña restringida. Pendientes rutas anidadas de módulos nuevos y UAT en navegador. |
| TEC-05 | Mitigado | El listado de usuarios solo se solicita en Equipo editable. Configurar etapas obtiene todas las membresías en una sola llamada autorizada (`GET /api/projects/{projectId}/stage-members`). Se eliminan las consultas HTTP por etapa y se prueba el acceso a la nueva ruta. Pendientes paginación de tareas, carga por módulo y prueba de volumen. |
| TEC-06 | Pendiente F1 | Aprobar snapshot de identidad y retención de auditabilidad. El historial actual sigue usando el nombre vigente. |
| TEC-07 | Pendiente F1 | Diseñar archivo/baja, visibilidad histórica y recuperación/retención según D10a antes de introducir borrado. |
| TEC-08 | Pendiente F1 | Matriz efectiva de Gerencia/TI/jefes, áreas y permisos. Switch de presentación, auditoría y pruebas de autorización. |
| TEC-09 | Pendiente F1 | Definir zona horaria de negocio y semántica de fecha de entrega, luego validar excepciones y vencimientos. |
| TEC-10 | Pendiente F2 | Validar formatos, antivirus, tamaño de 50 MB, límites de proxy y storage extremo a extremo y recuperación. |
| TEC-11 | Corregido | ADR 012 actualizado con limitación de intentos compartida en PostgreSQL, valores y proxy confiable. |
| TEC-12 | Mitigado; pendiente F1 | Ya se puede retirar al miembro con tareas completadas/canceladas conservando sus asignaciones históricas y revocando Mi trabajo, alertas y detalle. El administrador puede retirar membresías de etapa aunque el proyecto esté cerrado. Aún se exige resolver asignaciones abiertas y retirar membresías de etapa antes del retiro de proyecto; el Owner sigue protegido. F1: transferencia atómica con reemplazo, flujo de reasignación y retiro efectivo con responsabilidades pendientes. |
| TEC-13 | Corregido parcialmente | API rechaza editar proyecto cerrado, agregar miembros, crear tareas, mutar comentarios/adjuntos y demás cambios operativos de tareas, incluyendo bloqueos y protección de subtareas/dependencias heredadas. Cambios estructurales principales y cierre se coordinan con fila bloqueada. UI mantiene consulta y oculta acciones pertinentes; permite a admin revocar acceso al quitar membresías de etapa/proyecto. Pendiente política completa sobre archivo y correcciones excepcionales, y pruebas concurrentes más amplias. |

Los riesgos FUT-01 a FUT-12 siguen abiertos como condiciones de diseño/pruebas de las fases nuevas, junto al ensayo operativo de TEC-10.

#### Regresiones automatizadas de las correcciones

| Casos | Prueba automatizada |
| --- | --- |
| TEC-01, TEC-13 | `ProjectsApiTests.Closing_requires_terminal_tasks_and_closed_project_rejects_structural_changes` y `Concurrent_closure_and_task_creation_cannot_leave_an_open_task_in_a_closed_project`. Diferentes solicitudes HTTP concurrentes comparten PostgreSQL. |
| TEC-02, TEC-12 | `NotificationsApiTests.Removed_member_cannot_read_project_notifications_but_retains_other_project_notifications` y `Former_member_loses_closed_project_access_even_when_historical_task_assignment_is_preserved`. |
| TEC-03 | `TaskCollaborationApiTests.Attachment_deletion_queues_storage_cleanup_and_retries_after_failure` y `Database_failure_preserves_registered_attachment_and_recovers_unregistered_upload`. La segunda fuerza un fallo de escritura mediante trigger exclusivo de la base de integración local. |
| TEC-04, TEC-05 | `ProjectBoardView.test.js` (entrada directa a Historial, carga diferida por pestaña, atrás y permisos); `StagesApiTests.Project_stage_members_are_grouped_and_protected_by_project_access`. |
| TEC-13 | `TaskCollaborationApiTests.Closed_project_keeps_comments_and_files_readable_but_disallows_changes` y variante cerrada de `TaskDetailView.test.js`. |

**Verificación final local:** backend 176 pruebas aprobadas, 0 fallidas y 0 omitidas (`dotnet test Nakama.sln --configuration Release --no-restore`). Frontend 71 pruebas aprobadas en 23 archivos (`npm test`). Compilación Release de la solución sin errores ni advertencias y compilación de producción Vue/Vite correcta con una URL HTTPS sintética de API para el build. Se usaron datos de pruebas y PostgreSQL de integración local.

La nueva migración se verifica con las bases recreadas por las pruebas de PostgreSQL y `dotnet ef migrations has-pending-model-changes` confirma la coincidencia del modelo con el snapshot. La aplicación de la migración en ambientes de piloto/producción se realiza en su despliegue.


## 6. Muestras y evidencia necesaria antes de diseñar reglas definitivas

Solicitar ejemplos anonimizados o autorizados, con datos suficientes para representar reglas reales. El material puede provenir de la empresa en documentos y hojas aprobadas. No hacen falta cuentas ni contraseñas reales durante F0.

| Material | Para qué sirve | Estado |
| --- | --- | --- |
| Un proyecto terminado y uno en curso, con fases, responsables y cambios de plazo | Identificar ciclo de vida, atributos e historial | Pendiente |
| Lista de áreas y cargos, y quién crea/edita/valida cada entidad | Matriz de autorización y casos límite de usuarios | Pendiente |
| Excel oficial de entregables y master de control documentario, con datos autorizados | Diseñar importador, códigos, alias, revisiones y conciliación | Solo demo de 12 filas disponible |
| Ejemplo de envío/transmittal, acuse y respuesta con observaciones | Definir entidad, correlativo y flujo del cliente | Pendiente |
| Ejemplo de cálculo del avance y tableros usados por Planificación | Validar fórmula, pesos, no aplica y reportes | Pendiente |
| Excel de inventario, reservas, devolución y calibración | Diseñar importación, disponibilidad e inventario | Fuente Excel confirmada; archivo aún por conseguir |
| Solicitud de compra, cotización, OC y recepción, incluida excepción | Diseñar campos por estado y política de aprobación | Pendiente |
| Ejemplos de avisos y reportes que usa la empresa | Priorizar pantalla inicial y notificaciones | Pendiente |
| Requisitos de alojamiento, retención, backups y acceso remoto de TI | RNF y decisión de Railway | Pendiente |

## 7. Diseño técnico que debe decidirse en F0

La arquitectura del monolito modular de Nakama sigue siendo una buena base. Durante F0 se decide dónde termina la responsabilidad de cada módulo, cómo se enlazan las entidades y cómo asegurar que una ampliación conserva las funciones actuales. El diseño detallado de tablas, índices y endpoints se realiza junto con cada fase una vez validadas las reglas.

| Decisión de arquitectura | Propuesta de partida | Evidencia de aceptación |
| --- | --- | --- |
| Identidad, rol y permiso | Identidad única. Capacidades globales y por proyecto/área evaluadas en servidor, con matriz de autorización versionada. | Casos positivos/negativos, reglas de transferencia y retiro, auditoría y compatibilidad con cuentas v1.0.0. |
| Límites de dominios | Projects, Tasks, Correspondence, DocumentControl, Equipment, Procurement, Notifications y Reporting. Mantener relaciones por IDs y contratos explícitos. | Diagrama de relaciones con propietario de cada entidad e invariantes. |
| Estados | Definir máquina de estados y operaciones permitidas por módulo. Registrar correcciones, cancelaciones, estados terminales y precondiciones. | Tabla de transiciones aprobada por negocio, casos felices y excepciones. |
| Archivo y versiones | Servicio privado reutilizable, metadata por entidad, identidad del objeto independiente del nombre, versionado de revisiones y estrategia de reconciliación. | Ensayo de carga/descarga/restore y fallos entre DB y storage. |
| Transacciones e idempotencia | Usar PostgreSQL para invariantes y concurrencia. Separar entrega de avisos/reminders y otros efectos externos mediante trabajo persistente y reintentable. | Pruebas de concurrencia sobre reservas, correlativos, importaciones, compras y avisos. |
| Auditoría | Evento por actor/acción/proyecto/entidad con detalle necesario y retención aprobada. Separar permisos de lectura documental y de auditoría. | Integridad del historial, pruebas de acceso, modificación y exportación. |
| Navegación y rendimiento | Rutas de proyecto y submódulos persistentes en URL, carga diferida, filtros paginados, datos de resumen independientes de detalle. | Wireframes aprobados, prueba de navegación y consultas medibles. |
| Operación | Separar ambientes y secretos. Mantener release estable, migraciones aditivas y respaldo DB+archivos. Validar Railway con TI. | Despliegue de prueba, smoke test, backup/restore y límites de carga reales. |

### Glosario mínimo a validar

| Término | Definición de trabajo |
| --- | --- |
| Proyecto | Unidad empresarial a la que se asignan personas, alcance, cliente y fechas. |
| Fase empresarial | Situación de ejecución de un proyecto, como Planificación, Ingeniería o Fabricación. |
| Etapa de tablero | Columna ordenada de trabajo dentro del proyecto. |
| Etapa documental | Categoría de entregables a la que puede asignarse una ponderación. |
| Tarea | Trabajo interno asignado a una o más personas. |
| Entregable | Documento técnico comprometido con el cliente que conserva un código y sus revisiones. |
| Revisión | Versión contractual del entregable con su documentación, fechas y respuesta. |
| Envío / transmittal | Registro de una remisión concreta al cliente, que puede incluir varias revisiones. |
| Acuse | Evidencia de recepción de un envío por el cliente. |
| Observación | Comentario o solicitud de corrección originada en un correo o una revisión, con seguimiento hasta su levantamiento. |
| Reserva | Compromiso de disponibilidad de un equipo para un proyecto durante un intervalo. |
| Compra | Seguimiento del requerimiento, aprobación, pedido y recepción de un bien/servicio del proyecto según política. |

## 8. Plan de validación visual y pruebas de aceptación

1. **Mapa actual de Nakama.** Inventariar patrones existentes y principales recorridos de usuario/administración en v1.0.0. Reutilizar el sistema visual navy/amarillo y los controles de navegación actuales.
2. **Flujos de negocio.** Validar inicio, resultado, actor, decisión y errores principales. La [especificación de flujos y wireframes](f0-flujos-wireframes.md) contiene nodos, conexiones, decisiones, pantallas y estados para trasladar a Figma.
3. **Wireframes.** Revisar jerarquía de proyecto, navegación Cliente/Interno, fichas de documento y correo, historial, reserva y compra. Probar la ruta móvil. El usuario puede editar el esquema antes de invertir en componentes detallados.
4. **Prototipo Figma.** Crear un recorrido clicable por módulo y por rol, con datos ficticios y variantes de espera/error/sin acceso. Los nombres de frames y enlaces propuestos quedan escritos en el paquete de diseño.
5. **Validación de usabilidad.** Solicitar a representantes que ejecuten escenarios sin explicación del diseñador. Observar dudas, tiempos y errores, registrar hallazgos y revisar los wireframes. Las mediciones de tiempo deben distinguir un problema de interfaz de una decisión de negocio pendiente.
6. **Handoff.** Por pantalla acordar RF, data visible, operaciones, permisos, validaciones, estado vacío/loading/error, adaptación móvil, navegación, eventos de historial/alerta y criterio UAT. El código se implementa después de validar el flujo.

### Plan de pruebas para la ampliación (por cada módulo y al integrar)

| Nivel | Qué cubre |
| --- | --- |
| Dominio | Reglas, transiciones, fechas, pesos, montos y límites. |
| Integración real con PostgreSQL | Autorización, concurrencia, persistencia y migraciones, deduplicación, transacciones y errores. |
| API/contrato | 400/401/403/404/409, payloads, límites y compatibilidad con clientes actuales. |
| Frontend | Controles por rol, navegación, filtros, estados, feedback y accesibilidad. |
| E2E con datos sintéticos | Recorridos completos por perfil desde el login al resultado de negocio. |
| Operativa y seguridad | Despliegue, backup/restore, archivo de 50 MB, revocación, retry en dos instancias, conexiones y carga acordada. |
| UAT | Dueños de proceso, resultados esperados y evidencia de aceptación registrada. |

Conservar las 236 pruebas de referencia de `v1.0.0` y ampliar la suite con los hallazgos TEC y los nuevos RF. No se exige que todas las preguntas de almacén/compras se resuelvan para comenzar F1, pero los casos transversales que afectan a roles, proyectos y archivos sí deben estar definidos antes de cambiar esos dominios.

## 9. Condiciones para comenzar F1 y cerrar F0

### Antes de implementar F1

- [x] Release base publicado, fuentes y RF/RNF normalizados.
- [x] Objetivo del piloto integral y nivel de diseño acordados con el usuario.
- [x] Borrador de flujos, wireframes y riesgos preparado.
- [ ] Identificar responsable de producto y responsables funcionales.
- [ ] Validar D02 (roles, áreas y autoridad), D03 (proyecto y fase), D06 (tareas y evidencias), D10 (alcance y archivo). Acordar titularidad de datos de D01 si se usarán datos reales.
- [ ] Aceptar flujo de proyecto, asignación, retiro, tarea y cambio de fecha de entrega. Registrar las decisiones sobre cierre con trabajo pendiente.
- [x] Priorizar los riesgos TEC y corregir los de la base abordables en F0; registrar regresiones y pendientes en sección 5. Queda ratificar el backlog restante de F1.
- [ ] Crear historias de F1 con matriz RF, criterios de aceptación, diseño y pruebas. Mantener v1.0.0 como línea de comparación.

### Antes de aceptar F0 completo para el piloto integral

- [ ] Resolver o asignar responsable y plazo a D04, D05, D07, D08 y D09, y definir alcance de F6.
- [ ] Recibir ejemplos representativos autorizados de cada módulo o definir datos sintéticos alternativos aprobados como criterio de prueba.
- [ ] Validar el mapa de navegación y wireframes por perfil, incluidos los flujos de campo y móvil.
- [ ] Acordar alcance final de RF de prioridad media, integraciones externas, disponibilidad, privacidad y recuperación.
- [ ] Registrar los resultados UAT esperados por área y las condiciones de salida de F1–F6.

## 10. Próxima sesión de trabajo

Profundizar las decisiones aceptadas de D02, D03, D06 y D10. Concretar la matriz de autoridad global, TI, jefe de proyecto, encargado de área, miembros y validador de Control Documentario, así como las excepciones de cierre, retiro y archivo. El resultado será una matriz de permisos por acción y ámbito y diagramas operativos de alta, asignación, retiro y cierre. Detallar revisión/evidencia y vencimientos y preparar las primeras historias de F1. En paralelo, reunir el material de F2–F5 y trasladar el paquete inicial de wireframes a Figma.
