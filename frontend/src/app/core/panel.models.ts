import { Plan } from './models';

export type Role = 'Admin' | 'Agente' | 'Anunciante';

export interface Session {
  token: string;
  userName: string;
  role: Role;
  /** Expiration time in epoch milliseconds (from the JWT "exp" claim). */
  expiresAt: number;
}

export interface LoginResult {
  id: number;
  nombreUsuario: string;
  rol: Role;
  token: string;
}

export interface Registration {
  nombre: string;
  apellido: string;
  ci: string;
  nit?: string;
  telefono: string;
  email: string;
  nombreUsuario: string;
  contrasena: string;
  aceptaTerminos: boolean;
}

export interface AdvertiserProfile {
  nombre: string;
  apellido: string;
  ci: string;
  nit?: string;
  telefono: string;
  email: string;
  verificado: boolean;
  observacionVerificacion?: string;
  plan: Plan;
  planVence?: string;
  publicacionesUsadas: number;
  destacadasUsadas: number;
  tieneSolicitudPendiente: boolean;
}

export interface Listing {
  id: number;
  titulo: string;
  tipo: string;
  tipoOperacion: string;
  direccion: string;
  zona: string;
  precio: number;
  areaM2: number;
  habitaciones: number;
  banios: number;
  garajes: number;
  estado: string;
  descripcion?: string;
  imagenUrl?: string;
  latitud?: number;
  longitud?: number;
  destacada: boolean;
  folioReal?: string;
  fechaPublicacion?: string;
  consultasNuevas?: number;
  /** True when an admin approved the folio real of this listing. */
  documentacionVerificada?: boolean;
  /** Documents waiting for admin review. */
  documentosPendientes?: number;
}

export interface Inquiry {
  id: number;
  idPropiedad: number;
  tituloPropiedad: string;
  tipo: string;
  nombre: string;
  telefono: string;
  email?: string;
  mensaje?: string;
  fechaPreferida?: string;
  estado: string;
  fechaCreacion: string;
}

export interface Subscription {
  id: number;
  plan: string;
  anunciante: string;
  nitAnunciante?: string;
  estado: string;
  montoBs: number;
  metodoPago: string;
  referenciaPago: string;
  numeroFactura?: string;
  observacion?: string;
  fechaSolicitud: string;
  fechaInicio?: string;
  fechaFin?: string;
}

export interface PendingAdvertiser {
  idTrabajador: number;
  nombreCompleto: string;
  ci: string;
  nit?: string;
  telefono: string;
  email: string;
  fechaRegistro: string;
  propiedades: number;
  observacionVerificacion?: string;
  /** Mandatory verification steps already fulfilled. */
  pasosCumplidos: number;
  pasosObligatorios: number;
}

// ----- Property documents (private, shown only with a watermark) -----

export type PropertyDocumentType = 'FolioReal' | 'Titulo' | 'Plano' | 'Impuestos' | 'Autorizacion' | 'Otro';
/** Identity documents of the advertiser account (not tied to a listing). */
export type AccountDocumentType = 'CiAnverso' | 'CiReverso';
export type DocumentType = PropertyDocumentType | AccountDocumentType;
export type DocumentStatus = 'Pendiente' | 'Aprobado' | 'Rechazado';

/** User-facing label of each document type. */
export const DOCUMENT_TYPE_LABELS: Record<DocumentType, string> = {
  FolioReal: 'Folio real',
  Titulo: 'Testimonio / título de propiedad',
  Plano: 'Plano aprobado',
  Impuestos: 'Impuestos al día',
  Autorizacion: 'Autorización del propietario',
  Otro: 'Otro',
  CiAnverso: 'CI anverso',
  CiReverso: 'CI reverso',
};

/** Types an advertiser can upload for a listing. */
export const PROPERTY_DOCUMENT_TYPES: PropertyDocumentType[] = ['FolioReal', 'Titulo', 'Plano', 'Impuestos', 'Autorizacion', 'Otro'];
export const ACCOUNT_DOCUMENT_TYPES: AccountDocumentType[] = ['CiAnverso', 'CiReverso'];

