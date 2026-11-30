# TerraNova Marketplace

Portal web de anuncios inmobiliarios para Santa Cruz, Bolivia. Los dueños y agentes publican propiedades
en venta o alquiler; los interesados buscan, consultan y piden visitas.

**Modelo de negocio:** suscripción o publicación paga. La plataforma cobra por publicar o destacar,
**no cobra comisión por la operación y nunca maneja el dinero** de compradores, inquilinos ni dueños.

**Stack:** ASP.NET Core 10 (C#) · Entity Framework Core · SQL Server · JWT · Angular 21 con SSR · Leaflet + OpenStreetMap · SkiaSharp

## Demo en vivo

**https://terranova-marketplace.vercel.app**

En [Ingresar](https://terranova-marketplace.vercel.app/ingresar) hay botones para entrar con un clic, sin contraseña:

| Cuenta | Qué se puede ver |
|---|---|
| Anunciante verificado | Sus avisos, consultas recibidas, plan activo y los pasos de verificación cumplidos |
| Agente de la inmobiliaria | Consultas y gestión interna |
| Administrador | Anunciantes por verificar, documentos con checklist y marca de agua, pagos por aprobar |

Sin cuenta se puede recorrer el catálogo, ver fichas con mapa y enviar consultas. Los datos son inventados.
La API corre en un hosting .NET gratuito y el sitio en Vercel; si la API estuvo inactiva, el primer pedido tarda unos segundos.
En la demo están desactivadas las acciones que la dejarían rota para el siguiente visitante (cambiar contraseñas, borrar usuarios, suspender al anunciante de ejemplo).

| | |
|---|---|
| ![Inicio](docs/screenshots/inicio.png) | ![Catálogo](docs/screenshots/catalogo.png) |
| ![Panel del anunciante](docs/screenshots/panel-anunciante.png) | ![Documento con marca de agua](docs/screenshots/documento-marca-de-agua.png) |

<details>
<summary>Más capturas</summary>

![Ficha de propiedad con mapa](docs/screenshots/ficha.png)
![Panel del administrador](docs/screenshots/panel-admin.png)

</details>

## Estructura

```
backend/
  TerraNova.Api/       API ASP.NET Core 10 (JWT, EF Core, SQL Server)
  TerraNova.Shared/    DTOs compartidos
  BaseDatos/           ScriptCompleto.sql (la API lo ejecuta sola la primera vez)
frontend/              Angular 21 con SSR (Express) y Leaflet + OpenStreetMap
docs/                  notas de negocio y legales
odd/tasks/             seguimiento de tareas por fase
```

## Cómo correrlo en tu PC

### 1. API (puerto 5160)

```bash
cd backend/TerraNova.Api
cp appsettings.Local.example.json appsettings.Local.json   # completar la cadena de conexión y la clave JWT
dotnet run --launch-profile http
```

La primera vez crea la base `TerraNovaMarketDB` con datos de demostración. Usuario: `admin` / `Admin123!`.
Swagger: http://localhost:5160/swagger

### 2. Sitio web (puerto 4200)

```bash
cd frontend
npm install
npm start                                  # desarrollo con recarga
# o bien, igual que en producción (SSR):
npm run build && PORT=4200 node dist/frontend/server/server.mjs
```

Requiere Node 22.12 o superior.

## Endpoints públicos (sin login)

| Método | Ruta | Uso |
|---|---|---|
| GET | `/api/Publico/Propiedades` | Catálogo con filtros: `operacion`, `tipo`, `zona`, `precioMin`, `precioMax`, `habitaciones`, `orden`, `pagina`, `tamanio` |
| GET | `/api/Publico/Propiedades/{id}` | Ficha pública (sin datos privados del agente) |
| GET | `/api/Publico/Filtros` | Zonas y tipos disponibles |
| GET | `/api/Publico/Planes` | Planes de publicación |
| POST | `/api/Publico/Consultas` | Consulta o pedido de visita (máx. 5 cada 10 min por IP) |

Con login: `GET /api/Consulta/Lista` y `PUT /api/Consulta/CambiarEstado/{id}?estado=Atendida`
(el admin ve todas; cada agente solo las de sus propiedades).

## Panel web (fase 2)

- `/registro`: cuenta de **anunciante** (dueño particular o agente independiente). Queda **sin verificar**:
  sus avisos no son públicos hasta que el admin lo verifica.
- `/panel`: resumen (verificación, plan, cupos), mis propiedades (alta/edición con foto y mapa, retirar),
  consultas recibidas (WhatsApp, marcar atendida) y mi plan (informar pago).
- `/panel/admin/verificaciones` y `/panel/admin/pagos`: el admin verifica identidad/NIT y aprueba pagos
  registrando el **número de factura** (el plan queda activo 30 días).

Planes: sin suscripción activa rige el plan gratuito (1 publicación, 0 destacadas). Los datos de pago que ve
el anunciante se configuran en `Pagos:Instrucciones` (appsettings).

| Método | Ruta | Rol |
|---|---|---|
| POST | `/api/Cuenta/Registro` | anónimo (máx. 5 por hora por IP) |
| GET/PUT | `/api/Cuenta/Perfil` | Anunciante |
| GET | `/api/Anuncio/Mios` · POST `Guardar` · PUT `Modificar/{id}` · PUT `Retirar/{id}` | Anunciante |
| GET | `/api/Suscripcion/Instrucciones` · `Mias` · POST `Solicitar` | Anunciante |
| GET | `/api/Suscripcion/Lista` · PUT `Aprobar/{id}` · PUT `Rechazar/{id}` | Admin |
| GET | `/api/Verificacion/Pendientes` · PUT `Aprobar/{id}` · PUT `Observar/{id}` | Admin |

La gestión interna heredada (clientes, ventas, visitas, trabajadores, propiedades) queda solo para `Admin` y `Agente`.

Cambios de base de datos: `BaseDatos/Actualizaciones.sql` (idempotente) se aplica en **cada** inicio de la API,
así una base ya creada recibe las tablas y columnas nuevas sin perder datos.

## Documentos y panel admin (fase 3)

- Cada anunciante sube los **papeles de su propiedad** (folio real, título, plano, impuestos, autorización) desde
  la edición de la propiedad. Por ahora: fotos o escaneos JPG/PNG/WEBP, hasta 8 MB y 10 por propiedad.
- Los originales se guardan **fuera de `wwwroot`** (`AlmacenPrivado/documentos`, configurable con
  `Documentos:Carpeta`) y **nunca** se sirven directo: `GET /api/Documento/Ver/{id}` devuelve una copia con
  marca de agua diagonal "SOLO PARA VERIFICACIÓN · SIN VALIDEZ LEGAL", el usuario que la mira y la fecha.
- Solo los ven el anunciante dueño y el admin. El público solo ve la insignia **"Papeles verificados"** cuando
  el admin aprueba el folio real.
- Panel admin: `/panel/admin` (métricas), `/panel/admin/anunciantes` (búsqueda, ficha con propiedades,
  documentos y pagos, suspender/reactivar), `/panel/admin/documentos` (cola de revisión), verificaciones y pagos.
- Una cuenta suspendida pierde el acceso en la siguiente petición aunque su token siga vigente.

## Procedimiento de verificación (fase 4)

Aprobar una cuenta exige completar los pasos obligatorios (la API devuelve 400 si falta alguno):

1. **Identidad** (automático): CI anverso y reverso aprobados, cada uno con su checklist.
2. **Contacto** (manual): llamada o WhatsApp al teléfono registrado, con nota.
3. **NIT** (manual, solo si lo informó): padrón del SIN.
4. **Titularidad** (automático): al menos una propiedad con folio real aprobado.

Cada tipo de documento tiene un checklist definido en el servidor (`ServicioVerificacion.Checklists`) y aprobarlo
exige confirmar todos los ítems. Todo queda en el historial de auditoría (`VerificacionEventos`).

## Pruebas

Con la API (5160) y el sitio (4200) corriendo:

```bash
python tests/api_fase2.py     # 34 casos contra la API real (permisos, límites, pagos, verificación)
python tests/api_fase3.py     # documentos privados, marca de agua, admin, suspensión
python tests/api_fase4.py     # 31 casos: procedimiento de verificación, checklists, historial
node tests/panel_e2e.mjs .     # navegador real (Edge headless): registro, panel, mapa, documentos, admin, móvil
```

Crean datos de prueba en la base local. El registro está limitado a 5 por hora por IP: si dan 429, reiniciar la API.

## Seguridad

- CORS solo para el sitio propio (`Frontend:Origenes` en appsettings).
- Límite de envíos en el formulario público (HTTP 429).
- SSR solo responde a los hosts permitidos (`ALLOWED_HOSTS`, protección SSRF).
- Las respuestas públicas no incluyen CI, comisión ni email de los agentes.
- Un anunciante solo ve y edita lo suyo (filtrado por el trabajador del token); la gestión interna devuelve 403.
- Las fotos de los anuncios solo pueden ser rutas subidas por la API (`imagenes/propiedades/<guid>`).
- El redirect después del login solo acepta rutas internas (sin open redirect).
- `appsettings.Local.json` (secretos) no se sube a git.

## Producción

Variables mínimas:

- API: `ConnectionStrings__CadenaSql`, `Jwt__Clave`, `Frontend__Origenes__0=https://tudominio.bo`
- Web: `ALLOWED_HOSTS=tudominio.bo,www.tudominio.bo`, `PORT`
- La URL de la API para el frontend está en `frontend/src/environments/` (`environment.ts` por defecto,
  `environment.demo.ts` para `ng build --configuration production,demo`).
- Las variables de entorno mandan sobre `appsettings.Local.json`.
- Si la base ya existe vacía (la crea el panel del hosting), la API crea las tablas dentro de ella al iniciar;
  si no existe, la crea desde `master`.

### Demo pública

- API: `Demo__Habilitado=true` carga los datos del marketplace (anunciantes, planes, documentos, consultas),
  habilita `POST /api/Demo/Ingresar?rol=Anunciante|Agente|Admin` y bloquea las acciones que romperían la demo.
- Web: `frontend/vercel.json` construye la versión demo; las rutas que no son archivos estáticos pasan por
  `frontend/api/ssr.mjs`, que ejecuta el servidor SSR de Angular.
- Pruebas: `python tests/api_demo.py` (con la demo activa) y `python tests/api_demo.py --deshabilitada`.

## Aviso legal

Los textos de `/legal/*` son **borradores** y deben pasar por un abogado y un contador antes de cobrar.
Ver [docs/LEGAL.md](docs/LEGAL.md).
