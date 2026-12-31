# F0 — flujos funcionales y wireframes para Figma

**Borrador de baja fidelidad.** Material de diseño para la primera versión integral de Nakama. Incluye todos los ámbitos principales — organización, proyectos, trabajo interno, cliente, entregables, almacén, compras y capacidades transversales. Se complementa con [F0](f0-validacion-diseno.md) y los [RF/RNF trazables](plan-integracion-nakama.md). Los flujos incorporan las decisiones aceptadas de F0 y conservan como propuestas los puntos pendientes de ratificación. Los nombres, proyectos, importes y datos de ejemplo son ficticios. Su finalidad es facilitar la validación con los responsables antes de diseñar la interfaz definitiva.

## 1. Recorrido del proyecto y referencia visual

La secuencia de proyectos aclara el cambio entre el flujo actual y la propuesta. En v1.0.0, la tarjeta de proyecto abre el tablero directamente. En la propuesta, abre una portada breve del proyecto y desde allí se elige el tablero o un módulo nuevo.

![Recorrido desde la lista de proyectos hasta el tablero actual](images/recorrido-proyectos-a-tablero.png)

Las imágenes muestran cuatro pantallas de ejemplo con el sistema visual actual de Nakama. Una propone una entrada directa a cada tipo de trabajo. Otra separa revisión vigente, respuesta del cliente, validación de Control Documentario y observaciones por corregir. La tercera muestra correo y respuesta. La cuarta muestra compra, paso pendiente y persona responsable.

![Propuesta de pantallas Nakama para abrir trabajo por nombre y consultar estado documental](images/propuesta-pantallas-nakama.png)

![Propuesta de pantallas para correos y compras con siguiente responsable visible](images/propuesta-correos-compras-nakama.png)

Son propuestas ilustrativas generadas a partir de los colores, la barra lateral y los componentes visibles hoy. Los textos y datos de muestra requieren revisión. Las imágenes no implican que esas funciones ya estén implementadas. Sirven como punto de partida para dibujar en Figma junto a las capturas de referencia actuales.

### Páginas y frames propuestos

| Página | Contenido |
| --- | --- |
| 00 — Referencia v1.0.0 | Capturas o reconstrucción de Login, Resumen, Proyectos, Mi trabajo, Tablero, Usuarios e Historial de Nakama actual. |
| 01 — Arquitectura de información | Mapa de navegación global y dentro de cada proyecto. Visibilidad por alcance/rol. |
| 02 — Flujos de negocio | Diagramas FL-01 a FL-10, usando carriles por actor y los textos de conexión definidos abajo. |
| 03 — Wireframes escritorio | Frames W-01 a W-11, W-13 y W-14, ancho de referencia 1440 px. |
| 04 — Wireframes móvil | Frames W-12 y adaptaciones prioritarias, ancho de referencia 390 px. |
| 05 — Componentes y estados | Tabla, filtros, badge, calendario, timeline de revisión, alertas, formulario, modal, errores, permisos y conflictos de concurrencia. |
| 06 — Prototipo de recorridos | Conexiones entre frames ligadas a cada FL. Anotar reglas aún pendientes. |

Convención de diagramas: rectángulo = pantalla/acción, rombo = decisión, círculo inicial/final = entrada/salida y conector etiquetado = resultado. Usar carriles de Responsable, Jefe de Proyecto, TI, Control Documentario, Logística, Contabilidad, Cliente (externo) y Sistema cuando corresponda. El cliente externo representa una interacción registrada por el equipo o un canal autorizado, sin presuponer portal de acceso. Las ramas de autorización se comprueban en el servidor, incluso si no se ven en pantalla.

Cada frame debe indicar RF relacionados, rol/ámbito, objetivo, datos obligatorios y operación principal. Crear variantes `default`, `empty`, `loading`, `error`, `forbidden`, `conflict` y `read-only/archived` cuando apliquen. El estado deshabilitado debe explicar por qué, especialmente cuando hay un archivo inválido, datos obligatorios incompletos, conflicto de reserva o permiso insuficiente.

## 2. Dirección visual y estructura

Los usuarios reales son ingenieros, control documentario, jefes, logística y TI. En oficina necesitan encontrar/filtrar registros densos y en campo consultar una tarea, observación, equipo o entrega desde el móvil. El producto debe transmitir el contexto del proyecto, el siguiente paso y la evidencia que respalda una decisión o cambio.

El recorrido distintivo es la **trazabilidad cruzada entre una tarea, un entregable, su revisión, un envío y una observación**, visible desde el proyecto y su historial. Una persona debe saber qué está pendiente, de quién y por qué, incluso después de una nueva revisión o cambio de fecha. Los datos importantes predominan sobre elementos decorativos.

Aplicar las decisiones existentes de `.interface-design/system.md` y `src/frontend/src/shared/styles/workspace.css` para el diseño de alta fidelidad.

| Elemento | Patrón existente / propuesta |
| --- | --- |
| Identidad gráfica | Navy `#08075A` para acciones, navy profundo `#050452` para navegación, amarillo `#FFC800` para orientación/selección. Superficies blancas y canvas `#F5F7FB`. |
| Tipografía | IBM Plex Sans con alternativa Segoe UI. Etiquetas claras, encabezados por prioridad, tamaños cómodos de leer. |
| Densidad | Tarjetas para resumen y trabajo operativo, tablas para registros que requieren comparación por columnas. Usar espaciado de 4 px y bordes suaves. |
| Estados | Texto explícito junto al color. Pendiente, Enviado, Observado, Aprobado, Reservado, En uso, etc. Cada badge pertenece a su dominio. |
| Acciones | Una acción principal por vista. Las secundarias se mantienen próximas a la entidad. Acciones destructivas o de cierre revisan consecuencias antes de confirmar. |
| Accesibilidad | Controles primarios de al menos 44 px, foco visible, navegación por teclado, reducción de movimiento y estructura de tabla con encabezados semánticos. |
| Adaptación móvil | Menú mediante diálogo, tablas convertidas a lista/tarjetas o scroll controlado con identificación de entidad, acciones primarias accesibles y filtros en panel separado. |

## 3. Arquitectura de información (IA-01)

El inicio se personaliza por rol y permisos. La navegación principal contiene módulos que una persona puede usar. La navegación del proyecto mantiene el contexto y permite abrir directamente cualquier entidad autorizada. Decisión pendiente: qué funciones globales (almacén, compras, auditoría) aparecen para cada rol, según D02/D10. Para Gerencia y TI, incluir en cabecera el selector «Vista usuario / Vista admin» con estado visible; el switch cambia la presentación y los permisos se siguen verificando en servidor. Dentro de Proyectos, contemplar «Archivados/borrados» para jefes autorizados y validar «Terminados» de consulta para colaboradores que aún tienen acceso.

