import { ItemInventario } from './inventario.model';

export interface EliminacionRealizada {
  idMedicamento: number;
  nombreMedicamento: string;
  lotesEliminados: number;
  unidadesDadasDeBaja: number;
  mensaje: string;
}

export interface ResumenEliminacionMedicamento {
  idMedicamento: number;
  nombreMedicamento: string;
  lotesActivos: number;
  unidadesTotales: number;
  lotesCaducados: number;
}

export interface ObjetivoEliminacion {
  tipo: 'lote' | 'medicamento';
  item: ItemInventario;
}

export interface ResultadoEliminacion {
  tipo: 'exito' | 'error';
  mensaje: string;
}
