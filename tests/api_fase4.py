"""Fase 4 contra la API real: procedimiento de verificacion por pasos, checklist por documento e historial."""
import sys, time, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from verificacion_helper import req, png, checks, aprobar_documento

fallos = 0


def chequear(nombre, ok, extra=""):
    global fallos
    if not ok:
        fallos += 1
    print(("OK   " if ok else "FALLA") + " " + nombre + ("" if ok else "  -> " + str(extra)[:220]))


suf = str(int(time.time()))[-6:]
s, r = req("POST", "/Cuenta/Registro", {
    "nombre": "Vera", "apellido": "Pasos", "ci": "5" + suf + "7", "nit": "1020304050", "telefono": "7" + suf + "5",
    "email": f"vera{suf}@mail.com", "nombreUsuario": f"vera{suf}", "contrasena": "ClaveSegura1", "aceptaTerminos": True})
assert s == 200, (s, r)
tA, idA = r["valor"]["token"], r["valor"]["idTrabajador"]
_, r = req("POST", "/Usuario/Login", {"nombreUsuario": "admin", "contrasena": "Admin123!"})
tAdmin = r["valor"]["token"]
_, r = req("POST", "/Anuncio/Guardar", {"titulo": "Casa para verificar", "tipo": "Casa", "tipoOperacion": "Venta",
                                        "direccion": "Calle 9", "zona": "Sur", "precio": 99000, "areaM2": 120, "estado": "Disponible"}, tA)
idProp = r["valor"]

# ----- Estado inicial -----
s, r = req("GET", f"/Verificacion/{idA}", token=tAdmin)
pasos = {p["codigo"]: p for p in r["valor"]["pasos"]}
chequear("4 pasos en orden", [p["codigo"] for p in r["valor"]["pasos"]] == ["IDENTIDAD", "CONTACTO", "NIT", "TITULARIDAD"], r)
chequear("NIT obligatorio porque lo informo", pasos["NIT"]["obligatorio"] is True, pasos["NIT"])
chequear("no se puede aprobar al inicio", r["valor"]["puedeAprobar"] is False and len(r["valor"]["faltantes"]) == 4, r["valor"]["faltantes"])
s, r = req("PUT", f"/Verificacion/Aprobar/{idA}", token=tAdmin)
chequear("aprobar sin pasos 400 con faltantes", s == 400 and "faltan" in r["mensaje"], (s, r))
s, r = req("GET", "/Cuenta/Verificacion", token=tA)
chequear("anunciante ve sus pasos", s == 200 and len(r["valor"]["pasos"]) == 4, (s, r))

# ----- Pasos manuales -----
s, r = req("PUT", f"/Verificacion/{idA}/Pasos/IDENTIDAD", {"estado": "Cumplido"}, tAdmin)
chequear("paso automatico no se marca a mano 400", s == 400, (s, r))
s, r = req("PUT", f"/Verificacion/{idA}/Pasos/CONTACTO", {"estado": "Observado"}, tAdmin)
chequear("observar sin nota 400", s == 400, (s, r))
s, r = req("PUT", f"/Verificacion/{idA}/Pasos/CONTACTO", {"estado": "Observado", "nota": "No atiende el teléfono"}, tAdmin)
chequear("contacto observado con nota", s == 200, r)
_, r = req("GET", "/Cuenta/Verificacion", token=tA)
contacto = next(p for p in r["valor"]["pasos"] if p["codigo"] == "CONTACTO")
chequear("anunciante ve la nota del paso observado (sin revisor)", contacto["nota"] == "No atiende el teléfono" and not contacto.get("revisadoPor"), contacto)
req("PUT", f"/Verificacion/{idA}/Pasos/CONTACTO", {"estado": "Cumplido", "nota": "Atendió y confirmó datos"}, tAdmin)
_, r = req("GET", "/Cuenta/Verificacion", token=tA)
contacto = next(p for p in r["valor"]["pasos"] if p["codigo"] == "CONTACTO")
chequear("nota interna oculta al anunciante si cumplido", contacto["estado"] == "Cumplido" and not contacto.get("nota"), contacto)
s, _ = req("PUT", f"/Verificacion/{idA}/Pasos/CONTACTO", {"estado": "Cumplido"}, tA)
chequear("anunciante no marca sus pasos 403", s == 403, s)

