# Smoke test del piloto interno

Ejecute este checklist después del despliegue, migraciones y backup verificado. Use cuentas de prueba del piloto y un archivo permitido pequeño. Registre `traceId` si aparece un error.

## Flujo funcional

### Admin

1. Inicie sesión. ✔️
2. Abra Dashboard y confirme que carga. ✔️
3. Cree un proyecto.  "eh, si le doy aca creo un proyecto? (sigue en el dashboard y le da a uno de estado por proyecto)" (despues de explicarle va a Proyectos desde el menu izquierdo pero crearlo fue facil) ✔️
4. Cree etapas. "etapas? donde esta eso, Ahhhh en tablero de tareas? oh si, alli dice Etapa" ✔️
5. Agregue un Collaborator al proyecto. ✔️
6. Cree una tarea. ✔️
7. Asigne la tarea al Collaborator. "jaja, casi no lo veo, le di bien cierto? Responsables Diego Ramos, pero eso no le da administrador de la tarea?" ✔️ (luego le dio a Iniciar)
8. Confirme que el Collaborator recibe la notificación. ✔️

### Collaborator

9. Inicie sesión. ✔️
10. Abra **Mi trabajo** y encuentre la tarea asignada. "01 y 05 que es?, aaah las fechas" ✔️
11. Abra el detalle de la tarea. ✔️
12. Iníciela. ("ah, ya se inicio? yo creí que iba a cambiar toda la pantalla o asi jaja") ✔️
13. Cree una subtarea. "le di click y ya? ya se creo la subtarea. para q es, donde la veo, como lo modifico"✔️
14. Cree un comentario. "se veo un poco feo" ✔️
15. Cargue un adjunto permitido. ✔️
16. Reporte un blocker. "eso esta bien.... aunque.... uhm.... siento que le falta algo" ✔️
17. Resuelva el blocker. "ah, asi noma? jaja. lo de dependencia eso si no debería ns, elejir algo en vez de escribir o si esta bien, ns, tu eres el ingeniero" ✔️
18. Envíe la tarea a revisión. "y eso que hace? xq sigo en la misma pestaña"✔️

### Admin y cierre

19. Confirme la notificación de revisión. ✔️✔️
20. Solicite cambios. ✔️
21. Confirme que el Collaborator recibe esa notificación. ✔️ "como sé que ha cambiado, debería salir ns, como remarcado los cambios que no he hecho yo y han hecho otros, si son varios, con sus caritas o fotos de perfil y color, con una animacion si puedes de lo q cambia"
22. Como Collaborator, reenvíe la tarea a revisión.  ✔️
23. Como Admin, complete la tarea. ✔️
24. Verifique ActivityLog. ✔️"es lo de Actividad supongo"
25. Confirme que Dashboard se actualizó. ✔️
26. Marque y desmarque estado leído/no leído de notificaciones según el flujo disponible. ✔️
27. Descargue el adjunto autenticado. ✔️
28. Compruebe `GET /health/live` y `GET /health/ready`. (esto yo lo hago ✔️)
29. Compruebe las restricciones de permisos indicadas abajo. (✔️)

## Gestión de proyectos F1

Use sesiones separadas de Ana y Diego con las cuentas sintéticas del piloto. Cree un proyecto exclusivo para este recorrido.

| Bloque | Pasos y resultado esperado |
| --- | --- |
| Jefatura y Equipo | Como Ana, abra **Proyectos → Nuevo proyecto**. Compruebe que puede elegirse a sí misma y designe a otra persona activa. La portada muestra la jefatura elegida. Desde **Equipo**, agregue a Diego. Transfiera la jefatura a Diego con un motivo y verifique en **Historial** la autora, la jefatura anterior, el reemplazo y el motivo. |
| Tarea con revisión y evidencia | Cree una etapa y una tarea asignada a Diego. Compruebe que **Requiere revisión o evidencia** aparece marcada y elija **Revisión y evidencia adjunta**. Como Diego, entre desde **Mis proyectos → Tablero de tareas**, inicie la tarea y confirme que falta un archivo. Adjunte un archivo permitido y envíe a revisión. Como Ana, solicite cambios. Como Diego, reenvíe. Como Ana, complete la tarea. |
| Cierre directo | Cree otra tarea y desmarque **Requiere revisión o evidencia**. Iníciela y complétela como Ana. Con una cuenta de colaborador asignado, compruebe que la API de completar devuelve `403`. |
| Retiro y cierre | Antes de resolver la tarea de Diego, asígnelo también a una etapa. En **Equipo**, intente retirarlo y compruebe que aparecen enlaces a la tarea y la etapa. Intente completar el proyecto con la tarea abierta. Resuelva las obligaciones, retire a Diego seleccionando un reemplazo si sigue como jefe y complete el proyecto. |
| Revocación | Antes del retiro, abra en la sesión de Diego la notificación de asignación y descargue el adjunto. Tras el retiro, compruebe que el proyecto desaparece de **Mis proyectos** y que las notificaciones del proyecto dejan de mostrarse. Las direcciones guardadas del proyecto, la tarea y la descarga devuelven `403`. |

