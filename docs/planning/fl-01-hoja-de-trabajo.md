# FL-01 · Crear proyecto y asignar equipo

Hoja de decisión para F1. Las recomendaciones son propuestas para validar con Gerencia, TI y jefes de proyecto. [Borrador en Figma](https://www.figma.com/design/e2F5gMtrdFr48w4RojxRIh/Nakama-%C2%B7-flujos-y-capturas-F0?node-id=50-458) · [Flujo y wireframes F0](f0-flujos-wireframes.md#4-flujos-de-negocio-para-diagramar)

## Decisiones de autoridad

| Decisión | Opciones | Recomendación para el piloto |
| --- | --- | --- |
| ¿Quién crea el proyecto? | A. Solo Gerencia. B. Gerencia y personas con autorización explícita para crear. C. Cualquier encargado de área por su cargo. | **B.** Gerencia puede crear y delegar esta acción con alcance explícito. Así la operación no depende de una sola persona. El área por sí sola no habilita la creación ni la lectura de proyectos. TI administra cuentas y solo crea proyectos si recibe esa autorización de negocio. |
| ¿Quién nombra al primer jefe? | A. El creador queda como jefe automáticamente. B. La persona que crea el proyecto selecciona un jefe al guardar. C. Gerencia confirma en un paso separado. | **B.** La autorización de creación incluye designar al primer jefe dentro del alcance concedido. Seleccionar una cuenta activa, incluso la propia si corresponde. Guardar el proyecto y la jefatura en la misma operación y registrar quién la designó. La transferencia posterior pertenece a FL-02 y exige un reemplazo activo. |
| ¿Quién asigna miembros? | A. Solo Gerencia. B. El jefe de ese proyecto, con respaldo de Gerencia. C. Cualquier miembro o encargado del área. | **B.** El jefe agrega miembros a su proyecto y Gerencia puede hacerlo dentro de su alcance. El acceso nace de la membresía explícita. La delegación a terceros se incorpora cuando se aprueben sus límites. El selector debe ofrecer personas activas elegibles y el servidor debe rechazar duplicados y asignaciones fuera de alcance. |

La autoridad crea el proyecto y elige al jefe. Al guardar, quien tenga acceso puede abrir la portada. Si la persona que lo creó solo tiene permiso de alta, ve una confirmación con el código y el jefe designado. El jefe entra a **Equipo** y asigna un miembro. Nakama registra la membresía y su evento de historial, y notifica al miembro. El proyecto aparece en **Mis proyectos** y el aviso abre la portada autorizada. Si falla la creación o asignación, mostrar el motivo en el mismo paso y permitir corregirlo. La notificación de alta es parte de la propuesta de FL-01.

## Menú y portada para FL-01

| Perfil | Menú izquierdo | Portada y Equipo |
| --- | --- | --- |
| Gerencia | Inicio o Resumen, Proyectos, Mi trabajo y avisos. En cabecera, **Vista usuario / Vista admin**. | Ve todos los proyectos según el alcance global acordado. Ve estado, fechas, jefatura y accesos a Tablero de tareas, Equipo e Historial. Puede gestionar Equipo con permiso. **Nuevo proyecto** aparece en la lista de Proyectos. |
| Encargado de área con autorización de creación | Proyectos, Mi trabajo y avisos. | Ve **Nuevo proyecto** en la lista si tiene permiso. Una vez creado, su acceso al proyecto depende del alcance otorgado. Solo gestiona Equipo si además es jefe o tiene autorización explícita. |
| Jefe de proyecto | Proyectos, Mi trabajo y avisos. **Nuevo proyecto** aparece solo con autorización de creación. | En sus proyectos ve la jefatura, el estado, las fechas y los accesos del proyecto. En Equipo tiene **Asignar persona**. |
| Miembro | Mi trabajo, Mis proyectos y avisos. | Tras la asignación puede abrir la portada de ese proyecto. Ve estado, fechas, jefatura y los accesos habilitados. Equipo se consulta sin acciones de gestión. |
| TI | Usuarios, administración y avisos. En cabecera, **Vista usuario / Vista admin**. | Da de alta o recupera cuentas. El acceso al contenido del proyecto y las acciones de negocio dependen de permisos explícitos. |

En la portada, dar prioridad a **Tablero de tareas** y **Equipo**, con **Historial** como acceso secundario. Usar los mismos nombres de acceso en la portada y en la navegación del proyecto. El menú refleja los permisos y la API los verifica. El selector de vista cambia la presentación. Control Documentario, Logística y Contabilidad conservan las vistas que correspondan a su membresía y permisos de módulo en sus propios flujos.

## Qué implementar hoy

**Primer cambio recomendado: una portada funcional con datos y permisos actuales.** Hoy la API permite crear y agregar miembros con `Admin`. Al crear, el administrador que ejecuta la acción se guarda como `Owner`. Al agregar una persona, la API ya registra la membresía y el evento. El código puede entregar la navegación nueva sin cambiar aún quién tiene autoridad.

1. En [`ProjectBoardView.vue`](../../src/frontend/src/modules/projects/ProjectBoardView.vue), añadir la vista **Resumen** bajo `?tab=summary`. Extraer su contenido a `ProjectOverview.vue` si ayuda a mantener el tablero legible. Mostrar nombre, estado, descripción, fechas y responsable cuando el equipo ya lo informe. Enlazar **Tablero de tareas**, **Equipo** e **Historial** con la navegación existente.
2. En [`ProjectsView.vue`](../../src/frontend/src/modules/projects/ProjectsView.vue), abrir `/projects/:projectId?tab=summary` desde la tarjeta y al terminar **Nuevo proyecto**. En ese primer cambio, la URL directa sin pestaña sigue siendo el tablero y las URL actuales de Equipo, Configurar etapas e Historial siguen abriendo sus vistas.
3. En Equipo, reutilizar el formulario actual para Ana y la vista de consulta de Diego. Los permisos por ámbito, el selector de jefe al crear y los componentes del menú por perfil se implementan después de ratificar la matriz. La alerta de asignación, el código empresarial y el alias se trabajan como historias separadas.

**Criterios de aceptación para el primer cambio**

- Ana crea un proyecto o abre uno existente desde la lista y aterriza en Resumen. Puede abrir Tablero, Equipo e Historial. En Equipo mantiene la acción de agregar miembros con los permisos actuales.
- Diego abre desde **Mis proyectos** un proyecto donde ya es miembro. Llega a Resumen y puede consultar Equipo. La API sigue rechazando la consulta de proyectos fuera de su alcance y las mutaciones que su rol no permite.
- Un enlace existente al tablero o a una pestaña conserva su destino. Recargar `?tab=summary` conserva la portada. Los datos que no estén disponibles se muestran como tales.

Referencias del comportamiento actual: [crear proyecto](../../src/backend/Nakama.Api/Modules/Projects/Features/CreateProject.cs), [agregar miembro](../../src/backend/Nakama.Api/Modules/Projects/Features/AddProjectMember.cs) y [decisiones F0](f0-validacion-diseno.md#4-registro-de-decisiones-y-agenda-de-talleres).
