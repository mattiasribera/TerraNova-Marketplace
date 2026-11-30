"""Demo publica: datos del marketplace, entrada con un clic y guardia.

Requiere la API con Demo__Habilitado=true sobre una base nueva:
    python tests/api_demo.py
Con --deshabilitada comprueba que, sin la bandera, la entrada con un clic no existe.
"""
import sys

from verificacion_helper import req

fallos = 0


def chequear(nombre, ok, extra=""):
    global fallos
    if not ok:
        fallos += 1
    print(("OK   " if ok else "FALLA") + " " + nombre + ("" if ok else "  -> " + str(extra)[:220]))


def ingresar(rol):
    s, r = req("POST", f"/Demo/Ingresar?rol={rol}")
    return s, r, (r or {}).get("valor", {}) if isinstance(r, dict) else {}


if "--deshabilitada" in sys.argv:
    s, r = req("GET", "/Demo/Config")
    chequear("Config sin demo -> demo=false", s == 200 and r == {"demo": False}, r)
    s, r, _ = ingresar("Admin")
    chequear("Ingresar sin demo -> 404", s == 404, (s, r))
    sys.exit(1 if fallos else 0)

# ----- Configuracion y entrada con un clic -----
s, r = req("GET", "/Demo/Config")
chequear("Config con demo -> demo=true", s == 200 and r == {"demo": True}, r)

sesiones = {}
for rol, usuario in [("Anunciante", "sofia"), ("Agente", "lucia"), ("Admin", "admin")]:
    s, r, v = ingresar(rol)
    chequear(f"Ingresar {rol} -> sesion de {usuario}", s == 200 and v.get("nombreUsuario") == usuario
             and v.get("rol") == rol and v.get("token"), (s, r))
    sesiones[rol] = v.get("token")
    if rol == "Anunciante":
        id_sofia = v.get("idTrabajador")
    if rol == "Agente":
        id_lucia = v.get("idTrabajador")
s, r, _ = ingresar("Root")
chequear("Rol desconocido -> 400", s == 400, (s, r))

tA, tAdmin = sesiones["Anunciante"], sesiones["Admin"]

# ----- Anunciante verificado con contenido en el panel -----
_, r = req("GET", "/Anuncio/Mios", token=tA)
avisos = (r or {}).get("valor") or []
chequear("Anunciante: 4 avisos propios", len(avisos) == 4, r)
_, r = req("GET", "/Cuenta/Verificacion", token=tA)
pasos = ((r or {}).get("valor") or {}).get("pasos") or []
chequear("Anunciante: todos los pasos cumplidos o no aplican",
         pasos and all(p.get("estado") in ("Cumplido", "NoAplica") for p in pasos), r)
_, r = req("GET", "/Suscripcion/Mias", token=tA)
chequear("Anunciante: plan Profesional activo",
         any(x.get("estado") == "Activa" for x in (r or {}).get("valor") or []), r)
_, r = req("GET", "/Consulta/Lista", token=tA)
chequear("Anunciante: 3 consultas recibidas", len((r or {}).get("valor") or []) == 3, r)

# ----- Sus avisos estan en el catalogo publico -----
_, r = req("GET", "/Publico/Propiedades?zona=Urub%C3%B3&tamanio=50")
titulos = [p.get("titulo") for p in ((r or {}).get("valor") or {}).get("elementos") or []]
chequear("Catalogo publico muestra el aviso del anunciante verificado", "Terreno esquina en Urubó" in titulos, titulos)

# ----- Admin: tiene algo para revisar -----
_, r = req("GET", "/Verificacion/Pendientes", token=tAdmin)
pendientes = (r or {}).get("valor") or []
diego = next((p for p in pendientes if "Diego" in str(p)), None)
chequear("Admin: Diego pendiente de verificacion", diego is not None, r)
_, r = req("GET", "/Suscripcion/Lista", token=tAdmin)
chequear("Admin: un pago pendiente de aprobar",
         any(x.get("estado") == "Pendiente" for x in (r or {}).get("valor") or []), r)
