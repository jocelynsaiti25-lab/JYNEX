import { ItemInventario } from './inventario.model';

export interface EliminacionRealizada {
  idMedicamento: number;
  nombreMedicamento: string;
  lotesEliminados: number;
  unidadesDadasDeBaja: number;
  mensaje: string;
}

export interface ObjetivoEliminacion {
  tipo: 'lote' | 'medicamento';
  item: ItemInventario;
  lotes: number;
  unidades: number;
  lotesCaducados: number;
}

export interface ResultadoEliminacion {
  tipo: 'exito' | 'error';
  mensaje: string;
}
