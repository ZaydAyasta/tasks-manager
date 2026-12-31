# Nakama — especificación de requisitos y plan de integración

**Versión de trabajo 0.2 para validación con Nakama Soluciones.** Incorpora las decisiones del usuario en F0; ver [registro de decisiones](f0-validacion-diseno.md#4-registro-de-decisiones-y-agenda-de-talleres). Análisis de la especificación v0.5 de HELP-PROYECT y de Nakama en `master` (`9b290f9`). Esta propuesta permite estimar, priorizar y diseñar una nueva entrega sin dar por aprobadas las decisiones de negocio que todavía están abiertas. Su finalidad es planificar una futura entrega.

## 1. Resultado de la revisión y alcance

El requisito empresarial es más amplio que la aplicación Flask. El borrador v0.5 solicita una plataforma integral de gestión de proyectos de subestaciones, información del cliente, entregables y envíos, equipos de almacén, compras, auditoría y acceso remoto. Conserva 71 requisitos funcionales (51 de prioridad alta, 18 media y 2 por definir) y 10 no funcionales. Los números originales se conservan para facilitar la validación con las personas que redactaron la especificación. Se contrastaron PDF, Markdown y DOCX, cuyos identificadores de requisitos coinciden. El cuestionario de 55 preguntas es anterior a v0.5 y sus respuestas no constan en el PDF facilitado.

### Fuentes y criterio de confianza

| Fuente | Uso y fiabilidad |
| --- | --- |
| `documentacion/Requerimientos_Sistema_Gestion_Proyectos_Nakama_v0.5.md`, PDF de 12 páginas y DOCX equivalentes (12/11/2026) | Fuente principal de funcionalidades, prioridades y decisiones aún abiertas. Es un borrador para revisión, pendiente de aprobación operativa por responsables de área. Los RF están en PDF pp. 4–9, los RNF en p. 9, preguntas y anexo de calidad de datos en pp. 11–12. |
| `documentacion/Cuestionario_Validacion_Sistema_Nakama.pdf` (6 páginas, 55 preguntas) | Evidencia de decisiones y supuestos por validar. La versión corresponde a la consulta para v0.3, de modo que se reconcilia con los cambios posteriores de v0.5. |
| `PRUEBA - MASTER PROYECTO DEMO.xlsx`, `Sheet1!B9:N42` y `Hoja1!B2:E6` | Ejemplo de estructura de datos para pruebas. Contiene 12 filas con código interno y descripción, 12 códigos internos diferentes, 2 cerrados, 6 pendientes y 4 enviados. Tres registros carecen de versión, clasificación y fecha de envío. Hay fórmulas de tiempo de respuesta en la columna N, incluidas filas vacías. No contiene columna explícita de etapa ni todos los ciclos históricos. |
| Anexo 7 de v0.5 | El documento describe una revisión de dos Excel originales con 119 entregables y problemas de calidad. Es un recuento declarado por la fuente. Los libros originales requieren revisión cuando estén disponibles y no se localizaron entre los archivos facilitados. Se necesitan copias autorizadas para UAT. |
| `README.md`, `sistema/schema.sql`, `sistema/services/importador.py`, `avance.py`, `seguimiento.py`, `sistema/db.py` de HELP-PROYECT | Evidencia secundaria de posibles reglas, pantallas y casos límite. El código generado y sin revisión se utiliza como referencia secundaria que exige validación. Hay además prototipos HTML/MVC, PHP y C++ con alcances y arquitecturas diferentes. El esquema Flask no contiene tablas de equipos, reservas ni compras, aunque la v0.5 exige esas funciones. |
| Nakama: `README.md`, ADR 001–014, `docs/operations/`, módulos C# y Vue y pruebas | Base comprobada para determinar qué reutilizar. La aplicación usa ASP.NET Core, Vue, PostgreSQL/EF Core y monolito modular, con pruebas automatizadas y despliegue previsto en Railway. La última CI de este commit verificó 168 pruebas backend y 68 frontend. |

### Objetivos y límites

- Una sola cuenta y un único proyecto permiten coordinar tareas internas y seguir los compromisos documentarios con el cliente. Logística, compras y auditoría se incorporan con sus reglas propias.
- Se conservan proyectos, tareas, subtareas, dependencias, bloqueos, historial y notificaciones ya implementados. La integración extiende esas capacidades.
- Quedan fuera del alcance aprobado contabilidad general, facturación, planillas, edición CAD/SCD y fabricación de un ERP completo. El seguimiento de compras y su enlace con una orden externa sí forman parte de v0.5.
- La integración con SAP o un proveedor de correo concreto y un portal de clientes requieren una decisión del negocio. Confirmar contratación, titularidad empresarial y autorización de datos antes de integrar.

## 2. Arquitectura propuesta y reutilización

Mantener una API ASP.NET Core modular y una base PostgreSQL por instalación, con casos de uso por módulo (vertical slices), una interfaz Vue y almacenamiento privado de archivos. Los módulos comparten identificadores y APIs de dominio definidas. Las transacciones entre dominios relacionadas se coordinan en la misma base, mientras que las entregas externas y recordatorios se procesan mediante una cola persistente e idempotente.

```mermaid
flowchart TD
  I[Identity / permisos] --> P[Projects]
  P --> T[Tasks / Mi trabajo]
  P --> C[Correspondencia]
  P --> D[Control documentario]
  P --> W[Almacén y equipos]
  P --> B[Compras]
  C --> O[Observaciones del cliente]
  D --> O
  D --> V[Revisiones]
  V --> S[Envíos al cliente]
  T -. Relación opcional .-> D
  B -. Recepción de equipo .-> W
  A[Activity / auditoría]
  N[Notifications / recordatorios]
  R[Reporting / búsqueda]
  F[Storage privado]
  P --> A
  T --> A
  C --> A
  D --> A
  W --> A
  B --> A
  P --> N
  T --> N
  C --> N
  D --> N
  W --> N
  B --> N
  C --> F
  V --> F
  T --> F
  P --> R
  D --> R
  W --> R
  B --> R
```

| Capacidad de Nakama | Reutilización | Trabajo adicional |
| --- | --- | --- |
| `Identity`, JWT, CSRF, revocación, hash de contraseñas, rate limit PostgreSQL, usuarios | Base de autenticación y baja/reactivación | Áreas, cargos, permisos por función y proyecto, sesión por inactividad, auditoría de identidad y eventual MFA. |
| `Projects`, `Stage`, `ProjectMember`, `StageMember`, `ProjectAccess` | Identidad del proyecto, miembros, etapas configurables, restricciones de acceso y concurrencia | Código, clientes, ubicación, fase empresarial, jefe, áreas participantes, cambios justificados de plazo y reglas de archivo/baja. En v1.0.0 el retiro se bloqueaba con asignaciones a tareas o etapas. Corrección F0: las asignaciones de tareas terminales se conservan como historia; se resuelven primero tareas abiertas y membresías de etapa. |
| `Tasks`, `WorkTask`, `TaskAccess`, comentarios, `MyWorkView` | Asignación, fechas, prioridad, revisión interna, dependencias, bloqueos, evidencias, actividad | Área de ejecución, permisos de creación/cierre por rol, tareas fuera de plazo con justificación, vistas por área y vínculos con entregables/observaciones/compras. |
| `Activity` y `ProjectActivity` | Eventos históricos inmutables asociados a mutaciones de proyectos/tareas | Eventos de los módulos nuevos y auditoría corporativa de autenticación/usuarios. Conservar representación histórica aun si se archiva un proyecto. |
| `Notifications`, preferencias, lectura y desktop push | Feed, destinatarios, no autoaviso, contador, entrega en segundo plano | Nuevos tipos de alerta, destinatarios por rol/alcance, enlaces a entidades nuevas, avisos programados persistentes y canales de correo/celular cuando se aprueben. |
| `AttachmentStorage`, almacenamiento Local/S3, `AttachmentFormat` | Servicios de escritura/lectura privada y validación existente | Extraer un servicio compartido y añadir entidades de adjuntos por correo, revisión, observación y evidencia de plazo. El límite actual por defecto es 10 MB y la allowlist actual no cubre DWG ni SCD. |
| `Dashboard`, `MyWork` | Diseño y consultas de tareas/proyectos | Novedades, recordatorios transversalmente, avance documentario ponderado, filtros y resúmenes por área. Las métricas de trabajo interno y avance documental deben ser distinguibles. |
| `Reporting` (módulo reservado, sin endpoints actuales) | Ubicación natural de informes | Exportación Excel/PDF, consultas paginadas, permisos y búsqueda. |
| C# / EF Core / PostgreSQL / CI / Vue | Persistencia, seguridad, migraciones y entrega existentes | Implementar módulos nuevos `Correspondence`, `DocumentControl`, `Equipment`, `Procurement`, políticas compartidas y componentes Vue. |

Los servicios Python/JS/PHP de la compañera sirven para identificar escenarios y ejemplos. La implementación objetivo reconstruirá las reglas validadas en C#, con migraciones EF Core y pantallas Vue. Los Excel autorizados serán fixtures anonimizados de aceptación. Se evita sostener varios backends y bases de datos para el mismo proyecto, ya que tendrían permisos y estados duplicados.

### Modelo conceptual de información

| Dominio | Entidades propuestas y relación |
| --- | --- |
| Organización | `Area`, `UserArea` con pertenencia explícita (Gerencia y TI admiten varias áreas), cargo, permiso de módulo, rol de proyecto. Cada área tiene etiqueta de nombre y color. `User` continúa siendo la cuenta única. Personas responsables sin cuenta requieren decisión y, si se aprueban, se representan como personal distinto de una credencial de acceso. |
| Proyectos | `Project` con código, alias opcional, jefe principal activo, cliente contratante, cliente final opcional, ubicación, alcance, fase de negocio, fechas y áreas participantes. `ProjectDeadlineChange` conserva fecha anterior/nueva, motivo, actor, fecha y evidencia. `ProjectPhase` es distinto del estado del ciclo de vida del proyecto (`Active`, `Paused`, `Completed`, `Cancelled`). |
| Correspondencia | `ProjectCorrespondence`, `CorrespondenceAttachment`, destinatarios, responsable, estado y plazo. Distinguir correo registrado, original importado y evidencia de respuesta. `ExternalMessageId` único por buzón para sincronización idempotente. |
| Documentos | `Deliverable` por proyecto con códigos interno/cliente, descripción, área, responsables, subestación y etapa documental. `DocumentStage`, `DocumentType`, `WbsNode` (si se confirma la EDT), `DocumentRevision`, `RevisionAttachment`, clasificación y fecha de respuesta. Conservar revisiones emitidas y sus evidencias. |
| Observaciones | Una `ClientObservation` con proyecto, origen en correspondencia o revisión, adjunto de origen opcional, detalle, responsable, plazo, estado, fecha/actor de registro y levantamiento. Vínculo opcional a tareas internas para resolverla. |
| Envíos | `ClientSubmission`, `SubmissionItem`, acuse de recibo y relación con la revisión emitida. Tipos documentos, equipos/tableros y otros. Control transaccional del correlativo y los elementos que incluye. |
| Avance | `DocumentProgressPolicy` versionada por proyecto, clasificación con peso y ponderación por etapa. Métricas calculadas de revisiones y entregables vigentes. Se presenta de forma independiente del porcentaje de tareas completadas de Nakama. |
| Almacén | `Equipment`, `EquipmentReservation`, `EquipmentHandover`, devolución, historial de condición, calibración y certificados (si se requieren). |
| Compras | `PurchaseRequest`, etapa, proveedor, fechas, moneda, monto, referencia OC, recepción y aprobación según política validada. Alta opcional de equipo vinculado y única por recepción. |
| Capacidades transversales | `AuditEvent` para eventos globales y de proyecto con acceso acotado, `ReminderOccurrence` y entregas durables, datos de lectura por usuario, exportaciones y trabajos de importación. |

### Matriz inicial de autorización — requiere aprobación de Gerencia y TI

| Rol/alcance | Operaciones propuestas |
| --- | --- |
| Jefe de Nakama (Gerencia) | Acceso de negocio a todos los proyectos, gestión de miembros, delegación del rol global y supervisión de compras, almacén y auditoría. |
| TI | Administración de cuentas, áreas/cargos según autorización, bajas y restablecimiento de contraseñas, auditoría operativa. Privilegios administrativos de diagnóstico y revisión según política aprobada; acceso al contenido y exportaciones bajo autorización expresa. Switch Vista usuario/Vista admin, común con Gerencia. |
| Jefe de proyecto | Autoridad de su proyecto: miembros, fechas, observaciones, documentación, tareas y auditoría. Aprobaciones de compra según política. |
| Encargado de área | Creación y gestión de proyectos relacionados con su área, sujeta a definición de qué constituye participación y visibilidad. No conceder automáticamente acceso global. |
| Miembro | Contenido de los proyectos asignados, tareas según reglas confirmadas de asignación, observaciones, registro de correos, reservas y requerimientos de compra. La delegación de personal corresponde al jefe. |
| Control documentario | Rol propuesto para registrar/verificar entregables, revisiones y envíos dentro de un proyecto. Preferencia confirmada: Control Documentario valida registros cuando la política de proyecto/tipo lo exige. Alcance y sustitución pendientes. |
| Logística | Inventario, reservas operativas, entrega y devolución. Etapas autorizadas de compras. |
| Contabilidad | Etapas autorizadas de compras dentro del flujo de trabajo. La gestión contable integral queda fuera de alcance. |

La autorización se aplica en cada endpoint y consulta, además de la interfaz. Cada usuario tiene su área asignada y Gerencia/TI pueden tener varias, con etiquetas visibles. Los permisos por proyecto se mantienen explícitos. El switch Vista usuario/Vista admin cambia la presentación y las herramientas mostradas; la identidad autenticada y los permisos efectivos se verifican en servidor. La revisión desde una identidad de prueba requeriría un mecanismo específico, auditado y aprobado. El alcance de TI sobre contenido y exportaciones y las facultades de escalamiento se ratifican antes de F1.

## 3. Requisitos funcionales normalizados y trazabilidad

La numeración y prioridad **A** (alta), **M** (media) o **PD** (por definir) provienen de la v0.5. Las fases F1–F6 son una propuesta de ejecución, no una modificación de las prioridades de la fuente. La cobertura describe Nakama actual: **R** reutilización directa, **A** extensión de una capacidad existente, **D** desarrollo nuevo, **V** requiere decisión/validación previa (puede coexistir con A o D). Cada requisito incluye un resultado observable de aceptación. Las condiciones propuestas complementan la fuente y requieren conformidad del negocio cuando cambian su semántica.

### 3.1 Proyectos, organización y usuarios

| ID | Prio. | Fase | Cobertura | Requisito y criterio de aceptación |
| --- | --- | --- | --- | --- |
| RF-01 | A | F1 | A | Crear proyecto con código único bajo la política acordada, alias opcional, nombre, cliente, ubicación, fechas, alcance y fase (Planificación, Ingeniería, Fabricación, Ejecución, Pruebas/Puesta en servicio, Cerrado). Jefe global o encargado autorizado lo crea. Un rol no autorizado recibe rechazo. Mantener fase empresarial y estado técnico distintos. |
| RF-02 | A | F1 | A/V | Designar jefe y miembros de cualquier área con rol de proyecto. Solo autoridad global o jefe del proyecto asigna personal. Validar pertenencia y usuarios activos. Un jefe principal activo por proyecto; retirar o transferir su jefatura exige escoger un reemplazo activo y confirmar la transferencia auditada en la misma operación. |
| RF-03 | A | F1 | A | Consultar responsables, áreas, miembros y tareas abiertas por persona. Los totales coinciden con tareas activas asignadas sin exponer otro proyecto. |
| RF-04 | A | F1 | A/V | Retirar a un miembro y revocar inmediatamente su acceso efectivo. Mostrar y gestionar sus asignaciones activas con reasignación explícita, preservando la autoría pasada y asignaciones terminales. Probar acceso API, descargas, búsqueda, Mi trabajo y notificaciones. Corrección F0 permite retirar membresía con asignaciones terminales; aún exige resolver las abiertas y quitar membresías de etapa. |
| RF-05 | M | F1 | D | Consultar personal agrupado por área y proyectos autorizados en que participa. Los filtros y resultados respetan permisos. |
| RF-05a | A | F1 | A | Cambiar la fecha de entrega mediante caso de uso exclusivo con motivo obligatorio y respaldo opcional. El historial conserva fecha anterior/nueva, razón, actor y evidencia, y avisa al equipo. Al reducir el plazo, mostrar tareas afectadas y sus vencimientos; exigir replanificación o excepción motivada y auditada. La edición común del proyecto no cambia la fecha. |
| RF-05b | A | F1 | A/V | Editar o retirar proyectos con confirmación y autoridad global/encargado del área participante. La v0.5 exige eliminación en cascada de correos, tareas, documentos, envíos, reservas y compras con historial. Validar retención y cierre de obligaciones antes de implementar borrado físico. Propuesta preferida: archivo/baja justificada, preservación de auditoría y liberación controlada de reservas. Vista «Proyectos archivados/borrados» para jefes autorizados; validar «Proyectos terminados» de solo lectura para colaboradores aún autorizados. Cerrar bloquea obligaciones abiertas, salvo excepción aprobada/auditada. |
| RF-05c | A | F1–F5 | A | Separar la navegación de cada proyecto en Cliente (correo, entregables, envíos) e Interno (tareas, equipos, compras). Habilitar cada pestaña al liberar su módulo y según permiso. |
| RF-44 | A | F1 | A | TI y jefes globales administran usuarios, nombre, área(s) con etiquetas de color y texto, cargo, activación y restablecimiento de contraseña. Los casos de uso de cuenta existentes se extienden con permisos por función. |
| RF-45 | A | F1 | R/A | Una cuenta desactivada pierde acceso y no se puede asignar a trabajo nuevo, sin alterar su autoría histórica. Reutilizar revocación y controles de usuario activo existentes. Cubrir relaciones de todos los módulos nuevos. |
| RF-46 | A | F1 | A | Solo jefe global autorizado concede/modifica el rol global de jefe y modifica cuentas de otros jefes. TI puede operar cuentas ordinarias, con pruebas de escalación de privilegios y auditoría. |

### 3.2 Tareas, recordatorios y notificaciones internas

| ID | Prio. | Fase | Cobertura | Requisito y criterio de aceptación |
| --- | --- | --- | --- | --- |
| RF-13 | A | F1 | A/V | Crear tareas por proyecto vinculadas a área, responsable y vencimiento. Enviar alerta. Validar qué miembros pueden crear/asignar tareas y cuándo exige aprobación, preservando el control por asignación vigente. |
| RF-14 | A | F1 | A/V | Marcar tarea completada con fecha y actor. Reutilizar transición e historial de Nakama. «Requiere revisión o evidencia» marcada por defecto al crear tarea y configurable; si está marcada, especificar tipo de evidencia/revisión requerido y comprobarlo al cerrar. Si se desmarca, permitir cierre directo según permiso. Validar roles y configuración. Registrar por separado el cierre de tarea y la aprobación del cliente. |
| RF-15 | A | F1 | R | Agregar observaciones internas a una tarea con autor y fecha. Reutilizar los comentarios existentes con sus controles de acceso. Verificar que cumplen el checklist acordado. |
| RF-16 | M | F1 | A | Mostrar checklist agrupado por área y avance de tareas (completadas/total según política de canceladas). Reutilizar conteos actuales y validar que una tarea con varios responsables no se cuenta más de una vez. |
| RF-17 | A | F2 | D | Generar recordatorio próximo a vencer y vencido para cada responsable activo. Un recordatorio por entidad, fecha, umbral y destinatario, también con varias réplicas. |
| RF-17a | A | F1 | A | Validar vencimiento posterior a entrega del proyecto en servidor. Miembro recibe rechazo. Jefe autorizado puede registrar excepción con motivo obligatorio, identificable en el historial y la tarea. |
| RF-17b | M | F1 | A/V | Jefe autorizado edita o retira tareas con auditoría. Validar cancelación/archivo frente a eliminación física y tratamiento de dependencias. El cambio fallido preserva tarea e historial. |
| RF-30 | A | F2–F5 | A | Mostrar recordatorios de usuario en inicio: correo, tareas, reservas próximas y compras atrasadas a medida que los módulos están disponibles. Sin registros ajenos. |
| RF-30a | A | F2 | D | Mostrar cambios realizados por otras personas en proyectos permitidos desde última visita, con indicador nuevo y acción de marcar visto. Probar dos usuarios con estados de lectura independientes y pérdida de acceso. |
| RF-40 | A | F1–F2 | R/A/V | Mostrar campana/contador sin leer y última alerta. La fuente solicita movimiento y sonido repetitivo hasta abrirla. Validar necesidad en oficina, accesibilidad, preferencias y permiso de reproducción. Propuesta: distintivo visual persistente y sonido opt-in sin impedir el uso. |
| RF-41 | A | F1–F5 | A | Notificar únicamente afectados: falla de reserva al equipo, nuevo requerimiento a Logística/Contabilidad, compra al solicitante y al jefe al recibir, asignación personal al destinatario, cambio de fecha al equipo. Reutilizar deduplicación y exclusión del actor e incluir permisos/asignaciones actualizados. |
| RF-42 | A | F2–F5 | A | Cada alerta abre la entidad/pestaña correspondiente. Extender referencias actuales a tareas/proyectos, verificar permisos después de clic y manejar registros archivados. |
| RF-43 | M | F6 | A/V | Ofrecer avisos fuera de la pestaña por correo o celular según canal acordado. Reutilizar web push existente donde sea compatible. Verificar entrega en dispositivos objetivo y gestionar consentimiento/preferencias. |
| RF-43a | A | F2–F5 | D | Programar avisos por umbral configurable de entrega de proyecto, tareas, respuesta a correo y entregables comprometidos para destinatarios especificados. Referencia 10 y 5 días con amarillo/rojo, una sola vez por umbral. Reprogramar al cambiar fecha, no avisar de registros resueltos ni duplicar por reinicio de servidor. |

### 3.3 Correspondencia del cliente y archivos

| ID | Prio. | Fase | Cobertura | Requisito y criterio de aceptación |
| --- | --- | --- | --- | --- |
| RF-06 | A | F2 | D | Registrar correo recibido con proyecto, fecha, remitente, asunto, resumen, área y adjuntos. Mostrar lo registrado con autor y origen manual/importado. |
| RF-07 | A | F2 | D | Mostrar los correos por fecha de llegada y secuencia estable. El orden no se altera por editar el asunto ni por paginar. |
| RF-06a | A | F2 | D/V | Asignar responsable por defecto al jefe del proyecto. Permitir reasignación autorizada o sugerencia por destinatario si se conoce. Enviar alerta al asignado, confirmar reglas de múltiples destinatarios y ausencia de jefe. |
| RF-06b | A | F2 | D | Registrar observación del texto o adjunto de correo con origen verificable, responsable y plazo. Integrarla al panel unificado RF-36b. El vínculo abre el correo/archivo autorizado. |
| RF-08 | A | F2 | A | Adjuntar por selección o arrastre PDF, Excel, Word, planos y SCD de hasta 50 MB por archivo como mínimo requerido. Quitar antes de guardar, agregar/retirar según permiso y abrir o descargar. Validar tipos, tamaño y carga parcial. Aplicar política de seguridad de archivos. |
| RF-09 | A | F2 | D | Marcar correspondencia pendiente de respuesta con límite, posponer recordatorio y marcar respondida guardando quién/cuándo. Al responder o cambiar fecha se invalida la alerta programada correspondiente. |
| RF-10 | A | F2 | D | Generar avisos de correos próximos a vencer/vencidos para destinatarios autorizados. Verificar enlace con responsable y jefe, y resolver destinatarios frente a reasignación. |
| RF-11 | M | F6 | D/V | Integrar un buzón empresarial autorizado. Clasificar por código de proyecto en asunto, código de documento, dominio y palabras clave, en ese orden. Clasificaciones iniciales requieren confirmación humana. Ambiguos o no identificados van a “Por clasificar”. Reintentos no duplican correo/adjuntos. El origen y la decisión son auditables. |
| RF-12 | M | F2 | D | Filtrar/buscar correo por área, estado, remitente y nombre de adjunto con paginación y permiso de proyecto. |
| RF-12a | M | F2 | D/V | Jefe autorizado edita o retira correo y gestiona sus adjuntos. La v0.5 prescribe borrado de adjuntos. Definir retención, observaciones vinculadas y archivo antes de destruir evidencia. Registrar la acción. |
| RF-12b | M | F2 | D | Tabla de correspondencia con remitente, asunto, día, búsqueda y orden por columnas. Verificar filtros y orden con más de una página. |
| RF-12c | A | F2 | A | Mostrar archivo lógico por año, situación en curso/terminado, código–nombre y registro de correos con fecha, remitente, asunto, asignado, archivos y observaciones. Agrupar proyectos por año/situación. Las claves físicas de almacenamiento permanecen estables cuando se cambia nombre o estado. |

### 3.4 Entregables, revisiones, observaciones y envíos

| ID | Prio. | Fase | Cobertura | Requisito y criterio de aceptación |
| --- | --- | --- | --- | --- |
| RF-34 | A | F3 | D | Importar lista de entregables desde plantilla aprobada, agrupar por subestación y etapa. Ofrecer previsualización de altas, actualizaciones, conflictos, campos incompletos y errores por fila. Confirmar antes de guardar. Reimportar el mismo libro no duplica datos ni revisiones. |
| RF-35 | A | F3 | D | Registrar códigos interno/cliente, descripción, área, responsable seleccionado, estado y revisión vigente. Validar unicidad y alcance de código conforme al negocio, pertenencia de responsable y catálogos. Permitir datos pendientes identificados en importación histórica. |
| RF-36 | A | F3 | D | Conservar cada revisión enviada, fecha y respuesta del cliente, con historial y archivo enlazado. Una emisión nueva no reemplaza la revisión previa. Validar secuencia y concurrencia. |
| RF-36a | A | F3 | D | Registrar observación por revisión y marcar pendiente/levantada conservando autores, fechas, responsable y evidencia cuando proceda. Mostrar pendientes por documento y proyecto. Levantar una no modifica las demás. |
| RF-36b | A | F2–F3 | D | Panel unificado de observaciones de correo y revisión, con proyecto, detalle, origen, responsable, plazo y estado, filtros y exportación Excel/PDF. La observación existe una sola vez y su origen se conserva. |
| RF-37 | A | F3 | D | Resumen con total, enviados, pendientes, sin estado, no aplica y avance. Búsqueda por código/descripción, filtros por subestación, área, estado y responsable. Acordar métrica básica de avance junto con RF-38. Los conteos del detalle y del resumen concuerdan. |
| RF-37a | M | F3 | D | Desglosar totales por estado, etapa y subestación. Los totales parciales se reconcilian con el general sin doble conteo. |
| RF-38 | M | F3 | D/V | Calcular avance documental ponderado por clasificación y etapa con política versionada. La v0.5 propone E 25 %, DPC 50 %, ACC 75 %, A 95 %, AB 100 % y ponderaciones 5/30/50/10/5. Validar códigos, pesos, no aplica, sin estado y etapas sin documentos. Probar casos conocidos y excluir del cálculo los registros conforme a la regla aprobada. |
| RF-39 | M | F3 | D | Recordar documentos sin respuesta después de X días y devueltos para corrección, utilizando plazos y destinatarios aprobados. Distinguir espera de cliente y reemisión interna. |
| RF-47 | A | F3 | D | Registrar envío correlativo con fecha, tipo (documentos, equipos/tableros, otro), medio, descripción y actor. Conservar alcance, destinatario y estado aplicables. Validar numeración única y concurrencia. La inclusión de envíos físicos y su detalle debe confirmarse. |
| RF-48 | A | F3 | D/V | Seleccionar documentos para un envío, emitir siguiente revisión según secuencia aprobada y marcar enviados. La creación de envío y revisiones es atómica. Un conflicto no crea emisiones parciales ni consume un correlativo reutilizable de forma insegura. Evitar doble emisión por reintento. |
| RF-49 | A | F3 | D | Registrar acuse de recibo con fecha y evidencia opcional, mostrar pendientes de acuse. El acuse confirma recepción del envío. Las aprobaciones se registran por documento y revisión. |
| RF-50 | M | F3 | D/V | Importar emisiones históricas desde Excel con agrupación por fecha propuesta. Validar si destinatario, medio y número de envío existen. Agrupar por mismo día solo con confirmación, distinguir registros históricos reconstruidos de transmittals reales y garantizar reimportación idempotente. |

### 3.5 Almacén y equipos

| ID | Prio. | Fase | Cobertura | Requisito y criterio de aceptación |
| --- | --- | --- | --- | --- |
| RF-18 | A | F4 | D | Registrar equipos serializados por código interno, descripción, número de serie y área. Solo Logística o jefe global con permiso. Rechazar identificadores duplicados bajo el ámbito acordado. |
| RF-19 | A | F4 | D | Gestionar condición Disponible, En observación, En reparación y De baja, con nota de falla cuando corresponda. Reservado y En uso derivan de reservas y entregas. Un equipo con reserva futura sigue consultable para periodos libres. |
| RF-20 | A | F4 | D/V | Reservar equipo para proyecto y rango de fechas permitido. Dos solicitudes concurrentes con intervalos que se cruzan solo pueden producir una reserva activa. Definir límites inclusivos/exclusivos y aprobación de Logística. |
| RF-21 | A | F4 | D | Bloquear reserva/entrega de equipos no aptos, incluso si la condición cambia después de haberse creado la reserva. La validación ocurre en servidor y en una transacción consistente. |
| RF-22 | A | F4 | D | Logística registra entrega al campo y devolución con equipo, proyecto, fecha, actor y observación de estado. Impedir doble entrega, doble devolución y devolución sin entrega previa. |
| RF-23 | A | F4 | D/A | Si un equipo reservado queda no apto por observación, reparación o baja, identificar reservas/proyectos afectados y avisar al equipo correspondiente. Evitar avisos duplicados y preservar el historial de la incidencia. |
| RF-24 | M | F4 | D/V | Registrar próxima calibración y generar avisos previos para los equipos pertinentes. Validar plazos, uso de certificado y si una calibración vencida impide reserva o entrega. |
| RF-24a | M | F4 | D | Importar inventario inicial desde Excel (fuente actual confirmada, archivo aún por conseguir) y plantilla autorizada con previsualización, detección de duplicados, áreas y números de serie desconocidos. Repetir importación preserva registros existentes y reporta conflictos. |

### 3.6 Compras ligadas a proyectos

| ID | Prio. | Fase | Cobertura | Requisito y criterio de aceptación |
| --- | --- | --- | --- | --- |
| RF-25 | A | F5 | D | Miembro autorizado registra requerimiento de compra con proyecto, área, solicitante e información mínima acordada. Notificar a Logística y Contabilidad y registrar autor y fecha. |
| RF-26 | A | F5 | D/V | Seguimiento Requerimiento, Cotización, Orden de compra, En tránsito, Recibido. Cotización requiere proveedor y fecha aproximada, monto opcional. OC exige número y monto en S/ o US$. Recibido exige fecha. Validar saltos y permisos de transición según RF-28a. |
| RF-27 | A | F5 | D | Mostrar fecha aproximada de llegada o recepción efectiva según estado, con indicador de atraso calculado a partir del compromiso vigente. Una compra recibida deja de estar atrasada. |
| RF-27a | A | F5 | D/A | Avisar al solicitante cuando avance una compra y al jefe del proyecto cuando se reciba, con enlace autorizado al registro y deduplicación. |
| RF-28 | M | F5 | D | Permitir dar de alta en almacén un equipo comprado y recibido, enlazado a la compra. Evitar duplicar el equipo ante reintentos y exigir datos obligatorios de recepción. |
| RF-28a | A | F0/F5 | V | Definir matriz aprobada de etapa, rol decisor, umbral de monto, moneda, aprobador, suplencia y tratamiento de rechazos. La propuesta jefe aprueba, Logística cotiza/emite/recibe y Contabilidad paga requiere aprobación. Implementar los permisos resultantes, con pruebas de sustitución y escalación. |

### 3.7 Historial, informes, búsqueda y decisiones de alcance

| ID | Prio. | Fase | Cobertura | Requisito y criterio de aceptación |
| --- | --- | --- | --- | --- |
| RF-29 | A | F1–F6 | R/A | Registrar en cada mutación quién, qué, cuándo y entidad. Reutilizar `ActivityLog` y extender eventos nuevos, en la misma transacción cuando proceda. Un cambio rechazado no registra un éxito y el usuario no puede editar el historial. |
| RF-29a | A | F1–F6 | A/D/V | Auditoría corporativa de ingresos, administración de cuentas y acciones de proyectos, con filtros por actor, tipo y texto, y exportación Excel/PDF. Gerencia/TI ven el registro global según política aprobada y el jefe ve su proyecto. Controlar acceso a detalles sensibles de negocio y acceso a logs. |
| RF-31 | M | F6 | D/V | Enviar resumen diario de recordatorios por correo mediante buzón/proveedor empresarial autorizado, zona horaria y horario acordados. Evitar duplicaciones, destinatarios inactivos o contenido visible para quienes perdieron acceso. |
| RF-32 | M | F6 | D | Búsqueda unificada de proyectos, correspondencia, adjuntos y equipos, con resultados únicamente autorizados y paginados. Definir si la búsqueda incluye solo metadatos o también contenido documental y validar alcance antes de indexar archivos. |
| RF-33 | M | F6 | D | Exportar a Excel listados de proyectos, equipos y compras con filtros y permisos aplicados. Verificar cantidad de registros frente a la consulta y formatos de fechas/monedas. |
| RF-51 | PD | F2–F3 | D/V | Configurar por proyecto y tipo (correo, entregable, observación) si requiere validación formal. Cuando aplique, Por validar → Validado con actor/fecha, preferentemente por Control Documentario. Definir sustitución y rectificación; conservar historia y separar del estado documental o cierre de tarea. |
| RF-52 | PD | F0 / F1 | V | Determinar si jefes de área, control documentario u otros necesitan acceso global y si es solo lectura o edición. Hasta resolverlo, aplicar alcance de proyecto más las excepciones globales expresamente aprobadas. |

### Requisitos funcionales candidatos derivados de los prototipos

Son funcionalidades observadas que carecen de RF específico aprobado en v0.5. Mantenerlas en backlog para discusión y considerar su incorporación una vez validada la necesidad.

| ID propuesto | Capacidad | Justificación y validación necesaria |
| --- | --- | --- |
| RF-P01 | EDT/WBS y jerarquía documental | HELP-PROYECT contempla estructuras de desglose. Confirmar jerarquías, arrastre, códigos y si la WBS es obligatoria o basta subestación/etapa. |
| RF-P02 | Solicitudes de cambio del cliente | El esquema Flask contiene solicitudes y vínculos con documentos. Después de validar su diferencia frente a una observación o tarea de corrección, definir alta, asignación, resolución, envío y cierre. |
| RF-P03 | Reportes de tiempo de respuesta y Curva S | El Excel demo calcula días transcurridos y `seguimiento.py` propone curva S. Validar fórmula, unidades, calendario y necesidad contractual antes de implementar métricas. |
| RF-P04 | Generación de transmittal imprimible | El README del prototipo describe hoja de envío imprimible. Confirmar plantilla oficial, numeración, firma y formato PDF/Excel antes de incorporarlo. |
| RF-P05 | Plantillas de proyectos y catálogos documentales | Confirmar con TI/Ingeniería si hay un conjunto estándar de subestaciones, etapas, clientes, tipos, códigos y pesos por tipo de proyecto. Evitar reglas fijas tomadas de ejemplos. |

## 4. Requisitos no funcionales normalizados

Conservar los diez RNF de v0.5. La columna de verificación define una forma de comprobarlos antes de liberar cada módulo. Los valores que requieren acuerdos comerciales u operativos se mantienen identificados como propuestas. La infraestructura Railway y PostgreSQL se plantea como opción técnica del producto. Su uso con datos reales queda sujeto a las políticas y aprobación de la empresa.

| ID | Requisito | Cobertura actual | Criterio de aceptación / pendiente |
| --- | --- | --- | --- |
| RNF-01 | Acceso remoto por navegador sin instalación, adaptable a celular y tablet. | Vue responsive, modo web y guía de despliegue. | Probar login y flujos principales desde escritorio, celular y tablet, en redes corporativa/remota y HTTPS publicado. UAT de uso real en campo. |
| RNF-02 | Seguridad con credenciales personales, HTTPS y sesión cerrada por inactividad, MFA deseable. | JWT, cookies seguras, CSRF, rate limit compartido, revocación y restablecimiento. Falta inactividad específica y MFA. | Acordar tiempo de inactividad y duración absoluta, verificar cierre efectivo en servidor, revocación y reautenticación. Probar acceso anónimo, escalación y mutaciones sin CSRF. MFA queda pendiente de priorización. |
| RNF-03 | Permisos por proyecto y función en UI, API, búsquedas, archivos, reportes, exportaciones y auditoría. | `ProjectAccess` para miembros/admin y `TaskAccess` por asignación. | Matriz de casos autorizados y denegados por actor/proyecto/área/módulo. Revisar acceso directo a identificadores, enlaces previos, resultados de búsqueda, exportaciones y trabajo en cola al revocar permisos. |
| RNF-04 | Auditoría inalterable con usuario, fecha/hora y acción, incluyendo ingresos y administración de usuarios. | ActivityLog de proyecto/tarea en la API. | El registro auditado se asocia con una mutación exitosa. Usuarios operativos carecen de endpoints para modificar/borrar auditoría. Configurar cuenta DB/runtime y retención bajo política de TI. Auditar acceso y exportación cuando sea requerido, evitar secretos y registrar resultado de login según política. |
| RNF-05 | Respaldos automáticos diarios de datos y archivos con restauraciones verificadas periódicamente. | PostgreSQL y storage separados, guía y restore local documentado. | Automatizar copia coordinada, monitorear éxito y recuperar DB + archivos en entorno aislado con verificación de contenido y permisos. Objetivo propuesto RPO ≤24 h, RTO y periodicidad de restore pendientes de aprobación. |
| RNF-06 | Capacidad de al menos 50 MB por adjunto, incluyendo archivos técnicos. | Límite por defecto 10 MB y allowlist de adjuntos de tareas. Local/S3 soportados. | Configurar el límite consensuado, verificar carga/descarga de archivo de 50 MB extremo a extremo, rechazo coherente sobre máximo y recuperación de carga cancelada. Validar DWG/SCD y formatos aprobados, storage privado y reglas de cuarentena/antimalware antes de aceptar archivos externos. |
| RNF-07 | Interfaz, avisos y reportes en español y fechas peruanas dd/mm/aaaa. | Interfaz en español con diversos formateadores. | Revisar pantallas, PDF/Excel y notificaciones. Persistir instantes en UTC y presentar fecha/hora con zona acordada (propuesta America/Lima), mantener fechas calendario como fechas y evitar inversión por ambigüedad en Excel. |
| RNF-08 | Registrar correo o reservar equipo en menos de dos minutos. | Flujos aún pendientes. | Medir cada tarea de usuario con un escenario normal, datos preparados y representantes del área. Separar duración de uso de latencia técnica. Confirmar percentil y número de participantes. |
| RNF-09 | Disponibilidad 24/7, también para ventanas de corte en campo. | Liveness/readiness, contenedores y guía Railway. SLA productivo pendiente de validar. | Definir objetivo medible con TI, alertas, mantenimiento, escalado, backups y recuperación. Propuesta inicial 99,9 % mensual sujeta a presupuesto, plan de hosting y dependencias. Probar recuperación de API/DB, persistencia de archivos y comportamiento durante incidencias. |
| RNF-10 | Chrome, Edge, Safari y Firefox en computadora, tablet y celular sin instalación. | Vue/Vite y validación previa en Edge. Cobertura completa pendiente. | Matriz aprobada de versiones/dispositivos con UAT de login, formularios, archivos de 50 MB, filtros, navegación por teclado y flujos principales. Probar canales de notificación solo en plataformas con soporte y habilitación. |

### RNF candidatos técnicos (adicionales a v0.5)

Estos objetivos convierten riesgos técnicos en controles medibles. Son propuestas para aceptación, pendientes de confirmar capacidades, presupuesto y cargas de trabajo reales.

| ID propuesto | Requisito medible |
| --- | --- |
| RNF-P01 Rendimiento | Acordar un escenario con volumen de documentos, equipos y usuarios concurrentes representativo. Punto de partida para pruebas: 50 usuarios concurrentes y p95 ≤2 s para lecturas paginadas normales, excluyendo transferencia de archivos y trabajos Excel/PDF. Ajustar al medir carga real. |
| RNF-P02 Integridad y concurrencia | Las reservas superpuestas, importaciones repetidas, correlativos, revisiones y recepciones de compra se protegen mediante restricciones, transacciones y control de versión en PostgreSQL. Probar al menos dos solicitudes concurrentes y recuperación tras fallar entre pasos. |
| RNF-P03 Entrega de avisos | La ejecución concurrente de dos réplicas y los reinicios preservan las deduplicaciones de recordatorios por evento/umbral/destinatario/canal. Las entregas externas admiten reintento y distinguen estado pendiente, enviado y fallido. Expresar garantía de entrega según canal. |
| RNF-P04 Privacidad y almacenamiento | El entorno productivo usa cuentas/recursos empresariales aprobados, secretos externos, autorización de cada archivo, cifrado en tránsito y política de retención. Definir acceso de tercero, análisis antimalware y restricciones contractuales de alojamiento antes de manejar información externa. |
| RNF-P05 Operabilidad | Migraciones revisables y aplicadas antes de activar API, logs con correlación sin credenciales/documentos, métricas de errores/colas, monitoreo de readiness y procedimiento de rollback/restauración comprobado. CI ejecuta pruebas backend con PostgreSQL y frontend en cada entrega. |
| RNF-P06 Accesibilidad | Los flujos y alertas funcionan mediante teclado y tienen nombres accesibles, foco visible y alternativas textuales al color/sonido, con soporte para preferencias de movimiento reducido. Verificar con UAT y comprobaciones automatizables. |
| RNF-P07 Importaciones y exportaciones | Las importaciones grandes se procesan de forma controlada (previsualización, validación por fila, progreso, reintentos e idempotencia). Exportaciones respetan alcance y neutralizan fórmulas peligrosas procedentes de texto. Los límites de tamaño, filas y duración se acuerdan con TI. |

## 5. Reglas de negocio y contradicciones que deben resolverse

### 5.1 Separación del trabajo, documentación y avance

El progreso interno mide tareas completadas. El progreso documentario mide entregables por estado/revisión y ponderaciones. Una tarea puede terminar y su documento seguir en espera de aprobación externa. Un envío puede agrupar varias revisiones, y una revisión puede recibir varias observaciones y archivos. Se vinculan ambas entidades cuando resulte útil para Mi trabajo, con estados independientes y métricas diferenciadas.

La fuente v0.5 asigna A = 95 % y As Built/AB = 100 %. El README Flask afirma A = 100 % y su catálogo introduce además R = 30 %. El demo Excel usa EPA/DPC/ACC/A y V0/V1/V2. Son discrepancias que requieren confirmación de Ingeniería/Control Documentario y de cada cliente. El usuario plantea como hipótesis la generación por IA sin auditoría del prototipo. Se mantiene v0.5 como referencia provisional hasta obtener cálculos aprobados. Versionar tablas de mapeo, guardar la clasificación original del cliente, normalizar con una regla aprobada y preservar el historial.

Referencia provisional de RF-38 para validar con el equipo:

| Clasificación | Peso propuesto en v0.5 |
| --- | ---: |
| E (equivalencia EPA por confirmar) | 25 % |
| DPC | 50 % |
| ACC | 75 % |
| A | 95 % |
| AB o As Built | 100 % |

| Etapa documental | Ponderación en v0.5 |
| --- | ---: |
| Generales | 5 % |
| Básica | 30 % |
| Detalle | 50 % |
| FAT | 10 % |
| IEDs | 5 % |
| **Total** | **100 %** |

Propuesta matemática a validar. El avance de etapa es la media aritmética de documentos aplicables de esa etapa, cuyo peso proviene de su clasificación vigente. El avance del proyecto es la suma de avances de etapa multiplicados por ponderaciones aprobadas. Si existe una etapa sin documentos aplicables, hay que decidir entre renormalizar las ponderaciones activas, conservar el peso con avance cero o mostrar un indicador sin datos. Confirmar también sin estado, no aplica, documentos replicados, R, redondeo, cambios de pesos, revisión interna, emisión a distintos clientes y reaperturas. Estos casos requieren un set de pruebas firmado por Control Documentario.

Ejemplo de aceptación una vez aprobados los pesos y con un documento aplicable en cada etapa. Generales A (95 % × 5 %), Básica DPC (50 % × 30 %), Detalle ACC (75 % × 50 %), FAT E (25 % × 10 %) e IEDs AB (100 % × 5 %) deben producir 64,75 %.

### 5.2 Revisión, emisión, respuesta y archivos

- Distinguir identificador de versión interna, código de revisión contractual, estado de envío y clasificación de respuesta. Confirmar secuencia por cliente (A/B/C/D/0/1/2 frente a V0/V1/V2). El siguiente valor se calcula con catálogo aprobado. Una secuencia ambigua requiere intervención del usuario.
- Al emitir un lote, registrar correlativo, destino, medio, fecha, quién emite y exactamente qué documento/revisión/archivo fue entregado. PostgreSQL garantiza unicidad en el ámbito del correlativo acordado. El acuse confirma recepción del envío y una respuesta documentaria actualiza la revisión que le corresponde.
- Conservar fichero original, metadatos e historial de cada revisión. Las correcciones generan un nuevo registro o una corrección auditada. Acordar reglas de edición/eliminación y necesidad de revisión de vigencia.
- Preservar la relación entre observación, correo/revisión y tarea de resolución cuando exista. Una observación levantada debe conservar evidencia de quién, cuándo y, si se acuerda, qué revisión la resuelve. El cierre automático de observaciones al emitir requiere una regla aprobada.

### 5.3 Importación y conciliación de datos

La demo tiene una tabla de 12 registros y fórmulas de tiempo de respuesta. Sirve para probar campos individuales. Los dos Excel que el anexo menciona deben solicitarse en versión autorizada o anonimizada para verificar el flujo histórico. El anexo reporta códigos duplicados, responsables escritos con variantes, estados vacíos, referencias rotas y fechas ambiguas. Esos problemas constituyen escenarios de aceptación para los importadores.

La importación deberá reconocer plantilla/columnas aprobadas, preservar fila y archivo de origen, distinguir vacío de cero, resolver catálogos, mostrar fechas sospechosas para confirmación y marcar duplicados para conciliación. Confirmar la clave natural (por ejemplo, proyecto + código interno), política de actualización, alias de responsables, y si se permiten documentos incompletos. El modo de simulación debe generar resumen de altas, cambios, errores y omisiones antes de aplicar una mutación. Una segunda importación idéntica produce cero duplicados. La autorización, transacción y auditoría de lote se prueban con un Excel pequeño y otro de volumen representativo.

### 5.4 Autorización y eliminación

- RF-05b y RF-12a prescriben borrado de contenido, mientras RF-29/RNF-04 exigen un historial persistente. La política de archivo, retención y eliminación segura y el tratamiento de adjuntos, compras abiertas y reservas deben aprobarse. Se recomienda archivar primero y conservar los eventos de auditoría necesarios.
- RF-04 exige perder acceso de inmediato. Nakama hoy impide retirar membresía mientras permanezcan asignaciones a tareas/etapas. Introducir retirada de acceso efectiva con un flujo transaccional para reasignar, desvincular o finalizar asignaciones según decisión del jefe. Revisar roles y revocación en todos los recursos nuevos.
- RF-02 y RF-46 distinguen jefe del proyecto, jefe global y TI. Sustituir supuestos de Admin omnipotente mediante políticas explícitas por operación y ámbito, con migración de los roles existentes aprobada antes del despliegue.
- RF-51 tiene dirección aprobada (configurable por tipo y proyecto, Control Documentario preferente); quedan por ratificar sus transiciones y permisos. RF-52 sigue abierto. Mantener el esquema de permisos conservador durante la validación. El acceso de un cliente externo, subcontratista o personal sin cuenta requiere una política independiente.

## 6. Plan de entrega por fases

La v0.5 marca 51 RF como altos. En F0 se ha escogido como objetivo el **primer piloto integral** de la ampliación, con proyectos, tareas, correspondencia, control documentario, envíos al cliente, almacén y compras, además de las capacidades transversales de permisos, auditoría, avisos e informes que se aprueben para el piloto. F3 será un hito interno de validación documental. El piloto integral se acepta al completar F1–F5 y el alcance básico acordado de F6. La sincronización de correo, SAP y otros canales dependen de las decisiones de negocio y TI. Las fases preservan el piloto de Nakama 1.0.0 y pueden liberarse con migraciones aditivas y banderas de funcionalidad donde haga falta.

| Fase | Alcance y entregables | Dependencias | Esfuerzo relativo | Condición de salida |
| --- | --- | --- | --- | --- |
| **F0. Validación y diseño** | Talleres con Gerencia, TI, Ingeniería/SAS, Control Documentario, Logística y Contabilidad. Aprobar matriz de roles, clasificación/revisiones, código de proyecto, política de bajas, campos de Excel, calendario de vencimientos, alcance de envíos y compras. Seleccionar datasets anonimizados y entorno empresarial. Mantener piloto actual. | Dueños de proceso y fuentes autorizadas. | Medio, principalmente coordinación | Registro de decisiones aprobado para la siguiente fase. Dudas no críticas asignadas a responsables. Escenarios UAT y alcance del piloto acordados. |
| **F1. Base de identidad, proyectos y tareas** | Extender perfiles/áreas, roles por ámbito y políticas de autorización, clientes y atributos de proyecto, fase empresarial, cambios de plazo, checklist por área, tareas fuera de plazo. Base de auditoría corporativa, navegación Cliente/Interno y permisos de cuenta. Reutilizar Activity, Tasks, Identity y Notifications. | F0: autoridad, áreas y política de archivos/bajas. | Alto | Matriz de pruebas de permisos positiva/negativa, retirada segura, cambio de plazo auditado y regresión de flujos actuales. Auditoría de identidad y proyecto verificable, con exportación autorizada. |
| **F2. Correspondencia, archivos y avisos básicos** | Módulo de correos/archivos, registro manual, asignación, estados/plazos, observaciones de correo, tabla/carpeta lógica, storage privado de 50 MB y worker persistente de recordatorios para correo, proyecto y tareas. Inicio con recordatorios y novedades. Semillas de tipos de alerta y componentes Vue reutilizables. | F1: permisos/cliente/proyecto. TI: storage, seguridad de archivos, calendarios. | Alto | Un correo se registra, asigna, adjunta, recibe recordatorio y se cierra. Observaciones unificadas de correo visibles, tiempos de uso medidos. Carga/descarga privada de 50 MB, reintentos y recordatorios sin duplicados entre instancias. |
| **F3. Control documentario y envíos** | Maestro de entregables, catálogos y subestaciones, revisiones y archivos, observaciones por revisión, panel/exportación unificados, envíos con correlativo y acuse, importación de formatos autorizados, métricas ponderadas y avisos documentales. Vincular entregables con tareas cuando proceda. | F1–F2. Formatos Excel aprobados, clasificación, fórmula, secuencias y permisos documentales confirmados. | Muy alto | **Hito interno de control documentario** con registro de entregable, asignación, emisión a cliente, acuse, respuesta, observación/corrección, segunda revisión, avance comprobado e importación repetida sin duplicados. Permisos de documento y exportación comprobados. |
| **F4. Almacén y reservas** | Catálogo serializado, estado de condición, disponibilidad por tiempo, reserva, entrega, devolución, falla, aviso, calibración e importación de inventario. Ampliar notificaciones y vista de recordatorios. | F1 para permisos de Logística, F2 para recordatorios, inventario/flujo de aprobación confirmados. Puede avanzar en paralelo a F3 con responsables independientes. | Alto | Dos reservas solapadas concurrentes: una aceptada. Equipo no apto bloqueado, entrega/devolución auditadas y alerta de falla solo a proyectos afectados. Reconciliación del inventario inicial. |
| **F5. Compras y recepción** | Solicitud, etapas de compra, proveedor, fechas, OC, moneda/monto, aprobaciones, seguimiento de retrasos y alertas. Alta vinculada de equipo recibido, sin duplicados. | F1 roles, F2 alertas, F4 integración de alta de equipo. Matriz de aprobaciones/montos/monedas y límites frente a contabilidad/SAP. | Alto | Solicitud a recepción con autorizaciones y campos por etapa probados. Compra atrasada señalada, aprobación rechazada correctamente y recepción de equipo registrada una sola vez. |
| **F6. Integraciones, informes y consolidación** | Ingesta automática de correo con confirmación humana, notificaciones por correo/celular aprobadas, búsqueda global, exportaciones generales, operación de auditoría, métricas y hardening de capacidad. Integraciones SAP/ERP bajo decisión y contrato de datos. | F2–F5 según módulo, proveedor/consentimiento TI, reglas de clasificación, política de reportes y autorización de integración. | Alto/Muy alto, depende de proveedores | Reimportar mensaje sin duplicados, sin filtraciones en búsquedas/exports, clasificación ambigua revisada, entrega externa reintentable, pruebas de carga, navegadores y restore en entorno publicado. |

### Orden técnico transversal dentro de cada fase

1. Caso de uso, criterios de aceptación y permisos validados con el responsable funcional.
2. Modelo de dominio y migración EF Core, con datos previos compatibles, más reglas de concurrencia/retención. Primero pruebas contra PostgreSQL dedicado.
3. API y autorización en servidor, actividad histórica, notificaciones y servicios de archivo según corresponda. OpenAPI disponible en Development para revisar contratos.
4. Vue con navegación y estados de carga/error/acceso, validaciones útiles y apariencia de Nakama. Incorporar pruebas focalizadas del frontend y evitar duplicar vistas/módulos.
5. CI, validación de regresión, revisión de permisos, pruebas de integración, UAT con datos autorizados y publicación gradual. Respaldo y migración antes de activar versión en Railway o infraestructura acordada.

### Estimación de esfuerzo

La estimación aún es cualitativa porque faltan datos oficiales, responsables de aprobación y volumen operativo. Las fases documentarias requieren un esfuerzo alto y las de almacén, compras e integraciones amplían el producto hacia otros dominios. El hito F1–F3 y el piloto integral deben estimarse por separado tras F0. Evitar comprometer fechas antes de acordar requisitos, plantillas, responsables de desarrollo y UAT, descomponer en historias por RF y reestimar tras el primer módulo vertical completo.

## 7. Decisiones y riesgos — agenda de validación

| Decisión | Evidencia / conflicto | Quién debe resolver | Fase límite |
| --- | --- | --- | --- |
| D01. Plataforma, operación y datos empresariales | Cuestionario 1–6, 27–30. Correo M365 o Workspace, buzón, SAP contratado/evaluado, infraestructura, reglas de clientes, responsable del sistema. Railway es hipótesis de despliegue. | Gerencia + TI | F0, proveedor de correo antes de F6 |
| D02. Organización y delegación | Cuestionario 31–42. Fases, uno/varios jefes, cliente contratante/final, participación por área, archivo, Protección, personal externo y áreas de lectura. RF-04, RF-05b, RF-52 se relacionan. | Gerencia, TI y jefes de proyecto | F0/F1 |
| D03. Código de proyecto y fechas | Cuestionario 23, 25, 26, 31–35. Código oficial, plazo, subestaciones bajo un proyecto o separados, tolerancia de vencimientos, estado cerrado. | Jefes de proyecto + Control Documentario | F0/F1 |
| D04. Clasificaciones, secuencias y cálculo | Cuestionario 17–22. A/AB, E/EPA, R, versiones V0 y A–D, pesos por etapa, no aplica, etapas sin datos, responsable y fechas ambiguas. | Control Documentario + Ingeniería/SAS | Antes de F3 |
| D05. Registro recepción/emisión | Cuestionario 24–26, 43–44. Quién registra/reasigna correo, código en asunto, plazo de respuesta, acuse, alcance de envíos físicos, validación y pertenencia. | Jefe de proyecto + Control Documentario + TI | F2/F3, automático antes de F6 |
| D06. Tareas y evidencias | Cuestionario 45–48. Quién crea/termina, evidencia obligatoria, avance por tareas/entregables, horas-hombre como eventual nueva funcionalidad. RF-17a y workflow actual deben reconciliarse. | Jefes de proyecto + Planificación + Ingeniería | F1, comprobación de avance F3 |
| D07. Inventario y reservas | Cuestionario 7–11. Equipos serializados frente a consumibles, inventario inicial, autorización de reserva directa o aprobación, intervalos y devolución atrasada, certificado/calibración. | Logística + Operaciones | F4 |
| D08. Compras | Cuestionario 12–16 y 49–50. Cotizaciones mínimas, proveedores, gastos generales/centros de costo, monedas, OC/factura/pago, monto que aprueba Gerencia, compras propias u OC emitida por cliente. | Logística + Contabilidad + Gerencia | F5 |
| D09. Alertas y reportes | Cuestionario 51–55 y RF-40/RF-43a. Sonido repetitivo o discreto, correo, móvil, WhatsApp si se autoriza, plazos 10/5 u otros, informes y frecuencia. | TI + usuarios de oficina/campo + Gerencia | F2, canales externos F6 |
| D10. Validación y auditoría | RF-51/RF-52, RNF-03/04. Quién valida, qué campos, edición de información validada, alcance de TI sobre detalle, retención/borrado/archivo y exportación. | Gerencia + TI + Control Documentario | F0/F1 y antes de F3 |

| Riesgo principal | Impacto | Mitigación propuesta |
| --- | --- | --- |
| Tratar el prototipo generado por IA como requisitos aprobados | Reproducir reglas inconsistentes, permisos inseguros o datos incorrectos. | Usar v0.5 y decisiones firmadas como línea base. Escribir casos UAT y ejemplos de reglas, verificar contra documentos originales. Revisar código nuevo antes de integrar. |
| Hacer coincidir a la fuerza tarea, entregable, fase y revisión | Métricas incorrectas y cierres internos interpretados como aprobaciones externas. | Entidades/estados distintos, vínculo explícito, métricas separadas y reglas de cierre validadas. |
| Alterar seguridad existente al añadir roles | Exposición de proyectos, documentos, auditoría o compras. | Matriz de permisos en servidor, pruebas negativas para endpoints y exportaciones, revocación y migración de roles controladas. |
| Migrar Excel históricos con ambigüedad | Fechas invertidas, duplicados, clasificaciones inexistentes y cambios irreversibles. | Previsualización, conservación del origen, confirmación humana, lotes idempotentes, invalidaciones explícitas y conciliación antes de aplicar. |
| Volumen y formatos de ingeniería | Cargas fallidas, proliferación de copias y exposición de datos de clientes. | Storage persistente privado, límites configurados extremo a extremo, política de archivos, backups de objetos y DB, restauración de revisión específica. |
| Doble reserva/recepción/alerta en réplicas | Operaciones duplicadas o inconsistencia de inventario. | Restricciones transaccionales y deduplicación en PostgreSQL, pruebas de concurrencia, worker con reclamación segura de entregas, idempotencia y seguimiento de estados. |
| Convertir compras en un ERP paralelo | Solapamiento con SAP y diferencias de aprobación. | Limitar el flujo a seguimiento por proyecto, referencias de OC y recepción. Integración/autoridad de datos por decidir con Gerencia y Contabilidad. |
| Mezclar datos reales de la empresa con proyectos ajenos | Divulgación y pérdida de control de datos. | Instalación y cuentas empresariales aisladas, datasets sintéticos/anonimizados en QA, aprobación de retención y alojamiento. Excluir contraseñas/exportes no autorizados del repositorio. |

## 8. Escenarios UAT y aceptación de entregas

| Caso | Escenario de negocio | Evidencia exigida |
| --- | --- | --- |
| UAT-01 | Jefe crea un proyecto con cliente, fase y equipo. TI crea una cuenta ordinaria. Jefe asigna y luego retira a un colaborador. | Matriz de permisos, historial, acceso denegado a recursos previos, autoría histórica conservada. |
| UAT-02 | Cambiar fecha de entrega con motivo y adenda, crear tarea posterior con usuario ordinario y luego con jefe autorizado. | Rechazo sin motivo/permiso, fecha anterior/nueva, avisos y revisión de vencimientos. |
| UAT-03 | Registrar tres correos recibidos por partes, adjuntar archivo de 50 MB, asignar responsable, levantar observación del correo, marcar respondido. | Orden cronológico, autor/plazo, descarga autorizada, alerta única y panel actualizado. |
| UAT-04 | Importar plantilla con código duplicado, responsable desconocido, estado vacío y fecha ambigua. Confirmar solo datos validados y repetir importación. | Previsualización, reportes por fila, cero duplicados, conservación del origen y registros reconciliados. |
| UAT-05 | Emitir lote de dos entregables con correlativo único, recibir acuse, registrar DPC de uno y aprobación del otro, levantar observación y volver a emitir el primero. | Revisiones y archivos previos intactos, correspondencia exacta entre transmittal/revisión, acuse diferenciado, avance esperado y trazabilidad. |
| UAT-06 | Cambiar estado de documento y calcular ejemplo de avance ponderado. Incluir sin estado, no aplica y etapa vacía con reglas aprobadas. | Conteos y cálculo reproducibles, reconciliados con Excel de referencia y sin doble conteo. |
| UAT-07 | Dos miembros reservan el mismo equipo en periodos que se cruzan. Logística entrega, registra avería y devuelve. | Solo una reserva válida, bloqueo de equipo no apto, movimientos históricos y aviso de falla solo a proyectos afectados. |
| UAT-08 | Crear compra, intentar transición sin campos/permisos, cotizar, registrar OC, transportar y recibir. Dar de alta el equipo una sola vez. | Rechazos y auditoría, moneda/monto/fechas válidos, recordatorios y vínculo único de recepción. |
| UAT-09 | Abrir búsqueda, exportaciones y auditoría desde miembros, jefes y TI de diferentes proyectos. | Ningún acceso no autorizado, filtros correctos, historial inalterado y ausencia de secretos/datos de otro proyecto. |
| UAT-10 | Ejecutar dos réplicas, provocar reintentos, reiniciar worker y restaurar backup DB+archivos en entorno aislado. | Sin duplicados de envío/reserva/avisos, integridad referencial, descarga de versiones restauradas, métricas de recuperación y evidencias documentadas. |
| UAT-11 | Importar correo por buzón empresarial con código único y otro ambiguo, luego repetir la sincronización. | El primero se sugiere al proyecto autorizado, el segundo pasa a por clasificar, no hay duplicación y el usuario confirma. Solo al liberar F6. |

## 9. Estrategia de migración y entrega

- Si HELP-PROYECT ha sido únicamente una demostración, partir de la aplicación Nakama estable y cargar Excel autorizados, además de catálogos nuevos. Si existen datos productivos que recuperar, inventariar origen y propietarios, exportar una copia SQLite y archivos autorizados, crear tablas de correspondencia de IDs, mapear roles, códigos, fechas y clasificaciones y ejecutar en un sandbox con conciliación de cantidades y archivos. Las cuentas se crean o vinculan bajo la política de Identity de Nakama y se usan credenciales individuales nuevas.
- Usar migraciones aditivas, fixtures sintéticos, ramas de trabajo y releases graduales. Verificar backups/restores, CI, permisos y compatibilidad con datos existentes antes de activar un nuevo módulo. Mantener el RC actual disponible durante F0 y desarrollo inicial.
- Cada fase produce un backlog refinado por RF, modelo de datos, API/UI, pruebas, migración, configuración y aceptación del área. El equipo de negocio valida funcionalidad y reglas. TI valida seguridad, operación, capacidad y despliegue. La CI y pruebas automatizadas verifican comportamiento técnico y la aprobación empresarial requiere UAT.

## 10. Referencias internas para iniciar el backlog técnico

- `src/backend/Nakama.Api/Modules/Identity/Domain/UserRole.cs`, `Modules/Projects/Features/ProjectAccess.cs`, `Modules/Projects/Features/RemoveProjectMember.cs` y `Modules/Tasks/Features/TaskAccess.cs`: roles actuales, alcance y restricciones de retiro.
- `src/backend/Nakama.Api/Modules/Projects/Domain/Project.cs`, `Stage.cs` y `src/backend/Nakama.Api/Modules/Tasks/Domain/WorkTask.cs`: entidades y transiciones existentes.
- `src/backend/Nakama.Api/Modules/Activity/`, `Modules/Notifications/` y `Modules/Tasks/Infrastructure/AttachmentStorage.cs`: capacidades transversales compartibles.
- `src/backend/Nakama.Api/Modules/Dashboard/Features/DashboardEndpoints.cs` y `Modules/Reporting/ReportingModuleExtensions.cs`: métricas actuales y punto de extensión de informes.
- `src/frontend/src/modules/projects/`, `tasks/`, `work/`, `notifications/` y `dashboard/`: pantallas, componentes y patrones Vue a extender.
- `docs/architecture/decisions/001-modular-monolith.md`, `003-vertical-slices.md`, `011-activity-log.md`, `012-authentication-authorization.md`, `013-task-collaboration.md` y `014-notifications.md`: decisiones vigentes.
- `docs/operations/deployment.md`, `container-deployment.md`, `backup-restore.md`, `pilot-smoke-test.md` y `docs/releases/mvp-rc1.md`: requisitos operativos y estado del candidato actual.

La primera prioridad es validar F0 y cerrar el diseño de F1. A continuación F2 y F3 permiten comprobar internamente el recorrido documental. El primer piloto integral incorpora almacén, compras e informes básicos con las áreas responsables, conservando el mismo modelo de proyecto, usuario, permisos y auditoría. Consulte [F0 — validación y preparación](f0-validacion-diseno.md) y [flujos y wireframes](f0-flujos-wireframes.md).
