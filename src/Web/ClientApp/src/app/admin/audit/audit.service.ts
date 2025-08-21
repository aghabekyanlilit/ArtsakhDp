import {inject, Injectable} from '@angular/core';
import {AuditsClient} from "../../web-api-client";

export class GetAuditQuery{
  id: string;
  dateFrom: string;
  dateTo: string;
  tableName: string;
  pageNumber: number;
  pageSize: number;
}

@Injectable({
  providedIn: 'root'
})
export class AuditService {
  #audits = inject(AuditsClient);

  getAudits(query: GetAuditQuery){
    return this.#audits.audits_GetAuditLog(query.id, query.dateFrom, query.dateTo, query.tableName,
      query.pageNumber, query.pageSize)
  }

  getAuditTableName(){
    return this.#audits.audits_GetAuditTableNames()
  }
}
