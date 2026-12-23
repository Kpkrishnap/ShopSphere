import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { StatusBadgeComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-admin-audit-logs',
  standalone: true,
  imports: [CommonModule, FormsModule, StatusBadgeComponent],
  template: `
    <div class="d-flex flex-wrap justify-content-between align-items-center gap-3 mb-4">
      <h1 class="ss-section-title">Security & Audit Trail</h1>
      <div class="d-flex gap-2">
        <input class="ss-input" style="width:240px;" [(ngModel)]="search" (keyup.enter)="load()" placeholder="Search action or email..." />
        <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="load()">Filter</button>
      </div>
    </div>
    <div class="ss-table-wrap">
      <table class="ss-table">
        <thead><tr><th>Timestamp</th><th>Actor</th><th>Action</th><th>Entity</th><th>IP Address</th><th>Metadata</th></tr></thead>
        <tbody>
          @for (log of logs; track log.id) {
            <tr>
              <td class="small">{{ log.timestamp | date:'medium' }}</td>
              <td class="fw-semibold">{{ log.userEmail || 'system' }}</td>
              <td><app-status-badge [label]="log.action" variant="info" /></td>
              <td class="small">{{ log.entityName }}</td>
              <td><code class="small">{{ log.ipAddress || '—' }}</code></td>
              <td class="small text-muted">{{ log.metadataJson || '—' }}</td>
            </tr>
          } @empty {
            <tr><td colspan="6" class="text-center text-muted py-4">No audit events recorded yet.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `
})
export class AdminAuditLogsComponent implements OnInit {
  private readonly api = inject(ApiService);
  logs: any[] = [];
  search = '';
  ngOnInit(): void { this.load(); }
  load(): void { this.api.getAuditLogs(undefined, this.search || undefined).subscribe(res => this.logs = res.data.items); }
}

