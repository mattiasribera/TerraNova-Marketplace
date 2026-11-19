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
}