```mermaid
flowchart TD
    A[Inicio de sesión] --> B{Sesión y permisos vigentes}
    B -->|Sí| C[Inicio según rol]
    B -->|No| D[Login o acceso restringido]
    C --> E[Proyectos]
    C --> F[Mi trabajo y recordatorios]
    C --> G[Almacén según permiso]
    C --> H[Compras según permiso]
    C --> I[Usuarios y configuración según permiso]
    C --> J[Notificaciones]
    C --> K[Auditoría e informes según permiso]
    E --> P[Proyecto seleccionado]
    P --> S[Portada / resumen del proyecto]
    S --> B[Tablero de tareas]
    S --> L[Correos y respuestas]
    S --> M[Documentos y revisiones]
    S --> N[Observaciones pendientes]
    S --> Q[Compras y órdenes]
    S --> R[Equipo e historial]
    M --> M1[Revisión vigente]
    M --> M2[Respuesta del cliente]
    M --> M3[Control documentario]
    N --> N1[Responsable de corregir]
    Q --> Q1[Solicitud y aprobación]
```

Propuesta de rutas futuras. Mantener los enlaces de v1.0.0 compatibles cuando se incorporen rutas anidadas. `projectId` y el ID de recurso deben resolverse y autorizarse en servidor.

- `/projects/:projectId` — resumen del proyecto.
- `/projects/:projectId/board` — tablero. `/projects/:projectId/team` — equipo. `/projects/:projectId/history` — historial.
- `/projects/:projectId/correspondence/:correspondenceId?`, `/projects/:projectId/deliverables/:deliverableId?`, `/projects/:projectId/submissions/:submissionId?`, `/projects/:projectId/observations` y `/projects/:projectId/document-progress`.
- `/projects/:projectId/equipment`, `/projects/:projectId/purchases/:purchaseId?`. Vistas globales de `/equipment`, `/purchases` y `/audit` para roles autorizados.

Los filtros, pestañas y contexto deben sobrevivir la recarga. Un enlace de alerta abre el recurso concreto y muestra una respuesta adecuada si cambió de estado, fue archivado o dejó de estar autorizado. Validar navegación atrás/adelante y enlaces desde móvil.

## 4. Flujos de negocio para diagramar

### FL-01 — Crear proyecto y asignar equipo (RF-01, RF-02, RF-03, RF-04, RF-44–46)

Actores: TI crea cuentas, autoridad empresarial crea proyecto y el jefe autorizado configura el equipo. D02/D03 determinan quién puede hacerlo. Frames W-01, W-02 y W-03.

```mermaid
flowchart TD
    S[Inicio] --> A[Crear proyecto]
    A --> B{Permiso y datos válidos}
    B -->|No| E[Mostrar campo o acceso rechazado] --> A
    B -->|Sí| C[Guardar proyecto y jefe]
    C --> D[Seleccionar miembro activo, área y rol]
    D --> F{Asignación válida}
    F -->|No| G[Explicar conflicto] --> D
    F -->|Sí| H[Registrar membresía y evento histórico]
    H --> I[Notificar miembro]
    I --> J[Miembro accede a su proyecto]
    J --> Z[Fin]
```

Mostrar área(s) asignada(s) al usuario como etiquetas con texto y color. Gerencia y TI pueden tener varias áreas. El formulario de proyecto presenta código y alias (opcional). Bifurcaciones a dibujar: usuario inactivo, correo duplicado, área/rol inválido, ausencia de jefe, acceso a otro proyecto. Verificar que asignar una persona a un área no abre todos los proyectos de esa área por defecto.

### FL-02 — Retirar miembro, transferir jefatura y cerrar proyecto (RF-04, RF-05a, RF-05b, RNF-03/04)

Actores: jefe y autoridad global. Frames W-02 y W-03. D02/D10 confirman sustitución obligatoria del jefe principal y pérdida de acceso a información al retirar membresía; faltan autoridades de excepción y política de archivo.

```mermaid
flowchart TD
    A[Solicitar retiro o cierre] --> B{Permiso vigente}
    B -->|No| C[Acceso restringido]
    B -->|Sí| D[Consultar asignaciones y obligaciones abiertas]
    D --> E{Retiro o transferencia de jefe principal}
    E -->|Sí| F[Elegir reemplazo activo específico]
    F --> G{Reemplazo válido}
    G -->|No| H[Cancelar o conservar pendiente]
    G -->|Sí| P{Obligaciones abiertas}
    E -->|No| P
    P -->|Sí| R[Mostrar afectados y alternativas autorizadas]
    R --> Q{Resueltas o excepción aprobada}
    Q -->|No| H
    Q -->|Sí| I[Confirmar motivo y decisión]
    P -->|No| I
    I --> J[Aplicar cambios y registrar auditoría]
    J --> K[Revocar acceso cuando corresponda y avisar afectados]
    K --> L[Mostrar historial y estado final]
```

Especificar en Figma una confirmación que liste tareas, documentos, reservas o compras afectadas. El flujo de cambio de fecha debe mostrar fecha anterior, nueva, motivo, respaldo opcional y lista de compromisos posteriores. Si la fecha se cruza con otra obligación, identificar las tareas afectadas y sus fechas, y mostrar replanificación o excepción motivada/auditada. En el cierre, ofrecer consulta del historial a jefes autorizados y comprobar pérdida de acceso del miembro retirado incluso desde alertas y enlaces antiguos.

### FL-03 — Crear tarea, trabajar y revisar (RF-13–17b)

Actores: jefe/miembro autorizado, responsable, revisor. Reutiliza el tablero actual. Frames W-02 y W-05. D06 confirma configurable la exigencia de revisión/evidencia; la opción se marca por defecto.

```mermaid
flowchart LR
    A[Crear tarea y asignar] --> T{Requiere revisión o evidencia}
    T -->|Sí por defecto| V[Especificar tipo requerido]
    V --> B{Fecha permitida}
    T -->|No| B
    B -->|No| C[Solicitar excepción con motivo y autoridad]
    C -->|Rechazada| X[Corregir fecha]
    C -->|Aprobada| D[Pendiente]
    B -->|Sí| D
    D --> E[En progreso]
    E --> F{Bloqueo o dependencia}
    F -->|Sí| G[Bloqueada]
    G -->|Resuelto| E
    F -->|No| H{Requisito de revisión o evidencia activo}
    H -->|No| J[Completar con permiso]
    H -->|Sí| K[Presentar evidencia o revisión solicitada]
    K --> I[Validar requisito configurado]
    I -->|Solicitar cambios| E
    I -->|Cumplido| J
```

En alta/edición, checkbox «Requiere revisión o evidencia» inicialmente marcado. Al marcar, mostrar tipo de evidencia y/o revisión requerida y comprobar los campos; al desmarcar permitir cierre directo según permiso. Mostrar responsable, fecha, dependencias, evidencia y acciones válidas. Mantener historial de bloqueos, cambios solicitados, cancelación y excepciones de fecha. Una tarea ligada a una observación muestra el enlace al entregable sin alterar automáticamente la revisión externa.

### FL-04 — Registrar correo y observaciones del cliente (RF-06–12c, RF-36b)

Actores: miembro autorizado, jefe, responsable y sistema de avisos. Frames W-04 y W-07.

