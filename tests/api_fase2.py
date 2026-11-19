import json, os, sys, time, urllib.request, urllib.error
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from verificacion_helper import verificar_completo

B = "http://localhost:5160/api"
fallos = 0

def req(metodo, ruta, cuerpo=None, token=None):
    datos = json.dumps(cuerpo).encode() if cuerpo is not None else None
    r = urllib.request.Request(B + ruta, data=datos, method=metodo)
    r.add_header("Content-Type", "application/json")
    if token: r.add_header("Authorization", "Bearer " + token)
    try:
        with urllib.request.urlopen(r) as resp:
            txt = resp.read().decode()
            return resp.status, (json.loads(txt) if txt else None)
    except urllib.error.HTTPError as e:
        txt = e.read().decode()
        try: return e.code, json.loads(txt)
        except Exception: return e.code, txt

def chequear(nombre, ok, extra=""):
    global fallos
    if not ok: fallos += 1
    print(("OK   " if ok else "FALLA") + " " + nombre + ("  -> " + str(extra)[:160] if not ok else ""))

sufijo = str(int(time.time()))[-6:]
def registro(letra):
    return {"nombre": "Ana" + letra, "apellido": "Prueba", "ci": "9" + sufijo + str(ord(letra) % 10),
            "telefono": "7" + sufijo + "1", "email": f"ana{letra}{sufijo}@mail.com",
            "nombreUsuario": f"ana{letra.lower()}{sufijo}", "contrasena": "ClaveSegura1", "aceptaTerminos": True}

anuncio = {"titulo": "Casa de prueba en Norte", "tipo": "Casa", "tipoOperacion": "Venta", "direccion": "Calle 1",
           "zona": "Norte", "precio": 90000, "areaM2": 150, "habitaciones": 3, "banios": 2, "garajes": 1,
           "estado": "Disponible", "latitud": -17.75, "longitud": -63.17}

# 1. Registro
s, r = req("POST", "/Cuenta/Registro", registro("A"))
chequear("registro A", s == 200 and r["valor"]["token"], r)
tA = r["valor"]["token"]
idTrabA = r["valor"]["idTrabajador"]
s, r = req("POST", "/Cuenta/Registro", registro("A"))
chequear("registro duplicado 409", s == 409, (s, r))
s, r = req("POST", "/Cuenta/Registro", {**registro("Z"), "aceptaTerminos": False})
chequear("registro sin terminos 400", s == 400, (s, r))

# 2. Anunciante no entra a la gestion interna
for ruta in ["/Cliente/Lista", "/Venta/Lista", "/Visita/Lista", "/Trabajador/Lista", "/Propiedad/Lista", "/Usuario/Lista", "/Verificacion/Pendientes", "/Suscripcion/Lista"]:
    s, _ = req("GET", ruta, token=tA)
    chequear(f"anunciante {ruta} 403", s == 403, s)

# 3. Perfil y limites del plan gratuito
s, r = req("GET", "/Cuenta/Perfil", token=tA)
chequear("perfil plan Particular sin verificar", s == 200 and r["valor"]["plan"]["nombre"] == "Particular" and not r["valor"]["verificado"], r)
s, r = req("POST", "/Anuncio/Guardar", anuncio, tA)
chequear("primer anuncio ok", s == 200, r)
idA = r["valor"]
s, r = req("POST", "/Anuncio/Guardar", anuncio, tA)
chequear("segundo anuncio supera plan 400", s == 400 and "permite 1" in r["mensaje"], (s, r))
s, r = req("PUT", f"/Anuncio/Modificar/{idA}", {**anuncio, "destacada": True}, tA)
chequear("destacada sin plan 400", s == 400, (s, r))
s, r = req("PUT", f"/Anuncio/Modificar/{idA}", {**anuncio, "imagenUrl": "imagenes/trabajadores/x.jpg"}, tA)
chequear("foto de otra carpeta 400", s == 400, (s, r))

# 4. No verificado -> no aparece en el catalogo publico
s, _ = req("GET", f"/Publico/Propiedades/{idA}")
chequear("sin verificar no es publico 404", s == 404, s)

