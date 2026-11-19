export interface ApiResponse<T> {
  esCorrecto: boolean;
  valor?: T;
  mensaje?: string;
}

export interface Page<T> {
  elementos: T[];
  total: number;
  pagina: number;
  tamanioPagina: number;
}

export interface PublicProperty {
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
  fechaPublicacion: string;
  anunciante: string;
  /** True when an admin approved the folio real (the documents themselves are never public). */
  documentacionVerificada: boolean;
}

export interface CatalogFilters {
  operacion?: string;
  tipo?: string;
  zona?: string;
  precioMin?: number;
  precioMax?: number;
  habitaciones?: number;
  orden?: string;
  pagina?: number;
  tamanio?: number;
}

export interface FilterOptions {
  zonas: string[];
  tipos: string[];
}

export interface Plan {
  id: number;
  nombre: string;
  descripcion: string;
  precioMensualBs: number;
  maxPublicaciones: number;
  maxDestacadas: number;
}

export interface NewInquiry {
  idPropiedad: number;
  tipo: 'Contacto' | 'Visita';
  nombre: string;
  telefono: string;
  email?: string;
  mensaje?: string;
  fechaPreferida?: string;
  aceptaPrivacidad: boolean;
}
