# Marco legal y tributario (Bolivia), resumen de trabajo

> Investigación hecha en noviembre de 2026. **No es asesoramiento legal.** Confirmar todo con un abogado y un contador.

## Rol de la plataforma

- Plataforma de **anuncios clasificados**: cobra por publicar o destacar (suscripción).
- **No** es parte de los contratos, **no** cobra comisión por operación y **no** recibe ni retiene dinero de terceros
  (evita acercarse a actividad financiera regulada).

## Obligaciones propias

- Inscripción como empresa o comerciante en el **SEPREC** (reemplazó a Fundempresa en 2022, trámite en línea):
  https://www.seprec.gob.bo/index.php/tramite1/
- **NIT** en el SIN y facturación de los planes que se cobren.
- No se encontró una norma específica para corretaje inmobiliario ni para plataformas digitales: **consultar a un abogado**.
- Tratamiento tributario exacto de los ingresos por suscripción: **consultar a un contador**.

## Datos personales

- Bolivia **no tiene ley general** de protección de datos (proyecto PL-538/2025-2026 en tratamiento a septiembre de 2026).
  https://www.opinion.com.bo/tendencias/quien-queda-tus-datos-bolivia-todavia-tiene-ley-que-obligue-responder/20260916111314996213.html
- Aplica la acción de protección de privacidad (CPE arts. 130 y 131).
- Igual se implementa: consentimiento explícito en el formulario, datos mínimos, uso solo para responder,
  plazo de conservación y borrado a pedido.

## Lo que la plataforma ayuda a cumplir a los usuarios

- Alquiler: NIT, factura, IVA 13 % e IT 3 %. https://boliviaimpuestos.com/impuestos-por-alquileres-en-bolivia/
- Venta: IT a cargo del vendedor en la primera transferencia; IMT municipal en las siguientes; inscripción en Derechos Reales.
  https://www.congestbolivia.com/pub_det2.php?pageNum_publika=5&totalRows_publika=43&recordID=26

## Implementado en la fase 2

- Registro con declaración de ser dueño o estar autorizado y aceptación de términos y privacidad.
- Verificación manual de identidad/NIT por el admin antes de publicar (no se guardan imágenes del CI).
- Folio real declarado por propiedad (opcional).
- Cobro de planes por QR/transferencia con aprobación manual y registro del número de factura.

## Implementado en la fase 3

- Documentos de la propiedad privados (dueño + admin), mostrados siempre con marca de agua "sin validez legal"
  que identifica quién los vio y cuándo; los originales no tienen URL pública y se re-codifican sin metadatos.
- Insignia pública "Papeles verificados" sin exponer los documentos.
- Suspensión de cuentas y retiro de avisos con motivo (moderación).

## Pendiente

- Emitir las facturas en el SIN (facturación electrónica en línea) con el NIT de la empresa.
- Pasarela de pago automática (requiere contrato con un proveedor).
- Vencimiento de planes: hoy los límites se controlan al publicar; falta retirar destacadas al vencer.
- Aceptar PDF (escrituras digitales de Derechos Reales) con marca de agua.
- Cifrar los documentos en disco y definir plazo de borrado en la política de privacidad.
- Al borrar una propiedad desde la app interna, también borrar sus archivos de documentos.
- Revisión final de términos y privacidad por un abogado.
