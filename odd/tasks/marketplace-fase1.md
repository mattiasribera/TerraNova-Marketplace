# Marketplace TerraNova - Fase 1 (catalogo publico + consultas)
Rama: main (repo nuevo, solo local). Entrega: commits por unidad, sin coautor. Tests: build de dotnet + build de Angular + prueba manual con curl.

## Specs
- S1 Repo separado: "puedes crear un repo aparte copiando todo el codigo". Backend copiado (API + Shared + BaseDatos) con base propia `TerraNovaMarketDB`, puerto 5160, clave JWT propia.
- S2 Modelo de negocio: "quiero la suscripcion o publicacion paga". La plataforma cobra por publicar o destacar; comprador y dueño cierran entre ellos. La plataforma NO cobra ni retiene el dinero de la operacion. Fase 1: tabla de planes y propiedades destacadas (sin cobro real todavia).
- S3 Catalogo publico (sin login): listado con filtros (operacion, tipo, zona, precio min/max, habitaciones) y paginacion, ficha de propiedad, zonas. Sin datos privados del agente (CI, comision, email).
- S4 Contacto: "poder contactar gente con compradores, tenemos lo de las visitas". Formulario publico de consulta o solicitud de visita, con consentimiento explicito de privacidad; el agente o dueño las ve en el panel (API autenticada).
- S5 Frontend Angular con SSR (indexable por Google): inicio, catalogo, ficha con mapa, planes, terminos, privacidad y guia de impuestos.
- S6 Legal: "cumplir legalmente ... tengan la seguridad de leyes y demas impuestos al dia". Textos marcados como BORRADOR a revisar por abogado/contador. Rol de la plataforma: intermediario de anuncios, no parte del contrato.

## Tasks
- [x] T1 (S1) inline - copia del backend, base y puerto propios
- [x] T2 (S2,S3,S4) inline - tablas Planes/Consultas + PublicoController + ConsultaController + CORS + rate limit
- [x] T3 (S5,S6) inline - app Angular SSR con paginas publicas y legales
- [x] T4 (S1) inline - README, .gitignore, git init y primer commit

Fase 2 (fuera de alcance): cuentas de propietarios particulares, cobro de planes, verificacion de identidad/NIT, panel web interno, PostgreSQL y almacenamiento de fotos en la nube.

## Log
- L1 (2026-11-19) "sabes que se me ocurrio hacer en un sitio aparte para no dañar este repo, hacer un estilo marketplace para vender o alquilar propiedades, poder contactar gente con compradores, tenemos lo de las visitas y demas, que opinas puedes crear un repo aparte copiando todo el codigo, ya que talves deberia pensar en un version web mejorada"
- L2 "si vamos con angular quiero tener una infraestructura teniendo en cuenta que controlare el proyecto por mi cuenta y mi intencion es cumplir legalmente para ser un intermediario entre personas que desean controlar su agenda y distintas propiedades o si quieres contratar algo sin necesidad de ir por un intermediario, el sitio para aquellos que vendan/alquilen sitios tambien tengan la seguridad de leyes y demas impuestos al dia"
- L3 "quiero la suscripcion o publicacion paga"
- L4 Decision: por ahora se mantiene SQL Server (reutiliza el script); PostgreSQL queda para la fase 2.
- L5 Verificado: API (catalogo, filtros, planes, consulta valida 200, fecha pasada 400, sin consentimiento 400, 6ta consulta 429, CORS solo localhost:4200, /Consulta/Lista sin token 401). Angular 21 (Node 22.22.2 no alcanza para Angular 22) con SSR: home, catalogo y ficha llegan renderizados con datos y meta tags; capturas OK en 1280 y 520 px.
