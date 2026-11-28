import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';
import { EliminacionRealizada, ResumenEliminacionMedicamento } from '../models/eliminacion-inventario.model';

@Injectable({ providedIn: 'root' })
export class EliminacionInventarioService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/inventario`;

  consultarResumenMedicamento(idMedicamento: number): Observable<ResumenEliminacionMedicamento> {
    return this.http.get<ResumenEliminacionMedicamento>(
      `${this.apiUrl}/medicamentos/${idMedicamento}/resumen-eliminacion`,
    );
  }

  eliminarLote(idLote: number, motivo: string): Observable<EliminacionRealizada> {
    return this.http.post<EliminacionRealizada>(`${this.apiUrl}/lotes/${idLote}/eliminacion`, { motivo });
  }

  eliminarMedicamento(idMedicamento: number, motivo: string): Observable<EliminacionRealizada> {
    return this.http.post<EliminacionRealizada>(`${this.apiUrl}/medicamentos/${idMedicamento}/eliminacion`, { motivo });
  }
}
