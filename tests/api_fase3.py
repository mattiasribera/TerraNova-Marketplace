"""Fase 3 contra la API real: documentos privados con marca de agua y panel admin.
Uso: python tests/api_fase3.py [carpeta_para_guardar_la_copia_con_marca]"""
import json, os, struct, sys, time, uuid, zlib, urllib.request, urllib.error
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from verificacion_helper import aprobar_documento, verificar_completo

B = "http://localhost:5160/api"
fallos = 0


def req(metodo, ruta, cuerpo=None, token=None, crudo=False, multipart=None):
    datos, tipo = None, "application/json"
    if multipart is not None:
        borde = uuid.uuid4().hex
        nombre, contenido = multipart
        datos = (f"--{borde}\r\nContent-Disposition: form-data; name=\"archivo\"; filename=\"{nombre}\"\r\n"
                 f"Content-Type: application/octet-stream\r\n\r\n").encode() + contenido + f"\r\n--{borde}--\r\n".encode()
        tipo = f"multipart/form-data; boundary={borde}"
    elif cuerpo is not None:
        datos = json.dumps(cuerpo).encode()
    r = urllib.request.Request(B + ruta, data=datos, method=metodo)
    r.add_header("Content-Type", tipo)
    if token:
        r.add_header("Authorization", "Bearer " + token)
    try:
        with urllib.request.urlopen(r) as resp:
            cuerpo_resp = resp.read()
            if crudo:
                return resp.status, cuerpo_resp, dict(resp.headers)
            return resp.status, (json.loads(cuerpo_resp) if cuerpo_resp else None)
    except urllib.error.HTTPError as e:
        txt = e.read().decode(errors="replace")
        try:
            return (e.code, json.loads(txt), {}) if crudo else (e.code, json.loads(txt))
        except Exception:
            return (e.code, txt, {}) if crudo else (e.code, txt)


def chequear(nombre, ok, extra=""):
    global fallos
    if not ok:
        fallos += 1
    print(("OK   " if ok else "FALLA") + " " + nombre + ("" if ok else "  -> " + str(extra)[:200]))