```mermaid
flowchart TD
    A[Registrar correo recibido] --> B[Datos, adjuntos y responsable]
    B --> C{Validación y carga correctas}
    C -->|No| D[Errores por campo o archivo] --> B
    C -->|Sí| E[Guardar correo y notificar]
    E --> F{Requiere respuesta}
    F -->|Sí| G[Pendiente con plazo]
    F -->|No| H[Registrado]
    E --> I{Contiene observaciones}
    I -->|Sí| J[Registrar observación y vincular origen]
    J --> K[Panel de observaciones del proyecto]
    G --> L{Vence sin responder}
    L -->|Sí| M[Aviso al responsable según umbral]
    L -->|No| N[Registrar respuesta]
    M --> N
    N --> O[Respondido e historial]
```

En el futuro, la ingesta automática entra antes de E mediante una bandeja por clasificar y confirmación humana. Para el primer flujo, registro manual y carga autorizada. Mostrar errores de límite/archivo, responsable inactivo y conflictos de edición. La observación puede vincularse a una tarea.

### FL-05 — Importar lista de entregables (RF-34–35, RF-50)

Actor: control documentario autorizado. Frames W-06 y W-08.

```mermaid
flowchart TD
    A[Seleccionar Excel y proyecto] --> B[Reconocer plantilla y columnas]
    B --> C{Plantilla compatible}
    C -->|No| D[Explicar columnas faltantes] --> A
    C -->|Sí| E[Previsualizar altas, cambios, errores y conflictos]
    E --> F{Reconciliación necesaria}
    F -->|Sí| G[Resolver fechas, códigos y responsables]
    G --> E
    F -->|No| H[Confirmar importación]
    H --> I{Versión y transacción válidas}
    I -->|No| J[Reintentar desde previsualización]
    I -->|Sí| K[Resumen del lote y trazabilidad]
    K --> L[Maestro de entregables]
```

Especificación de pantalla: mostrar archivo/hoja, filas, registros nuevos/actualizados/sin cambio/rechazados, errores por fila y columna, vista de diferencias y botón de confirmar con alcance visible. La reimportación debe poder mostrar cero cambios. Fechas ambiguas y códigos repetidos requieren decisión humana conforme D04.

### FL-06 — Emitir documento, recibir respuesta y reenviar (RF-36–39, RF-47–50)

Actores: Control Documentario, responsable técnico, jefe de proyecto y Cliente externo. Frames W-06, W-07 y W-09.

```mermaid
flowchart TD
    A[Seleccionar entregable y preparar revisión] --> B{Emisión válida}
    B -->|No| C[Corregir código, archivo o permisos] --> A
    B -->|Sí| D[Seleccionar entregables del envío]
    D --> E[Previsualizar correlativo, revisión, destino y archivos]
    E --> F[Confirmar emisión y registrar transmittal]
    F --> G[Enviado a cliente]
    G --> H[Registrar acuse cuando llegue]
    G --> I[Registrar respuesta por revisión]
    I --> J{Clasificación aprobada}
    J -->|Corrección o comentarios| K[Observaciones y trabajo interno]
    K --> L[Levantar observaciones y preparar nueva revisión]
    L --> D
    J -->|Aprobación según regla| M[Estado y avance actualizado]
    J -->|Ambigua| N[Validar clasificación]
    N --> I
```

El diseño de revisión debe mostrar código, versión vigente, evidencia emitida, fecha, clasificación, respuesta/acuse y observaciones como información relacionada pero con estados distinguibles. Cada observación expone origen, revisión vinculada cuando aplique, persona que debe corregir y plazo. No perder versiones anteriores. Si un transmittal agrupa documentos, sus respuestas pueden registrarse por separado. El acuse y la clasificación se presentan como campos distintos. Incluir estados sin respuesta, corrección, aprobado/As Built y sin estado según las reglas de D04. Si la emisión falla o entra en conflicto, informar qué ocurrió y permitir verificar el envío existente antes de reintentar.

### FL-07 — Consultar, reservar y mover equipos (RF-18–24a)

Actores: miembro autorizado, Logística, jefe de proyecto y sistema. Frame W-10. D07 define aprobación, fechas y casos de falla.

```mermaid
flowchart TD
    A[Buscar equipo y rango de fechas] --> B{Disponible y apto}
    B -->|No| C[Mostrar condición o reserva en conflicto] --> A
    B -->|Sí| D[Solicitar reserva]
    D --> E{Aprobación requerida}
    E -->|Sí| F[Logística aprueba o rechaza]
    E -->|No| G[Validar disponibilidad al guardar]
    F -->|Rechaza| H[Explicar rechazo]
    F -->|Aprueba| G
    G --> I{Intervalo libre}
    I -->|No| C
    I -->|Sí| J[Reserva registrada]
    J --> K[Entregar a campo]
    K --> L[En uso]
    L --> M[Registrar devolución y condición]
    M --> N[Actualizar disponibilidad]
    J -->|Falla o baja| O[Avisar proyectos afectados y gestionar sustitución]
```

Distinguir condición del equipo y disponibilidad para un periodo. Mostrar reservas del usuario y conflictos sin revelar información de proyectos no autorizados. Permitir visualizar el rango solicitado, opción de cancelación según permiso y aviso claro de devolución/calibración pendiente.

### FL-08 — Solicitar compra, aprobar y recibir (RF-25–28a)

Actores: solicitante, jefe, Logística, Contabilidad y posible aprobador global. Frame W-11. La matriz D08 es pendiente, por lo que las operaciones de aprobación son propuestas.

```mermaid
flowchart TD
    A[Crear requerimiento vinculado a proyecto] --> B[Notificar responsables]
    B --> C{Aprobación según política}
    C -->|Rechazado| D[Registrar motivo y avisar]
    C -->|Aprobado| E[Cotización y fecha estimada]
    E --> F[Orden de compra, número, importe y moneda]
    F --> G[En tránsito]
    G --> H{Recepción válida}
    H -->|Pendiente o parcial si se aprueba| G
    H -->|Recibido| I[Registrar fecha y notificar]
    I --> J{Es equipo inventariable}
    J -->|Sí| K[Alta de equipo vinculada]
    J -->|No| L[Fin]
    K --> L
```

En Figma, marcar qué campos son obligatorios por estado y qué rol puede realizar cada transición. Incluir estados de atraso, rechazo, cancelación/reversión si se aprueba, monto en S/ o USD, discrepancia de recepción y compra vinculada a inventario. Una transición denegada conserva el registro actual.

### FL-09 — Avisos, recordatorios y acceso al recurso (RF-17, RF-29–33, RF-39–43a)

Actores: Sistema y usuario. Frames W-01, W-12 y W-13.

