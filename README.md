# TerraNova Marketplace

Portal web de anuncios inmobiliarios para Santa Cruz, Bolivia. Los dueños y agentes publican propiedades
en venta o alquiler; los interesados buscan, consultan y piden visitas.

**Modelo de negocio:** suscripción o publicación paga. La plataforma cobra por publicar o destacar,
**no cobra comisión por la operación y nunca maneja el dinero** de compradores, inquilinos ni dueños.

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

## Seguridad

- CORS solo para el sitio propio (`Frontend:Origenes` en appsettings).
- Límite de envíos en el formulario público (HTTP 429).
- SSR solo responde a los hosts permitidos (`ALLOWED_HOSTS`, protección SSRF).
- Las respuestas públicas no incluyen CI, comisión ni email de los agentes.
- `appsettings.Local.json` (secretos) no se sube a git.

## Producción

Variables mínimas:

- API: `ConnectionStrings__CadenaSql`, `Jwt__Clave`, `Frontend__Origenes__0=https://tudominio.bo`
- Web: `ALLOWED_HOSTS=tudominio.bo,www.tudominio.bo`, `PORT`
- La URL de la API para el frontend se cambia en `frontend/src/app/core/api.config.ts`.

## Aviso legal

Los textos de `/legal/*` son **borradores** y deben pasar por un abogado y un contador antes de cobrar.
Ver [docs/LEGAL.md](docs/LEGAL.md).
