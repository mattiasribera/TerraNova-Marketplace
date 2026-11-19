# Marketplace TerraNova - Fase 3 (documentos con marca de agua + panel admin completo)
Rama: main (local). Entrega: commits por unidad, sin coautor. Tests: dotnet build + tests/api_fase3.py contra la API real + ng build + tests/panel_e2e.mjs.

## Specs
- S1 Documentos de la propiedad: "no veo como cada anunciante puede cargar informacion talves subir los papeles de su casa". El anunciante sube imagenes (JPG/PNG/WEBP, max 8 MB, max 10 por propiedad) por propiedad con un tipo: FolioReal, Titulo, Plano, Impuestos, Autorizacion, Otro. Puede borrar los suyos mientras no esten aprobados.
- S2 Marca de agua: "nosotros meter una marca de agua para que los documentos del sitio no tengan validez legal". El original se guarda FUERA de wwwroot y nunca se sirve; toda visualizacion pasa por la API y lleva marca de agua diagonal repetida: "TERRANOVA · SOLO PARA VERIFICACIÓN · SIN VALIDEZ LEGAL" + usuario que lo ve + fecha/hora. Se re-codifica (sin EXIF).
- S3 Privacidad: solo el anunciante dueño y el Admin pueden listar/ver documentos. El publico solo ve `documentacionVerificada` (hay un FolioReal aprobado).
- S4 Revision de documentos (Admin): cola de pendientes, ver, aprobar, rechazar con motivo.
- S5 Panel admin completo: "todo lo que es panel admin siento que todo esta incompleto". Resumen con metricas; listado de anunciantes con busqueda/estado; ficha del anunciante (datos, propiedades, documentos, pagos); suspender/reactivar cuenta; retirar cualquier aviso (moderacion) con motivo.
- S6 Suspension efectiva: una cuenta suspendida no puede usar la API aunque tenga un token vigente (filtro global que revisa Usuario.Activo).

## Contrato de la API (lo implementa T1, lo consume T2)
Todas las respuestas usan `ResponseAPI<T>` = `{ esCorrecto, valor, mensaje }` (JSON camelCase). Errores: 400/403/404 con `mensaje`.

DocumentoDTO: `{ id, idPropiedad, tituloPropiedad, idTrabajador, anunciante, tipo, nombreOriginal, tamanoBytes, estado: "Pendiente"|"Aprobado"|"Rechazado", observacion?, fechaSubida, fechaRevision? }`

Anunciante dueño o Admin:
- GET `/api/Documento/Propiedad/{idPropiedad}` -> `DocumentoDTO[]`
- POST `/api/Documento/Subir/{idPropiedad}?tipo=FolioReal` multipart, campo `archivo` -> `DocumentoDTO` (solo el dueño)
- DELETE `/api/Documento/{id}` -> dueño solo si no esta Aprobado; Admin siempre
- GET `/api/Documento/Ver/{id}` -> `image/jpeg` con marca de agua (requiere header Authorization; el front lo pide como blob)

Admin:
- GET `/api/Documento/Pendientes` -> `DocumentoDTO[]`
- PUT `/api/Documento/Aprobar/{id}`; PUT `/api/Documento/Rechazar/{id}` body `{ motivo }`
- GET `/api/Admin/Resumen` -> `{ anunciantes, anunciantesPendientes, anunciantesSuspendidos, propiedadesPublicadas, propiedadesOcultas, documentosPendientes, pagosPendientes, ingresosMesBs, suscripcionesActivas, consultasMes }`
  (propiedadesOcultas = activas de anunciantes no verificados o suspendidos)
- GET `/api/Admin/Anunciantes?buscar=&estado=` (estado: Pendiente|Verificado|Suspendido) -> `{ idTrabajador, nombreCompleto, ci, nit?, telefono, email, verificado, activo, plan, planVence?, propiedadesActivas, documentosPendientes, fechaRegistro }[]`
- GET `/api/Admin/Anunciantes/{id}` -> resumen + `{ observacionVerificacion?, propiedades: AnuncioDTO[], documentos: DocumentoDTO[], suscripciones: SuscripcionDTO[] }`
- PUT `/api/Admin/Anunciantes/{id}/Suspender` body `{ motivo }`; PUT `/api/Admin/Anunciantes/{id}/Reactivar`
- PUT `/api/Admin/Propiedades/{id}/Retirar` body `{ motivo }`

Campos nuevos: PropiedadPublicaDTO `documentacionVerificada: boolean`; AnuncioDTO `documentacionVerificada: boolean`, `documentosPendientes: number`.

## Tasks
- [x] T1 (S1,S2,S3,S4,S5,S6) inline (parent) - API + tests/api_fase3.py. Risk: item 2 (permisos, documentos privados), item 1 (archivos privados).
- [x] T2 (S1,S3,S4,S5) delegated writer (paralelo a T1, superficie disjunta: frontend/) - paginas Angular segun el contrato
- [x] T3 seam check: ng build + E2E + docs + commits

## Log
- L1 (2026-11-19) "todo lo que es panel admin siento que todo esta incompleto, no veo como cada anunciante puede cargar informacion talves subir los papeles de su casa y nosotros meter una marca de agua para que los documentos del sitio no tengan validez legal"
- L2 Decisiones: documentos privados (dueño + admin), publico ve solo la insignia; marca de agua dinamica al servir (incluye quien mira); solo imagenes por ahora (PDF requiere otra libreria, queda pendiente).
- L3 Ruteo: T2 delegado por paralelismo (unidad independiente, superficie frontend/ disjunta de backend/, varios archivos).
- L4 T1: tests/api_fase3.py 30/30 contra la API real; marca de agua revisada visualmente. Regresion api_fase2.py 34/34.
- L5 T2 (writer delegado): ng build limpio; seam check con tests/panel_e2e.mjs 20/20 (subida de documento, visor con marca, resumen, cola, listado y ficha admin, movil sin desborde, consola sin errores).
- L6 Pendientes: PDF, cifrado en disco, borrar archivos al eliminar propiedad desde la app interna.