```mermaid
flowchart TD
    A[Evento o vencimiento de un recurso] --> B[Calcular destinatarios y umbral]
    B --> C{Activo, aún pendiente y autorizado}
    C -->|No| D[No generar aviso vigente]
    C -->|Sí| E{Ya existe aviso equivalente}
    E -->|Sí| F[Conservar registro existente]
    E -->|No| G[Registrar alerta y estado no leído]
    G --> H[Mostrar en Inicio y Notificaciones]
    H --> I[Usuario pulsa alerta]
    I --> J{Acceso actual al recurso}
    J -->|Sí| K[Abrir pestaña o entidad concreta]
    J -->|No| L[Mostrar acceso restringido o registro retirado]
    K --> M[Marcar visto según interacción]
```

Una alerta explica qué requiere acción, el plazo, quién debe actuar y a qué registro enlaza. En oficina el sonido debe ser discreto y configurable, sujeto a D09. Una persona puede silenciar canales que el negocio considere opcionales. Para avisos críticos, confirmar política de entrega y escalamiento.

### FL-10 — Búsqueda, informes, exportación y auditoría (RF-29a, RF-32, RF-33, RF-36b, RNF-03/04)

Actores: miembro, jefe, Gerencia y TI con permisos específicos. Frames W-13 y W-14.

```mermaid
flowchart TD
    A[Buscar o aplicar filtros de informe] --> B[Resolver alcance autorizado]
    B --> C[Consultar y mostrar resultados paginados]
    C --> D{Usuario solicita exportar}
    D -->|No| E[Continuar consulta]
    D -->|Sí| F{Permiso de exportación vigente}
    F -->|No| G[Explicar restricción]
    F -->|Sí| H[Generar exportación con filtros]
    H --> I{Acceso vigente al descargar}
    I -->|No| G
    I -->|Sí| J[Descargar archivo y registrar auditoría según política]
```

Mostrar tipo de recurso, proyecto, estado y dato relevante. Las exportaciones especifican fecha, filtros, alcance y estado del trabajo si es asíncrono. Las vistas de auditoría tienen filtros de actor, entidad, acción y rango de fechas. Cada nivel muestra únicamente el detalle autorizado según D10.

## 5. Wireframes de baja fidelidad

Las cajas representan regiones y jerarquía, no tamaños definitivos. Copiar a Figma como layouts Auto Layout por frame. Para los ejemplos, usar un único proyecto ficticio `NK-DEMO-001` y dos entregables ficticios `DOC-001` y `DOC-002`. Mantener la misma identidad de cada registro entre pantallas para evaluar navegación y continuidad.

### W-01 — Inicio por rol

Objetivo: saber qué debe atender la persona al entrar. RF-30, RF-30a, RF-40, RF-43a. El resumen de gestión se muestra solo a quien tiene alcance para consultarlo.

```text
┌───────────────────────────────────────────────────────────────────┐
│ Nakama  /  Inicio                           Avisos 3   Mi cuenta  │
├──────────────┬────────────────────────────────────────────────────┤
│ Inicio       │ Mi trabajo de hoy                                  │
│ Proyectos    │ [3 tareas] [2 observaciones] [1 reserva próxima]   │
│ Mi trabajo   │                                                    │
│ Almacén*     │ Requiere atención                Fecha    Acción   │
│ Compras*     │ Tarea · Revisar esquema          Hoy      Abrir    │
│ Usuarios*    │ Observación · Ajuste documento   Mañana   Abrir    │
│ Auditoría*   │ Reserva · Equipo de prueba       Viernes  Ver      │
│              │                                                    │
│              │ Novedades desde mi última visita                   │
│              │ Revisión emitida · NK-DEMO-001       Ver cambio    │
│              │                                                    │
│              │ Proyectos asignados             [Ver proyectos]    │
└──────────────┴────────────────────────────────────────────────────┘
* visible según permiso
```

Variantes: miembro sin pendientes, jefe con varios proyectos, Gerencia/TI con acceso administrativo. Para estos dos últimos, añadir esta cabecera alternativa:

```text
┌────────────────────────────────────────────────────────────────────────────┐
│ Nakama / Inicio   [Vista usuario | Vista admin ●]      Avisos 3   Mi cuenta │
└────────────────────────────────────────────────────────────────────────────┘
```

El modo seleccionado es visible. La vista de usuario permite revisar la presentación simplificada del producto con la identidad actual. Las tarjetas dirigen a listados filtrados, se actualizan al resolver un pendiente y usan estados textuales.

### W-02 — Portada y navegación del proyecto

En v1.0.0, la ruta de proyecto abre directamente el tablero. La propuesta agrega una portada como primer paso para elegir el módulo. La lista de proyectos se mantiene.

| Paso | Pantalla | Acción |
| --- | --- | --- |
| 1 | Proyectos | Seleccionar una tarjeta de proyecto. |
| 2 | Portada del proyecto (propuesta) | Ver estado y próximos pendientes; elegir una tarjeta o pestaña. |
| 3a | Tablero de tareas | Abre la vista Kanban actual, con sus etapas y tarjetas. |
| 3b | Correos, Documentos, Observaciones o Compras | Abre el nuevo módulo dentro del mismo proyecto cuando esté implementado. |

La tarjeta de la lista puede conservar el diseño actual de estado, nombre, descripción, miembros y periodo. Sugerencia: hacer visible una acción «Abrir proyecto» y sumar solo código, fecha de entrega y un indicador breve de pendientes cuando estén disponibles. Añadir búsqueda y filtros por estado si la lista real lo requiere. La portada no reemplaza el tablero; lo vuelve una de las opciones dentro del proyecto.

En navegación, llamar a esta sección «Tablero de tareas». Reservar «Mi trabajo» para las tareas asignadas a la persona que inició sesión.

Objetivo de la portada: entender estado, fase, fecha y módulos de un proyecto sin cargar toda su actividad. RF-01, RF-03, RF-05a, RF-05c, RF-16, RF-37, RF-38, RF-29.

```text
┌───────────────────────────────────────────────────────────────────┐
│ Proyectos / NK-DEMO-001                                           │
│ Proyecto de demostración   [En curso]        [Editar proyecto]    │
│ Cliente: Demo | Fase: Ingeniería | Entrega: 15/03/2027            │
│ Jefatura: Jefa de proyecto                  [Cambiar fecha]       │
├───────────────────────────────────────────────────────────────────┤
│ [Resumen] [Correos] [Documentos] [Observaciones]                  │
│ [Tablero de tareas] [Equipo] [Compras] [Historial]                │
│                                                                    │
│ [Correos y respuestas] [Documentos y revisiones] [Observaciones]  │
│ [Tablero de tareas]            [Compras y órdenes]                 │
├───────────────────────────────────────────────────────────────────┤
│ Tareas abiertas       Documentos por revisar   Pendientes         │
│ 4 de 10               2 por revisar            3 por atender      │
│ [Abrir tablero]       [Ver documentos]         [Ver pendientes]    │
│                                                                   │
│ Últimos cambios                    Próximos vencimientos          │
│ ...                               ...                             │
└───────────────────────────────────────────────────────────────────┘
```

La navegación mantiene los accesos por nombre visibles dentro del proyecto. Resumen enlaza a tarjetas y a la lista de pendientes. Al abrir un vínculo directo, el sistema muestra la sección correspondiente. Los indicadores de avance de ejemplo son ficticios. Mostrar ausencia de datos de manera explícita. El cierre de proyecto es una acción de administración con resumen de obligaciones afectadas.

