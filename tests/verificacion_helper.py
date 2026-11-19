"""Helpers compartidos por las pruebas: subir CI, aprobar con checklist y completar el procedimiento de verificacion."""
import json, struct, uuid, zlib, urllib.request, urllib.error

B = "http://localhost:5160/api"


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
            valor = json.loads(txt)
        except Exception:
            valor = txt
        return (e.code, valor, {}) if crudo else (e.code, valor)


def png(ancho=300, alto=200):
    """PNG valido generado sin librerias (franjas grises, como un escaneo)."""
    filas = b"".join(b"\x00" + bytes([235 if (y // 20) % 2 else 250] * 3 * ancho) for y in range(alto))

    def bloque(t, d):
        return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xFFFFFFFF)
    return (b"\x89PNG\r\n\x1a\n" + bloque(b"IHDR", struct.pack(">IIBBBBB", ancho, alto, 8, 2, 0, 0, 0))
            + bloque(b"IDAT", zlib.compress(filas)) + bloque(b"IEND", b""))


_checklist = None


def checks(tipo, token_admin):
    global _checklist
    if _checklist is None:
        _checklist = req("GET", "/Documento/Checklist", token=token_admin)[1]["valor"]
    return [c["codigo"] for c in _checklist[tipo]]


def aprobar_documento(id_doc, tipo, token_admin):
    return req("PUT", f"/Documento/Aprobar/{id_doc}", {"checks": checks(tipo, token_admin)}, token_admin)


def verificar_completo(token_anunciante, id_trabajador, id_propiedad, token_admin, con_nit=False):
    """Recorre el procedimiento entero: CI aprobado, contacto, NIT (si aplica), folio real aprobado y aprobacion."""
    for tipo in ("CiAnverso", "CiReverso"):
        s, r = req("POST", f"/Documento/SubirCuenta?tipo={tipo}", token=token_anunciante, multipart=(f"{tipo}.png", png()))
        assert s == 200, (tipo, s, r)
        assert aprobar_documento(r["valor"]["id"], tipo, token_admin)[0] == 200
    s, r = req("POST", f"/Documento/Subir/{id_propiedad}?tipo=FolioReal", token=token_anunciante, multipart=("folio.png", png()))
    assert s == 200, (s, r)
    assert aprobar_documento(r["valor"]["id"], "FolioReal", token_admin)[0] == 200
    assert req("PUT", f"/Verificacion/{id_trabajador}/Pasos/CONTACTO", {"estado": "Cumplido", "nota": "Llamada OK"}, token_admin)[0] == 200
    if con_nit:
        assert req("PUT", f"/Verificacion/{id_trabajador}/Pasos/NIT", {"estado": "Cumplido", "nota": "Padron OK"}, token_admin)[0] == 200
    return req("PUT", f"/Verificacion/Aprobar/{id_trabajador}", token=token_admin)