# 5. Admin verifica
s, r = req("POST", "/Usuario/Login", {"nombreUsuario": "admin", "contrasena": "Admin123!"})
tAdmin = r["valor"]["token"]
s, r = req("GET", "/Verificacion/Pendientes", token=tAdmin)
pend = [p for p in r["valor"] if p["email"] == f"anaA{sufijo}@mail.com".lower()]
chequear("admin ve pendiente", len(pend) == 1, r)
s, r = req("PUT", f"/Verificacion/Aprobar/{pend[0]['idTrabajador']}", token=tAdmin)
chequear("aprobar sin procedimiento 400", s == 400, (s, r))
s, r = verificar_completo(tA, idTrabA, idA, tAdmin)
chequear("admin aprueba tras el procedimiento", s == 200, r)
s, _ = req("GET", f"/Publico/Propiedades/{idA}")
chequear("verificado ya es publico 200", s == 200, s)

# 6. Pago de plan
s, r = req("GET", "/Publico/Planes")
prof = next(p for p in r["valor"] if p["nombre"] == "Profesional")
gratis = next(p for p in r["valor"] if p["precioMensualBs"] == 0)
s, r = req("POST", "/Suscripcion/Solicitar", {"idPlan": gratis["id"], "metodoPago": "QR", "referenciaPago": "123456"}, tA)
chequear("plan gratis no se paga 400", s == 400, (s, r))
s, r = req("POST", "/Suscripcion/Solicitar", {"idPlan": prof["id"], "metodoPago": "QR", "referenciaPago": "QR-778899"}, tA)
chequear("solicita Profesional", s == 200, r)
s, r = req("POST", "/Suscripcion/Solicitar", {"idPlan": prof["id"], "metodoPago": "QR", "referenciaPago": "QR-778899"}, tA)
chequear("segunda solicitud pendiente 400", s == 400, (s, r))
s, r = req("GET", "/Suscripcion/Lista?estado=Pendiente", token=tAdmin)
sol = next(x for x in r["valor"] if x["referenciaPago"] == "QR-778899" and x["anunciante"] == "AnaA Prueba")
s, r = req("PUT", f"/Suscripcion/Aprobar/{sol['id']}", {"numeroFactura": ""}, tAdmin)
chequear("aprobar sin factura 400", s == 400, (s, r))
s, r = req("PUT", f"/Suscripcion/Aprobar/{sol['id']}", {"numeroFactura": "F-0001"}, tAdmin)
chequear("aprobar con factura", s == 200, r)
s, r = req("GET", "/Cuenta/Perfil", token=tA)
chequear("perfil ahora Profesional", r["valor"]["plan"]["nombre"] == "Profesional" and r["valor"]["planVence"], r)
s, r = req("POST", "/Anuncio/Guardar", {**anuncio, "destacada": True}, tA)
chequear("segundo anuncio destacado con plan", s == 200, r)

# 7. Aislamiento entre anunciantes
s, r = req("POST", "/Cuenta/Registro", registro("B"))
tB = r["valor"]["token"]
s, r = req("PUT", f"/Anuncio/Modificar/{idA}", anuncio, tB)
chequear("B no edita anuncio de A 404", s == 404, (s, r))
s, r = req("PUT", f"/Anuncio/Retirar/{idA}", token=tB)
chequear("B no retira anuncio de A 404", s == 404, (s, r))
s, r = req("GET", "/Anuncio/Mios", token=tB)
chequear("B no ve anuncios de A", s == 200 and r["valor"] == [], r)

# 8. Consultas solo para el dueno
s, r = req("POST", "/Publico/Consultas", {"idPropiedad": idA, "tipo": "Contacto", "nombre": "Interesado", "telefono": "70011122", "aceptaPrivacidad": True})
chequear("consulta publica", s == 200, (s, r))
s, r = req("GET", "/Consulta/Lista", token=tA)
chequear("A ve su consulta", any(c["idPropiedad"] == idA for c in r["valor"]), r)
s, r = req("GET", "/Consulta/Lista", token=tB)
chequear("B no ve consultas de A", r["valor"] == [], r)

# 9. Admin sigue con acceso a la gestion interna
s, _ = req("GET", "/Cliente/Lista", token=tAdmin)
chequear("admin Cliente/Lista 200", s == 200, s)

print(f"\n{fallos} fallos")