### W-03 — Equipo, roles y delegación

Objetivo: comprender quién puede acceder y qué puede hacer. RF-02–05b, RF-44–46, RNF-03. La sección de TI de usuarios y áreas reutiliza la tabla existente con filtros de área, estado y acceso global autorizado.

```text
┌───────────────────────────────────────────────────────────────────┐
│ Proyecto de demostración / Equipo               [Asignar persona] │
│ Jefatura principal: Jefa de proyecto   [Transferir jefatura]      │
├───────────────────────────────────────────────────────────────────┤
│ Buscar persona...                   [Área ▼] [Rol ▼] [Estado ▼]   │
│ Persona             Área          Rol           Tareas   Acción   │
│ Colaborador A       [Ingeniería]  Miembro           2    Gestionar│
│ Colaborador B       [Logística]   Miembro           0    Gestionar│
│ Control doc. C      Ingeniería    Documentario      1    Gestionar│
├───────────────────────────────────────────────────────────────────┤
│ Gestión de miembro                                                │
│ Proyecto: NK-DEMO-001  Persona: Colaborador A                     │
│ Rol en proyecto: [Miembro ▼]    Ámbito autorizado: [Resumen]      │
│ Tareas/entregables activos: 2     [Reasignar si corresponde]      │
│ [Cancelar]                         [Guardar] [Retirar acceso]     │
└───────────────────────────────────────────────────────────────────┘
```

Etiquetas de área(s) de color con texto visible en la tabla y ficha de usuario (varias para Gerencia/TI). El panel de retiro muestra asignaciones y la autoridad que debe resolverlas. Modal de «Transferir jefatura»: jefe actual, selector obligatorio de reemplazo activo, motivo y confirmación. Si el admin intenta quitar al jefe principal, abrir el mismo flujo y conservar la jefatura si cancela. En una cuenta sin permisos, gestión y transferencia se omiten o muestran como lectura si se necesita comprender el alcance. Probar que un jefe local carece de acceso a usuarios de otros proyectos y que TI conserva su ámbito de cuentas.

### W-04 — Correos y archivos del proyecto

Objetivo: registrar y encontrar información del cliente, ver quién debe responder. RF-06–12c y RF-36b.

```text
┌───────────────────────────────────────────────────────────────────┐
│ Cliente / Correos y archivos               [Registrar correo]     │
│ Proyectos / 2027 / En curso / NK-DEMO-001                         │
│ Buscar asunto o archivo...  [Área ▼] [Estado ▼] [Responsable ▼]   │
├───────────────────────────────────────────────────────────────────┤
│ Fecha     Remitente    Asunto        Responsable   Plazo Estado   │
│ 02/03/27  Cliente      Lista señales Colaborador A 06/03 Pendiente│
│ 03/03/27  Cliente      Comentarios   Jefatura      08/03 Pendiente│
│ ...                                                               │
├───────────────────────────────────────────────────────────────────┤
│ Correo seleccionado                          [Ver registro]       │
│ Resumen, origen, archivos (PDF 18 MB) y observaciones abiertas 2  │
│ [Asignar] [Posponer recordatorio] [Registrar respuesta]           │
└───────────────────────────────────────────────────────────────────┘
```

Form de alta en frame derivado W-04a. Proyecto contextual, fecha de recepción, remitente, asunto, área, responsable, resumen, requiere respuesta, plazo, adjuntos y observaciones. Selector de archivos con progreso, nombre, tamaño, quitar y error por archivo. Validar acciones y tiempo objetivo de menos de dos minutos con datos preparados.

### W-05 — Tarea vinculada a una obligación del proyecto

Objetivo: trabajar con el tablero/detalle existente y ver el origen de una tarea. RF-13–17b, RF-36a y vínculo propuesto.

```text
┌──────────────────────────────────────────────────────────────────┐
│ Interno / Tareas / Revisar esquema          [En progreso]        │
│ Responsable: Colaborador A   Vence: 06/03/2027  Prioridad: Alta  │
│ [Enviar a revisión] [Reportar bloqueo]                           │
├───────────────────────────────┬──────────────────────────────────┤
│ Checklist / subtareas         │ Contexto vinculado               │
│ [ ] Verificar señales         │ Entregable DOC-001               │
│ [ ] Corregir esquema          │ Revisión B · Observación abierta │
│ [x] Requiere revisión/evidencia│ [Ir a entregable] [Ver origen]   │
│ Tipo requerido [Seleccionar ▼] │ [Adjuntar evidencia]           │
│                               │                                  │
│ Comentarios y evidencias       │ Dependencias y bloqueos         │
│ [Agregar comentario]          │ Historial de cambios             │
└───────────────────────────────┴──────────────────────────────────┘
```

Reutilizar TaskDetail actual. Mostrar excepción de plazo con motivo si existe, conflictos de versión y controles según rol. La resolución de tarea enlazada no fuerza la aprobación de la revisión externa. D06 permite cierre directo si se desmarca esta exigencia, con permisos vigentes. El frame de alta incluye checkbox marcado y selector del tipo de requisito.

### W-06 — Maestro de entregables y resumen documental

Objetivo: localizar y controlar documentos comprometidos. RF-34–38. Favorecer tabla ordenable y filtrable, paginación y resumen reconciliable.

```text
┌─────────────────────────────────────────────────────────────────────────┐
│ Cliente / Entregables      [Importar Excel] [Nuevo entregable]          │
│ Total 12    Enviados 4    Pendientes 6    Cerrados 2    NA 0            │
│ [Avance documentario y definición de cálculo ↗]                         │
│ Buscar código o descripción...                                          │
│ [Subestación ▼] [Etapa ▼] [Área ▼] [Estado ▼] [Responsable ▼]           │
├─────────────────────────────────────────────────────────────────────────┤
│ □ Código   Descripción       Área      Resp. Rev. Estado / Clasif. Obs. │
│ □ DOC-001  Esquema general   Ing.      A     B    Pend. / DPC   2       │
│ □ DOC-002  Lista de señales  SAS       B     A    Enviado / EPA 0       │
│ □ ...                                                                   │
│ < 1  2  3 >     Mostrando 1–20 de N             [Ver detalle]           │
└─────────────────────────────────────────────────────────────────────────┘
```

Los estados de muestra deben mapearse a la clasificación aprobada en D04. Diseñar encabezados, filtros persistentes, detalle de responsables múltiples, vencimiento y estado sin datos. Usar texto y procedencia junto al color en todos los estados técnicos y clasificaciones. Mantener la selección de documentos para el envío visible y confirmable.

### W-07 — Detalle de entregable, revisiones y observaciones

Objetivo: poder responder quién cambió qué, cuál es la revisión vigente y qué está esperando el cliente. RF-35–39, RF-36a, RF-36b.

