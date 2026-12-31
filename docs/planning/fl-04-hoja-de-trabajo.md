# FL-04 · Registrar correo y observaciones del cliente

Hoja de decisión para el primer recorrido de correspondencia en F2. El usuario aprobó las opciones recomendadas y confirmó **UTC−05:00** como zona horaria de negocio. La propuesta usa las vistas W-04 y W-07 y recoge D05a y D10c. [Flujo y wireframes](f0-flujos-wireframes.md#4-flujos-de-negocio-para-diagramar) · [Requisitos de correspondencia](plan-integracion-nakama.md) · [Decisiones F0](f0-validacion-diseno.md#4-registro-de-decisiones-y-agenda-de-talleres)

## 1. Quién registra, asigna y valida

| Decisión | Opciones | Recomendación para el piloto |
| --- | --- | --- |
| **01 · Registrar** | A. Solo Control Documentario. B. Miembros con autorización para registrar en su proyecto. C. Cualquier miembro del proyecto. | **B.** Permite registrar el correo desde el equipo que lo recibe y conserva el control por proyecto. Abrir **Registrar correo** desde la portada del proyecto y guardar automáticamente quién lo registró. El área se usa para clasificar el registro. La API verifica el permiso por separado. |
| **02 · Asignar y reasignar** | A. Solo el jefe asigna y reasigna. B. Jefatura por defecto, con reasignación posterior por jefatura o delegado autorizado. C. El registrador asigna y cualquier responsable puede pasar el correo a otro miembro. | **B.** Al guardar, proponer a la jefatura activa y mostrar el nombre antes de confirmar. Quien tiene permiso de reasignación puede elegir otra persona activa del proyecto, con motivo. Guardar responsable anterior, nuevo, autor y fecha. Si el proyecto carece de una jefatura activa, pedir a alguien autorizado que designe un responsable elegible para el correo. |
| **03 · Validar** | A. Valida el jefe de proyecto. B. Valida una persona de Control Documentario designada para el proyecto, con sustituto explícito. C. Valida cualquier administrador de Nakama. | **B.** Aplica el acuerdo D10c. Configurar por proyecto si **Correo** y **Observación** requieren validación, de manera independiente. Cuando se exija, mostrar **Por validar** y registrar quién confirmó y cuándo. Si falta un validador elegible, mostrar qué designación está pendiente. |
| **04 · Separar funciones** | A. El registrador puede validar su propio registro si también tiene permiso. B. Otra persona autorizada valida. | **B.** Mantiene una segunda revisión cuando se activa el control. En equipos pequeños, acordar quién actúa de sustituto. Una solicitud de corrección del validador debe incluir la indicación y conservar el historial de intentos. |

Al reasignar, conservar el plazo vigente y avisar al nuevo responsable. Si se cambia también la fecha, conservar ambos cambios en el historial. La nueva asignación y los avisos deben seguir el acceso al proyecto y la pertenencia vigentes.

En el código actual existen los roles globales **Administrador** y **Colaborador**, además de la membresía y la jefatura del proyecto. La delegación para correspondencia y la designación de personas validadoras necesitan permisos explícitos por proyecto para implementar las opciones recomendadas.

## 2. Qué datos pedir

| Decisión | Opciones | Recomendación para el piloto |
| --- | --- | --- |
| **05 · Alta del correo** | A. Solo remitente, asunto y recepción. B. Datos de trazabilidad con campos condicionales. C. Ficha completa con todos los destinatarios, copia, canal, código externo y archivo original. | **B.** Pedir fecha y hora de recepción, remitente, asunto, resumen breve y área relacionada. El proyecto viene de la pantalla actual, el responsable queda visible antes de guardar y Nakama registra autor, fecha de alta y origen **Manual**. Si se conoce, permitir correo del remitente, referencia externa o código del asunto. Pedir plazo solo si requiere respuesta. |
| **06 · Adjuntos** | A. Opcionales según el correo. B. Siempre exigir un archivo original. C. Exigir archivo solo para los tipos de correo que el negocio defina. | **A.** Permitir guardar un correo sin adjuntos y adjuntar los que aporten evidencia. Antes de habilitar en el piloto el objetivo de 50 MB por archivo, validar con TI tipos aceptados, carga parcial, límites del despliegue y descarga autorizada. Mostrar el resultado por archivo. |
| **07 · Observaciones** | A. Texto dentro del resumen del correo. B. Registro propio vinculado al correo y, cuando aplique, al adjunto. C. Crear siempre una tarea por observación. | **B.** Una observación tiene descripción, responsable activo, plazo y estado propios. Registrar si nace del texto o de un archivo y conservar el enlace al origen. Proponer el responsable del correo y permitir cambiarlo con autorización. Vincular una tarea cuando haya trabajo que gestionar. |

Sugerencia para W-04a. Mostrar primero recepción, remitente y asunto. A continuación, resumen, área y responsable. Mostrar plazo al marcar **Requiere respuesta**. Dejar adjuntos y observaciones como acciones visibles al final. La lista W-04 muestra recepción, asunto, responsable y estado, con orden estable por llegada. El panel W-07b abre el mismo registro de observación y su origen autorizado.

## 3. Plazo, recordatorios y respuesta

| Decisión | Opciones | Recomendación para el piloto |
| --- | --- | --- |
| **08 · Fijar el plazo** | A. Fecha explícita por correo. B. Valor sugerido por proyecto que se puede corregir. C. Cálculo obligatorio por días hábiles y calendario. | **A.** Al marcar **Requiere respuesta**, elegir una fecha explícita. Si el cliente indicó una hora, permitir guardarla. Sin hora, el plazo abarca todo el día elegido en UTC−05:00 y el correo pasa a **Vencido** al comenzar el día siguiente si sigue pendiente. Para cambios posteriores, pedir motivo y registrar fecha anterior, nueva y autor. |
| **09 · Recordar y posponer** | A. Avisar al vencer. B. Un aviso previo y uno de vencimiento. C. Varios avisos por prioridad o área. | **B.** Proponer como punto de partida un aviso el día anterior y otro al vencer, pendiente de confirmar con el equipo. Enviar al responsable vigente y avisar a la jefatura al vencer. **Posponer recordatorio** cambia la próxima alerta personal y conserva el plazo. Reasignar, cambiar el plazo o registrar la respuesta invalida los recordatorios anteriores que sigan programados. |
| **10 · Registrar respuesta** | A. Casilla «Respondido». B. Registrar una respuesta enviada fuera de Nakama, con fecha, resumen y evidencia opcional. C. Enviar la respuesta desde Nakama. | **B.** El responsable o una persona autorizada registra destinatario, fecha y hora de envío y resumen. Nakama guarda también quién y cuándo registró la respuesta. Permitir un adjunto o referencia como evidencia. Un acuse solo confirma recepción y queda como registro separado cuando aplique. |
| **11 · Responder antes de validar** | A. Exigir validación antes de registrar la respuesta. B. Permitir registrar la respuesta y mantener la validación pendiente. | **B.** Dado que el envío ocurre fuera de Nakama, registrar el hecho conserva la trazabilidad. Si el correo requiere validación, seguirá **Por validar** hasta confirmación. Si una política exige aprobación previa al envío, acordar esa regla con Control Documentario antes de habilitarla. |

La pantalla puede mostrar **Sin respuesta requerida**, **Pendiente de respuesta** o **Respondido**. Mostrar **Vencido** cuando el plazo haya pasado y siga pendiente. La validación formal usa sus propias etiquetas, por ejemplo **Por validar** y **Validado**. Si se rectifica un dato ya validado, la propuesta es volver a **Por validar** y guardar el motivo junto al valor anterior.

El plazo debe ser igual o posterior a la recepción. Un correo histórico puede registrarse con un plazo ya vencido para conservar el dato real. La fecha del envío de la respuesta y la fecha en que se registró en Nakama se conservan por separado.

## 4. Recorrido y prueba de aceptación

1. Desde **Proyectos → Portada → Correos → Registrar correo**, una persona autorizada carga un correo de ejemplo con un adjunto. Comprueba quién quedó responsable y abre la observación desde ese mismo correo.
2. La jefatura reasigna el correo a un miembro activo. En el historial se entiende a quién pasó y por qué. La notificación abre el correo correcto. Una persona ajena al proyecto tampoco puede abrir el adjunto ni la observación desde una URL guardada.
3. En un correo que requiere respuesta, el responsable ve el plazo, pospone un aviso y luego registra el envío. El plazo original sigue visible hasta que se cambia expresamente. Los avisos pendientes de esa respuesta quedan invalidados al registrar el envío.
4. En un proyecto que exige control, una persona de Control Documentario valida el correo. La observación se valida por separado si su regla está activa. Si se registra una respuesta antes, se pueden ver **Respondido** y **Por validar** al mismo tiempo.

Para la validación con usuarios, usar un correo real anonimizado con adjunto, una observación y un compromiso de respuesta. Pedir a una persona que encuentre quién debe responder, cuándo y dónde se registró la respuesta, sin indicarle la pestaña.

## 5. Decisiones aprobadas y orden de entrega

- **Recorrido aprobado.** `01B · 02B · 03B · 04B · 05B · 06A · 07B · 08A · 09B · 10B · 11B`. Fechas de negocio en UTC−05:00, independientemente de la zona del navegador o del servidor.
- **Datos para el piloto.** Un correo anonimizado con adjunto y observación. Identificar al validador y sustituto reales antes de probar validación. Acordar la hora del aviso previo antes de probar recordatorios. Estos dos datos pueden resolverse en sus respectivos incrementos.
- **Primera entrega propuesta:** alta manual, lista y detalle de correo, adjuntos, asignación, observación vinculada, plazo y respuesta registrada. La validación y los recordatorios se prueban como incrementos del mismo flujo. La conexión automática al buzón queda en F6 según RF-11.

La entrega local se abre desde **Portada → Correos**. **Permisos de correos** permite a jefatura y administración autorizar registro y reasignación por separado. La portada también enlaza a **Observaciones**, desde donde se puede abrir el correo y su observación de origen. Los archivos se cargan por separado y se descargan con el permiso vigente del proyecto.

Para el piloto local se aplica el tope vigente de adjuntos (10 MB por defecto). La ampliación a 50 MB queda sujeta a la comprobación con TI descrita en la decisión 06. La notificación de asignación aparece en la bandeja de Nakama y abre el correo. Falta la prueba con el correo anonimizado del equipo y la confirmación de horarios y responsables de validación para los incrementos siguientes.

**Validación documentaria.** En **Correos → Validación documentaria**, jefatura o administración puede activar la regla de Correo y Observación por separado, y designar a un titular y un sustituto del área de Control Documentario. La regla también se aplica a los registros existentes. Se conservan las revisiones previas y los intentos de corrección. Registrar una respuesta conserva el estado de validación.

**Avisos.** El piloto programa el aviso previo a las **09:00 UTC−05:00** del día anterior, y el de vencimiento al cumplirse el plazo. El responsable puede posponer su aviso en el detalle del correo. La jefatura conserva su aviso de vencimiento. El horario del aviso previo es provisional hasta confirmarlo con el equipo.

## 6. Ajustes de usabilidad y accesos de la portada

| Pantalla | Observación | Propuesta y momento |
| --- | --- | --- |
| **Mi trabajo** | El recuento `01` queda en un extremo y el estado **En progreso** en el otro. Los contadores superiores muestran tres grupos y el total puede incluir otros estados. | Antes de la siguiente ronda de prueba, poner cantidad y estado juntos, por ejemplo **En progreso · 1**. Mostrar qué se contó en el resumen y usar el mismo alcance para encabezados según los filtros y las páginas cargadas. |
| **Portada W-02** | La portada ya ofrece Tablero, Equipo e Historial. El «6» de la captura se interpreta provisionalmente como los seis accesos de trabajo propuestos para W-02. | **Tareas y Equipo** ya existen. Con FL-04 añadir **Correos** y sumar **Observaciones** cuando esté lista su vista por proyecto. Añadir **Documentos** en F3 y **Compras** en F5. Mantener **Historial** como acceso secundario. Mostrar cada acceso según la funcionalidad disponible y el permiso. |
| **Detalle de tarea** | Una tarjeta de Subtareas casi vacía ocupa la altura de la tarjeta contigua de Bloqueos. | En la misma ronda de usabilidad, usar altura natural en la tarjeta y mostrar un estado compacto, por ejemplo **Sin subtareas** y **Añadir subtarea**. Probar escritorio y una pantalla estrecha con 0, 1 y varias subtareas. |

## 7. Referencia del proyecto de la compañera

La revisión local fue de código y documentación. En el proyecto Flask, la bandeja de correos ofrece filtros por área, estado, remitente y vencimiento. El modelo guarda recepción, asunto, cuerpo, área, proyecto y fecha límite; la actualización usa estados generales como **Atendido**. Para Nakama sirve como referencia de campos y filtros. FL-04 añade un responsable explícito, una respuesta con datos propios y una validación independiente, según las decisiones aprobadas.

En el proyecto Flask, las tareas aparecen como una lista del proyecto con área, responsable, vencimiento y la acción de completar. En los archivos de tareas y en los requisitos revisados, el término **checklist** describe las tareas del proyecto agrupadas por área (RF-16). Las **subtareas** de Nakama son los pasos de una tarea concreta. La mejora visual de su tarjeta corresponde a F1. El checklist por área y su avance se tratan aparte como RF-16.