def png(ancho=600, alto=400):
    """PNG valido generado sin librerias (franjas grises, como un documento escaneado)."""
    filas = b"".join(b"\x00" + bytes([235 if (y // 20) % 2 else 250] * 3 * ancho) for y in range(alto))
    def bloque(t, d):
        return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xFFFFFFFF)
    return (b"\x89PNG\r\n\x1a\n" + bloque(b"IHDR", struct.pack(">IIBBBBB", ancho, alto, 8, 2, 0, 0, 0))
            + bloque(b"IDAT", zlib.compress(filas)) + bloque(b"IEND", b""))


suf = str(int(time.time()))[-6:]


def registrar(letra):
    s, r = req("POST", "/Cuenta/Registro", {
        "nombre": "Doc" + letra, "apellido": "Prueba", "ci": "6" + suf + str(ord(letra) % 10), "telefono": "6" + suf + "1",
        "email": f"doc{letra}{suf}@mail.com", "nombreUsuario": f"doc{letra.lower()}{suf}", "contrasena": "ClaveSegura1",
        "aceptaTerminos": True})
    assert s == 200, (s, r)
    return r["valor"]["token"], r["valor"]["idTrabajador"]


tA, idA = registrar("A")
tB, _ = registrar("B")
_, r = req("POST", "/Usuario/Login", {"nombreUsuario": "admin", "contrasena": "Admin123!"})
tAdmin = r["valor"]["token"]

anuncio = {"titulo": "Casa con papeles en regla", "tipo": "Casa", "tipoOperacion": "Venta", "direccion": "Calle 2",
           "zona": "Norte", "precio": 150000, "areaM2": 200, "estado": "Disponible", "latitud": -17.76, "longitud": -63.18}
_, r = req("POST", "/Anuncio/Guardar", anuncio, tA)
idProp = r["valor"]

# ----- Subida -----
s, r = req("POST", f"/Documento/Subir/{idProp}?tipo=FolioReal", token=tA, multipart=("folio.png", png()))
chequear("A sube folio real", s == 200 and r["valor"]["estado"] == "Pendiente", (s, r))
idDoc = r["valor"]["id"] if s == 200 else 0
s, r = req("POST", f"/Documento/Subir/{idProp}?tipo=FolioReal", token=tA, multipart=("virus.png", b"MZ\x90\x00 no es imagen"))
chequear("archivo que no es imagen 400", s == 400, (s, r))
s, r = req("POST", f"/Documento/Subir/{idProp}?tipo=Cualquiera", token=tA, multipart=("x.png", png(10, 10)))
chequear("tipo invalido 400", s == 400, (s, r))
s, r = req("POST", f"/Documento/Subir/{idProp}?tipo=Plano", token=tB, multipart=("x.png", png(10, 10)))
chequear("B no sube a propiedad de A 404", s == 404, (s, r))
s, r = req("POST", f"/Documento/Subir/{idProp}?tipo=Plano", token=tAdmin, multipart=("x.png", png(10, 10)))
chequear("admin no sube documentos 403", s == 403, (s, r))

# ----- Privacidad -----
s, r = req("GET", f"/Documento/Propiedad/{idProp}", token=tB)
chequear("B no lista documentos de A 404", s == 404, (s, r))
s, _, _ = req("GET", f"/Documento/Ver/{idDoc}", token=tB, crudo=True)
chequear("B no ve documento de A 404", s == 404, s)
s, _, _ = req("GET", f"/Documento/Ver/{idDoc}", crudo=True)
chequear("anonimo no ve documento 401", s == 401, s)
s, r = req("GET", f"/Publico/Propiedades?tamanio=48")
chequear("la API publica no expone documentos", "documentos" not in json.dumps(r).lower().replace("documentacionverificada", ""), "")

# ----- Marca de agua -----
s, img, cab = req("GET", f"/Documento/Ver/{idDoc}", token=tA, crudo=True)
es_jpeg = s == 200 and img[:3] == b"\xff\xd8\xff"
chequear("A ve copia JPEG (no el PNG original)", es_jpeg, (s, img[:20] if isinstance(img, bytes) else img))
chequear("copia sin cache", "no-store" in cab.get("Cache-Control", ""), cab)
if es_jpeg and len(sys.argv) > 1:
    open(f"{sys.argv[1]}/documento-con-marca.jpg", "wb").write(img)
s, img2, _ = req("GET", f"/Documento/Ver/{idDoc}", token=tAdmin, crudo=True)
chequear("admin ve copia distinta (marca con su usuario)", s == 200 and img2 != img, s)

# ----- Revision -----
s, r = req("GET", "/Documento/Pendientes", token=tA)
chequear("anunciante no ve cola de revision 403", s == 403, s)
s, r = req("GET", "/Documento/Pendientes", token=tAdmin)
chequear("admin ve el documento pendiente", any(d["id"] == idDoc for d in r["valor"]), r)
s, r = req("PUT", f"/Documento/Rechazar/{idDoc}", {"motivo": ""}, tAdmin)
chequear("rechazar sin motivo 400", s == 400, (s, r))
s, r = req("PUT", f"/Documento/Aprobar/{idDoc}", token=tAdmin)
chequear("aprobar sin checklist 400", s == 400, (s, r))
s, r = aprobar_documento(idDoc, "FolioReal", tAdmin)
chequear("admin aprueba folio real con checklist", s == 200, r)
s, r = req("DELETE", f"/Documento/{idDoc}", token=tA)
chequear("anunciante no borra documento aprobado 400", s == 400, (s, r))
_, r = req("GET", "/Anuncio/Mios", token=tA)
chequear("anuncio marca documentacionVerificada", r["valor"][0]["documentacionVerificada"] is True, r)

# ----- Admin: anunciantes -----
s, r = req("GET", "/Admin/Resumen", token=tAdmin)
chequear("resumen admin", s == 200 and r["valor"]["anunciantesPendientes"] >= 2, r)
s, _ = req("GET", "/Admin/Resumen", token=tA)
chequear("anunciante no ve resumen admin 403", s == 403, s)
s, r = req("GET", f"/Admin/Anunciantes?buscar=docA{suf}", token=tAdmin)
chequear("buscar anunciante por email", s == 200 and len(r["valor"]) == 1 and r["valor"][0]["idTrabajador"] == idA, r)
s, r = req("GET", f"/Admin/Anunciantes/{idA}", token=tAdmin)
chequear("ficha con propiedades y documentos", s == 200 and len(r["valor"]["propiedades"]) == 1 and len(r["valor"]["documentos"]) >= 1, r)
s, r = verificar_completo(tA, idA, idProp, tAdmin)
chequear("procedimiento completo", s == 200, r)
s, r = req("GET", f"/Publico/Propiedades/{idProp}")
chequear("publico ve 'papeles verificados'", s == 200 and r["valor"]["documentacionVerificada"] is True, r)

# ----- Suspension: corta el token vigente -----
s, r = req("PUT", f"/Admin/Anunciantes/{idA}/Suspender", {"motivo": "Documentos falsos"}, tAdmin)
chequear("admin suspende", s == 200, r)
s, _ = req("GET", "/Cuenta/Perfil", token=tA)
chequear("token de suspendido ya no sirve 401", s == 401, s)
s, r = req("POST", "/Usuario/Login", {"nombreUsuario": f"doca{suf}", "contrasena": "ClaveSegura1"})
chequear("suspendido no puede iniciar sesion", r["esCorrecto"] is False, r)
s, _ = req("GET", f"/Publico/Propiedades/{idProp}")
chequear("avisos del suspendido ocultos 404", s == 404, s)
req("PUT", f"/Admin/Anunciantes/{idA}/Reactivar", token=tAdmin)
s, _ = req("GET", "/Cuenta/Perfil", token=tA)
chequear("reactivado vuelve a funcionar", s == 200, s)

# ----- Moderacion -----
s, r = req("PUT", f"/Admin/Propiedades/{idProp}/Retirar", {"motivo": "Precio engañoso"}, tAdmin)
chequear("admin retira aviso", s == 200, r)
s, _ = req("GET", f"/Publico/Propiedades/{idProp}")
chequear("aviso retirado ya no es publico 404", s == 404, s)

print(f"\n{fallos} fallos")
