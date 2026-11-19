# Marketplace TerraNova - Fase 2 (anunciantes, panel web, planes y verificacion)
Rama: main (local). Entrega: commits por unidad, sin coautor. Tests: dotnet build + pruebas con curl contra la API real + ng build + SSR/capturas.

## Specs
- S1 Cuentas para propietarios particulares: registro publico (rol `Anunciante`), con aceptacion de terminos. Un anunciante es un Trabajador con Cargo "Anunciante" (reutiliza la propiedad de los avisos por IdTrabajador).
- S2 Panel web para anunciantes: login, mis propiedades (crear/editar/retirar, foto, ubicacion), consultas recibidas (cambiar estado), mi plan.
- S3 Cobro de planes con factura: el anunciante solicita un plan e informa el pago (QR/transferencia + referencia); el admin lo aprueba con numero de factura y queda activo 30 dias. Sin pasarela automatica (requiere contrato con un proveedor de pagos).
- S4 Verificacion de identidad/NIT: el anunciante declara CI y NIT (opcional); el admin verifica. Sus propiedades solo aparecen en el catalogo publico cuando esta verificado. No se guardan imagenes del CI.
- S5 Limites del plan: publicaciones activas <= MaxPublicaciones y destacadas <= MaxDestacadas del plan vigente (sin plan activo = plan Particular).
- S6 Seguridad: un Anunciante no accede a clientes, ventas, visitas, trabajadores ni usuarios internos; solo gestiona lo suyo.

## Tasks
- [x] T1 (S1,S3,S4,S5,S6) inline - API: tablas, registro, perfil, mis propiedades, suscripciones, verificacion, roles internos
- [x] T2 (S2,S3,S4) inline - Angular: auth (token, interceptor, guard), registro/login, panel anunciante, panel admin
- [x] T3 docs y commits

Risk: item 2 (auth, permisos y roles nuevos) - verificar con pruebas de acceso cruzado.

## Log
- L1 (2026-11-19) "si haz la fase 2" (respuesta a: "Fase 2: 1. Cuentas para propietarios particulares. 2. Panel web para que los anunciantes publiquen y respondan las consultas. 3. Cobro de planes con factura. 4. Verificación de identidad y del NIT.")
- L2 La creacion del repo en GitHub fue bloqueada por el clasificador de permisos; queda pendiente de confirmacion explicita del usuario.
- L3 T1 verificado: 34/34 pruebas (scratchpad/prueba_fase2.py) contra la API real: registro, 403 en gestion interna para Anunciante, limites del plan, visibilidad solo verificados, pago pendiente->aprobado con factura, aislamiento entre anunciantes, consultas solo del dueño.
- L4 T2 verificado con navegador real (tests/panel_e2e.mjs, 15/15): sin sesion -> login, registro -> panel, cuenta en revision, mapa marca ubicacion, alta de anuncio, limite del plan, admin verificaciones, sin desborde en movil, sin errores de consola.
- L5 Bugs encontrados y corregidos: Leaflet CJS en import dinamico (L.map no era funcion, afectaba tambien la ficha publica de fase 1); bucle de redireccion del guard para Admin; desborde horizontal en movil (header y grid sin minmax).
