import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, output, signal, untracked } from '@angular/core';

import {
  ObjetivoEliminacion,
  ResultadoEliminacion,
  ResumenEliminacionMedicamento,
} from '../../core/models/eliminacion-inventario.model';
import { EliminacionInventarioService } from '../../core/services/eliminacion-inventario.service';
import { ConfirmacionComponent } from '../../shared/components/confirmacion/confirmacion.component';
import { LONGITUD_MAXIMA_MOTIVO, validarMotivo } from '../baja-lotes/baja-lote.component';

interface ErrorApi {
  detail?: string;
  errores?: string[];
}

type Paso = 'motivo' | 'confirmar' | null;

export function normalizarNombre(texto: string): string {
  return texto.trim().replace(/\s+/g, ' ').toLowerCase();
}

@Component({
  selector: 'app-eliminar-inventario',
  standalone: true,
  imports: [ConfirmacionComponent],
  templateUrl: './eliminar-inventario.component.html',
  styleUrl: './eliminar-inventario.component.scss',
})
export class EliminarInventarioComponent {
  private readonly servicio = inject(EliminacionInventarioService);

  readonly objetivo = input<ObjetivoEliminacion | null>(null);
  readonly terminada = output<ResultadoEliminacion>();
  readonly cancelada = output<void>();

  readonly paso = signal<Paso>(null);
  readonly motivo = signal('');
  readonly nombreEscrito = signal('');
  readonly errorMotivo = signal<string | null>(null);
  readonly errorNombre = signal<string | null>(null);
  readonly enviando = signal(false);
  readonly resumen = signal<ResumenEliminacionMedicamento | null>(null);
  readonly cargandoResumen = signal(false);
  readonly errorResumen = signal<string | null>(null);
  readonly longitudMaxima = LONGITUD_MAXIMA_MOTIVO;

  readonly esMedicamento = computed(() => this.objetivo()?.tipo === 'medicamento');
  readonly datos = computed(() => {
    const objetivo = this.objetivo();
    if (!objetivo) return null;
    if (objetivo.tipo === 'lote') {
      return {
        lotes: 1,
        unidades: objetivo.item.existencias,
        lotesCaducados: objetivo.item.estaCaducado ? 1 : 0,
      };
    }
    const resumen = this.resumen();
    return resumen
      ? { lotes: resumen.lotesActivos, unidades: resumen.unidadesTotales, lotesCaducados: resumen.lotesCaducados }
      : null;
  });
  readonly listo = computed(() => this.datos() !== null && !this.cargandoResumen());
  readonly exigeNombre = computed(() => {
    const objetivo = this.objetivo();
    const datos = this.datos();
    return !!objetivo && !!datos && (objetivo.tipo === 'medicamento' || datos.unidades > 0);
  });
  readonly titulo = computed(() => (this.esMedicamento() ? 'Eliminar medicamento' : 'Eliminar lote'));

  constructor() {
    effect(() => {
      const objetivo = this.objetivo();
      untracked(() => {
        this.motivo.set('');
        this.nombreEscrito.set('');
        this.errorMotivo.set(null);
        this.errorNombre.set(null);
        this.enviando.set(false);
        this.resumen.set(null);
        this.errorResumen.set(null);
        this.cargandoResumen.set(false);
        this.paso.set(objetivo ? 'motivo' : null);
        if (objetivo?.tipo === 'medicamento') {
          this.cargarResumen();
        }
      });
    });
  }

  cargarResumen(): void {
    const objetivo = this.objetivo();
    if (!objetivo || objetivo.tipo !== 'medicamento') return;

    this.errorResumen.set(null);
    this.cargandoResumen.set(true);
    this.servicio.consultarResumenMedicamento(objetivo.item.idMedicamento).subscribe({
      next: (resumen) => {
        if (this.objetivo() !== objetivo) return;
        this.resumen.set(resumen);
        this.cargandoResumen.set(false);
      },
      error: () => {
        if (this.objetivo() !== objetivo) return;
        this.errorResumen.set('No se pudo obtener el resumen de lotes. Inténtalo de nuevo.');
        this.cargandoResumen.set(false);
      },
    });
  }

  actualizarMotivo(valor: string): void {
    this.motivo.set(valor);
    if (this.errorMotivo()) {
      this.errorMotivo.set(validarMotivo(valor));
    }
  }

  actualizarNombre(valor: string): void {
    this.nombreEscrito.set(valor);
    if (this.errorNombre()) {
      this.errorNombre.set(this.validarNombre());
    }
  }

  continuar(): void {
    if (!this.listo()) return;
    const errorMotivo = validarMotivo(this.motivo());
    const errorNombre = this.validarNombre();
    this.errorMotivo.set(errorMotivo);
    this.errorNombre.set(errorNombre);
    if (errorMotivo || errorNombre) return;
    this.paso.set('confirmar');
  }

  confirmar(): void {
    const objetivo = this.objetivo();
    if (!objetivo || this.enviando() || !this.listo()) return;

    this.enviando.set(true);
    const motivo = this.motivo().trim();
    const peticion =
      objetivo.tipo === 'lote' && objetivo.item.idLote !== null
        ? this.servicio.eliminarLote(objetivo.item.idLote, motivo)
        : this.servicio.eliminarMedicamento(objetivo.item.idMedicamento, motivo);

    peticion.subscribe({
      next: (resultado) => {
        this.paso.set(null);
        this.enviando.set(false);
        this.terminada.emit({
          tipo: 'exito',
          mensaje: resultado.mensaje || (objetivo.tipo === 'lote' ? 'Lote eliminado' : 'Medicamento eliminado'),
        });
      },
      error: (error: HttpErrorResponse) => {
        this.paso.set(null);
        this.enviando.set(false);
        this.terminada.emit({ tipo: 'error', mensaje: mensajeDeError(error, objetivo.tipo) });
      },
    });
  }

  cancelar(): void {
    if (this.enviando()) return;
    this.paso.set(null);
    this.cancelada.emit();
  }

  private validarNombre(): string | null {
    const objetivo = this.objetivo();
    if (!objetivo || !this.exigeNombre()) return null;
    const esperado = normalizarNombre(objetivo.item.nombreComercial);
    return normalizarNombre(this.nombreEscrito()) === esperado
      ? null
      : 'El nombre escrito no coincide con el nombre comercial';
  }
}

function mensajeDeError(error: HttpErrorResponse, tipo: 'lote' | 'medicamento'): string {
  const cuerpo = (error.error ?? {}) as ErrorApi;
  if (error.status === 404) return cuerpo.detail ?? `El ${tipo} ya no existe.`;
  if (error.status === 400 && cuerpo.errores?.length) return cuerpo.errores.join(' ');
  return tipo === 'lote' ? 'No se pudo eliminar el lote' : 'No se pudo eliminar el medicamento';
}