# ----- Identidad: CI con checklist -----
s, r = req("POST", "/Documento/SubirCuenta?tipo=FolioReal", token=tA, multipart=("x.png", png()))
chequear("tipo de cuenta invalido 400", s == 400, (s, r))
s, r = req("POST", "/Documento/SubirCuenta?tipo=CiAnverso", token=tA, multipart=("ci1.png", png()))
idCi1 = r["valor"]["id"]
chequear("CI anverso subido como documento de cuenta", s == 200 and r["valor"]["idPropiedad"] is None, r)
s, r = req("POST", "/Documento/SubirCuenta?tipo=CiAnverso", token=tA, multipart=("ci1-mejor.png", png()))
idCi1b = r["valor"]["id"]
_, r = req("GET", "/Cuenta/Verificacion", token=tA)
anversos = [d for d in r["valor"]["documentosCuenta"] if d["tipo"] == "CiAnverso"]
chequear("CI nuevo reemplaza al pendiente", len(anversos) == 1 and anversos[0]["id"] == idCi1b, anversos)
s, r = req("PUT", f"/Documento/Aprobar/{idCi1b}", {"checks": ["legible"]}, tAdmin)
chequear("aprobar con checklist incompleto 400", s == 400 and "Falta confirmar" in r["mensaje"], (s, r))
s, r = aprobar_documento(idCi1b, "CiAnverso", tAdmin)
chequear("aprobar con checklist completo", s == 200, r)
s, r = req("POST", "/Documento/SubirCuenta?tipo=CiReverso", token=tA, multipart=("ci2.png", png()))
idCi2 = r["valor"]["id"]
req("PUT", f"/Documento/Rechazar/{idCi2}", {"motivo": "Foto borrosa"}, tAdmin)
_, r = req("GET", f"/Verificacion/{idA}", token=tAdmin)
ident = next(p for p in r["valor"]["pasos"] if p["codigo"] == "IDENTIDAD")
chequear("identidad observada por CI rechazado", ident["estado"] == "Observado" and "borrosa" in ident["nota"], ident)
s, r = req("POST", "/Documento/SubirCuenta?tipo=CiReverso", token=tA, multipart=("ci2-nitida.png", png()))
aprobar_documento(r["valor"]["id"], "CiReverso", tAdmin)
_, r = req("GET", f"/Verificacion/{idA}", token=tAdmin)
ident = next(p for p in r["valor"]["pasos"] if p["codigo"] == "IDENTIDAD")
chequear("identidad cumplida con ambos lados aprobados", ident["estado"] == "Cumplido" and ident["revisadoPor"] == "admin", ident)
s, r = req("POST", "/Documento/SubirCuenta?tipo=CiAnverso", token=tA, multipart=("otra.png", png()))
chequear("no se reemplaza un CI aprobado 400", s == 400, (s, r))
s, _, _ = req("GET", f"/Documento/Ver/{idCi1b}", token=tA, crudo=True)
chequear("anunciante ve su CI con marca", s == 200, s)

# ----- Titularidad + NIT -----
s, r = req("POST", f"/Documento/Subir/{idProp}?tipo=FolioReal", token=tA, multipart=("folio.png", png()))
aprobar_documento(r["valor"]["id"], "FolioReal", tAdmin)
_, r = req("GET", f"/Verificacion/{idA}", token=tAdmin)
chequear("solo falta NIT", r["valor"]["faltantes"] == ["NIT"], r["valor"]["faltantes"])
req("PUT", f"/Verificacion/{idA}/Pasos/NIT", {"estado": "Cumplido", "nota": "Padrón SIN: activo"}, tAdmin)
_, r = req("GET", f"/Verificacion/{idA}", token=tAdmin)
chequear("ahora puede aprobar", r["valor"]["puedeAprobar"] is True, r["valor"])
s, r = req("PUT", f"/Verificacion/Aprobar/{idA}", token=tAdmin)
chequear("cuenta verificada", s == 200, (s, r))
s, _ = req("GET", f"/Publico/Propiedades/{idProp}")
chequear("aviso publico tras verificar", s == 200, s)

# ----- Cambiar NIT reabre el paso -----
req("PUT", "/Cuenta/Perfil", {"telefono": "7" + suf + "5", "nit": "9988776655"}, tA)
_, r = req("GET", f"/Verificacion/{idA}", token=tAdmin)
nit = next(p for p in r["valor"]["pasos"] if p["codigo"] == "NIT")
chequear("cambio de NIT: cuenta en revision y paso NIT pendiente", r["valor"]["verificado"] is False and nit["estado"] == "Pendiente", (r["valor"]["verificado"], nit))

# ----- Historial -----
acciones = [e["accion"] for e in r["valor"]["eventos"]]
for esperado in ["Cuenta verificada", "Documento aprobado", "Documento rechazado", "Paso CONTACTO: Observado", "NIT modificado"]:
    chequear(f"historial registra '{esperado}'", esperado in acciones, acciones)

# ----- Pendientes con progreso -----
_, r = req("GET", "/Verificacion/Pendientes", token=tAdmin)
yo = next((p for p in r["valor"] if p["idTrabajador"] == idA), None)
chequear("pendientes muestran progreso N/M", yo is not None and yo["pasosObligatorios"] == 4 and yo["pasosCumplidos"] == 3, yo)

print(f"\n{fallos} fallos")