export interface PropertyDocument {
  id: number;
  /** Null for account (identity) documents. */
  idPropiedad: number | null;
  tituloPropiedad: string;
  idTrabajador: number;
  anunciante: string;
  tipo: DocumentType;
  nombreOriginal: string;
  tamanoBytes: number;
  estado: DocumentStatus;
  observacion?: string;
  fechaSubida: string;
  fechaRevision?: string;
  /** Checklist item codes confirmed by the reviewer on approval. */
  checksCumplidos: string[];
  revisadoPor?: string;
}

export interface ChecklistItem {
  codigo: string;
  texto: string;
}

/** Review checklist by document type. */
export type DocumentChecklist = Partial<Record<DocumentType, ChecklistItem[]>>;

// ----- Advertiser verification procedure -----

export type VerificationStepCode = 'IDENTIDAD' | 'CONTACTO' | 'NIT' | 'TITULARIDAD';
export type VerificationStepStatus = 'Pendiente' | 'Cumplido' | 'Observado' | 'NoAplica';

export interface VerificationStep {
  codigo: VerificationStepCode;
  titulo: string;
  descripcion: string;
  automatico: boolean;
  obligatorio: boolean;
  estado: VerificationStepStatus;
  nota?: string;
  revisadoPor?: string;
  fecha?: string;
}

export interface VerificationEvent {
  fecha: string;
  usuario: string;
  accion: string;
  detalle?: string;
}

export interface VerificationProcedure {
  idTrabajador: number;
  nombreCompleto: string;
  ci: string;
  nit?: string;
  telefono: string;
  email: string;
  verificado: boolean;
  activo: boolean;
  observacionVerificacion?: string;
  pasos: VerificationStep[];
  puedeAprobar: boolean;
  faltantes: string[];
  documentosCuenta: PropertyDocument[];
  eventos: VerificationEvent[];
}

/** What the advertiser sees about their own verification (GET /Cuenta/Verificacion). */
export interface MyVerification {
  verificado: boolean;
  observacionVerificacion?: string;
  pasos: VerificationStep[];
  documentosCuenta: PropertyDocument[];
}

// ----- Admin -----

export interface AdminSummary {
  anunciantes: number;
  anunciantesPendientes: number;
  anunciantesSuspendidos: number;
  propiedadesPublicadas: number;
  /** Active listings of advertisers that are not verified or are suspended. */
  propiedadesOcultas: number;
  documentosPendientes: number;
  pagosPendientes: number;
  ingresosMesBs: number;
  suscripcionesActivas: number;
  consultasMes: number;
}

export type AdvertiserStatus = 'Pendiente' | 'Verificado' | 'Suspendido';

export interface AdminAdvertiser {
  idTrabajador: number;
  nombreCompleto: string;
  ci: string;
  nit?: string;
  telefono: string;
  email: string;
  verificado: boolean;
  activo: boolean;
  /** Plan name (the contract does not fix its shape, so a Plan object is accepted too). */
  plan?: string | Plan | null;
  planVence?: string;
  propiedadesActivas: number;
  documentosPendientes: number;
  fechaRegistro: string;
}

export interface AdminAdvertiserDetail extends AdminAdvertiser {
  observacionVerificacion?: string;
  propiedades: Listing[];
  documentos: PropertyDocument[];
  suscripciones: Subscription[];
}

/** Account status shown to the admin: suspension wins over verification. */
export function advertiserStatus(a: Pick<AdminAdvertiser, 'activo' | 'verificado'>): AdvertiserStatus {
  if (!a.activo) return 'Suspendido';
  return a.verificado ? 'Verificado' : 'Pendiente';
}

export function planName(plan: AdminAdvertiser['plan']): string {
  if (!plan) return 'Sin plan';
  return typeof plan === 'string' ? plan : plan.nombre;
}