Compruebe por separado en las pruebas PostgreSQL que dos transferencias con la misma versión dejan una sola jefatura y una sola entrada de transferencia. El intento rechazado recibe `409` y la interfaz pide abrir de nuevo el diálogo con los datos actualizados.

Queda por definir qué roles futuros podrán transferir, aprobar tareas y autorizar excepciones, así como la consulta de proyectos archivados y las obligaciones de módulos como Compras y Almacén. En F1, administración aplica las reglas de cierre a las tareas del proyecto. La evidencia se cumple con un adjunto en la tarea y las instrucciones indican qué archivo se espera.

## Reprueba de usabilidad con colaboradores

| Situación que se plantea a la persona | Qué comprobar |
| --- | --- |
| «¿De qué área es esta persona del proyecto?» | Encuentra el área junto al nombre en **Equipo** y distingue el área del rol en el proyecto. Si falta el dato, identifica **Sin asignar**. |
| «Te devolvieron una tarea. Encuéntrala y dime qué debes corregir». | Distingue **Pendiente** de **Cambios solicitados** en **Mi trabajo** y encuentra la instrucción de corrección al abrir la tarea. |
| «Llegó este correo con un PDF. Deja constancia en el proyecto y dime quién debe responder». | Encuentra **Registro de correos** sin indicaciones. Con permiso, identifica **Registrar correo recibido**. En otro proyecto con acceso de consulta, sabe a quién pedir el permiso. Si ya contestó desde su buzón de trabajo, localiza **Registrar respuesta** en el detalle del correo. |

Verificación técnica local de estos ajustes. Pasaron 187 pruebas de backend con PostgreSQL 17 en Docker sobre WSL y 85 de frontend, sin omisiones. Se verificaron en Edge los accesos de consulta y registro, las áreas y la corrección pendiente con Diego. Queda repetir las situaciones con una persona del piloto sin guiarla por la interfaz.

## Smoke test de seguridad

Con una cuenta de prueba, confirme en Production que el login crea la cookie `nakama.access-token` con `HttpOnly`, `Secure` y `SameSite=None`, y que el cuerpo de la respuesta no contiene un access token. Use la SPA para crear el proyecto de prueba y confirme que la mutación normal funciona; una repetición autenticada sin `X-Nakama-Csrf` debe devolver `403`.

Con un Admin temporal, inicie sesión, cámbiele el rol a Collaborator desde otra sesión Admin y confirme que la sesión anterior recibe `403` al abrir `/api/admin/dashboard`. No reutilice una cuenta de administración real para esta prueba.

Con un Collaborator autenticado, confirme que recibe `403` al intentar:

- Abrir `/api/admin/dashboard`.
- Crear un proyecto.
- Ejecutar gestión estructural de proyecto, etapas o miembros.

Con un usuario que no pertenece al proyecto, confirme el rechazo al intentar:

- Abrir una tarea del proyecto.
- Listar, crear o editar comentarios de esa tarea.
- Listar, cargar, descargar o borrar adjuntos de esa tarea.

No use estos intentos para modificar datos reales del piloto. Haga el smoke test sobre el proyecto de prueba creado en este procedimiento y archive o elimine sus datos conforme a la política operativa.

## Resultado

El piloto queda aprobado sólo si el flujo funcional, descarga de adjuntos, health check y rechazos de permisos se completan. Si hay un fallo, conserve hora, usuario, URL, `traceId` y logs relacionados antes de reintentar.