```text
┌──────────────────────────────────────────────────────────────────────┐
│ Entregables / DOC-001 · Esquema general                              │
│ Código cliente: DEMO-K001   Responsable: A   Estado: Pendiente · DPC │
│ Revisión vigente: B    Fecha comprometida 08/03   [Preparar C]       │
├───────────────────────────────┬──────────────────────────────────────┤
│ Datos del entregable           │ Revisiones / evidencia              │
│ Proyecto, área, subestación    │ B · emitida 03/03 · TR-002          │
│ Código, etapa, clasificación   │ [Archivo] Respuesta DPC 05/03       │
│                               │ A · emitida 01/03 · TR-001           │
│ Observaciones (2 pendientes)   │ [Ver archivo] [Ver historial]       │
│ - Corregir esquema · Vence 07/03│                                    │
│ - Añadir nota · Vence 07/03    │ Próximo paso: reemisión             │
│ [Vincular tarea] [Levantar]*   │                                     │
└───────────────────────────────┴──────────────────────────────────────┘
```

Frame W-07b. Panel unificado de observaciones: origen correo/revisión, responsable, plazo, estado, fecha y autor de levantamiento, filtros y exportación. Abrir cada origen con permiso vigente. Los archivos y datos de una revisión emitida son accesibles en modo histórico conforme a D04/D10.

### W-08 — Importación Excel con previsualización

Objetivo: comprender y confirmar cambios antes de que se registren. RF-34, RF-50, RNF-P07.

```text
┌──────────────────────────────────────────────────────────────────┐
│ Importar entregables · NK-DEMO-001                               │
│ 1 Archivo  →  2 Previsualización  →  3 Confirmación              │
│ [maestro-demo.xlsx] Hoja: LISTA                                  │
│ 10 altas | 2 cambios | 1 conflicto | 2 errores | 0 sin cambios   │
├──────────────────────────────────────────────────────────────────┤
│ Fila    Campo          Registro       Resultado                  │
│ 12      Fecha envío    08/01/2026     Fecha ambigua · Revisar    │
│ 15      Código         DOC-001       Código repetido · Resolver  │
│ 21      Responsable    Alias X       Seleccionar responsable     │
│                                                                  │
│ [Ver diferencias] [Descargar errores]                            │
│ [Cancelar]                 [Confirmar cambios validados]         │
└──────────────────────────────────────────────────────────────────┘
```

Frame de resultado del lote: altas, cambios, omitidos y fallos por fila, origen, actor y fecha. Si la importación tiene conflictos que impiden confirmar, ofrecer resolución y explicar la restricción. Reimportar mismo libro muestra registros sin cambio. D04 decide si se acepta guardar filas válidas de un lote con errores restantes.

### W-09 — Crear envío al cliente

Objetivo: emitir exactamente los documentos/revisiones correctos y registrar su evidencia. RF-47–50.

```text
┌───────────────────────────────────────────────────────────────────┐
│ Cliente / Envíos / Nuevo envío                                    │
│ Paso 1 Detalles → Paso 2 Selección → Paso 3 Revisar y emitir      │
│ Tipo [Documentos ▼] Medio [Correo ▼] Destinatario [Cliente Demo]  │
│ Fecha [06/03/2027]   Asunto [Envío de esquemas]                   │
├───────────────────────────────────────────────────────────────────┤
│ Seleccionados 2             Revisión vigente   Nueva    Archivo   │
│ DOC-001                     B                  C        listo     │
│ DOC-002                     A                  B        listo     │
│                                                                   │
│ Correlativo asignado al confirmar      [Revisar documentación]    │
│ [Volver]                                     [Confirmar emisión]  │
└───────────────────────────────────────────────────────────────────┘
```

Frame W-09b. Historial de envíos con correlativo, fecha, tipo, medio, documentos incluidos y acuse. Detalle abre revisión exacta. Registrar acuse y respuesta sin reemplazar evidencia previa. En fallo/concurrencia, indicar si la emisión se guardó, impedir doble acción y permitir recargar antes de repetir.

### W-10 — Almacén y reservas

Objetivo: encontrar equipo apto y libre para las fechas del proyecto. RF-18–24a.

```text
┌───────────────────────────────────────────────────────────────────┐
│ Almacén / Disponibilidad                 [Registrar equipo]*      │
│ Proyecto: [NK-DEMO-001 ▼] Desde [07/03] Hasta [10/03] [Buscar]    │
│ [Tipo ▼] [Área ▼] [Condición ▼] [Disponible para fechas ✓]        │
├───────────────────────────────────────────────────────────────────┤
│ Equipo         Condición      07 08 09 10   Acción                │
│ EQ-DEMO-01     Apto           □  □  □  □    Reservar              │
│ EQ-DEMO-02     Apto           ▪  ▪  □  □    Ver disponibilidad    │
│ EQ-DEMO-03     En reparación  !  !  !  !    Ver condición         │
├───────────────────────────────────────────────────────────────────┤
│ Selección: EQ-DEMO-01 | Proyecto: NK-DEMO-001                     │
│ Fechas: 07–10 marzo | Calibración: vigente                        │
│ [Cancelar]                         [Confirmar reserva]            │
└───────────────────────────────────────────────────────────────────┘
```

`□` Libre, `▪` reservado, `!` condición no apta. En alta fidelidad reemplazar marcadores por celdas con texto/leyenda accesible. Logística dispone de entrega/devolución/condición. Una vista de detalle presenta historial de reservas, responsable, próxima calibración y evidencia aprobada. Si el equipo cambia a no apto, mostrar proyectos afectados y acción para gestionar sustitución.

### W-11 — Seguimiento de compras

Objetivo: ver el estado, próximo responsable, retraso y datos obligatorios. RF-25–28a.

```text
┌──────────────────────────────────────────────────────────────────┐
│ Interno / Compras                 [Crear requerimiento]          │
│ [Estado ▼] [Área ▼] [Solicitante ▼] [Solo atrasadas □]           │
│ Solicitud  Cotización  Orden compra  En tránsito  Recibido       │
├──────────────────────────────────────────────────────────────────┤
│ REQ-001       REQ-002      REQ-003      REQ-004     REQ-005      │
│ Dispositivo   Cable        Equipamiento Sensor      Herramienta  │
│ Pend. validar Proveedor    OC-DEMO      10/03       03/03        │
│ [Abrir]       [Abrir]      [Abrir]      Atrasada    [Abrir]      │
├──────────────────────────────────────────────────────────────────┤
│ REQ-003 · Orden de compra                                        │
│ Proveedor [Demo proveedor]   OC [OC-DEMO]                        │
│ Importe [1000.00] Moneda [S/ ▼] Llegada prevista [10/03/2027]    │
│ Historial de aprobación    Próxima acción según permiso          │
│ [Cerrar]                                    [Avanzar etapa]*     │
└──────────────────────────────────────────────────────────────────┘
```

Diseñar opción tabla para proyectos con muchas solicitudes y vista móvil alternativa al tablero. Si faltan aprobaciones, permisos, moneda o importe, explicar el motivo y no presentar un avance inválido. Si el equipo recibido es inventariable, mostrar acción “Dar de alta en almacén” y vínculo al equipo existente después de ejecutarse. D08 determina recepción parcial y correcciones.

