# Marketplace TerraNova - Fase 4 (procedimiento de verificacion)
Rama: main (local). Entrega: commits por unidad, sin coautor. Tests: dotnet build + tests/api_fase4.py contra la API real + regresion api_fase2/api_fase3 + ng build + tests/panel_e2e.mjs.

## Specs
- S1 "como es posible que la verificacion solo sea verificar observar, deberia tener un procedimiento cada uno". La verificacion de cada anunciante es un procedimiento de pasos con evidencia; la API NO permite aprobar la cuenta si falta un paso obligatorio.
- S2 Pasos (definidos en el servidor, en este orden):
  1. IDENTIDAD (automatico, obligatorio): documentos de cuenta CiAnverso y CiReverso, ambos Aprobados.
  2. CONTACTO (manual, obligatorio): el admin confirma por llamada/WhatsApp al telefono registrado; nota obligatoria si Observado.
  3. NIT (manual; obligatorio solo si el anunciante informo NIT; si no -> NoAplica): padron del SIN, NIT activo y a su nombre.
  4. TITULARIDAD (automatico, obligatorio): al menos una propiedad con FolioReal Aprobado.
  Estados de paso: Pendiente | Cumplido | Observado | NoAplica. Automaticos: Cumplido si se cumple la condicion; Observado si el/los documentos relevantes estan Rechazados y ninguno aprobado; si no Pendiente.
- S3 Checklist por tipo de documento: aprobar un documento exige confirmar TODOS los items de su tipo; se guardan los items confirmados y quien reviso.
- S4 Documentos de cuenta (identidad): el anunciante sube CiAnverso/CiReverso (privados, marca de agua, mismas reglas que fase 3). Subir uno nuevo del mismo tipo reemplaza al anterior si no estaba Aprobado.
- S5 Historial de auditoria por anunciante: cada accion (paso, documento revisado, observar, aprobar, suspender, reactivar, retirar aviso) queda con fecha, usuario y detalle.
- S6 El anunciante ve en su panel el estado de cada paso y que le falta (nota visible solo si el paso esta Observado).

## Contrato de la API (lo implementa T1, lo consume T2)
`ResponseAPI<T>` = `{ esCorrecto, valor, mensaje }`, JSON camelCase.

Tipos nuevos:
- PasoVerificacionDTO `{ codigo: "IDENTIDAD"|"CONTACTO"|"NIT"|"TITULARIDAD", titulo, descripcion, automatico: boolean, obligatorio: boolean, estado: "Pendiente"|"Cumplido"|"Observado"|"NoAplica", nota?, revisadoPor?, fecha? }`
- EventoVerificacionDTO `{ fecha, usuario, accion, detalle? }`
- ChecklistItemDTO `{ codigo, texto }`
- ProcedimientoVerificacionDTO `{ idTrabajador, nombreCompleto, ci, nit?, telefono, email, verificado, activo, observacionVerificacion?, pasos: PasoVerificacionDTO[], puedeAprobar: boolean, faltantes: string[], documentosCuenta: DocumentoDTO[], eventos: EventoVerificacionDTO[] }`
- DocumentoDTO (cambia): `idPropiedad: number | null` (null = documento de cuenta), `tituloPropiedad` = "Identidad del anunciante" cuando es de cuenta, nuevos `checksCumplidos: string[]`, `revisadoPor?`. Tipos de documento: FolioReal, Titulo, Plano, Impuestos, Autorizacion, Otro (de propiedad) y CiAnverso, CiReverso (de cuenta).
- AnunciantePendienteDTO (cambia): agrega `pasosCumplidos: number`, `pasosObligatorios: number`.

Anunciante:
- GET `/api/Cuenta/Verificacion` -> `{ verificado, observacionVerificacion?, pasos: PasoVerificacionDTO[], documentosCuenta: DocumentoDTO[] }` (en pasos, `nota` solo viene si estado = Observado; sin revisadoPor)
- POST `/api/Documento/SubirCuenta?tipo=CiAnverso|CiReverso` multipart campo `archivo` -> `DocumentoDTO`
- Ver/Eliminar documentos de cuenta: mismos endpoints de fase 3 (`GET /api/Documento/Ver/{id}`, `DELETE /api/Documento/{id}`).

Admin:
- GET `/api/Documento/Checklist` -> `Record<tipo, ChecklistItemDTO[]>` (tambien accesible al Anunciante, para mostrar que se revisa)
- PUT `/api/Documento/Aprobar/{id}` body `{ checks: string[] }` -> 400 `"Falta confirmar: ..."` si no estan todos los codigos del tipo
- PUT `/api/Documento/Rechazar/{id}` body `{ motivo }` (igual que antes)
- GET `/api/Verificacion/{idTrabajador}` -> `ProcedimientoVerificacionDTO`
- PUT `/api/Verificacion/{idTrabajador}/Pasos/{codigo}` body `{ estado: "Cumplido"|"Observado"|"Pendiente", nota? }` -> solo pasos manuales (CONTACTO, NIT); Observado exige nota; NIT con NoAplica -> 400
- PUT `/api/Verificacion/Aprobar/{idTrabajador}` -> 400 `"No se puede verificar: faltan ..."` si `puedeAprobar` es false
- PUT `/api/Verificacion/Observar/{idTrabajador}` body `{ motivo }` (igual que antes, ahora registra evento)
- GET `/api/Verificacion/Pendientes` (agrega pasosCumplidos/pasosObligatorios)

## Tasks
- [x] T1 (S1-S6) inline (parent) - API + tests/api_fase4.py. Risk: item 2 (verificacion/permisos), item 1 (cambio de esquema en Documentos: IdPropiedad pasa a NULL + IdTrabajador).
- [x] T2 (S1,S3,S4,S6) delegated writer (paralelo, superficie frontend/) - UI segun contrato
- [x] T3 seam check + docs + commits

## Log
- L1 (2026-11-19) "como es posible que la verificacion solo sea verificar observar, deberia tener un procedimiento cada uno"
- L2 Decision: se piden fotos del CI (privadas, marca de agua) porque sin ellas el paso de identidad no tiene evidencia; revierte la decision de fase 2 de no guardar imagenes del CI.
- L3 Ruteo: T2 delegado por paralelismo (superficie frontend/ disjunta).
- L4 T1: api_fase4.py 31/31; regresion api_fase2 y api_fase3 en 0 fallos (adaptadas: aprobar exige procedimiento y checklist).
- L5 T2 (writer delegado): ng build limpio. E2E ampliado con el procedimiento (resultado en el commit de cierre).
- L6 (2026-11-19) "guarda todo en git terminamos por hoy"
