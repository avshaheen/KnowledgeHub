import { HttpClient, HttpEvent } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { CompanyDocument } from '../models';

/** Calls DocumentsController. The token is added by authInterceptor. */
@Injectable({ providedIn: 'root' })
export class DocumentsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/documents';

  list(): Observable<CompanyDocument[]> {
    return this.http.get<CompanyDocument[]>(this.baseUrl);
  }

  departments(): Observable<string[]> {
    return this.http.get<string[]>(`${this.baseUrl}/departments`);
  }

  /** Emits upload progress events and finally the response. */
  upload(file: File, department: string): Observable<HttpEvent<CompanyDocument>> {
    const form = new FormData();
    form.append('file', file, file.name);
    form.append('department', department);
    return this.http.post<CompanyDocument>(this.baseUrl, form, { observe: 'events', reportProgress: true });
  }

  addSamples(): Observable<{ added: number }> {
    return this.http.post<{ added: number }>(`${this.baseUrl}/samples`, {});
  }

  reprocess(id: string): Observable<CompanyDocument> {
    return this.http.post<CompanyDocument>(`${this.baseUrl}/${id}/reprocess`, {});
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  /**
   * Opens the original file in a new tab. A normal link can't be used, because the browser
   * would not send the Authorization header: so we download it with HttpClient (which adds the token)
   * and open the downloaded copy. PDFs jump to the page with #page=N.
   */
  open(id: string, page?: number | null): void {
    const tab = window.open('', '_blank'); // opened right away, so popup blockers allow it
    this.http.get(`${this.baseUrl}/${id}/file`, { responseType: 'blob' }).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        if (tab) {
          tab.location.href = url + (page ? `#page=${page}` : '');
        }
        setTimeout(() => URL.revokeObjectURL(url), 60_000);
      },
      error: () => tab?.close(),
    });
  }
}