### W-12 — Móvil / Mi trabajo y recordatorios

Objetivo: que en campo la persona pueda encontrar su próximo paso y registrar evidencia sin navegar por menús largos. RF-13–17, RF-30, RF-40–43a y RNF-01/08/10.

```text
┌─────────────────────────────┐
│ Nakama      Avisos 3    ☰   │
│ Mi trabajo                  │
│ [Hoy] [Próximos] [Todos]    │
├─────────────────────────────┤
│ HOY                         │
│ Revisar esquema             │
│ NK-DEMO-001 · Tarea         │
│ Alta · En progreso          │
│ [Abrir]                     │
├─────────────────────────────┤
│ Observación DOC-001         │
│ Vence mañana · Pendiente    │
│ [Ver observación]           │
├─────────────────────────────┤
│ Reserva próxima             │
│ EQ-DEMO-01 · 07–10 marzo    │
│ [Ver reserva]               │
└─────────────────────────────┘
```

Frame W-12b: tarea móvil con nombre, proyecto, vencimiento, checklist, botón de evidencia, estado de carga y acción principal fija según permiso. Para lista de documentos, correos y compras, priorizar código, nombre, estado y plazo, y permitir acceder a los demás datos al tocar una fila. Evitar controles pequeños y scroll horizontal obligatorio en acciones críticas.

### W-13 — Notificaciones y búsqueda global

Objetivo: encontrar un registro o abrir una alerta a su destino. RF-30–33, RF-40–43a, RNF-03.

```text
┌──────────────────────────────────────────────────────────────────┐
│ Notificaciones                         [Marcar visibles leídas]  │
│ [Todas] [No leídas] [Vencimientos]                               │
│ Hoy · Entregable DOC-001 vence mañana       NK-DEMO-001 [Abrir]  │
│ Hoy · Equipo EQ-DEMO-01 no disponible       NK-DEMO-001 [Abrir]  │
│ Ayer · Compra REQ-002 recibida               NK-DEMO-001 [Abrir] │
├──────────────────────────────────────────────────────────────────┤
│ Búsqueda global [DOC-001                         Buscar]         │
│ [Todo] [Proyectos] [Correos] [Documentos] [Equipos]              │
│ DOC-001 · Entregable · NK-DEMO-001               [Ver]           │
│ ...                                                              │
└──────────────────────────────────────────────────────────────────┘
```

En caso de pérdida de acceso, no utilizar los metadatos de la alerta como una vía alternativa para exponer información. D10a confirma revocación de acceso, incluida la visibilidad de alertas históricas; conservar eventos para audiencia autorizada. Para el buscador, actualizar resultados respetando permisos y mostrar búsqueda vacía/ningún resultado/error.

### W-14 — Auditoría e informes

Objetivo: supervisar acciones, conciliar cambios y exportar datos autorizados. RF-29, RF-29a, RF-32, RF-33, RF-36b, RNF-03/04.

```text
┌────────────────────────────────────────────────────────────────────┐
│ Auditoría       Alcance: [Proyectos autorizados ▼] [Exportar]      │
│ [Fecha desde/hasta] [Usuario ▼] [Tipo acción ▼] Buscar...          │
│ Fecha y hora    Actor          Entidad       Acción   Detalle      │
│ 03/03 14:10    Jefatura       NK-DEMO-001   Fecha    [Ver]         │
│ 04/03 09:20    Doc. C         DOC-001       Revisión [Ver]         │
├────────────────────────────────────────────────────────────────────┤
│ Detalle de evento                                                  │
│ Entidad: Proyecto · Actor: Jefatura · Hora: ...                    │
│ Fecha anterior: 10/03 → Nueva: 15/03  Motivo: ejemplo              │
│ Evidencia: [Ver si autorizado]                                     │
└────────────────────────────────────────────────────────────────────┘
```

Para reportes, usar el mismo patrón de filtros y resumen desglosable, distinguiendo avance de tareas, avance documental, equipos y compras. Exportación indica formatos, filtros y alcance. UAT exige que el resultado exportado coincida con la consulta autorizada y que la auditoría conserve la historia de cambios.

## 6. Matriz de conexiones y validación del prototipo

| Recorrido Figma | Frames conectados | Resultado esperado |
| --- | --- | --- |
| FL-01 / FL-02 | W-01 → W-02 → W-03 → W-02 / historial | Crear proyecto, asignar miembro, transferir/retirar con consecuencias visibles y acceso correcto. |
| FL-03 | W-01 → W-02 → Tablero de tareas → W-05 → revisión/historial | Completar trabajo interno, explicar bloqueos y conservar evidencia. |
| FL-04 | W-01 → W-02 → Correos → W-04a → W-07b → correo | Encontrar correo, respuesta, observación y persona responsable desde el proyecto. |
| FL-05 | W-06 → W-08 → W-06 | Prevalidar, decidir conflictos, aplicar y visualizar cambios. |
| FL-06 | W-01 → W-02 → Documentos → W-07 → W-09 → W-09b → W-07 | Ver revisión vigente, respuesta/acuses por separado, validación interna si aplica y quién corrige cada observación. |
| FL-07 | W-02 → W-10 → confirmación → detalle/reserva → W-10 | Reservar equipo sin conflicto, entregar/devolver y gestionar falla. |
| FL-08 | W-01 → W-02 → Compras → W-11 → detalle/etapas → W-10 (equipo recibido) | Encontrar solicitud de compra desde proyecto, ver quién debe actuar y registrar recepción autorizada. |
| FL-09 / FL-10 | W-01/W-12 → W-13 → recurso y W-14 → exportación | Abrir una alerta, encontrar información y generar reporte de alcance permitido. |

Cada recorrido debe probarse con tres estados representativos: normal, error o conflicto, y rol sin acceso. Para móvil, probar al menos tarea, correspondencia y reserva/entrega. Registrar interacción observada, dificultad, cambio de diseño y RF afectado.

### Variantes nuevas a trasladar a Figma (decisiones F0)

| Variante | Campos y acciones |
| --- | --- |
| W-01a / W-02a | Selector Vista usuario/Vista admin en la cabecera de Gerencia y TI; estado visible, menús contextuales y acceso real comprobado por el servidor. En Proyectos, filtro de archivados/borrados para jefes autorizados y propuesta de terminados de solo lectura para colaboradores con acceso. |
| W-02b | Formulario de proyecto con código y alias opcional. Cambio de plazo con tabla de tareas afectadas, fecha anterior/nueva, motivo, autoridad y evidencia opcional. |
| W-03a | Ficha de usuario con etiquetas de áreas, selector múltiple autorizado para Gerencia y TI. Modal obligatorio de reemplazo de jefe, cancelación sin cambios y vista de asignaciones afectadas. |
| W-05a | Checkbox «Requiere revisión o evidencia» marcado por defecto, campos condicionales para especificar requisito, variante sin revisión/evidencia con acción de cierre directo según permiso. |
| W-04b / W-07c | En configuración del proyecto, tabla de tipos de registro (correo, entregable, observación), switch de validación y rol validador (Control Documentario preferente). En cada registro que requiera control, badge «Por validar», acción autorizada de validar y detalle de actor/fecha. Los estados documentarios y de validación se muestran por separado. |
| W-10a | Importación de inventario Excel con archivo, hoja, mapeo, vista previa y errores. Campos definitivos condicionados a la copia real que aún debe conseguirse. |