_, r = req("GET", "/Documento/Pendientes", token=tAdmin)
chequear("Admin: documentos pendientes de revisar", len((r or {}).get("valor") or []) >= 3, r)

# ----- Guardia -----
s, r = req("PUT", "/Usuario/Modificar/1", {"nombreUsuario": "admin", "contrasena": "otra", "rol": "Admin", "activo": True}, tAdmin)
chequear("Guardia: cambiar usuario -> 403", s == 403, (s, r))
s, r = req("DELETE", "/Usuario/Eliminar/1", token=tAdmin)
chequear("Guardia: borrar usuario -> 403", s == 403, (s, r))
s, r = req("PUT", "/Cuenta/Perfil", {"telefono": "70000000"}, tA)
chequear("Guardia: editar perfil de la cuenta demo -> 403", s == 403, (s, r))
s, r = req("PUT", f"/Admin/Anunciantes/{id_sofia}/Suspender", {"motivo": "prueba"}, tAdmin)
chequear("Guardia: suspender al anunciante de la demo -> 403", s == 403, (s, r))
s, r = req("PUT", f"/Verificacion/Observar/{id_sofia}", {"nota": "prueba"}, tAdmin)
chequear("Guardia: observar al anunciante de la demo -> 403", s == 403, (s, r))
s, r = req("PUT", f"/Trabajador/Modificar/{id_sofia}", {"id": id_sofia, "nombre": "Sofía", "apellido": "Rojas Vaca",
          "ci": "9876543", "cargo": "Anunciante", "telefono": "76543210", "email": "otra@demo.bo", "activo": False}, tAdmin)
chequear("Guardia: editar el trabajador de la cuenta demo -> 403", s == 403, (s, r))
s, r = req("PUT", f"/Trabajador/Modificar/{id_lucia}", {"id": id_lucia, "nombre": "Lucía"}, sesiones["Agente"])
chequear("Guardia: el agente demo no edita su ficha -> 403", s == 403, (s, r))
id_aviso = avisos[0].get("id") if avisos else 0
s, r = req("PUT", f"/Admin/Propiedades/{id_aviso}/Retirar", {"motivo": "prueba"}, tAdmin)
chequear("Guardia: retirar un aviso de la demo (admin) -> 403", s == 403, (s, r))
s, r = req("PUT", f"/Anuncio/Retirar/{id_aviso}", {"motivo": "prueba"}, tA)
chequear("Guardia: retirar un aviso de la demo (anunciante) -> 403", s == 403, (s, r))
docs = [d for a in avisos for d in ((req("GET", f"/Documento/Propiedad/{a.get('id')}", token=tAdmin)[1] or {}).get("valor") or [])]
id_doc = docs[0].get("id") if docs else 0
chequear("La demo tiene un documento de propiedad para probar", id_doc > 0, docs)
s, r = req("PUT", f"/Documento/Rechazar/{id_doc}", {"motivo": "prueba"}, tAdmin)
chequear("Guardia: rechazar un documento de la demo -> 403", s == 403, (s, r))
s, r = req("DELETE", f"/Documento/{id_doc}", token=tAdmin)
chequear("Guardia: borrar un documento de la demo -> 403", s == 403, (s, r))
if diego:
    id_diego = diego.get("idTrabajador") or diego.get("id")
    s, r = req("PUT", f"/Admin/Anunciantes/{id_diego}/Suspender", {"motivo": "prueba de la demo"}, tAdmin)
    chequear("Guardia: suspender a otro anunciante sigue permitido", s != 403, (s, r))
    req("PUT", f"/Admin/Anunciantes/{id_diego}/Reactivar", None, tAdmin)  # deja la demo como estaba

print(f"\n{fallos} fallos")
sys.exit(1 if fallos else 0)
