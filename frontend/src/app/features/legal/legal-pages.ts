import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

/*
 * DRAFT legal texts. They must be reviewed by a Bolivian lawyer and accountant
 * before the site charges money or goes to production.
 */

const DRAFT_NOTICE = `
  <p class="draft">Borrador: este texto debe ser revisado por un abogado y un contador antes de su publicación definitiva.</p>
`;

@Component({
  selector: 'app-terms-page',
  template: `
    <article class="container section legal">
      <h1>Términos y condiciones</h1>
      ${DRAFT_NOTICE}
      <h2>1. Qué es este sitio</h2>
      <p>TerraNova es una plataforma de anuncios clasificados de inmuebles. Permite que dueños, agentes e
        inmobiliarias publiquen propiedades en venta o alquiler, y que los interesados los contacten.</p>
      <h2>2. Rol de la plataforma</h2>
      <p>TerraNova <strong>no es parte</strong> de los contratos de compraventa o alquiler, no actúa como corredor
        ni cobra comisión por las operaciones, y <strong>no recibe ni administra el dinero</strong> de las partes.
        La plataforma solo cobra a los anunciantes por sus planes de publicación, con la factura correspondiente.</p>
      <h2>3. Obligaciones del anunciante</h2>
      <ul>
        <li>Ser el propietario del inmueble o contar con autorización escrita del propietario.</li>
        <li>Publicar información veraz: precio, superficie, estado y situación legal del inmueble.</li>
        <li>Cumplir sus obligaciones tributarias (por ejemplo, facturar los alquileres) y municipales.</li>
        <li>Usar los datos de los interesados solo para responder su consulta.</li>
      </ul>
      <h2>4. Recomendaciones para los interesados</h2>
      <p>Antes de pagar o firmar, verificá la titularidad en Derechos Reales, no entregues dinero sin un
        documento firmado y desconfiá de precios muy por debajo del mercado.</p>
      <h2>5. Contenido prohibido</h2>
      <p>Se podrán retirar anuncios falsos, duplicados, engañosos o de inmuebles sin autorización del dueño.</p>
    </article>
  `,
})
export class TermsPage {}

@Component({
  selector: 'app-privacy-page',
  template: `
    <article class="container section legal">
      <h1>Política de privacidad</h1>
      ${DRAFT_NOTICE}
      <p>Bolivia todavía no cuenta con una ley general de protección de datos personales (hay proyectos en
        tratamiento). Igualmente aplicamos buenas prácticas y respetamos el derecho a la privacidad reconocido
        en la Constitución Política del Estado (acción de protección de privacidad, arts. 130 y 131).</p>
      <h2>Qué datos pedimos</h2>
      <p>Cuando enviás una consulta: nombre, teléfono, email (opcional), tu mensaje y la fecha preferida de visita.</p>
      <h2>Para qué los usamos</h2>
      <p>Solo para que el anunciante de esa propiedad pueda responderte. No los vendemos ni los usamos para publicidad de terceros.</p>
      <h2>Con quién se comparten</h2>
      <p>Únicamente con el anunciante de la propiedad que consultaste.</p>
      <h2>Cuánto tiempo se guardan</h2>
      <p>Mientras el anuncio esté activo y hasta 12 meses después, salvo que pidas que se borren antes.</p>
      <h2>Tus derechos</h2>
      <p>Podés pedir ver, corregir o eliminar tus datos escribiendo a privacidad&#64;tudominio.bo.</p>
    </article>
  `,
})
export class PrivacyPage {}

@Component({
  selector: 'app-taxes-page',
  imports: [RouterLink],
  template: `
    <article class="container section legal">
      <h1>Guía de impuestos y trámites</h1>
      ${DRAFT_NOTICE}
      <p>Información general para Bolivia. No reemplaza el asesoramiento de un contador o abogado:
        las normas cambian y cada caso es distinto.</p>

      <h2>Si alquilás tu inmueble</h2>
      <ul>
        <li>Necesitás <strong>NIT</strong> y emitir <strong>factura</strong> por el alquiler.</li>
        <li>El alquiler está alcanzado por el <strong>IVA (13 %)</strong> y el <strong>IT (3 %)</strong>, que se declaran mensualmente ante el SIN.</li>
        <li>Si tu inquilino es una empresa y no le das factura, la empresa debe retenerte los impuestos.</li>
      </ul>

      <h2>Si vendés tu inmueble</h2>
      <ul>
        <li>En la primera venta de un inmueble (o si no estaba registrado en Derechos Reales) corresponde el
          <strong>IT (3 %)</strong> nacional, a cargo del vendedor.</li>
        <li>En las ventas siguientes corresponde el <strong>Impuesto Municipal a las Transferencias (IMT)</strong>,
          que se paga en el gobierno municipal.</li>
        <li>La transferencia se inscribe en <strong>Derechos Reales</strong> a nombre del comprador.</li>
      </ul>

      <h2>Si comprás o alquilás</h2>
      <ul>
        <li>Pedí el folio real actualizado y verificá que quien vende sea el titular.</li>
        <li>Revisá que el inmueble no tenga deudas de impuestos municipales ni gravámenes.</li>
        <li>Firmá un contrato y guardá los comprobantes de pago.</li>
      </ul>

      <p><a routerLink="/legal/terminos">Términos y condiciones</a></p>
    </article>
  `,
})
export class TaxesPage {}