Flujo complementario D10c (aplica por proyecto y tipo de registro):

```mermaid
flowchart TD
    A[Registrar correo, entregable u observación] --> B{¿Configuración requiere validación?}
    B -->|No| C[Registro disponible según permiso]
    B -->|Sí| D[Por validar]
    D --> E[Control Documentario autorizado revisa]
    E -->|Confirmar| F[Validado con actor y fecha]
    E -->|Rectificar según política| G[Solicitar corrección]
    G --> D
```

La rectificación posterior a una validación y el sustituto autorizado quedan por definir con Control Documentario.

## 7. Preguntas de validación y opciones para discutir

La primera prueba ya dio un resultado claro. A las personas que probaron las agrupaciones Cliente e Interno les costó encontrar los registros, sobre todo a quienes usan menos tecnología. Se descarta usar esas dos palabras como navegación principal. Se propone nombrar cada acceso con el trabajo que la persona busca, como en la imagen de referencia. En las pruebas incluir personas de distintas edades y, en particular, colegas que reportaron más dificultad. Observar si encuentran el correo, la revisión vigente y una compra sin ayuda, y cuánto tardan.

Para el resto de las decisiones, se pueden presentar estas opciones durante la sesión:

| Tema | Interpretación de trabajo | Opciones para preguntar | Sugerencia inicial |
| --- | --- | --- | --- |
| Navegación del proyecto | La gente busca una tarea concreta, no una categoría conceptual. | A. Pestañas con nombres de trabajo: Correos, Documentos, Observaciones, Tareas, Equipo, Compras. B. Página Resumen con tarjetas a esas mismas secciones. C. Las dos, con tarjetas en Resumen y pestañas persistentes. | C. La imagen muestra ambas puertas de entrada y mantiene el proyecto visible. Probar con una persona poco habituada a sistemas antes de elegir. |
| Entregable y sus estados | La revisión vigente, lo que respondió el cliente, el acuse del envío y la validación interna contestan preguntas diferentes. Las observaciones pertenecen a una revisión o correo y cada una necesita su responsable de corrección. | A. Una línea de estado combinada. B. Estados separados en bloques y una cronología común. C. Resumen con estados separados y detalle expandible de historial. | B/C. No afirmar «aprobado» por un acuse de recibo. Mostrar primero revisión actual y respuesta que se espera. La regla exacta depende del tipo de documento, cliente y proceso, y debe aprobarse con Control Documentario. |
| Aprobación, respuesta y acuse | «Recibido», «en revisión», «aprobado» y «observado» podrían representar eventos diferentes. | A. El acuse solo confirma recepción. B. El acuse también puede cerrar el trámite en ciertos casos. C. Depende de cliente, tipo de envío o documento, mediante una política explícita. | C como hipótesis de trabajo. Registrar por separado los eventos y marcar cuál completa el flujo según la regla aplicable. Traer ejemplos reales de casos distintos para precisar el «depende». |
| Validación de Control Documentario | Se solicita por proyecto y tipo de registro. No todos los correos, entregables u observaciones necesariamente la requieren. | A. Validación obligatoria en todos. B. Configuración por proyecto y tipo. C. Además, excepción al crear un registro individual. | B, de acuerdo con tu decisión. Dejar C solo si el negocio necesita excepciones por registro. Probar quién cambia la configuración y cómo se corrige un registro validado. |
| Calendario y condición del equipo | Quien reserva necesita saber si está disponible en el rango y si está apto para uso. | A. Calendario semanal. B. Vista de lista por fecha y equipo. C. Ambas. Estados visibles con texto: Disponible, Reservado, En uso, No apto. | C. Pedir una reserva de una semana, dos periodos que se cruzan y un equipo averiado. La pantalla debe explicar qué rango está libre y por qué una reserva se rechaza. |
| Compras | El solicitante necesita ver a quién le toca actuar y qué falta para avanzar. | A. Aprobador fijo por rol. B. Niveles de aprobación según monto/proyecto. C. Una aprobación operativa para todo, con excepción de monto. | B como hipótesis hasta conocer la política de la empresa. Dibujar solicitante, revisor/aprobador, cotizaciones faltantes, orden y recepción. Validar las facultades de Logística, Contabilidad y Gerencia con casos reales. |
| Permisos y modo de vista | Gerencia/TI pueden necesitar revisar qué encuentra una persona y contar con herramientas de diagnóstico. | A. Switch que cambia solo la presentación. B. Acceso de diagnóstico ampliado, registrado y limitado por alcance. C. Ambas funciones claramente separadas. | C. El cambio de vista no debería simular a otra persona ni ocultar qué identidad realiza la acción. Probar enlaces de un proyecto ajeno y acciones autorizadas/denegadas. |
| Uso desde móvil | En campo, la pantalla debe priorizar el registro que vence o necesita una acción inmediata. | A. Consultar y actualizar tareas. B. Adjuntar evidencia y responder observaciones. C. Consultar disponibilidad, reservar o devolver un equipo. D. Un conjunto priorizado de dos o tres. | D. Pedir que cada área ordene sus tres operaciones móviles frecuentes. Evaluar tamaño de controles, formularios, adjuntos con mala conexión y recuperación de errores. |
| Revisión vigente y quién corrige | La última revisión emitida puede no ser la revisión que tiene una observación pendiente. | A. Cada observación apunta a revisión específica. B. Apunta solo al entregable. C. A revisión o entregable según el origen. | C como propuesta. Probar ejemplos donde una observación afecta a una revisión antigua y otra al registro general. Control Documentario debe confirmar la regla. |

### Guion breve para la prueba de usabilidad

Dar a la persona un proyecto de ejemplo y pedirle, sin señalar botones:

1. Encuentra el correo más reciente y quién debe responder.
2. Encuentra el documento que espera respuesta y muestra cuál es su revisión vigente.
3. Encuentra una observación y di a quién le corresponde corregirla.
4. Encuentra la compra de un equipo y di cuál es el paso pendiente.

Registrar si lo encontró, tiempo, ayudas solicitadas, palabras que confundieron y el punto donde intentó hacer clic. Repetir con personas de distintos niveles de familiaridad tecnológica. No instruirles a buscar en una categoría específica.

Tras esta sesión, usar las imágenes generadas como referencias visuales iniciales y reconstruir los frames en Figma con componentes existentes de Nakama. Sustituir texto, iconos o estados que no coincidan con ejemplos aprobados de la empresa. Mantener separados los flujos donde las reglas cambian por cliente o tipo de entregable.
